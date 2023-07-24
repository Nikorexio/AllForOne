using AllForOne.SimpleEXtensions.CachedObjects;
using AllForOne.SimpleEXtensions.Global;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using DreamPoeBot.Loki.Bot.Pathfinding;
using Message = DreamPoeBot.Loki.Bot.Message;
using DreamPoeBot.Loki.RemoteMemoryObjects;
using DreamPoeBot.Loki.Coroutine;

namespace AllForOne.SimpleEXtensions.CommonTasks
{
    public class OpenChestTask : ITask
    {
        private const int MaxChestAttempts = 3;
        private const int MaxStrongboxAttempts = 5;
        private const int MaxShrineAttempts = 5;
        private const int MaxSpecialChestAttempts = 10;
        private const float AbandonDistanceMult = 1.25f;

        //private static readonly Settings Settings = OpenChestTask.Settings.Instance;
        private static readonly Settings Settings = Settings.Instance;

        private static readonly Interval TickInterval = new Interval(100);

        private static readonly Dictionary<int, Stopwatch> TemporaryIgnoredObjects = new Dictionary<int, Stopwatch>();
        private static readonly TimeSpan IgnoringTime = TimeSpan.FromSeconds(3);

        //private static CachedObject _chest;
        private static CachedObject _specialChest;
        private static CachedObject _shrine;
        public static CachedStrongbox _strongbox;

        public async Task<bool> Run()
        {
            if (!World.CurrentArea.IsCombatArea)
                return false;

            var cache = CombatAreaCache.Current;

            //if (Settings.ChestOpenRange != 0)
            //{
            //    if (_chest != null)
            //    {
            //        await ProcessChest();
            //        return true;
            //    }
            //    var closestChest = cache.Chests.ClosestValid();
            //    if (closestChest != null && ShouldOpen(closestChest, Settings.ChestOpenRange, Settings.Chests))
            //    {
            //        _chest = closestChest;
            //        return true;
            //    }
            //}
            if (Settings.ShrineOpenRange != 0)
            {
                if (_shrine != null)
                {
                    await ProcessShrine();
                    return true;
                }
                var closestShrine = cache.Shrines.ClosestValid();
                if (closestShrine != null && ShouldOpen(closestShrine, Settings.ShrineOpenRange, Settings.Shrines))
                {
                    _shrine = closestShrine;
                    return true;
                }
            }
            if (Settings.StrongboxOpenRange != 0)
            {
                if (_strongbox != null && !IsTemporaryIgnored(_strongbox.Id))
                {
                    await ProcessStrongbox();
                    return true;
                }
                var closestStrongbox = cache.Strongboxes.ClosestValid();
                if (closestStrongbox != null &&
                    closestStrongbox.Rarity <= Settings.MaxStrongboxRarity &&
                    ShouldOpen(closestStrongbox, Settings.StrongboxOpenRange, Settings.Strongboxes))
                {
                    _strongbox = closestStrongbox;
                    return true;
                }
            }

            if (_specialChest != null)
            {
                await ProcessSpecialChest();
                return true;
            }
            var closestSpecialChest = cache.SpecialChests.ClosestValid();
            if (closestSpecialChest != null)
            {
                _specialChest = closestSpecialChest;
                return true;
            }

            return false;
        }

        public void Tick()
        {
            if (!LokiPoe.IsInGame || !TickInterval.Elapsed)
                return;

            //if (_chest != null)
            //{
            //    var chestObj = _chest.Object as Chest;
            //    if (chestObj != null && chestObj.IsOpened)
            //    {
            //        CombatAreaCache.Current.Chests.Remove(_chest);
            //        _chest = null;
            //    }
            //}
            if (_strongbox != null)
            {
                var boxObj = _strongbox.Object;
                if (boxObj != null && (boxObj.IsOpened || !boxObj.IsTargetable))
                {
                    CombatAreaCache.Current.Strongboxes.Remove(_strongbox);
                    _strongbox = null;
                }
            }
            if (_shrine != null)
            {
                var shrineObj = _shrine.Object as Shrine;
                if (shrineObj != null && shrineObj.IsDeactivated)
                {
                    CombatAreaCache.Current.Shrines.Remove(_shrine);
                    _shrine = null;
                }
            }
            if (_specialChest != null)
            {
                var chestObj = _specialChest.Object as Chest;
                if (chestObj != null && chestObj.IsOpened)
                {
                    CombatAreaCache.Current.SpecialChests.Remove(_specialChest);
                    _specialChest = null;
                }
            }
        }

