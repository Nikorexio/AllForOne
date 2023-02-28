using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Bot.Pathfinding;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensionsShaper;
using AllForOne.SimpleEXtensionsShaper.CachedObjects;
using AllForOne.SimpleEXtensionsShaper.Global;
using AllForOne.SimpleEXtensionsShaper.Positions;

namespace AllForOne.Simulacrum
{
    public class KillBossTask : ITask
    {
        private const int MaxKillAttempts = 150;

        private static readonly Interval LogInterval = new Interval(1000);
        private static readonly Interval TickInterval = new Interval(200);

        public static bool BossKilled { get; private set; }

        private static readonly List<CachedBoss> CachedBosses = new List<CachedBoss>();
        public List<NetworkObject> DangersPools = new List<NetworkObject>();

        public static CachedBoss _currentTarget;
        private static int _bossesKilled;

        private static bool _multiPhaseBoss;
        private static bool _teleportingBoss;
        private static string _priorityBossName;
        private static int _bossRange;

        private static Func<Monster, bool> _isMapBoss = DefaultBossSelector;

        public async Task<bool> Run()
        {
            if (BossKilled || MapExplorationTask.MapCompleted)
                return false;

            var area = World.CurrentArea;

            if (!area.IsCombatArea)
                return false;

            if (_currentTarget == null)
            {
                if ((_currentTarget = CachedBosses.ClosestValid(b => !b.IsDead)) == null)
                    return false;
            }

            if (Blacklist.Contains(_currentTarget.Id))
            {
                GlobalLog.Warn("[KillBossTask] Boss is in global blacklist. Now marking it as killed.");
                _currentTarget.IsDead = true;
                _currentTarget = null;
                RegisterDeath();
                return true;
            }

            if (_priorityBossName != null && _currentTarget.Position.Name != _priorityBossName)
            {
                var priorityBoss = CachedBosses.ClosestValid(b => !b.IsDead && b.Position.Name == _priorityBossName);
                if (priorityBoss != null)
                {
                    GlobalLog.Debug($"[KillBossTask] Switching current target to \"{priorityBoss}\".");
                    _currentTarget = priorityBoss;
                    return true;
                }
            }

            if (_currentTarget.IsDead)
            {
                var newBoss = CachedBosses.Valid().FirstOrDefault(b => !b.IsDead);
                if (newBoss != null) _currentTarget = newBoss;
            }

            var pos = _currentTarget.Position;
            if (pos.Distance <= 95 && pos.PathDistance <= 100)
            {
                var bossObj = _currentTarget.Object as Monster;
                if (bossObj == null)
                {
                    if (_teleportingBoss)
                    {
                        CachedBosses.Remove(_currentTarget);
                        _currentTarget = null;
                        return true;
                    }
                    GlobalLog.Debug("[KillBossTask] We are close to last know position of map boss, but boss object does not exist anymore.");
                    GlobalLog.Debug("[KillBossTask] Most likely this boss does not spawn a corpse or was shattered/exploded.");
                    _currentTarget.IsDead = true;
                    _currentTarget = null;
                    RegisterDeath();
                    return true;
                }
            }

            var Shaper = _currentTarget.Object as Monster;
            bool go = true;
            if (Shaper != null)
            {

                if (Shaper.HasCurrentAction && Shaper.CurrentAction.Skill != null &&
                    Shaper.CurrentAction.Skill.InternalName.Contains("ullet") && Shaper.Name.Contains("Shaper"))
                {
                    go = false;
                    DangersPools = LokiPoe.ObjectManager.Objects.Where(x => x.AnimatedPropertiesMetadata.Contains("/super_blackhole/rig")).ToList();

                    if (DangersPools != null && DangersPools.Count != 0)
                    {
                        GlobalLog.Debug($"[KillBossTask]Шары тут есть... {DangersPools.Count}");
                        foreach (var pool in DangersPools)
                        {
                            if (pool.Distance <= 13)
                            {
                                Vector2i evade = CalcSafePositionFromPool(pool.Position.X,pool.Position.Y);
                                if (evade.Distance(pool.Position) > 13)
                                {
                                    GlobalLog.Debug($"[KillBossTask]А вот сейчас должны прыгать в сторону от лужи... {evade}");
                                    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, evade, false);

                                    if (err1 != LokiPoe.InGameState.UseResult.None)
                                    {
                                    }
                                }
                            }
                        }
                    }
                    if (DangersPools.Count == 0 || DangersPools == null || !DangersPools.Exists(x => new Vector2i(1953, 1496).Distance(x.Position) < 10))
                        Move.Towards(new Vector2i(1953, 1496), "Zana, Master Cartographer");
                    else
                    {
                        Move.Towards(CalcSafePositionFromPool(1953, 1496), "Zana, Master Cartographer");
                    }

                    return true;
                }
                if (Shaper.HasCurrentAction && Shaper.CurrentAction.Skill != null &&
                    Shaper.CurrentAction.Skill.InternalName.Contains("ortal") && Shaper.Name.Contains("Shaper"))
                {
                    return true;
                }
            }
            if (pos.Distance > _bossRange && go)
            {
                var bossObj = _currentTarget.Object as Monster;

                if (LogInterval.Elapsed)
                {
                    GlobalLog.Debug($"[KillBossTask] Going to {pos}");
                }

                if (bossObj != null)
                    if (bossObj.HasCurrentAction && bossObj.CurrentAction.Skill != null && (bossObj.CurrentAction.Skill.InternalName.Contains("ullet") || bossObj.CurrentAction.Skill.InternalName.Contains("ell")) && bossObj.Name.Contains("Shaper"))
                    {
                        GlobalLog.Debug("SHIT, GO TO ZANA");
                        return true;
                    }

                if (!pos.TryCome())
                {
                    GlobalLog.Error(MapData.Current.Type == MapType.Regular
                        ? $"[KillBossTask] Unexpected error. Fail to move to map boss ({pos.Name}) in a regular map."
                        : $"[KillBossTask] Fail to move to the map boss \"{pos.Name}\". Will try again after area transition.");
                    _currentTarget.Unwalkable = true;
                    _currentTarget = null;
                }
                if (bossObj != null)
                    if (bossObj.HealthPercent < 100 && bossObj.HealthPercent != 0)
                        return true;
                return true;
            }

