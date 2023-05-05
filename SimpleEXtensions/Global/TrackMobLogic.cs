using System.Linq;
using System.Threading.Tasks;
using AllForOne.SimpleEXtensions.CachedObjects;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.Objects;

namespace AllForOne.SimpleEXtensions.Global
{
    public static class TrackMobLogic
    {
        private const int MaxKillAttempts = 9;
        private static readonly Interval LogInterval = new Interval(1000);

        public static CachedObject CurrentTarget;

        static TrackMobLogic()
        {
            Events.AreaChanged += (sender, args) => CurrentTarget = null;
        }

        private static bool HandleSanctumJump(int range = -1)
        {
            if (CombatAreaCache.Current.AreaTransitions.Count > 0)
            {
                var cachedMonsters = CombatAreaCache.Current.Monsters;
                //GlobalLog.Warn("HERE");
                var transition = CombatAreaCache.Current.AreaTransitions.ClosestT(t => t.Type == TransitionType.Local);
                //GlobalLog.Warn("RIGHT");
                if (transition != null)
                {
                    if (transition.Position.Distance < 100)
                    {
                        // GlobalLog.Warn("NOW");
                        if (transition.Object.Metadata.Contains("SanctumReturnPortal"))
                        {
                            GlobalLog.Warn("FUCK");
                            //CombatAreaCache.Current.AreaTransitions.Remove(transition);
                            GlobalLog.Warn("HELL");
                            foreach (var monster in cachedMonsters)
                            {
                                if (CurrentTarget == null)
                                {
                                    CurrentTarget = range == -1
                                        ? cachedMonsters.ClosestValid()
                                        : cachedMonsters.ClosestValid(m => m.Position.Distance <= range);

                                    if (CurrentTarget == null)
                                        return false;
                                }
                                CurrentTarget.Unwalkable = true;
                                CurrentTarget = null;
                            }
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public static async Task<bool> Execute(int range = -1)
        {
            var cachedMonsters = CombatAreaCache.Current.Monsters;

            if (CurrentTarget == null)
            {
                CurrentTarget = range == -1
                    ? cachedMonsters.ClosestValid()
                    : cachedMonsters.ClosestValid(m => m.Position.Distance <= range);

                if (CurrentTarget == null)
                    return false;
            }

            if (Blacklist.Contains(CurrentTarget.Id))
            {
                GlobalLog.Debug("[TrackMobLogic] Current target is in global blacklist. Now abandoning it.");
                CurrentTarget.Ignored = true;
                CurrentTarget = null;
                return true;
            }

            var pos = CurrentTarget.Position;
            if (pos.IsFar || pos.IsFarByPath)
            {
                if (LogInterval.Elapsed)
                {
                    GlobalLog.Debug($"[TrackMobTask] Cached monster locations: {cachedMonsters.Valid().Count()}");
                    GlobalLog.Debug($"[TrackMobTask] Moving to {pos}");
                }
                if (!PlayerMoverManager.MoveTowards(pos))
                {
                    GlobalLog.Error($"[TrackMobTask] Fail to move to {pos}. Marking this monster as unwalkable.");
                    //Sanctum league wait, till it become core mechanic
                    //if (HandleSanctumJump(range))
                    //{
                    //    return true;
                    //}
                    CurrentTarget.Unwalkable = true;
                    CurrentTarget = null;
                }
                return true;
            }

            var monsterObj = CurrentTarget.Object as Monster;

            // Untested fix to not wait on a captured beast. Will be changed once confirmed issue is solved.
            //if (monsterObj == null || monsterObj.IsDead || (Loki.Game.LokiPoe.InstanceInfo.Bestiary.IsActive && (monsterObj.HasBestiaryCapturedAura || monsterObj.HasBestiaryDisappearingAura)))

            if (monsterObj == null || monsterObj.IsDead  || monsterObj.IsHidden)
            {
                cachedMonsters.Remove(CurrentTarget);
                CurrentTarget = null;
            }
            else
            {
                var attempts = ++CurrentTarget.InteractionAttempts;
                if (attempts > MaxKillAttempts)
                {
                    GlobalLog.Error("[TrackMobTask] All attempts to kill current monster have been spent. Now ignoring it.");
                    CurrentTarget.Ignored = true;
                    CurrentTarget = null;
                    return true;
                }

                //if (attempts == 3)
                //{
                //    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, true, monsterObj.Position, true);

                //    if (err1 != LokiPoe.InGameState.UseResult.None)
                //    {
                //        GlobalLog.Error("OH NOOOOOOOOOOOOOOOOOOOOO");
                //    }
                //}
                GlobalLog.Debug($"[TrackMobTask] Alive monster is nearby, this is our {attempts}/{MaxKillAttempts} attempt to kill it.");
                await DreamPoeBot.Loki.Coroutine.Coroutine.Sleep(200);
            }
            return true;
        }
    }
}
