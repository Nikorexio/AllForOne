using System.Threading.Tasks;
using DreamPoeBot.Loki.Bot;
using AllForOne.SimpleEXtensionsSimulacrum;
using AllForOne.SimpleEXtensionsSimulacrum.Global;
using AllForOne.SimpleEXtensionsSimulacrum.Positions;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;

namespace AllForOne.Simulacrum
{
    public class TrackMobTask : ITask
    {
        private const int RestrictedRange = 1000;

        private static int _range = -1;

        public async Task<bool> Run()
        {
            // ReSharper disable once PossibleInvalidOperationException
            //if (!MapData.Current.TrackMob.Value)
            //    return false;

            if (!World.CurrentArea.IsCombatArea)
                return false;

            if (!MapExplorationTask.Move)
                return true;

            var cachedMonsters = CombatAreaCache.Current.Monsters;

            var closestMonster = cachedMonsters.ClosestValid(n => !n.Name.Contains("Banner"));
            if (closestMonster != null)
            {
                if (!IsTemporaryIgnored(closestMonster.Id))
                {
                    if (closestMonster.Position.PathDistance > CremationRoutine.CremationRoutineSettings.Instance.CombatRange)
                    {
                        GlobalLog.Warn("NEW LOGIC WORKS");
                        if (closestMonster.Position == Vector2i.Zero)
                        {
                            CombatAreaCache.Current.Monsters.Remove(closestMonster);
                            return false;
                        }
                        closestMonster.Position.TryCome();
                        await Wait.SleepSafe(50);
                    }
                    return true;
                }
            }
            else
            {
                var obj = LokiPoe.ObjectManager.Objects.Closest<Monster>(n => !n.Name.Contains("Banner"));
                if (obj != null)
                {
                   var m = ProcessMonster(obj);
                   if (m != null)
                   {
                       if (!IsTemporaryIgnored(closestMonster.Id))
                       {
                           if (closestMonster.Position.PathDistance > CremationRoutine.CremationRoutineSettings.Instance.CombatRange)
                           {
                               GlobalLog.Warn("EXTRA NEW LOGIC WORKS");
                               m.WalkablePosition().TryCome();
                               await Wait.SleepSafe(50);
                           }
                           return true;
                       }
                   }
                }
            }
            //return await TrackMobLogic.Execute(_range);
            return false;
        }

        internal static void RestrictRange()
        {
            GlobalLog.Info($"[TrackMobTask] Restricting monster tracking range to {RestrictedRange}");
            _range = RestrictedRange;
            TrackMobLogic.CurrentTarget = null;
        }

        public MessageResult Message(Message message)
        {
            if (message.Id == SimulacrumBot.Messages.NewSimulacrumEntered)
            {
                _range = -1;

                var areaName = message.GetInput<string>();
                if (areaName == MapNames.MaoKun)
                {
                    MapData.Current.TrackMob = true;
                    GlobalLog.Info("[MapExplorationTask] Monster Tracking is hard enabled for this map.");
                }
                return MessageResult.Processed;
            }
            return MessageResult.Unprocessed;
        }

        private Monster ProcessMonster(Monster m)
        {
            if (m.IsDead || m.CannotDie || m.Reaction != Reaction.Enemy || m.IsHidden || m.ArchnemesisIsTrapped)
                return null;

            if ((!m.IsTargetable || m.GetStat(StatTypeGGG.CannotBeDamaged) == 1) && !IsEmerging(m))
                return null;
            return m;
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

        private static bool IsEmerging(Monster mob)
        {
            if (mob.GetStat(StatTypeGGG.IsHiddenMonster) != 1)
                return false;

            var m = mob.Metadata;
            return m.Contains("/SandSpitterEmerge/") ||
                   m.Contains("/WaterElemental/") ||
                   m.Contains("/RootSpiders/") ||
                   m.Contains("ZombieMiredGraspEmerge") ||
                   m.Contains("ReliquaryMonsterEmerge");
        }

        #region Unused interface methods

        public async Task<LogicResult> Logic(Logic logic)
        {
            return LogicResult.Unprovided;
        }

        public void Tick()
        {
        }

        public void Start()
        {
        }

        public void Stop()
        {
        }

        public string Name => "TrackMobTask";
        public string Description => "Task for tracking monsters.";
        public string Author => "ExVault";
        public string Version => "1.0";

        #endregion
    }
}