        /*
        private static async Task ProcessChest()
        {
            var pos = _chest.Position;

            if (Settings.ChestOpenRange != -1)
            {
                //stop processing if other logic (combat/looting) moved us too far away from current chest
                //checking path distance is not an option because chest's position could be unwalkable
                if (pos.Distance > Settings.ChestOpenRange * AbandonDistanceMult)
                {
                    GlobalLog.Debug("[OpenChestTask] Abandoning current chest because its too far away.");

                    //we should ignore it for some time to prevent back and forth loop
                    TemporaryIgnore(_chest.Id);
                    _chest = null;
                    return;
                }
            }

            if (pos.IsFar)
            {
                if (!pos.TryCome())
                {
                    GlobalLog.Error($"[OpenChestTask] Fail to move to {pos}. Marking this chest as unwalkable.");
                    _chest.Unwalkable = true;
                    _chest = null;
                }
                return;
            }
            var chestObj = _chest.Object as Chest;
            if (chestObj == null || chestObj.IsOpened)
            {
                CombatAreaCache.Current.Chests.Remove(_chest);
                _chest = null;
                return;
            }
            var attempts = ++_chest.InteractionAttempts;
            if (attempts > MaxChestAttempts)
            {
                GlobalLog.Error("[OpenChestTask] All attempts to open a chest have been spent. Now ignoring it.");
                _chest.Ignored = true;
                _chest = null;
                return;
            }
            if (await PlayerAction.Interact(chestObj))
            {
                await Wait.LatencySleep();
                if (await Wait.For(() => chestObj.IsOpened, "chest opening", 50, 300))
                {
                    CombatAreaCache.Current.Chests.Remove(_chest);
                    _chest = null;
                }
                return;
            }
        }
        */
        private static NetworkObject Finder(string name)
        {
            return LokiPoe.ObjectManager.Objects.Closest(s => s != null && s.Name.Contains(name));
        }

        private static async Task<bool> EnableAlwaysHiglight()
        {
            if (!LokiPoe.ConfigManager.IsAlwaysHighlightEnabled)
            {
                GlobalLog.Info("[EnableAlwaysHiglight] Now enabling Always Highlight.");
                LokiPoe.Input.SimulateKeyEvent(LokiPoe.Input.Binding.highlight_toggle, true, false, false);
                await Wait.SleepSafe(16);
                return true;
            }
            return false;
        }

        private static async Task ProcessStrongbox()
        {
            var pos = _strongbox.Position;

            if (Settings.StrongboxOpenRange != -1)
            {
                if (pos.Distance > Settings.StrongboxOpenRange * AbandonDistanceMult)
                {
                    GlobalLog.Debug("[OpenChestTask] Abandoning current strongbox because its too far away.");
                    TemporaryIgnore(_strongbox.Id);
                    _strongbox = null;
                    return;
                }
            }

            if (pos.IsFar)
            {
                if (!await pos.TryCome())
                {
                    GlobalLog.Error($"[OpenChestTask] Fail to move to {pos}. Marking this strongbox as unwalkable.");
                    _strongbox.Unwalkable = true;
                    _strongbox = null;
                }

                return;
            }

            var boxObj = _strongbox.Object;
            if (boxObj == null || boxObj.IsOpened)
            {
                CombatAreaCache.Current.Strongboxes.Remove(_strongbox);
                _strongbox = null;
                return;
            }

            var attempts = ++_strongbox.InteractionAttempts;
            if (attempts > MaxStrongboxAttempts)
            {
                GlobalLog.Error("[OpenChestTask] All attempts to open a strongbox have been spent. Now ignoring it.");
                _strongbox.Ignored = true;
                _strongbox = null;
                return;
            }

            var name = boxObj.Name;
            var position = boxObj.Position;
            GlobalLog.Warn($"Position before interact:{position}");
            GlobalLog.Warn($"Name before interact:{name}");
            var states = boxObj.ExplicitStats;
            int j = 0;
            foreach (var stat in states)
            {
                GlobalLog.Warn($"{j} stat :{stat}");
                j++;
            }

            await Coroutines.FinishCurrentAction();

            if (await Coroutines.InteractWith(boxObj))
            {

            }

            GlobalLog.Debug($"[Interact] has been successfully interacted.");
            CombatAreaCache.Current.Strongboxes.Remove(_strongbox);
            _strongbox = null;
            int trying = 0;
            double escapeAngle = GCRoutine.GCRoutine.GetAngleBetweenPoints(position.ToVector2(), LokiPoe.Me.Position.ToVector2());
            prop:
            Vector2i newPosition = GCRoutine.GCRoutine.CalcSafePositionDanger(escapeAngle, 45);
            if (!ExilePather.IsWalkable(newPosition) && trying <= 5)
            {
                trying++;
                goto prop;
            }

            GlobalLog.Warn($"Safe position {newPosition}");

            //PlayerMoverManager.MoveTowards(newPosition); // Does not seem to work when the character is busy.
            var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, true, newPosition, true);
            if (err1 != LokiPoe.InGameState.UseResult.None)
            {
                GlobalLog.Warn("[OpenChestTask]ERROR on jumping out from danger");
            }

