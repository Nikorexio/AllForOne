using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Remoting.Activation;
using System.Threading.Tasks;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using AllForOne.SimpleEXtensionsSimulacrum;
using AllForOne.SimpleEXtensionsSimulacrum.CachedObjects;
using AllForOne.SimpleEXtensionsSimulacrum.CommonTasks;
using AllForOne.SimpleEXtensionsSimulacrum.Global;
using AllForOne.SimpleEXtensionsSimulacrum.Positions;
using DreamPoeBot.BotFramework;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot.Pathfinding;
using DreamPoeBot.Loki.Game.GameData;
using LootItemTask = AllForOne.SimpleEXtensionsSimulacrum.CommonTasks.LootItemTask;
using DreamPoeBot.Loki.Game.NativeWrappers;

namespace AllForOne.Simulacrum
{
    public class SpecialObjectTask : ITask
    {
        private const int MaxInteractionAttempts = 5;

        private static readonly Interval TickInterval = new Interval(200);

        public static readonly List<CachedObject> Objects = new List<CachedObject>();

        private static bool _enabled = true;
        public static bool getPos = true;
        private static CachedObject _current;
        private static Func<Task> _postInteraction;
        public static bool IsInteracted = false;
        public static bool MustLoot = false;
        private static List<WalkablePosition> positions;
        public static int CurrentWave = 0;
        public async Task<bool> Run()
        {
            if (!World.CurrentArea.IsCombatArea)
                return false;

            if (_current == null)
            {
                if ((_current = Objects.ClosestValid()) == null)
                    return false;
            }

            if (StashTask.timesScrolled > 0)
            {
                for (int i = 0; i < StashTask.timesScrolled;i++)
                {
                    MouseManager.ScrollMouseDown();
                    StashTask.timesScrolled--;
                }
            }
            if (LootItemTask.timesScrolled > 0)
            {
                for (int i = 0; i < LootItemTask.timesScrolled;i++)
                {
                    MouseManager.ScrollMouseDown();
                    LootItemTask.timesScrolled--;
                }
            }

            GlobalLog.Warn("CHECK");
            var pos = _current.Position;
            //var pos = positions.Find(p => p.Name.Contains("Stash"));
            if (pos.IsFar || pos.IsFarByPath)
            {
                if (!pos.TryCome())
                {
                    GlobalLog.Error($"[SpecialObjectTask] Fail to move to {pos}. Marking this special object as unwalkable.");
                    _current.Unwalkable = true;
                    _current = null;
                }
                return true;
            }

            GlobalLog.Warn("CHECK!!!");
            var obj = _current.Object;
            if (obj == null || !obj.IsTargetable)
            {
                Objects.Remove(_current);
                _current = null;
                return true;
            }

            if (_current.Position == positions.Find(p => p.Name.Contains("Loot")))
            {
                await pos.ComeAtOnce();
                MustLoot = true;
                _current.Ignored = true;
                _current = null;
                return true;
            }

            GlobalLog.Warn("CHECK@@@@");
            if (IsInteracted)
            {
                //MustLoot = true;
                IsInteracted = false;
                //await positions.Find(p => p.Name.Contains("Loot")).ComeAtOnce();
            }
            GlobalLog.Warn("ISINTERACTED AFTER@@@@");
            var name = _current.Position.Name;

            var attempts = ++_current.InteractionAttempts;
            if (attempts > MaxInteractionAttempts)
            {
                GlobalLog.Error($"[SpecialObjectTask] All attempts to interact with \"{name}\" have been spent. Now ignoring it.");
                _current.Ignored = true;
                _current = null;
                return true;
            }
            //await positions.Find(p => p.Name.Contains("Afflictionator")).ComeAtOnce();
            if (await PlayerAction.Interact(obj, () => !obj.Fresh().IsTargetable, $"\"{name}\" interaction", 1000))
            {
                if (_postInteraction != null)
                    await _postInteraction();
                MapExplorationTask.Move = false;
                CremationRoutine.CremationRoutine.countdown.Restart();
                CremationRoutine.CremationRoutine.FirstUse = true;
                MapExplorationTask._waitForMobSpawn.Restart();
                IsInteracted = true;
                MustLoot = false;
                LootItemTask.Looted = false;
                CremationRoutine.CremationRoutine.TemporaryIgnoredObjects.Clear();
                ApplyIncubators.isAvailable = true;
                SimulacrumBot.IsOnRun = true;
            }
            else
            {
                await Wait.SleepSafe(500);
            }
            return true;
        }

        private static bool IsTemporaryIgnored(int id)
        {
            if (CremationRoutine.CremationRoutine.TemporaryIgnoredObjects.TryGetValue(id, out var sw))
            {
                if (sw.Elapsed >= CremationRoutine.CremationRoutine.IgnoringTime)
                {
                    CremationRoutine.CremationRoutine.TemporaryIgnoredObjects.Remove(id);
                    return false;
                }
                return true;
            }
            return false;
        }