            var attempts = ++_currentTarget.InteractionAttempts;

                // Helps to trigger Gorge and Underground River bosses
            if (attempts == (MaxKillAttempts / 4) && go)
            {
                GlobalLog.Debug("[KillBossTask] Trying to move around to trigger a boss.");
                var distantPos = WorldPosition.FindPathablePositionAtDistance(40, 70, 5);
                if (distantPos != null)
                {
                    await Move.AtOnceShaper(distantPos, "distant position", 10);
                }
            }
            if (attempts > MaxKillAttempts && go)
            {
                GlobalLog.Error("[KillBossTask] Boss did not become active. Now ignoring it.");
                _currentTarget.Ignored = true;
                _currentTarget = null;
                RegisterDeath();
                return true;
            }
            //await Coroutines.FinishCurrentAction(false);
            GlobalLog.Debug($"[KillBossTask] Waiting for map boss to become active ({attempts}/{MaxKillAttempts})");
            await Wait.SleepSafe(200);
            return true;
        }

        public void Tick()
        {
            if (BossKilled || MapExplorationTask.MapCompleted)
                return;

            if (!TickInterval.Elapsed)
                return;

            if (!LokiPoe.IsInGame || !World.CurrentArea.IsMap)
                return;

            foreach (var obj in LokiPoe.ObjectManager.Objects)
            {
                var mob = obj as Monster;

                if (mob == null || !_isMapBoss(mob) || mob.Name.Contains("Maven") || mob.Name.Contains("Zana"))
                    continue;

                var id = mob.Id;
                var cached = CachedBosses.Find(b => b.Id == id);

                if (!mob.IsDead)
                {
                    var pos = mob.WalkablePosition(5, 20);
                    if (cached != null)
                    {
                        cached.Position = pos;
                    }
                    else
                    {
                        CachedBosses.Add(new CachedBoss(id, pos, false));
                        GlobalLog.Warn($"[KillBossTask] Registering {pos}");
                    }
                }
                else
                {
                    if (cached == null)
                    {
                        GlobalLog.Warn($"[KillBossTask] Registering dead map boss \"{mob.Name}\".");
                        CachedBosses.Add(new CachedBoss(id, mob.WalkablePosition(), true));
                        RegisterDeath();
                    }
                    else if (mob.Name.Contains("Reflection") && !cached.IsDead)
                    {
                        GlobalLog.Warn($"[KillBossTask] Registering death of \"{mob.Name}\".");
                        cached.IsDead = true;
                    }
                    else if (mob.Name.Contains("Chosen") && !cached.IsDead)
                    {
                        GlobalLog.Warn($"[KillBossTask] Registering death of \"{mob.Name}\".");
                        cached.IsDead = true;
                    }
                    else if (!cached.IsDead)
                    {
                        GlobalLog.Warn($"[KillBossTask] Registering death of \"{mob.Name}\".");
                        cached.IsDead = true;
                        if (!_multiPhaseBoss) _currentTarget = null;
                        RegisterDeath();
                    }
                }
            }
        }

