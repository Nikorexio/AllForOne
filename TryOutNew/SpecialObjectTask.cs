using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Bot.Pathfinding;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.Objects;
using System.Diagnostics;
using AllForOne.SimpleEXtensions;
using AllForOne.SimpleEXtensions.CachedObjects;
using AllForOne.SimpleEXtensions.Global;

namespace AllForOne.TryOutNew
{
    public class SpecialObjectTask : ITask
    {
       private const int MaxInteractionAttempts = 10;

        private static readonly Interval TickInterval = new Interval(200);

        private static readonly List<CachedObject> Objects = new List<CachedObject>();
        
        //private static bool Available = true;
        //private static bool DeAvailable = true;

        //private static bool crucibleBlocked = false;
        //private static bool crucibleRestart = false;
        //private readonly Stopwatch _crucible = Stopwatch.StartNew();

        private static bool _enabled = true;
        private static CachedObject _current;
        private static Func<Task> _postInteraction;

        public async Task<bool> Run()
        {
            if (!_enabled || !World.CurrentArea.IsCombatArea)
                return false;
            //var sanc = LokiPoe.ObjectManager.Objects.Find(o => o.Metadata.Contains("Metadata/Terrain/Leagues/Sanctum/Objects/SanctumWorldTransition"));
            //if (sanc != null && Available) 
            //{
            //    var posi = sanc.Position;
            //    GlobalLog.Warn($"Blacklisting SanctumWorldTransition at {posi}");    
            //    ExilePather.PolyPathfinder.AddObstacle(posi,25);
            //    ExilePather.PolyPathfinder.UpdateObstacles();
            //    Available = false;
            //}
            //else if (sanc != null && sanc.Components.TransitionableComponent?.Flag1 != 1 && DeAvailable)
            //{
            //    var posi = sanc.Position;
            //    GlobalLog.Warn($"Removing from blacklist SanctumWorldTransition at {posi}");    
            //    ExilePather.PolyPathfinder.RemoveObstacle(posi);
            //    ExilePather.PolyPathfinder.UpdateObstacles();
            //    DeAvailable = false;
            //}
            if (_current == null)
            {
                if ((_current = Objects.ClosestValid()) == null)
                    return false;
            }
            //GlobalLog.Warn("AFTER NULL");
           //   if (_current.Object.Components.TransitionableComponent.Flag1 != 1 && _current.Object.Metadata.Contains("Metadata/Terrain/Missions/CraftingUnlocks"))
           //  {
           //       _current.Ignored = true;
           //     _current = null;
           //     return true;
           //  }
           var pos = _current.Position;
            if ((pos.IsFar || pos.IsFarByPath))// && !_current.Object.Metadata.Contains("SanctumWorldTransition"))
            {
                if (!await pos.TryCome())
                {
                    GlobalLog.Error($"[SpecialObjectTask] Fail to move to {pos}. Marking this special object as unwalkable.");
                    _current.Unwalkable = true;
                    _current = null;
                }
                return true;
            }
            //GlobalLog.Warn("AFTER POS");
            var obj = _current.Object;
            
            //GlobalLog.Warn((obj.Components.TransitionableComponent.Flag1 != 1 && obj.Metadata.Contains("Metadata/Terrain/Missions/CraftingUnlocks")));

            if (obj == null || !obj.IsTargetable)// || (obj.Components.TransitionableComponent.Flag1 != 1 && obj.Metadata.Contains("Metadata/Terrain/Missions/CraftingUnlocks")))
            {
                Objects.Remove(_current);
                _current = null;
                return true;
            }
            //GlobalLog.Warn("AFTER OBJ NULL");
            //var canSee = ExilePather.CanObjectSee(LokiPoe.Me, obj);
            var canReach = ExilePather.PathExistsBetween(LokiPoe.MyPosition, obj.Position);

            var name = _current.Position.Name;

            var attempts = ++_current.InteractionAttempts;
            if (attempts > MaxInteractionAttempts)
            {
                GlobalLog.Error($"[SpecialObjectTask] All attempts to interact with \"{name}\" have been spent. Now ignoring it.");
                _current.Ignored = true;
                _current = null;
                return true;
            }

            if (obj.Metadata.Contains("Metadata/Terrain/Missions/CraftingUnlocks") && obj.Components.TransitionableComponent.Flag1 == 1 && canReach)
            {
                if (await obj.WalkablePosition(5, 20).TryComeAtOnce())
                {

                    if (!await CraftingRecipeInteraction(obj))
                    {
                        await PlayerAction.Interact(obj);
                    }
                }
            }

            if (obj.Metadata.Contains("Metadata/Terrain/Leagues/Betrayal/Objects/BetrayalMakeChoice"))
            {
                //await obj.AsTownNpc().OpenDialogPanel();
                await PlayerAction.Interact(obj);
                await BetrayalInteraction();
            }

            //if (obj.Metadata.Contains("Envoy"))
            //{
            //    await PlayerAction.Interact(obj);
            //    await obj.AsTownNpc().OpenDialogPanel();
            //    await Coroutines.CloseBlockingWindows();
            //    _current.Ignored = true;
            //    _current = null;
            //    return true;
            //}
            //GlobalLog.Warn("Here???");
            if (await PlayerAction.Interact(obj,
                    () => !obj.Fresh().IsTargetable,
                    $"\"{name}\" interaction", 1000))
            {
                if (_postInteraction != null)
                    await _postInteraction();
            }
            else
            {
                await Wait.SleepSafe(500);
            }

            return true;
        }