        public void Tick()
        {
            if (MapExplorationTask.MapCompleted)
                return;

            if (!TickInterval.Elapsed)
                return;
            
            if (!LokiPoe.IsInGame || !World.CurrentArea.IsCombatArea)
                return;

            if (getPos)
            {
                positions = GetPositions();
                getPos = false;
            }

            foreach (var icon in LokiPoe.InstanceInfo.MinimapIcons)
            {
                if (icon.MinimapIcon.Name.Contains("LootFilter") &&
                    (icon.LastSeenPosition == positions.Find(p => p.Name.Contains("Loot"))))
                {
                    if (CombatAreaCache.Current.Items.FindAll(i => !i.Ignored && !i.Unwalkable).Count > 0 && !LootItemTask.MustStash)
                    {
                        var id = icon.NetworkObject.Id;
                        var cached = Objects.Find(s => s.Id == id);
                        if (icon.NetworkObject.IsTargetable)
                        {
                            if (cached == null)
                            {
                                var pos = positions.Find(p => p.Name.Contains("Loot"));
                                Objects.Add(new CachedObject(icon.NetworkObject.Id, pos));
                                GlobalLog.Debug($"[SpecialObjectTask] Registering {pos}");
                            }
                        }
                        else
                        {
                            if (cached != null)
                            {
                                if (cached == _current) _current = null;
                                Objects.Remove(cached);
                            }
                        }
                    }
                }
            }

            var obj = LokiPoe.ObjectManager.AflictionInitiator;
            if (obj != null)
            {
                if (obj.CurrentWave >=0)
                    CurrentWave = obj.CurrentWave;
                var id = obj.Id;
                var cached = Objects.Find(s => s.Id == id);
                if (obj.IsTargetable)
                {
                    if (cached == null)
                    {
                        var pos = obj.WalkablePosition(5, 20);
                        Objects.Add(new CachedObject(obj.Id, pos));
                        GlobalLog.Debug($"[SpecialObjectTask] Registering {pos}");
                    }
                }
                else
                {
                    if (cached != null)
                    {
                        if (cached == _current) _current = null;
                        Objects.Remove(cached);
                    }
                }
            }
        }

        private static void Reset(string areaName)
        {
            _enabled = false;
            _current = null;
            _postInteraction = null;
            Objects.Clear();
            getPos = true;

            //if (LokiPoe.LocalData.MapMods.ContainsKey(StatTypeGGG.MapZanaSubareaMission))
            //{
            //    GlobalLog.Info("[SpecialObjectTask] Zana map detected.");
            //    _enabled = true;
            //    return;
            //}
            if (areaName == MapNames.OlmecSanctum)
            {
                _enabled = true;
                _postInteraction = OlmecPostInteraction;
                return;
            }
            if (areaName == MapNames.MaoKun)
            {
                _enabled = true;
                _postInteraction = MaoKunPostInteraction;
                return;
            }
            if (areaName == MapNames.Desert ||
                areaName == MapNames.WastePool ||
                areaName == MapNames.WhakawairuaTuahu)
            {
                _enabled = true;
            }
        }

        private static readonly HashSet<string> SpecialObjectMetadata = new HashSet<string>
        {
            "Afflictionator"
            // Zana quest objects
            //"Metadata/Effects/Environment/artifacts/Gaius/ObjectiveTablet",
            //"Metadata/Effects/Environment/artifacts/Gaius/TimeTablet",

            //// Desert - Storm-Weathered Chest
            //"Metadata/Terrain/EndGame/MapDesert/Objects/MummyEventChest",

            //// Waste Pool - Valve
            //"Metadata/Monsters/Doedre/DoedreSewer/DoedreCauldronValve",

            //// Whakawairua Tuahu - Ancient Seal
            //"Metadata/Terrain/EndGame/MapShipGraveyardCagan/Objects/IncaReleaseBall",

            //// Olmec's Sanctum - Silver Monkey body parts
            //"Metadata/Terrain/EndGame/MapIncaUniqueLegends/Objects/LegendsGlyph1",
            //"Metadata/Terrain/EndGame/MapIncaUniqueLegends/Objects/LegendsGlyph2",
            //"Metadata/Terrain/EndGame/MapIncaUniqueLegends/Objects/LegendsGlyph3",
            //"Metadata/Terrain/EndGame/MapIncaUniqueLegends/Objects/LegendsGlyph4",
            //"Metadata/Terrain/EndGame/MapIncaUniqueLegends/Objects/LegendsGlyphMain",

            //// Mao Kun - Fairgraves
            //"Metadata/Terrain/EndGame/MapTreasureIsland/Objects/FairgravesTreasureIsland",
        };

        public static readonly WalkablePosition Hysteria_Stash = new WalkablePosition("Stash", new Vector2i(287, 350),5);
        public static readonly WalkablePosition Hysteria_Loot = new WalkablePosition("Loot", new Vector2i(202, 350),5);

        public static readonly WalkablePosition Hysteria_Afflictionator =
            new WalkablePosition("Afflictionator", new Vector2i(309, 391),5);