            //Log.InfoFormat("[DangerDodger] Kiting towards a safer position. CurrentPosition: [{0}], NewPosition: [{1}]", LokiPoe.Me.Position, newPosition);
            PlayerMoverManager.Current.MoveTowards(newPosition);

            trying = 0;
            await Coroutines.FinishCurrentAction();

            escapeAngle = GCRoutine.GCRoutine.GetAngleBetweenPoints(newPosition.ToVector2(), LokiPoe.Me.Position.ToVector2());
            prop1:
            Vector2i newPosition1 = GCRoutine.GCRoutine.CalcSafePositionDanger(escapeAngle, 20);
            if (!ExilePather.IsWalkable(newPosition1) && newPosition1.Distance(position) > 50 && trying <= 5)
            {
                trying++;
                goto prop1;
            }
            GlobalLog.Warn($"Safe position {newPosition1}");

            //PlayerMoverManager.MoveTowards(newPosition); // Does not seem to work when the character is busy.
            if (newPosition1.Distance(newPosition) >= 27)
            {
                var err2 = LokiPoe.InGameState.SkillBarHud.UseAt(3, true, newPosition1, true);
                if (err2 != LokiPoe.InGameState.UseResult.None)
                {
                    GlobalLog.Warn("[OpenChestTask]ERROR on jumping out from danger");
                }
            }
            else
            {
                PlayerMoverManager.Current.MoveTowards(newPosition1);
            }

            //Log.InfoFormat("[DangerDodger] Kiting towards a safer position. CurrentPosition: [{0}], NewPosition: [{1}]", LokiPoe.Me.Position, newPosition);

            PlayerMoverManager.Current.MoveTowards(newPosition1);

            if (LokiPoe.Me.Metadata.Contains("Characters/Str/Str"))
            {
                await Coroutines.LatencyWait();
                await Coroutines.LatencyWait();
            }
            //var box = Finder(name);
            //if (box != null)
            //{
            //    var strongbox = box as Chest;
            //    if (strongbox != null)
            //    {
            //        int i = 0;
            //        try
            //        {
            //            var stats = strongbox.ExplicitStats;
            //            foreach (var stat in stats)
            //            {
            //                GlobalLog.Warn($"{i} stat :{stat}");
            //                i++;
            //            }
            //            GlobalLog.Warn("WOW IT WORKS NORMALLY");
            //        }
            //        catch (ArgumentException exception)
            //        {
            //            Console.WriteLine(exception);
            //            try
            //            {
            //                foreach (var strong in CombatAreaCache.Current.Strongboxes)
            //                {
            //                    if (strong.Position == position)
            //                    {
            //                        _strongbox = strong;
            //                        if (_strongbox.Object != null)
            //                        {
            //                            var chest = _strongbox.Object;
            //                            int k = 0;
            //                            try
            //                            {
            //                                var stats = chest.ExplicitStats;
            //                                foreach (var stat in stats)
            //                                {
            //                                    GlobalLog.Warn($"{k} stat :{stat}");
            //                                    k++;
            //                                }
            //                                GlobalLog.Warn("WOW IT WORKS STRANGE");
            //                            }
            //                            catch (ArgumentException e)
            //                            {
            //                                Console.WriteLine(e);
            //                                throw;
            //                            }
            //                        }
            //                    }
            //                }
            //            }
            //            catch (ArgumentException exc)
            //            {
            //                Console.WriteLine(exc);
            //                throw;
            //            }
            //            throw;
            //        }
            //    }
            //}
            //await EnableAlwaysHiglight();
            //int val;
            //int t = 0;
            //if (box != null)
            //{
            //    var strongbox = box as Chest;
            //    if (strongbox != null)
            //    {
            //        GlobalLog.Warn("WE FOUND BOX");
            //        GlobalLog.Warn(strongbox.Name);
            //        var stats = strongbox.ExplicitStats;
            //        foreach (var stat in stats)
            //        {
            //            GlobalLog.Warn($"{t} stat :{stat}");
            //            t++;
            //        }