        public void Tick()
        {
            if (!_enabled)
                return;
            if (!TickInterval.Elapsed)
                return;
            if (!LokiPoe.IsInGame || !World.CurrentArea.IsCombatArea)
                return;

            var recipe = LokiPoe.ObjectManager.Objects.Find(o => o.Metadata.Contains("Missions/CraftingUnlocks/"));
            if (recipe != null)
            {
                if (recipe.Components.TransitionableComponent.Flag1 != 2)
                {
                    var id = recipe.Id;
                    var cached = Objects.Find(s => s.Id == id);
                    if (recipe.IsTargetable)
                    {

                        if (cached == null)
                        {
                            var pos = recipe.WalkablePosition(5, 20);
                            Objects.Add(new CachedObject(recipe.Id, pos));
                            GlobalLog.Warn($"[SpecialObjectTask] Registering {pos}");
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
                else
                {
                    var id = recipe.Id;
                    var cached = Objects.Find(s => s.Id == id);
                    if (cached != null)
                    {
                        if (cached == _current) _current = null;
                        Objects.Remove(cached);
                    }
                }
            }

            foreach (var obj in LokiPoe.ObjectManager.Objects)
            {
                //if (obj.Metadata == "Metadata/Terrain/Leagues/Crucible/Objects/CrucibleDevice")
                //{
                //    if (!crucibleBlocked)
                //    {
                //        ExilePather.PolyPathfinder.AddObstacle(obj.Position, 20);
                //        ExilePather.PolyPathfinder.UpdateObstacles();
                //        _crucible.Restart();
                //        crucibleBlocked = true;
                //        continue;
                //    }

                //    if (crucibleBlocked && !crucibleRestart && _crucible.ElapsedMilliseconds >= 1800)
                //    {
                //        ExilePather.PolyPathfinder.AddObstacle(obj.Position, 7);
                //        ExilePather.PolyPathfinder.UpdateObstacles();
                //        ExilePather.PolyPathfinder.RemoveObstacle(obj.Position);
                //        crucibleRestart = true;
                //        continue;
                //    }
                //}

                if (!SpecialObjectMetadata.Contains(obj.Name))
                    continue;
                if (SpecialObjectMetadata.Contains(obj.Name))
                    GlobalLog.Warn($"{obj.Metadata} and {obj.Position}");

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
            _enabled = true;
            _current = null;
            _postInteraction = null;
            Objects.Clear();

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
            if (GeneralSettings.Instance.BreakNests &&
                (areaName == MapNames.AridLake ||
                 areaName == MapNames.Bog))
            {
                _enabled = true;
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
            "Valve",
            "Metadata/Terrain/EndGame/MapAtlasMaven/Objects/MavenBossRushObject",
            //"The Envoy",
            //"Metadata/Terrain/Missions/CraftingUnlocks/",
            // Ivory Temple
            "Metadata/Terrain/EndGame/MapInnerTemple/Objects/BossFightInitiator",

            // Betrayal mobs
            "Metadata/Terrain/Leagues/Betrayal/Objects/BetrayalMakeChoice",

            // Zana quest objects
            "Metadata/Effects/Environment/artifacts/Gaius/ObjectiveTablet",
            "Metadata/Effects/Environment/artifacts/Gaius/TimeTablet",

            // Desert - Storm-Weathered Chest
            "Metadata/Terrain/EndGame/MapDesert/Objects/MummyEventChest",

            // Waste Pool - Valve
            "Metadata/Monsters/Doedre/DoedreSewer/DoedreCauldronValve",

            // Whakawairua Tuahu - Ancient Seal
            "Metadata/Terrain/EndGame/MapShipGraveyardCagan/Objects/IncaReleaseBall",

            // Olmec's Sanctum - Silver Monkey body parts
            "Metadata/Terrain/EndGame/MapIncaUniqueLegends/Objects/LegendsGlyph1",
            "Metadata/Terrain/EndGame/MapIncaUniqueLegends/Objects/LegendsGlyph2",
            "Metadata/Terrain/EndGame/MapIncaUniqueLegends/Objects/LegendsGlyph3",
            "Metadata/Terrain/EndGame/MapIncaUniqueLegends/Objects/LegendsGlyph4",
            "Metadata/Terrain/EndGame/MapIncaUniqueLegends/Objects/LegendsGlyphMain",

            // Mao Kun - Fairgraves
            "Metadata/Terrain/EndGame/MapTreasureIsland/Objects/FairgravesTreasureIsland",
        };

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

        private static async Task BetrayalInteraction()
        {
            await Wait.For(() => LokiPoe.InGameState.SyndicateUI.IsOpened, "waiting till UI open", 150, 1500);

            if (LokiPoe.InGameState.SyndicateUI.IsExecuteVisible)
            {
                LokiPoe.InGameState.SyndicateUI.Execute();
                await Wait.LatencySleep();
            }

            if (LokiPoe.InGameState.SyndicateUI.IsBargainVisible)
            {
                LokiPoe.InGameState.SyndicateUI.Bargain();
                await Wait.LatencySleep();
            }

            if (LokiPoe.InGameState.SyndicateUI.IsBetrayVisible)
            {
                LokiPoe.InGameState.SyndicateUI.Betray();
                await Wait.LatencySleep();
            }

            await Coroutines.CloseBlockingWindows();
        }

        private static async Task<bool> CraftingRecipeInteraction(NetworkObject obj)
        {
            if (await PlayerAction.Interact(obj, () => obj.Fresh().Components.TransitionableComponent?.Flag1 != 1,
                    "interaction", 300))
            {
                if (_postInteraction != null)
                    await _postInteraction();
                return true;
            }
            else
            {
                await Wait.SleepSafe(500);
                return false;
            }
        }

        private static async Task MaoKunPostInteraction()
        {
            GlobalLog.Warn("[SpecialObjectTask] Fairgraves has been interacted. Now resetting the Explorer.");
            CombatAreaCache.Current.Explorer.BasicExplorer.Reset();
        }

        public MessageResult Message(Message message)
        {
            var id = message.Id;
            if (id == MapBot.Messages.NewMapEntered)
            {
                GlobalLog.Info("[SpecialObjectTask] Reset.");

                Reset(message.GetInput<string>());

                //Available = true;
                //DeAvailable = true;
                //crucibleRestart = false;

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