        public static readonly WalkablePosition Lunacy_Stash = new WalkablePosition("Stash", new Vector2i(386, 630),5);
        public static readonly WalkablePosition Lunacy_Loot = new WalkablePosition("Loot", new Vector2i(324, 621),5);

        public static readonly WalkablePosition Lunacy_Afflictionator =
            new WalkablePosition("Afflictionator", new Vector2i(355, 669),5);

        public static readonly WalkablePosition
            Enraptured_Stash = new WalkablePosition("Stash", new Vector2i(593, 627),5);
        public static readonly WalkablePosition Enraptured_Loot = new WalkablePosition("Loot", new Vector2i(544, 648),5);

        public static readonly WalkablePosition Enraptured_Afflictionator =
            new WalkablePosition("Afflictionator", new Vector2i(552, 705),5);
        public static readonly WalkablePosition Syndrome_Stash = new WalkablePosition("Stash", new Vector2i(316, 449),5);
        public static readonly WalkablePosition Syndrome_Loot = new WalkablePosition("Loot", new Vector2i(322, 407),5);

        public static readonly WalkablePosition Syndrome_Afflictionator =
            new WalkablePosition("Afflictionator", new Vector2i(382, 481),5);

        public static readonly WalkablePosition Delusion_Stash = new WalkablePosition("Stash", new Vector2i(374, 300),5);
        public static readonly WalkablePosition Delusion_Loot = new WalkablePosition("Loot", new Vector2i(417, 278),5);

        public static readonly WalkablePosition Delusion_Afflictionator =
            new WalkablePosition("Afflictionator", new Vector2i(439, 366),5);

        private static List<WalkablePosition> GetPositions()
        {
            DatWorldAreaWrapper area = World.CurrentArea;
            switch (area.Name)
            {
                case "Hysteriagate":

                    return new List<WalkablePosition>()
                    {
                        Hysteria_Stash,
                        Hysteria_Loot,
                        Hysteria_Afflictionator
                    };
                case "Lunacy's Watch":
                    return new List<WalkablePosition>()
                    {
                        Lunacy_Stash,
                        Lunacy_Loot,
                        Lunacy_Afflictionator
                    };
                case "The Bridge Enraptured":
                    return new List<WalkablePosition>()
                    {
                        Enraptured_Stash,
                        Enraptured_Loot,
                        Enraptured_Afflictionator
                    };
                case "The Syndrome Encampment":
                    return new List<WalkablePosition>()
                    {
                        Syndrome_Stash,
                        Syndrome_Loot,
                        Syndrome_Afflictionator
                    };
                case "Oriath Delusion":
                    return new List<WalkablePosition>()
                    {
                        Delusion_Stash,
                        Delusion_Loot,
                        Delusion_Afflictionator
                    };
            }

            return null;
        }

        internal static void ToggleRhoaNests(bool enable)
        {
            if (enable)
            {
                SpecialObjectMetadata.Add("Metadata/Terrain/EndGame/MapSaltFlats/Objects/AngeredBird");
                SpecialObjectMetadata.Add("Metadata/Terrain/EndGame/MapSwampFetid/Objects/AngeredBird");
            }
            else
            {
                SpecialObjectMetadata.Remove("Metadata/Terrain/EndGame/MapSaltFlats/Objects/AngeredBird");
                SpecialObjectMetadata.Remove("Metadata/Terrain/EndGame/MapSwampFetid/Objects/AngeredBird");
            }
        }

        private static async Task OlmecPostInteraction()
        {
            await Wait.For(() => CombatAreaCache.Current.AreaTransitions
                .Any(a => a.Position.Name == MapNames.OlmecSanctum && a.Position.Distance < 200), "area transition activation");
        }

        private static async Task MaoKunPostInteraction()
        {
            GlobalLog.Warn("[SpecialObjectTask] Fairgraves has been interacted. Now resetting the Explorer.");
            CombatAreaCache.Current.Explorer.BasicExplorer.Reset();
        }

        public MessageResult Message(Message message)
        {
            var id = message.Id;
            if (id == SimulacrumBot.Messages.NewSimulacrumEntered)
            {
                GlobalLog.Info("[SpecialObjectTask] Reset.");

                Reset(message.GetInput<string>());

                if (_enabled)
                    GlobalLog.Info("[SpecialObjectTask] Enabled.");

                return MessageResult.Processed;
            }
            if (id == ComplexExplorer.LocalTransitionEnteredMessage)
            {
                GlobalLog.Info("[SpecialObjectTask] Resetting unwalkable flags.");
                foreach (var speacialObj in Objects)
                {
                    speacialObj.Unwalkable = false;
                }
                return MessageResult.Processed;
            }
            return MessageResult.Unprocessed;
        }

        #region Unused interface methods

        public async Task<LogicResult> Logic(Logic logic)
        {
            return LogicResult.Unprovided;
        }

        public void Start()
        {
        }

        public void Stop()
        {
        }

        public string Name => "SpecialObjectTask";
        public string Description => "Task that handles objects specific to certain maps.";
        public string Author => "ExVault";
        public string Version => "1.0";

        #endregion
    }
}