        private static void RegisterDeath()
        {
            ++_bossesKilled;
            var total = BossAmountForMap;
            GlobalLog.Warn($"[KillBossTask] Bosses killed: {_bossesKilled} out of {total}.");
            if (_bossesKilled >= BossAmountForMap) BossKilled = true;
        }

        public static Vector2i GetPointOnCircle(int centerX, int centerY, double angle, int radius)
        {
            int xOncircle = centerX + (int)(radius * Math.Cos(angle));
            int yOncircle = centerY + (int)(radius * Math.Sin(angle));
            return new Vector2i(xOncircle, yOncircle);
        }

        public static Vector2i CalcSafePositionFromPool(int x, int y, double escapeAngle = 0, int safeDistance = 14)
        {
            Vector2i result = new Vector2i();
            for (int angleModificator = 0; angleModificator < 36; angleModificator++)
            {
                //We prioritize a route as close to our escape angle as possible
                double angle = escapeAngle + (Math.Ceiling((double)angleModificator / 2) * 0.174533 * (angleModificator % 2 == 0 ? 1 : -1));
                Vector2i pos = GetPointOnCircle(x, y, angle, safeDistance);
                bool skipPos = false;
                try
                {
                    skipPos = !ExilePather.IsWalkable(pos) ||
                              !ExilePather.CanObjectSee(LokiPoe.Me, pos, true);
                }
                catch
                {
                    skipPos = true;
                }
                if (skipPos) continue;
                result = pos;
                break;

            }
            return result;
        }

        private static int BossAmountForMap
        {
            get
            {
                int bosses;
                if (!BossesPerMap.TryGetValue(World.CurrentArea.Name, out bosses))
                {
                    bosses = 1;
                }
                LokiPoe.LocalData.MapMods.TryGetValue(StatTypeGGG.MapSpawnTwoBosses, out int twoBossesFlag);
                if (twoBossesFlag == 1)
                {
                    return bosses * 2;
                }
                return Math.Max(bosses, CachedBosses.Count);
            }
        }

        private static readonly Dictionary<string, int> BossesPerMap = new Dictionary<string, int>
        {
            [MapNames.ShaperRealm] = 7
        };

        public MessageResult Message(Message message)
        {
            var id = message.Id;
            if (id == ShaperBot.Messages.NewShaperRealmEntered)
            {
                GlobalLog.Info("[KillBossTask] Reset.");
                var areaName = message.GetInput<string>();
                _bossesKilled = 0;
                _currentTarget = null;
                BossKilled = false;
                _multiPhaseBoss = false;
                _teleportingBoss = false;
                CachedBosses.Clear();
                SetBossSelector(areaName);
                SetPriorityBossName(areaName);
                SetBossRange(areaName);

                if (areaName == MapNames.VaultsOfAtziri)
                {
                    BossKilled = true;
                    GlobalLog.Info($"[KillBossTask] BossKilled is set to true ({areaName})");
                    return MessageResult.Processed;
                }

                if (areaName == MapNames.MineralPools ||
                    areaName == MapNames.Palace ||
                    areaName == MapNames.Basilica ||
                    areaName == MapNames.MaelstromOfChaos)
                {
                    _multiPhaseBoss = true;
                    GlobalLog.Info($"[KillBossTask] MultiPhaseBoss is set to true ({areaName})");
                    return MessageResult.Processed;
                }

                if (areaName == MapNames.Pen ||
                    areaName == MapNames.Pier ||
                    areaName == MapNames.Shrine ||
                    areaName == MapNames.DesertSpring ||
                    areaName == MapNames.Summit ||
                    areaName == MapNames.DarkForest ||
                    areaName == MapNames.PutridCloister ||
                    areaName == MapNames.ShaperRealm)
                {
                    _teleportingBoss = true;
                    GlobalLog.Info($"[KillBossTask] TeleportingBoss is set to true ({areaName})");
                    return MessageResult.Processed;
                }
                return MessageResult.Processed;
            }
            if (id == ComplexExplorer.LocalTransitionEnteredMessage)
            {
                GlobalLog.Info("[KillBossTask] Resetting unwalkable flags.");
                foreach (var cachedBoss in CachedBosses)
                {
                    cachedBoss.Unwalkable = false;
                }
                return MessageResult.Processed;
            }
            return MessageResult.Unprocessed;
        }