            //        foreach (var stat in stats)
            //        {
            //            if (stat.Key == StatTypeGGG.ChestDisplayExplodesCorpses ||
            //               stat.Key == StatTypeGGG.ChestDisplayIceNova ||
            //               stat.Key == StatTypeGGG.ChestDisplayExplosion)
            //            //if (stats.TryGetValue(StatTypeGGG.ChestDisplayExplodesCorpses, out val) ||
            //            //    stats.TryGetValue(StatTypeGGG.ChestDisplayIceNova, out val) ||
            //            //    stats.TryGetValue(StatTypeGGG.ChestDisplayExplosion, out val))
            //            {
            //                PlayerMoverManager.Current.MoveTowards(newPosition1);
            //                GlobalLog.Warn("TOO MUCH SHIT");
            //                await Coroutines.LatencyWait();
            //            }
            //        }
            //    }
            //    else
            //    {
            //        GlobalLog.Warn("SHEESH,WE DIDN'T FOUND BOX");
            //        //double escapeAngle =
            //        //    GCRoutine.GCRoutine.GetAngleBetweenPoints(position.ToVector2(), LokiPoe.Me.Position.ToVector2());
            //        //Vector2i newPosition = GCRoutine.GCRoutine.CalcSafePositionDanger(escapeAngle, 45);
            //        //GlobalLog.Warn($"Safe position {newPosition}");
            //        //if (newPosition != LokiPoe.Me.Position)
            //        //{
            //        //    //PlayerMoverManager.MoveTowards(newPosition); // Does not seem to work when the character is busy.
            //        //    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, true, newPosition, true);
            //        //    if (err1 != LokiPoe.InGameState.UseResult.None)
            //        //    {
            //        //        GlobalLog.Warn("[OpenChestTask]ERROR on jumping out from danger");
            //        //    }

            //        //    //Log.InfoFormat("[DangerDodger] Kiting towards a safer position. CurrentPosition: [{0}], NewPosition: [{1}]", LokiPoe.Me.Position, newPosition);
            //        //    PlayerMoverManager.Current.MoveTowards(newPosition);
            //        //}
            //        //return;
            //    }
            //}
            //else
            //{
            //    GlobalLog.Warn("SHEESH,WE DIDN'T FOUND BOX");
            //    //double escapeAngle =
            //    //    GCRoutine.GCRoutine.GetAngleBetweenPoints(position.ToVector2(), LokiPoe.Me.Position.ToVector2());
            //    //Vector2i newPosition = GCRoutine.GCRoutine.CalcSafePositionDanger(escapeAngle, 45);
            //    //GlobalLog.Warn($"Safe position {newPosition}");
            //    //if (newPosition != LokiPoe.Me.Position)
            //    //{
            //    //    //PlayerMoverManager.MoveTowards(newPosition); // Does not seem to work when the character is busy.
            //    //    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, true, newPosition, true);
            //    //    if (err1 != LokiPoe.InGameState.UseResult.None)
            //    //    {
            //    //        GlobalLog.Warn("[OpenChestTask]ERROR on jumping out from danger");
            //    //    }

            //    //    //Log.InfoFormat("[DangerDodger] Kiting towards a safer position. CurrentPosition: [{0}], NewPosition: [{1}]", LokiPoe.Me.Position, newPosition);
            //    //    PlayerMoverManager.Current.MoveTowards(newPosition);
            //    //}
            //    return;
            //}

            //if (CombatAreaCache.Current.Strongboxes.Contains(_strongbox))
            //    CombatAreaCache.Current.Strongboxes.Remove(_strongbox);
            

            return;
            //if (await PlayerAction.Interact(boxObj))
            //{

            //    if (await Wait.For(() => boxObj.IsLocked, "strongbox opening", 50, 100))
            //    {
            //        TemporaryIgnore(_strongbox.Id);
            //        //CombatAreaCache.Current.Strongboxes.Remove(_strongbox);
            //        //_strongbox = null;
            //    }
            //    TemporaryIgnore(_strongbox.Id);
                
            //}
        }

