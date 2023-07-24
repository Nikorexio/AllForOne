using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using AllForOne.SimpleEXtensions.CommonTasks;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Components;
using DreamPoeBot.Loki.Game;
using AllForOne.SimpleEXtensionsSimulacrum;
using AllForOne.SimpleEXtensionsSimulacrum.Global;
using Inventories = AllForOne.SimpleEXtensionsSimulacrum.Inventories;
using LootItemTask = AllForOne.SimpleEXtensionsSimulacrum.CommonTasks.LootItemTask;
using Routine = AllForOne.CremationRoutine.CremationRoutine;

namespace AllForOne.Simulacrum
{
    public class MapExplorationTask : ITask
    {
        private static readonly Interval TickInterval = new Interval(100);
        public static Stopwatch _waitForMobSpawn = new Stopwatch();
        public static Stopwatch _waitForFinish = new Stopwatch();
        public static bool Move = true;
        private static bool _mapCompletionPointReached;
        private static bool _mapCompleted;
        private static bool _bossInTheEnd;
        public int I = 0;

        public static bool MapCompleted
        {
            get => _mapCompleted;
            private set
            {
                _mapCompleted = value;
                if (value) TrackMobTask.RestrictRange();
            }
        }

        public async Task<bool> Run()
        {
            if (MapCompleted || !World.CurrentArea.IsMap)
                return false;
            //if (CombatAreaCache.Current.Monsters.Count == 0)
            if (Move)
                return await CombatAreaCache.Current.Explorer.Execute();
            return true;
        }

        public void Tick()
        {
            if (MapCompleted || !TickInterval.Elapsed)
                return;

            if (!LokiPoe.IsInGame || !World.CurrentArea.IsMap)
                return;

            if (I == 0)
            {
                MapData.ResetCurrent();
                I += 1;
            }

            var mapData = MapData.Current;
            var type = mapData.Type;

            if (!_mapCompletionPointReached)
            {
                if (SpecialObjectTask.CurrentWave == 30)
                {
                    if (!_waitForFinish.IsRunning)
                        _waitForFinish.Start();
                    if (_waitForFinish.ElapsedMilliseconds >= 7500)
                    {
                        if (LokiPoe.InstanceInfo.MonstersRemaining == 0)
                        {
                            SpecialObjectTask.MustLoot = true;
                        }

                        if (SpecialObjectTask.IsInteracted)
                        {
                            if (LootItemTask.Looted)
                            {
                                if (Inventories.InventoryItems.Count <= 2)
                                {
                                    var obj = LokiPoe.ObjectManager.AflictionInitiator;
                                    if (obj != null && !obj.IsTargetable)
                                    {
                                        GlobalLog.Warn(
                                            $"[MapExplorationTask] Monsters are killed, finishing simulacrum");
                                        MapCompleted = true;
                                        I = 0;
                                        _mapCompletionPointReached = true;
                                    }
                                }
                            }
                        }

                        _waitForFinish.Restart();
                    }
                }

                if (!Move)
                {
                    if (SpecialObjectTask.IsInteracted)
                    {
                        if (!_waitForMobSpawn.IsRunning)
                            _waitForMobSpawn.Start();
                        if (_waitForMobSpawn.ElapsedMilliseconds >= 26100)
                        {
                            GlobalLog.Warn($"[MapExplorationTask] Monsters are killed, start exploring");
                            Move = true;
                        }

                        if (Routine.NumberOfMobsNear(LokiPoe.Me,
                                45) == 0)
                        {
                            if (!Routine.countdown.IsRunning)
                                Routine.countdown.Start();
                            if (Routine.countdown.ElapsedMilliseconds >= 7500)
                            {
                                GlobalLog.Warn($"[MapExplorationTask] Monsters around player are killd, start exploring");
                                Move = true;
                            }

                            Routine.countdown.Restart();
                        }
                    }
                }
            }
        }

        public static void Reset(string areaName)
        {
            MapCompleted = false;
            _mapCompletionPointReached = false;
            _bossInTheEnd = false;

            Move = false;
            Routine.countdown.Restart();
            Routine.FirstUse = true;
            _waitForMobSpawn.Restart();
            SpecialObjectTask.IsInteracted = true;
            SpecialObjectTask.MustLoot = false;
            LootItemTask.Looted = false;
            Routine.TemporaryIgnoredObjects.Clear();
            SpecialObjectTask.CurrentWave = 0;

            if (areaName == MapNames.Excavation || areaName == MapNames.Arena)
            {
                _bossInTheEnd = true;
                GlobalLog.Info("[MapExplorationTask] BossInTheEnd is set to true.");
                return;
            }
            if (areaName == MapNames.VaultsOfAtziri)
            {
                MapData.Current.MobRemaining = -1;
                GlobalLog.Info("[MapExplorationTask] Monster remaining is set to -1.");
            }
        }

        private static void SpecificTweaksOnLocalTransition()
        {
            var areaName = World.CurrentArea.Name;
            if (areaName == MapNames.JungleValley || areaName == MapNames.ArachnidNest || areaName == MapNames.DarkForest)
            {
                GlobalLog.Info("[MapExplorationTask] Setting TileSeenRadius to 1 for this bossroom.");
                CombatAreaCache.Current.Explorer.BasicExplorer.TileSeenRadius = 1;
                return;
            }
            if (areaName == MapNames.Ramparts)
            {
                var backTransition = CombatAreaCache.Current.AreaTransitions
                    .Where(t => t.Type == TransitionType.Local && !t.LeadsBack && !t.Visited)
                    .OrderByDescending(t => t.Position.DistanceSqr)
                    .FirstOrDefault();

                if (backTransition != null)
                {
                    GlobalLog.Info($"[MapExplorationTask] Marking {backTransition.Position} as back transition.");
                    backTransition.LeadsBack = true;
                }
            }
        }

        public MessageResult Message(Message message)
        {
            var id = message.Id;
            if (id == SimulacrumBot.Messages.NewSimulacrumEntered)
            {
                GlobalLog.Info("[MapExplorationTask] Reset.");
                Reset(message.GetInput<string>());
                return MessageResult.Processed;
            }
            if (id == ComplexExplorer.LocalTransitionEnteredMessage)
            {
                SpecificTweaksOnLocalTransition();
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

        public string Name => "MapExplorationTask";
        public string Description => "Task that handles map exploration.";
        public string Author => "ExVault";
        public string Version => "1.0";

        #endregion
    }
}