        private static void SetPriorityBossName(string areaName)
        {
            if (areaName == MapNames.Racecourse)
            {
                _priorityBossName = "Bringer of Blood";
                GlobalLog.Info("[KillBossTask] Priority boss name is set to \"Bringer of Blood\".");
            }
            else if (areaName == MapNames.InfestedValley)
            {
                _priorityBossName = "Gorulis' Nest";
                GlobalLog.Info("[KillBossTask] Priority boss name is set to \"Gorulis' Nest\".");
            }
            else if (areaName == MapNames.Siege)
            {
                _priorityBossName = "Tukohama's Protection";
                GlobalLog.Info("[KillBossTask] Priority boss name is set to \"Tukohama's Protection\".");
            }
            else
            {
                _priorityBossName = null;
            }
        }

        private static void SetBossRange(string areaName)
        {
            if (areaName == MapNames.Tower)
            {
                _bossRange = 35;
            }
            else if (areaName == MapNames.Fields)
            {
                _bossRange = 30;
            }
            else if (areaName == MapNames.UndergroundRiver)
            {
                _bossRange = 7;
            }
            else
            {
                _bossRange = 30;
            }
            GlobalLog.Info($"[KillBossTask] Boss range: {_bossRange}");
        }

        private static void SetBossSelector(string areaName)
        {
            if (areaName == MapNames.Precinct)
            {
                GlobalLog.Info("[KillBossTask] This map has a group of Rogue Exiles as map bosses.");
                _isMapBoss = m => m.Rarity == Rarity.Unique && m.Metadata.Contains("MapBoss");
                return;
            }
            if (areaName == MapNames.Courthouse)
            {
                GlobalLog.Info("[KillBossTask] This map has a group of dark Rogue Exiles as map bosses.");
                _isMapBoss = m => m.Rarity == Rarity.Unique && m.Metadata.EndsWith("Kitava") && m.Metadata.Contains("/Exiles/");
                return;
            }
            if (areaName == MapNames.InfestedValley)
            {
                GlobalLog.Info("[KillBossTask] Nests have to be killed to activate boss on this map.");
                _isMapBoss = m => m.IsMapBoss || m.Name == "Gorulis' Nest";
                return;
            }
            if (areaName == MapNames.Siege)
            {
                GlobalLog.Info("[KillBossTask] Totems must be killed to remove boss immunity on this map.");
                _isMapBoss = m => m.IsMapBoss || m.Name == "Tukohama's Protection";
                return;
            }
            if (areaName == MapNames.WhakawairuaTuahu)
            {
                GlobalLog.Info("[KillBossTask] This map has Shade of a player as one of the map bosses.");
                _isMapBoss = m => m.IsMapBoss || (m.Rarity == Rarity.Unique && m.Metadata.Contains("DarkExile"));
                return;
            }

            if (areaName == MapNames.Shipyard ||
                areaName == MapNames.Lighthouse ||
                areaName == MapNames.Iceberg)
            {
                GlobalLog.Info("[KillBossTask] This map has a Warband leader as a map boss.");
                _isMapBoss = m => m.Rarity == Rarity.Unique && m.ExplicitAffixes.Any(a => a.InternalName == "MonsterWbLeader");
                return;
            }

            _isMapBoss = DefaultBossSelector;
        }

        private static bool DefaultBossSelector(Monster m)
        {
            return m.IsMapBoss;
        }

        public class CachedBoss : CachedObject
        {
            public bool IsDead { get; set; }

            public CachedBoss(int id, WalkablePosition position, bool isDead) : base(id, position)
            {
                IsDead = isDead;
            }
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

        public string Name => "KillBossTask";
        public string Description => "Task for killing map boss.";
        public string Author => "ExVault";
        public string Version => "1.0";

        #endregion
    }
}