        private static async Task ProcessShrine()
        {
            //check if current shrine was blacklisted by Combat Routine
            if (Blacklist.Contains(_shrine.Id))
            {
                GlobalLog.Error("[OpenChestTask] Current shrine was blacklisted from outside.");
                _shrine.Ignored = true;
                _shrine = null;
                return;
            }

            var pos = _shrine.Position;

            if (Settings.ShrineOpenRange != -1)
            {
                if (pos.Distance > Settings.ShrineOpenRange * AbandonDistanceMult)
                {
                    GlobalLog.Debug("[OpenChestTask] Abandoning current shrine because its too far away.");
                    TemporaryIgnore(_shrine.Id);
                    _shrine = null;
                    return;
                }
            }

            if (pos.IsFar)
            {
                if (!await pos.TryCome())
                {
                    GlobalLog.Error($"[OpenChestTask] Fail to move to {pos}. Marking this shrine as unwalkable.");
                    _shrine.Unwalkable = true;
                    _shrine = null;
                }
                return;
            }
            var shrineObj = _shrine.Object as Shrine;
            if (shrineObj == null || shrineObj.IsDeactivated)
            {
                CombatAreaCache.Current.Shrines.Remove(_shrine);
                _shrine = null;
                return;
            }
            var attempts = ++_shrine.InteractionAttempts;
            if (attempts > MaxShrineAttempts)
            {
                GlobalLog.Error("[OpenChestTask] All attempts to take a shrine have been spent. Now ignoring it.");
                _shrine.Ignored = true;
                _shrine = null;
                return;
            }
            if (await PlayerAction.Interact(shrineObj))
            {
                await Wait.LatencySleep();
                if (await Wait.For(() => shrineObj.IsDeactivated, "shrine deactivation", 100, 400))
                {
                    CombatAreaCache.Current.Shrines.Remove(_shrine);
                    _shrine = null;
                }
                return;
            }
        }

        private static async Task ProcessSpecialChest()
        {
            var pos = _specialChest.Position;

            if (pos.IsFar)
            {
                if (!await pos.TryCome())
                {
                    GlobalLog.Error($"[OpenChestTask] Fail to move to {pos}. Marking this special chest as unwalkable.");
                    _specialChest.Unwalkable = true;
                    _specialChest = null;
                }
                return;
            }
            var chestObj = _specialChest.Object as Chest;
            if (chestObj == null || chestObj.IsOpened)
            {
                CombatAreaCache.Current.SpecialChests.Remove(_specialChest);
                _specialChest = null;
                return;
            }
            var attempts = ++_specialChest.InteractionAttempts;
            if (attempts > MaxSpecialChestAttempts)
            {
                GlobalLog.Error($"[OpenChestTask] All attempts to open {pos.Name} have been spent. Now ignoring it.");
                _specialChest.Ignored = true;
                _specialChest = null;
                return;
            }
            if (await PlayerAction.Interact(chestObj))
            {
                await Wait.LatencySleep();
                if (await Wait.For(() => chestObj.IsOpened, $"{pos.Name} opening", 100, 400))
                {
                    CombatAreaCache.Current.SpecialChests.Remove(_specialChest);
                    _specialChest = null;
                }
                await Wait.LatencySleep();
                await Wait.LatencySleep();
                await Wait.LatencySleep();
                return;
            }
        }

        private static bool ShouldOpen(CachedObject obj, int openRange, List<Settings.ChestEntry> settingsList)
        {
            if (openRange != -1)
            {
                if (obj.Position.Distance > openRange) return false;
            }
            return !IsTemporaryIgnored(obj.Id) && settingsList.Where(c => !c.Enabled).All(c => c.Name != obj.Position.Name);
        }

        private static void TemporaryIgnore(int id)
        {
            TemporaryIgnoredObjects.Add(id, Stopwatch.StartNew());
        }

        private static bool IsTemporaryIgnored(int id)
        {
            if (TemporaryIgnoredObjects.TryGetValue(id, out var sw))
            {
                if (sw.Elapsed >= IgnoringTime)
                {
                    TemporaryIgnoredObjects.Remove(id);
                    return false;
                }
                return true;
            }
            return false;
        }

        public MessageResult Message(Message message)
        {
            if (message.Id == Events.Messages.AreaChanged)
            {
                //_chest = null;
                _specialChest = null;
                _strongbox = null;
                _shrine = null;
                TemporaryIgnoredObjects.Clear();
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

        public string Name => "OpenChestTask";
        public string Description => "Task for opening chests, strongboxes and shrines.";
        public string Author => "ExVault";
        public string Version => "1.0";

        #endregion
    }
}