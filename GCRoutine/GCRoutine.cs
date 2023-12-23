using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Input;
using AllForOne.QuestBot.QuestHandlers;
using AllForOne.SimpleEXtensions;
using AllForOne.SimpleEXtensions.CachedObjects;
using AllForOne.SimpleEXtensions.Positions;
using DreamPoeBot.BotFramework;
using DreamPoeBot.Common;
using DreamPoeBot.DreamPoe;
using DreamPoeBot.Framework.Helpers;
using DreamPoeBot.Loki;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Bot.Pathfinding;
using DreamPoeBot.Loki.Common;
using DreamPoeBot.Loki.Coroutine;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using DreamPoeBot.Loki.RemoteMemoryObjects;
using JetBrains.Annotations;
using log4net;

namespace AllForOne.GCRoutine
{
    public class GCRoutine : IRoutine
    {
        private GCRoutineGui _gui;

        private int _bloodRageSlot = -1;
        private int _berserkSlot = -1;
        private int _moltenShellSlot = -1;

        private bool _needsUpdate;
        private readonly Stopwatch _totemoneStopwatch = Stopwatch.StartNew();
        private readonly Stopwatch _totemtwoStopwatch = Stopwatch.StartNew();
        private readonly Stopwatch _movementStopwatch = Stopwatch.StartNew();

        //private readonly Stopwatch _moltenShellStopwatch = Stopwatch.StartNew();

        private readonly Stopwatch _shaperBeamDuration = Stopwatch.StartNew();
        private readonly Stopwatch _shaperSlamBeforeTp = Stopwatch.StartNew();

        private readonly Stopwatch _shaperKillingBalls = Stopwatch.StartNew();
        //private readonly Stopwatch _shaperBulletHell = Stopwatch.StartNew();
        //private Stopwatch suicideStopwatch = Stopwatch.StartNew();
        public static readonly Dictionary<int, Stopwatch> TemporaryIgnoredObjects = new Dictionary<int, Stopwatch>();
        public static readonly TimeSpan IgnoringTime = TimeSpan.FromMilliseconds(1000);
        private const int BEACON_COOLDOWN = 1000;
        private const int SUICIDE_COOLDOWN = 1000;
        private const int SCAN_RADIUS = 100;
        int dangerRadius = 0;

        private static Dictionary<string, int> Threats = new Dictionary<string, int>
        {
            { "Metadata/Effects/Spells/monsters_effects/elemental_beacon_v2", 30 },
            { "Metadata/Projectiles/LightningTrap", 20 },
            { "MonsterTotemArchemesisObelisk", 20 },
            { "Metadata/Monsters/LeagueAffliction/Volatile/AfflictionVolatile", 20 },
            { "LegionMarakethBossSnipeProjectile", 20 },
            { "TrapFireRune", 20 },
            { "AfflictionDeamonPhysicalLeapSlam", 30 },
            { "LightningClone", 20 },
            { "Monsters/SaplingMonster/Objects/seed_Thorn", 20 },
            { "FlameBubbleVolatileSpawnDaemon", 20 },
            { "/LeagueArchnemesis/ToxicVolatile", 20 },
            { "Metadata/Monsters/VolatileCore/VolatileCoreArchnemesis", 20 },
            //{ "/super_blackhole/rig", 15},
            { "/ao/meteor_fall.ao", 25 },
            { "/Hydra/frost_bolt/projectile.ao", 10 }
        };

        public JsonSettings Settings => GCRoutineSettings.Instance;
        public UserControl Control => _gui ?? (_gui = new GCRoutineGui());
        public string Author => "Bibus";
        public string Description => "An GC Routine";
        public string Name => "GCRoutine";
        public string Version => "1.0";

        public void Deinitialize()
        {
            _combatTargeting.InclusionCalcuation -= CombatTargetingOnInclusionCalcuation;
            _combatTargeting.WeightCalculation -= CombatTargetingOnWeightCalculation;
        }

        public void Initialize()
        {
            // The Initialization function is called during the Bot loading stage, as soon all components are been integrated in the bot. here we execute basic component initializations.
            _combatTargeting.InclusionCalcuation += CombatTargetingOnInclusionCalcuation;
            _combatTargeting.WeightCalculation += CombatTargetingOnWeightCalculation;

            RegisterExposedSettings();
        }

        public async Task<LogicResult> Logic(Logic logic)
        {
            // Something, usually a specific task, requested the Routine to perform this Logic with a `hook_combat` id, here we can implement new id for differents porpose.
            if (logic.Id == "hook_combat")
            {
                //Here we can execute some combat setup actions, like trigger a Stance, cast a aura we absolutly need to be active 100 % of the time, etc etc.

                //if (!LokiPoe.Me.HasBuff("Blood Stance"))
                //{
                //    var skill = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.InternalName == "BloodSandStance");

                //    var err1 = LokiPoe.InGameState.SkillBarHud.Use(skill.Slot, false);
                //    if (err1 == LokiPoe.InGameState.UseResult.None)
                //    {
                //        return LogicResult.Provided;
                //    }

                //}
                // Now Update the Targeting class, that will process all objects around us (the game see object with a max distance of 210, after that range everithing disappear, the game dont recieve those info from the server)
                CombatTargeting.Update();

                // We now signal always highlight needs to be disabled, but won't actually do it until we cast something.
                _needsToDisableAlwaysHighlight = true;
                var myPos = LokiPoe.MyPosition;
                if (LokiPoe.Me.HasAura("Grace Period"))
                {
                    // This is a moment of Invulnerability you have when you first enter a zone, you can move but you cant cast skills, or you lose your invulnerability.
                    Log.DebugFormat($"Grace period detected!");
                }

                // TODO: _currentLeashRange of -1 means we need to use a cached location system to prevent back and forth issues of mobs despawning.

                // This is pretty important. Otherwise, components can go invalid and exceptions are thrown.
                var bestTarget = CombatTargeting.Targets<Monster>()
                    .FirstOrDefault(m => m != null && !IsTemporaryIgnored(m.Id));

                // No monsters, we can execute non-critical combat logic, like buffs, auras, etc...
                // For this example, just going to continue executing bot logic.

                //if (_moltenShellSlot != -1 && _moltenShellStopwatch.ElapsedMilliseconds >= 4000)
                //{
                //    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_moltenShellSlot);
                //    if (!LokiPoe.Me.HasMoltenShellBuff && skill.CanUse())
                //    {
                //        if (NumberOfMobsNear(LokiPoe.Me, GCRoutineSettings.Instance.CombatRange) > 0)
                //        {
                //            //await Coroutines.FinishCurrentAction(false);

                //            var err1 = LokiPoe.InGameState.SkillBarHud.Use(_moltenShellSlot, false, false);

                //            _moltenShellStopwatch.Restart();

                //            if (err1 == LokiPoe.InGameState.UseResult.None)
                //            {
                //                await Coroutines.FinishCurrentAction(true);

                //                return LogicResult.Provided;
                //            }
                //        }
                //    }
                //}

                if (bestTarget == null)
                {
                    if (await HandleShrines())
                    {
                        return LogicResult.Provided;
                    }

                    return await CombatLogicEnd();
                }

                IEnumerable<CachedNetworkObject> surroundingObjects;
                var cachedTargetName = bestTarget.Name;
                var cachedTargetPosition = bestTarget.Position;
                var cachedTargetDistance = bestTarget.Distance;
                var cachedRarity = bestTarget.Rarity;
                var cachedHpPercent = (int)bestTarget.HealthPercentTotal;
                var cachedNumberOfMobsNearTarget = NumberOfMobsNear(bestTarget, 20);
                var cachedProxShield = bestTarget.HasProximityShield ||
                                       bestTarget.Metadata == "Metadata/Monsters/Tukohama/TukohamaShieldTotem";
                {
                    surroundingObjects = LokiPoe.ObjectManager.Objects
                        .Where(o => o.Distance <= SCAN_RADIUS)
                        .OrderBy(m => m.Distance)
                        .Select(o => new CachedNetworkObject()
                        {
                            Name = o.Name,
                            Distance = o.Distance,
                            Position = new Vector2i(o.Position.X, o.Position.Y),
                            Metadata = o.Metadata,
                            AnimatedPropertiesMetadata = o.AnimatedPropertiesMetadata
                        });
                }
                var dangerousObjects = surroundingObjects.Where(o =>
                {
                    foreach (var variable in Threats.Keys)
                    {
                        if (o.Metadata.ContainsIgnorecase(variable))
                            return true;
                        if (o.AnimatedPropertiesMetadata.ContainsIgnorecase(variable))
                            return true;
                    }

                    return false;
                });

                var canMove = true;

                if (await HandleShrines())
                {
                    return LogicResult.Provided;
                }

                var myspot = LokiPoe.MyPosition;
                var canSee = ExilePather.CanObjectSee(LokiPoe.Me, bestTarget, false);
                var pathDistance = ExilePather.PathDistance(myPos, cachedTargetPosition, false, false);
                var blockedByDoor = ClosedDoorBetween(LokiPoe.Me, bestTarget, 10, 10, false);
                var rangelocation = myspot.GetPointAtDistanceAfterThis(cachedTargetPosition, cachedTargetDistance / 2);

                var skipPathing = bestTarget.Rarity == Rarity.Unique &&
                                  (bestTarget.Metadata.Contains("KitavaBoss/Kitava") ||
                                   bestTarget.Metadata.Contains("VaalSpiderGod/Arakaali"));

                if (pathDistance.CompareTo(float.MaxValue) == 0 && !skipPathing)
                {
                    Log.ErrorFormat(
                        "[Logic] Could not determine the path distance to the best target. Now blacklisting it.");
                    if (!bestTarget.Name.ContainsIgnorecase("Chimera"))
                        Blacklist.Add(bestTarget.Id, TimeSpan.FromMinutes(1), "Unable to pathfind to.");
                    return LogicResult.Provided;
                }

                // Prevent combat loops from happening by preventing combat outside CombatRange.
                if (pathDistance > GCRoutineSettings.Instance.CombatRange && !skipPathing)
                {
                    await EnableAlwaysHiglight();

                    return LogicResult.Unprovided;
                }

                if (!canSee || blockedByDoor)
                {
                    //if (ranged && rangelocation != null)
                    //{
                    //	if (!PlayerMoverManager.MoveTowards(rangelocation))
                    //	{
                    //	}
                    //}
                    //else
                    //{
                    if (!PlayerMoverManager.MoveTowards(cachedTargetPosition))
                    {
                        return LogicResult.Unprovided;
                    }
                    //}	
                }

                #region EvadeDangerousPools

                //DangersPools = LokiPoe.ObjectManager.Objects.Where(x => x.AnimatedPropertiesMetadata.Contains("/super_blackhole/rig")).ToList();

                //if (DangersPools != null && DangersPools.Count != 0)
                //{
                //    Log.Warn($"Шары в зоне вообще блин или как? Ну и сколько их:{DangersPools.Count}");
                //    foreach (var pool in DangersPools)
                //    {
                //        Log.Warn($"Позиция шара и расстояние до него: {pool.Position},{pool.Distance}");
                //        if (pool.Distance <= 13)
                //        {
                //            //((pool.Position.X - evade.X) ^ 2 + (pool.Position.Y - evade.Y) ^
                //            //2) > 25
                //            Vector2i evade = CalcSafePositionFromPool(pool.Position.X,pool.Position.Y);
                //            if (evade.Distance(pool.Position) > 13)
                //            {
                //                Log.Warn($"А вот сейчас должны уходить в сторону от лужи... {evade}");

                //                PlayerMoverManager.MoveTowards(evade);
                //            }
                //        }
                //    }
                //}

                #endregion

                if (_bloodRageSlot != -1)
                {
                    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_bloodRageSlot);
                    if (skill.CanUse() && !LokiPoe.Me.HasBloodRageBuff &&
                        cachedTargetDistance < GCRoutineSettings.Instance.CombatRange)
                    {
                        var err1 = LokiPoe.InGameState.SkillBarHud.Use(_bloodRageSlot, false, false);
                        if (err1 != LokiPoe.InGameState.UseResult.None)
                        {
                            return LogicResult.Unprovided;
                        }
                    }
                }

                if (_berserkSlot != -1)
                {
                    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_berserkSlot);
                    if (LokiPoe.Me.HasBuff("Rage"))
                    {
                        if (skill.CanUse() /*&& LokiPoe.Me.GetBuff(BuffDefinitionsEnum.rage).Charges >= 24*/ &&
                            cachedTargetDistance < GCRoutineSettings.Instance.CombatRange)
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.Use(_berserkSlot, false, false);
                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                                return LogicResult.Unprovided;
                            }
                        }
                    }
                }

                if (_moltenShellSlot != -1 /*&& _moltenShellStopwatch.ElapsedMilliseconds >= 4000*/)
                {
                    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_moltenShellSlot);
                    if (!LokiPoe.Me.HasMoltenShellBuff && skill.CanUse() && cachedTargetDistance <= 60)
                    {
                        if (NumberOfMobsNear(LokiPoe.Me, GCRoutineSettings.Instance.CombatRange) > 0)
                        {
                            //await Coroutines.FinishCurrentAction(false);

                            var err1 = LokiPoe.InGameState.SkillBarHud.Use(_moltenShellSlot, false, false);

                            //_moltenShellStopwatch.Restart();

                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                                await Coroutines.FinishCurrentAction(false);

                                return LogicResult.Unprovided;
                            }
                        }
                    }
                }

                // Here we decide what skil to use based on configuration and current situation:
                var aip = false;
                var aoe = false;
                var melee = false;
                int slot = -1;

                // Logic for figuring out if we should use an AoE skill instead.
                if (myPos.Distance(cachedTargetPosition) < GCRoutineSettings.Instance.MaxMeleeRange)
                {
                    melee = true;
                    if (cachedNumberOfMobsNearTarget >= GCRoutineSettings.Instance.AoePackSize)
                    {
                        aoe = true;
                    }
                    else
                    {
                        aoe = false;
                    }
                }

                // This sillyness is for making sure we always use a skill, and is why generic code is a PITA
                // when it can be configured like so.
                KeyValuePair<int, bool> skillAndRange = await FindSkillAndRange(aoe, melee);
                slot = skillAndRange.Key;
                melee = skillAndRange.Value;

                if (GCRoutineSettings.Instance.AlwaysAttackInPlace)
                    aip = true;

                //if (slot == -1)
                //{
                //    slot = GCRoutineSettings.Instance.FallbackSlot;
                //    melee = true;
                //}

                //if (slot == -1)
                //{
                //    Log.ErrorFormat("[Logic] There is no slot configured to use.");
                //    return LogicResult.Provided;
                //}

                if (cachedProxShield)
                {
                    var dist = LokiPoe.MyPosition.Distance(cachedTargetPosition);
                    if (dist > 20)
                    {
                        if (skipPathing)
                        {
                            Log.Info(
                                $"[Logic] Cannot move towards {cachedTargetName}. We will rely on QuestBot to bring us close to him.");
                            return LogicResult.Unprovided;
                        }

                        if (!canMove)
                        {
                            Log.InfoFormat(
                                "[Logic] Not moving towards the target because we should not move currently.");

                            return LogicResult.Unprovided;
                        }

                        Log.InfoFormat("[Logic] Now moving towards {0} because [Target has ProxShield]",
                            cachedTargetPosition);
                        //LokiPoe.ProcessHookManager.ClearAllKeyStates();
                        if (ExilePather.IsWalkable(cachedTargetPosition))
                            if (!PlayerMoverManager.Current.MoveTowards(cachedTargetPosition))
                            {
                                Log.ErrorFormat("[Logic] MoveTowards failed for {0}.", cachedTargetPosition);
                                //await Coroutines.FinishCurrentAction(false);
                            }

                        return LogicResult.Provided;
                    }
                }

                if (melee)
                {
                    var dist = LokiPoe.MyPosition.Distance(cachedTargetPosition);
                    if (dist > GCRoutineSettings.Instance.MaxMeleeRange)
                    {
                        if (skipPathing)
                        {
                            Log.Info(
                                $"[Logic] Cannot move towards {cachedTargetName}. We will rely on QuestBot to bring us close to him.");
                            return LogicResult.Unprovided;
                        }

                        if (!canMove)
                        {
                            Log.InfoFormat(
                                "[Logic] Not moving towards the target because we should not move currently.");

                            return LogicResult.Unprovided;
                        }

                        Log.InfoFormat("[Logic] Now moving towards {0} because [dist ({1}) > MaxMeleeRange ({2})]",
                            cachedTargetPosition, dist, GCRoutineSettings.Instance.MaxMeleeRange);
                        //LokiPoe.ProcessHookManager.ClearAllKeyStates();
                        if (ExilePather.IsWalkable(cachedTargetPosition))
                            if (!PlayerMoverManager.Current.MoveTowards(cachedTargetPosition))
                            {
                                Log.ErrorFormat("[Logic] MoveTowards failed for {0}.", cachedTargetPosition);
                                //await Coroutines.FinishCurrentAction(false);
                            }

                        return LogicResult.Provided;
                    }
                }
                else
                {
                    var dist = LokiPoe.MyPosition.Distance(cachedTargetPosition);
                    if (dist > GCRoutineSettings.Instance.MaxRangeRange)
                    {
                        if (skipPathing)
                        {
                            Log.Info(
                                $"[Logic] Cannot move towards {cachedTargetName}. We will rely on QuestBot to bring us close to him.");
                            return LogicResult.Unprovided;
                        }

                        if (!canMove)
                        {
                            Log.InfoFormat(
                                "[Logic] Not moving towards the target because we should not move currently.");

                            return LogicResult.Unprovided;
                        }

                        Log.InfoFormat("[Logic] Now moving towards {0} because [dist ({1}) > MaxRangeRange ({2})]",
                            cachedTargetPosition, dist, GCRoutineSettings.Instance.MaxRangeRange);
                        //LokiPoe.ProcessHookManager.ClearAllKeyStates();
                        if (ExilePather.IsWalkable(cachedTargetPosition))
                            if (!PlayerMoverManager.MoveTowards(cachedTargetPosition))
                            {
                                Log.ErrorFormat("[Logic] MoveTowards failed for {0}.", cachedTargetPosition);
                                //await Coroutines.FinishCurrentAction(false);
                            }

                        return LogicResult.Provided;
                    }
                }

                await DisableAlwaysHiglight();

                if (_flaskHook != null && _flaskHook(cachedRarity, cachedHpPercent))
                {
                    return LogicResult.Provided;
                }

                //var slotSkill = LokiPoe.InGameState.SkillBarHud.Slot(slot);
                //if (slotSkill == null)
                //{
                //    Log.ErrorFormat("[Logic] There is no skill in the slot configured to use.");
                //    return LogicResult.Provided;
                //}
                //LokiPoe.ProcessHookManager.ClearAllKeyStates();

                #region Totems

                if (GCRoutineSettings.Instance.TotemSlotOne != -1)
                {
                    int totemslotone = -1;

                    if (_totemoneStopwatch.ElapsedMilliseconds >= GCRoutineSettings.Instance.TotemOneDelay &&
                        bestTarget != null && (bestTarget.Rarity == Rarity.Unique || bestTarget.Rarity == Rarity.Rare) &&
                        (!bestTarget.HasCurrentAction ||
                         (bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                          !bestTarget.CurrentAction.Skill.InternalName
                              .Contains(
                                  "Slam"))) /*&& !bestTarget.CurrentAction.Skill.InternalName.Contains("rojectile")*/
                        /*!bestTarget.CurrentAction.Skill.InternalName.Contains("eam") &&*/)
                    {
                        totemslotone = EnsurceCast(GCRoutineSettings.Instance.TotemSlotOne);
                        if (totemslotone != -1)
                        {
                            var totemskillone = LokiPoe.InGameState.SkillBarHud.Slot(totemslotone);
                            if (totemskillone.CanUse() &&
                                                       (totemskillone.DeployedObjects.Select(o => o as Monster)
                                                            .Count(t => !t.IsDead && t.Distance < 30) <
                                                        GCRoutineSettings.Instance.TotemOneMax))
                            {
                                if (ExilePather.IsWalkable(
                                        LokiPoe.MyPosition.GetPointAtDistanceAfterThis(cachedTargetPosition,
                                            cachedTargetDistance / 2)))
                                {
                                    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(totemslotone, true,
                                        LokiPoe.MyPosition.GetPointAtDistanceAfterThis(cachedTargetPosition,
                                            cachedTargetDistance / 2));
                                    if (err1 != LokiPoe.InGameState.UseResult.None)
                                    {
                                        return LogicResult.Unprovided;
                                    }

                                    _totemoneStopwatch.Restart();
                                    if (ExilePather.IsWalkable(cachedTargetPosition))
                                        PlayerMoverManager.Current.MoveTowards(cachedTargetPosition);
                                }
                                else
                                {
                                    var err2 = LokiPoe.InGameState.SkillBarHud.UseAt(totemslotone, true,
                                        LokiPoe.MyPosition + new Vector2i(LokiPoe.Random.Next(-5, 5),
                                            LokiPoe.Random.Next(-5, 5)));

                                    //LokiPoe.ProcessHookManager.ClearAllKeyStates();

                                    if (err2 != LokiPoe.InGameState.UseResult.None)
                                    {
                                        return LogicResult.Unprovided;
                                    }

                                    _totemoneStopwatch.Restart();
                                    if (ExilePather.IsWalkable(cachedTargetPosition))
                                        PlayerMoverManager.Current.MoveTowards(cachedTargetPosition);
                                }

                                //await Coroutines.FinishCurrentAction(false);
                            }
                        }
                    }
                }

                if (GCRoutineSettings.Instance.TotemSlotTwo != -1)
                {
                    int totemslottwo = -1;

                    if (_totemtwoStopwatch.ElapsedMilliseconds >= GCRoutineSettings.Instance.TotemTwoDelay &&
                        bestTarget != null && (bestTarget.Rarity == Rarity.Unique || bestTarget.Rarity == Rarity.Rare) &&
                        (!bestTarget.HasCurrentAction ||
                         (bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                          !bestTarget.CurrentAction.Skill.InternalName
                              .Contains(
                                  "Slam"))) /*&& !bestTarget.CurrentAction.Skill.InternalName.Contains("rojectile")*/
                        /*!bestTarget.CurrentAction.Skill.InternalName.Contains("eam") &&*/)
                    {
                        totemslottwo = EnsurceCast(GCRoutineSettings.Instance.TotemSlotTwo);
                        if (totemslottwo != -1)
                        {
                            var totemskilltwo = LokiPoe.InGameState.SkillBarHud.Slot(totemslottwo);
                            if (totemskilltwo.CanUse() &&
                                                       (totemskilltwo.DeployedObjects.Select(o => o as Monster)
                                                            .Count(t => !t.IsDead && t.Distance < 30) <
                                                        GCRoutineSettings.Instance.TotemOneMax))
                            {
                                if (ExilePather.IsWalkable(
                                        LokiPoe.MyPosition.GetPointAtDistanceAfterThis(cachedTargetPosition,
                                            cachedTargetDistance / 2)))
                                {
                                    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(totemslottwo, true,
                                        LokiPoe.MyPosition.GetPointAtDistanceAfterThis(cachedTargetPosition,
                                            cachedTargetDistance / 2));
                                    if (err1 != LokiPoe.InGameState.UseResult.None)
                                    {
                                        return LogicResult.Unprovided;
                                    }

                                    _totemtwoStopwatch.Restart();
                                    if (ExilePather.IsWalkable(cachedTargetPosition))
                                        PlayerMoverManager.Current.MoveTowards(cachedTargetPosition);
                                }
                                else
                                {
                                    var err2 = LokiPoe.InGameState.SkillBarHud.UseAt(totemslottwo, true,
                                        LokiPoe.MyPosition + new Vector2i(LokiPoe.Random.Next(-5, 5),
                                            LokiPoe.Random.Next(-5, 5)));

                                    //LokiPoe.ProcessHookManager.ClearAllKeyStates();

                                    if (err2 != LokiPoe.InGameState.UseResult.None)
                                    {
                                        return LogicResult.Unprovided;
                                    }

                                    _totemtwoStopwatch.Restart();
                                    if (ExilePather.IsWalkable(cachedTargetPosition))
                                        PlayerMoverManager.Current.MoveTowards(cachedTargetPosition);
                                }

                                //await Coroutines.FinishCurrentAction(false);
                            }
                        }
                    }
                }

                #endregion

                #region Dodger

                if (dangerousObjects.Any())
                {
                    var nearestThreat = dangerousObjects.ClosestN();
                    if (nearestThreat != null && nearestThreat.Distance <= 80)
                    {
                        bool flag = false;
                        foreach (var VARIABLE in Threats)
                        {
                            if (nearestThreat.Metadata.ContainsIgnorecase(VARIABLE.Key))
                                dangerRadius = VARIABLE.Value;
                            if (nearestThreat.AnimatedPropertiesMetadata.ContainsIgnorecase(VARIABLE.Key))
                            {
                                flag = true;
                                dangerRadius = VARIABLE.Value;
                            }
                        }

                        Log.Warn($"Name: {nearestThreat.Name}, " +
                                 $"Metadata: {nearestThreat.Metadata}, " +
                                 $"Position: {nearestThreat.Position}, " +
                                 $"Safe Distance: {dangerRadius}");
                        if (nearestThreat.Distance <= dangerRadius)
                        {
                            List<Vector2> positions = dangerousObjects.Select(o => o.Position.ToVector2()).ToList();
                            Vector2 dangerCenter = getAveragePoint(positions);
                            Log.Warn($"Danger center {dangerCenter}");
                            double escapeAngle = GetAngleBetweenPoints(dangerCenter, LokiPoe.Me.Position.ToVector2());
                            Vector2i newPosition = CalcSafePositionDanger(escapeAngle, dangerRadius + 2);
                            Log.Warn($"[GCROUTINE]Safe position {newPosition}");
                            if (newPosition != LokiPoe.Me.Position)
                            {
                                if (bestTarget != null &&
                                    bestTarget.Position.Distance(nearestThreat.Position) <= dangerRadius)
                                {
                                    TemporaryIgnoredObjects.Add(bestTarget.Id, Stopwatch.StartNew());
                                    bestTarget = CombatTargeting.Targets<Monster>().FirstOrDefault(m =>
                                        m != null && !IsTemporaryIgnored(m.Id) &&
                                        m.Position.Distance(nearestThreat.Position) <= dangerRadius);
                                }

                                if (ExilePather.IsWalkable(newPosition))
                                    PlayerMoverManager
                                        .MoveTowards(newPosition); // Does not seem to work when the character is busy.
                                if (!flag)
                                {
                                    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, newPosition, false);

                                    if (err1 != LokiPoe.InGameState.UseResult.None)
                                    {
                                        return LogicResult.Unprovided;
                                    }
                                }

                                //Log.InfoFormat("[DangerDodger] Kiting towards a safer position. CurrentPosition: [{0}], NewPosition: [{1}]", LokiPoe.Me.Position, newPosition);
                                if (ExilePather.IsWalkable(newPosition))
                                    PlayerMoverManager.Current.MoveTowards(newPosition);
                                return LogicResult.Provided;
                            }
                        }
                    }

                    #region FastMovingThroughMap

                    int movementskill = -1;
                    var moveskillrange = GCRoutineSettings.Instance.MoveSkillRange;

                    var movement = false;
                    if (GCRoutineSettings.Instance.MovementSlot != -1 && _movementStopwatch.ElapsedMilliseconds >= 3500)
                    {
                        movement = true;
                    }

                    if (cachedTargetDistance > GCRoutineSettings.Instance.MaxMeleeRange &&
                        bestTarget.Rarity != Rarity.Unique)
                    {
                        if ( /*movement && */!LokiPoe.Me.HasKaruiSpirit && cachedTargetDistance > moveskillrange &&
                                             cachedTargetPosition.Distance(nearestThreat.Position) > dangerRadius)
                        {
                            movementskill = EnsurceCast(GCRoutineSettings.Instance.MovementSlot);

                            //ДЛЯ ГК
                            {
                                var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(movementskill, false,
                                    cachedTargetPosition,
                                    false);

                                if (err1 != LokiPoe.InGameState.UseResult.None)
                                {
                                }

                                //await Coroutines.FinishCurrentAction(false);
                                _movementStopwatch.Restart();
                                //return LogicResult.Provided;
                            }
                        }
                    }
                    //else там было rangelocation
                    //{
                    //    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(movementskill, true, cachedPosition);

                    //    if (err1 != LokiPoe.InGameState.UseResult.None)
                    //    {
                    //    }

                    //    return LogicResult.Provided;
                    //}
                    //    }
                    //    //else
                    //    //{
                    //    //    //if (ranged)
                    //    //    //{
                    //    //    //    if (!PlayerMoverManager.MoveTowards(rangelocation))
                    //    //    //    {
                    //    //    //    }

                    //    //    //    return LogicResult.Provided;
                    //    //    //}
                    //    //    //else
                    //    //    {

                    //    //        if (!PlayerMoverManager.MoveTowards(cachedTargetPosition))
                    //    //        {
                    //    //        }
                    //    //        _movementStopwatch.Restart();
                    //    //        //return LogicResult.Provided;
                    //    //    }
                    //    //}
                    //}
                    //if (cachedTargetDistance > 10 && cachedProxShield)
                    //{
                    //    if (movement && !LokiPoe.Me.HasKaruiSpirit && cachedTargetDistance > moveskillrange)
                    //    {
                    //        movementskill = EnsurceCast(GCRoutineSettings.Instance.MovementSlot);

                    //        var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(movementskill, false, cachedTargetPosition, false);

                    //        if (err1 != LokiPoe.InGameState.UseResult.None)
                    //        {
                    //        }
                    //        _movementStopwatch.Restart();
                    //        //return LogicResult.Provided;

                    //    }
                    //    else
                    //    {
                    //        if (!PlayerMoverManager.MoveTowards(cachedTargetPosition))
                    //        {
                    //        }
                    //        _movementStopwatch.Restart();
                    //        //return LogicResult.Provided;
                    //    }
                    //}

                    #endregion
                }

                if (bestTarget != null && bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                    bestTarget.CurrentAction.Skill.InternalName
                        .Contains("Slam") && _shaperSlamBeforeTp.ElapsedMilliseconds >= 750)
                {
                    //1650 ideal
                    _shaperSlamBeforeTp.Restart();
                    if (bestTarget.Name.Contains("Shaper"))
                        while (_shaperSlamBeforeTp.ElapsedMilliseconds <= 850)
                        {

                        }

                    Log.Debug($"Where Slam was aimed {bestTarget.CurrentAction.Destination}");
                    double escapeAngle = GetAngleBetweenPoints(bestTarget.CurrentAction.Destination.ToVector2(),
                        LokiPoe.Me.Position.ToVector2());
                    Vector2i point =
                        CalcSafePositionFromPool(LokiPoe.Me.Position.X, LokiPoe.Me.Position.Y, escapeAngle, 50);
                    Log.Debug($"Where we going... {point}");
                    if (point != bestTarget.CurrentAction.Destination)
                    {
                        if (_moltenShellSlot != -1 /*&& _moltenShellStopwatch.ElapsedMilliseconds >= 4000*/)
                        {
                            var skill = LokiPoe.InGameState.SkillBarHud.Slot(_moltenShellSlot);
                            if (!LokiPoe.Me.HasMoltenShellBuff && skill.CanUse())
                            {
                                if (NumberOfMobsNear(LokiPoe.Me, GCRoutineSettings.Instance.CombatRange) > 0)
                                {
                                    //await Coroutines.FinishCurrentAction(false);

                                    var err2 = LokiPoe.InGameState.SkillBarHud.Use(_moltenShellSlot, false, false);

                                    //_moltenShellStopwatch.Restart();

                                    if (err2 != LokiPoe.InGameState.UseResult.None)
                                    {
                                        await Coroutines.FinishCurrentAction(false);

                                        return LogicResult.Unprovided;
                                    }
                                }
                            }
                        }

                        //movementskill = EnsurceCast(GCRoutineSettings.Instance.MovementSlot);
                        var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, point, false);

                        if (err1 != LokiPoe.InGameState.UseResult.None)
                        {
                            return LogicResult.Unprovided;
                        }

                        while (bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                               bestTarget.CurrentAction.Skill.InternalName.Contains("Slam"))
                        {
                            //bestTarget = CombatTargeting.Targets<Monster>().First(x => x.HasCurrentAction && x.CurrentAction.Skill != null && x.CurrentAction.Skill.InternalName.Contains("Slam"));
                            if (ExilePather.IsWalkable(point))
                                PlayerMoverManager.MoveTowards(point);
                        }

                        Vector2i pointt = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position,
                            cachedTargetDistance + 10);

                        LokiPoe.InGameState.SkillBarHud.UseAt(3, false, pointt, false);
                        
                        await Wait.For(() => (bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                                              !bestTarget.CurrentAction.Skill.InternalName.Contains("eleport"))
                            ,
                            "wait while he land...", 50, 500);
                        while (bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null && bestTarget.CurrentAction.Skill.InternalName.Contains("Slam"))
                        {
                            Log.Debug($"Still going, because he don't finished his slam... {point}");
                            PlayerMoverManager.MoveTowards(point);
                        }
                        return LogicResult.Provided;
                    }
                }

                if (BotManager.Current.Name.ContainsIgnorecase("shaper"))
                {
                    if (bestTarget != null && bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                        bestTarget.CurrentAction.Skill.InternalName.Contains("eam") &&
                        bestTarget.Name.Contains("Shaper") &&
                        (((bestTarget.CurrentAction.Destination.X - LokiPoe.Me.Position.X) ^
                          2 + (bestTarget.CurrentAction.Destination.Y - LokiPoe.Me.Position.Y) ^
                          2) <= 81) &&
                        _shaperBeamDuration.ElapsedMilliseconds >= 3900)
                    {
                        _shaperBeamDuration.Restart();

                        Log.Debug(
                            $"Where Shaper Beam was aimed {bestTarget.CurrentAction.Destination} Where am i {LokiPoe.Me.Position}");

                        Vector2i point = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position,
                            cachedTargetDistance + 12);
                        Vector2i pointt = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position,
                            cachedTargetDistance + 10);
                        if (ExilePather.IsWalkable(point) || ExilePather.IsWalkable(pointt))
                        {
                            double escapeAngle = GetAngleBetweenPoints(bestTarget.Position.ToVector2(),
                                LokiPoe.Me.Position.ToVector2());

                            Vector2i point1 = CalcSafePosition(escapeAngle, 39);
                            if (point1 != bestTarget.CurrentAction.Destination)
                            {
                                Log.Debug($"Calculated safeplace по формуле... {point1}");
                                if (_moltenShellSlot != -1 /*&& _moltenShellStopwatch.ElapsedMilliseconds >= 4000*/)
                                {
                                    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_moltenShellSlot);
                                    if (!LokiPoe.Me.HasMoltenShellBuff && skill.CanUse())
                                    {
                                        if (NumberOfMobsNear(LokiPoe.Me, GCRoutineSettings.Instance.CombatRange) > 0)
                                        {
                                            //await Coroutines.FinishCurrentAction(false);

                                            var err2 = LokiPoe.InGameState.SkillBarHud.Use(_moltenShellSlot, false,
                                                false);

                                            //_moltenShellStopwatch.Restart();

                                            if (err2 != LokiPoe.InGameState.UseResult.None)
                                            {
                                                await Coroutines.FinishCurrentAction(false);

                                                return LogicResult.Provided;
                                            }
                                        }
                                    }
                                }

                                //if (bestTarget.Distance <= 35)
                                //    while (bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                                //           bestTarget.CurrentAction.Skill.InternalName.Contains("eam"))
                                //    {
                                //        PlayerMoverManager.MoveTowards(point1);
                                //    }
                                //else
                                //{
                                if (CombatTargeting.Targets<Monster>().Single(x => x.Rarity == Rarity.Unique)
                                        .Distance >= 50)
                                {
                                    //Скорректировать после проверки на карте шейпера координат передвижения, в какую сторону на старте следует двигаться относительно x/y
                                    //Vector2i point3 = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position,
                                    //    cachedTargetDistance / 2);
                                    Vector2i point4 = CalcSafePositionFar(escapeAngle, 45);
                                    Log.Debug(
                                        $"А вот сейчас должны прыгать в сторону от луча потому что далеко... {point4}");
                                    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, point4, false);

                                    if (err1 != LokiPoe.InGameState.UseResult.None)
                                    {
                                        return LogicResult.Unprovided;
                                    }

                                    Log.Debug($"по идее прыгаем за спину от луча?... {point}");
                                    LokiPoe.InGameState.SkillBarHud.UseAt(3, false, pointt, false);
                                    LokiPoe.InGameState.SkillBarHud.UseAt(3, false, pointt, false);
                                    while (bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                                           bestTarget.CurrentAction.Skill.InternalName.Contains("eam"))
                                    {
                                        bestTarget = CombatTargeting.Targets<Monster>()
                                            .Single(x => x.Rarity == Rarity.Unique);
                                        PlayerMoverManager.MoveTowards(pointt);
                                    }

                                    return LogicResult.Provided;

                                    //await Coroutines.FinishCurrentAction(false);
                                }

                                Log.Debug($"прыгаем в безопасность от луча... {point1}");
                                var err3 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, point1, false);
                                if (err3 != LokiPoe.InGameState.UseResult.None)
                                {
                                    return LogicResult.Unprovided;
                                }

                                LokiPoe.InGameState.SkillBarHud.UseAt(3, false, pointt, false);
                                LokiPoe.InGameState.SkillBarHud.UseAt(3, false, pointt, false);
                                while (bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                                       bestTarget.CurrentAction.Skill.InternalName.Contains("eam"))
                                {
                                    bestTarget = CombatTargeting.Targets<Monster>()
                                        .Single(x => x.Rarity == Rarity.Unique);
                                    PlayerMoverManager.MoveTowards(pointt);
                                }

                                return LogicResult.Provided;
                            }
                        }
                    }

                    if (bestTarget != null && bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                        bestTarget.CurrentAction.Skill.InternalName.Contains("rojectile") &&
                        _shaperKillingBalls.ElapsedMilliseconds >= 1300 && bestTarget.Name.Contains("Shaper"))
                    {
                        _shaperKillingBalls.Restart();

                        Log.Debug($"Where Shaper BALLS was aimed {bestTarget.CurrentAction.Destination}");
                        double escapeAngle = GetAngleBetweenPoints(bestTarget.CurrentAction.Destination.ToVector2(),
                            LokiPoe.Me.Position.ToVector2());
                        Vector2i point = CalcSafePosition(escapeAngle, 25);
                        Vector2i points = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position,
                            cachedTargetDistance + 12);

                        if (((point.X - LokiPoe.Me.Position.X) ^ 2 + (point.Y - LokiPoe.Me.Position.Y) ^
                             2) <= 36)
                        {
                            if (_moltenShellSlot != -1 /*&& _moltenShellStopwatch.ElapsedMilliseconds >= 4000*/)
                            {
                                var skill = LokiPoe.InGameState.SkillBarHud.Slot(_moltenShellSlot);
                                if (!LokiPoe.Me.HasMoltenShellBuff && skill.CanUse())
                                {
                                    if (NumberOfMobsNear(LokiPoe.Me, GCRoutineSettings.Instance.CombatRange) > 0)
                                    {
                                        //await Coroutines.FinishCurrentAction(false);

                                        var err2 = LokiPoe.InGameState.SkillBarHud.Use(_moltenShellSlot, false, false);

                                        //_moltenShellStopwatch.Restart();

                                        if (err2 != LokiPoe.InGameState.UseResult.None)
                                        {
                                            await Coroutines.FinishCurrentAction(false);

                                            return LogicResult.Provided;
                                        }
                                    }
                                }
                            }

                            if (CombatTargeting.Targets<Monster>().Single(x => x.Rarity == Rarity.Unique).Distance >=
                                50)
                            {
                                //Vector2i point3 = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position,
                                //    cachedTargetDistance / 2);
                                //Log.Debug($"Where we going... {point}");
                                Vector2i point4 = CalcSafePositionFar(escapeAngle, 45);
                                Log.Debug(
                                    $"А вот сейчас должны прыгать в сторону от шаров потому что мы далеко... {point4}");
                                var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, point4, false);

                                if (err1 != LokiPoe.InGameState.UseResult.None)
                                {
                                    return LogicResult.Unprovided;
                                }

                                await Coroutines.FinishCurrentAction(false);
                            }

                            Log.Debug($"Прыгаем в безопасность от шаров... {point}");
                            var err3 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, point, false);
                            if (err3 != LokiPoe.InGameState.UseResult.None)
                            {
                                return LogicResult.Unprovided;
                            }

                            await Coroutines.FinishCurrentAction(false);
                        }
                        else
                        {
                            Log.Debug($"Прыгаем в безопасность от шаров ИНАЧЕ... {points}");
                            var err3 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, points, false);
                            if (err3 != LokiPoe.InGameState.UseResult.None)
                            {
                                return LogicResult.Unprovided;
                            }

                            await Coroutines.FinishCurrentAction(false);
                        }
                    }

                    if (bestTarget != null && bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                        bestTarget.CurrentAction.Skill.InternalName.Contains("ummon") &&
                        bestTarget.Name.Contains("Daresso"))
                    {
                        Log.Debug(
                            $"Where Daresso was looking {bestTarget.CurrentAction.Destination} Where am i {LokiPoe.Me.Position}");
                        double escapeAngle = GetAngleBetweenPoints(bestTarget.CurrentAction.Destination.ToVector2(),
                            LokiPoe.Me.Position.ToVector2());
                        Vector2i point = GetPointOnCircle(bestTarget.Position.X, bestTarget.Position.Y, escapeAngle,
                            47);
                        Log.Debug($"Where we going... {point}");
                        if (_moltenShellSlot != -1 /*&& _moltenShellStopwatch.ElapsedMilliseconds >= 4000*/)
                        {
                            var skill = LokiPoe.InGameState.SkillBarHud.Slot(_moltenShellSlot);
                            if (!LokiPoe.Me.HasMoltenShellBuff && skill.CanUse())
                            {
                                if (NumberOfMobsNear(LokiPoe.Me, GCRoutineSettings.Instance.CombatRange) > 0)
                                {
                                    //await Coroutines.FinishCurrentAction(false);

                                    var err2 = LokiPoe.InGameState.SkillBarHud.Use(_moltenShellSlot, false, false);

                                    //_moltenShellStopwatch.Restart();

                                    if (err2 != LokiPoe.InGameState.UseResult.None)
                                    {
                                        await Coroutines.FinishCurrentAction(true);

                                        return LogicResult.Provided;
                                    }
                                }
                            }
                        }

                        //movementskill = EnsurceCast(GCRoutineSettings.Instance.MovementSlot);
                        var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, point, false);

                        if (err1 != LokiPoe.InGameState.UseResult.None)
                        {
                            return LogicResult.Unprovided;
                        }

                        while (bestTarget.HasCurrentAction && bestTarget.CurrentAction.Skill != null &&
                               bestTarget.CurrentAction.Skill.InternalName.Contains("ummon"))
                        {
                            Log.Debug($"Still going, because he don't finished his summon... {point}");
                            PlayerMoverManager.MoveTowards(point);
                        }
                    }
                }

                #endregion
                Vector2i CalcSafePosition(double escapeAngle, int safeDistance)
                {
                    Vector2i result = new Vector2i();
                    for (int angleModificator = 0 /*26*/; angleModificator < 39 /*34*/; angleModificator++)
                    {
                        //We prioritize a route as close to our escape angle as possible
                        //Изменение угла на (до) +-180 градусов (было по стандарту) - стало от +-100 до 150
                        double angle = escapeAngle + angleModificator * 0.08726646259971647 *
                            (angleModificator % 2 == 0 ? 1 : -1);
                        //Log.Debug(angle);
                        Vector2i pos = GetPointOnCircle(bestTarget.Position.X, bestTarget.Position.Y, angle,
                            safeDistance);
                        //+1.5708
                        bool skipPos = false;
                        try
                        {
                            skipPos = !ExilePather.IsWalkable(pos) ||
                                      !ExilePather.CanObjectSee(LokiPoe.Me, pos, true);

                            // ||ClosedDoorBetween(LokiPoe.Me, pos, 10, 10, true)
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
                if (bestTarget != null && bestTarget.HasCurrentAction)
                {
                    double escapeAngle1 = GetAngleBetweenPoints(bestTarget.CurrentAction.Destination.ToVector2(),
                        LokiPoe.Me.Position.ToVector2());
                    Vector2i
                        point2 = CalcSafePosition(escapeAngle1,
                            LokiPoe.Random.Next(10,
                                15)); /*GetPointOnCircle(bestTarget.Position.X, bestTarget.Position.Y, escapeAngle1, 10);*/
                    if (ExilePather
                        .IsWalkable(
                            point2)) // && (((bestTarget.CurrentAction.Destination.X - LokiPoe.Me.Position.X) ^ 2 + (bestTarget.CurrentAction.Destination.Y - LokiPoe.Me.Position.Y) ^
                        //   2) > 25)) //&& bestTarget.CurrentAction.Skill != null &&
                        //!bestTarget.CurrentAction.Skill.InternalName.Contains("eam") && !bestTarget.CurrentAction.Skill.InternalName.Contains("rojectile"))
                    {
                        Log.Debug($"Where we going... {point2}");
                        PlayerMoverManager.Current.MoveTowards(point2);
                    }
                    else
                    {
                        for (int i = 14; i > 5; i--)
                        {
                            var pos = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position,
                                cachedTargetDistance + i);
                            if (ExilePather.IsWalkable(pos))
                            {
                                Log.Debug(
                                    $"Движемся Иначе... {LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position, cachedTargetDistance + i)}");
                                PlayerMoverManager.Current.MoveTowards(LokiPoe.MyPosition.GetPointAtDistanceAfterThis(
                                    bestTarget.Position,
                                    cachedTargetDistance + i));
                                break;
                            }

                            Log.Warn("За мобом нет места.");
                        }
                    }
                }
                else if (bestTarget != null)
                {
                    for (int i = 14; i > 5; i--)
                    {
                        var pos = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position,
                            cachedTargetDistance + i);
                        if (ExilePather.IsWalkable(pos))
                        {
                            Log.Debug(
                                $"Движемся Иначе... {LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position, cachedTargetDistance + i)}");
                            PlayerMoverManager.Current.MoveTowards(LokiPoe.MyPosition.GetPointAtDistanceAfterThis(
                                bestTarget.Position,
                                cachedTargetDistance + i));
                            break;
                        }

                        Log.Warn("За мобом нет места.");
                    }
                }

                if (bestTarget == null || bestTarget.IsDead || bestTarget.IsHidden)
                {
                    attemptss = 0;
                }

                if (bestTarget != null && bestTarget.Distance < 20 && bestTarget.Rarity != Rarity.Unique)
                {
                    var attempts = ++attemptss;
                    if (attempts > MaxKillAttempts)
                    {
                        GlobalLog.Error(
                            "[GCRoutine] All attempts to kill current monster have been spent. Now ignoring it.");
                        Blacklist.Add(bestTarget.Id, TimeSpan.FromMinutes(4), "BUG");
                        attemptss = 0;
                    }

                    if (attempts == 5)
                    {
                        var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, true, bestTarget.Position, true);

                        if (err1 != LokiPoe.InGameState.UseResult.None)
                        {
                            GlobalLog.Error("OH NOOOOOOOOOOOOOOOOOOOOO");
                        }
                    }

                    GlobalLog.Debug(
                        $"[GCRoutine] Alive monster is nearby, this is our {attempts}/{MaxKillAttempts} attempt to kill it.");
                }

                return LogicResult.Provided;
            }

            return LogicResult.Unprovided;
        }

        private const int MaxKillAttempts = 10;
        private int attemptss = 0;

        public void SwitchMover(string to)
        {
            BackgroundWorker bg = new BackgroundWorker();
            bg.DoWork += (sender, args) =>
            {
                var sw = Stopwatch.StartNew();
                while (BotManager.IsRunning)
                {
                    if (sw.ElapsedMilliseconds > 3100)
                        break;
                }

                if (!BotManager.IsRunning)
                {
                    GlobalLog.Debug($"[SwitchMoverMethod] waiting 500ms before bot switching");
                    foreach (var Mover in PlayerMoverManager.PlayerMovers)
                    {
                        GlobalLog.Debug($"{Mover} it's Name: {Mover.Name}");
                    }

                    var mover = PlayerMoverManager.PlayerMovers.FirstOrDefault(p => p.Name == to);
                    Thread.Sleep(3000);

                    if (mover != null)
                    {
                        var currentName = PlayerMoverManager.Current.Name;
                        PlayerMoverManager.Current = mover;
                        GlobalLog.Debug($"[SwitchMoverMethod] from: {currentName} to {mover.Name}");
                        BotManager.Start();
                        Utility.BroadcastMessage(this, "botswitch_event", $"from: {currentName} to {mover.Name}");
                    }
                    else
                    {
                        GlobalLog.Error("cant switch bot, just stopping");
                    }
                }
            };
            bg.RunWorkerAsync();
            BotManager.Stop();
        }

        public MessageResult Message(Message message)
        {
            // This is the Message system to generically let all bot components to read this Routine Settings, this is just an Example.
            Func<Tuple<object, string>[], object> f;
            if (_exposedSettings.TryGetValue(message.Id, out f))
            {
                message.AddOutput(this, f(message.Inputs.ToArray()));
                return MessageResult.Processed;
            }

            // Retrive the CombatTargeting 
            if (message.Id == "GetCombatTargeting")
            {
                message.AddOutput(this, CombatTargeting);
                return MessageResult.Processed;
            }

            // Reset the CombatTargeting 
            if (message.Id == "ResetCombatTargeting")
            {
                _combatTargeting.ResetInclusionCalcuation();
                _combatTargeting.ResetWeightCalculation();
                _combatTargeting.InclusionCalcuation += CombatTargetingOnInclusionCalcuation;
                _combatTargeting.WeightCalculation += CombatTargetingOnWeightCalculation;
                return MessageResult.Processed;
            }

            // If some components of the bot implement this message, here we react to it.
            if (message.Id == "player_leveled_event")
            {
                Log.InfoFormat("[Logic] We are now level {0}!", message.GetInput<int>());
                return MessageResult.Processed;
            }

            if (message.Id == "SetLeash")
            {
                var range = message.GetInput<int>();
                _currentLeashRange = range;
                return MessageResult.Processed;
            }

            if (message.Id == "SetCombatRange")
            {
                var range = message.GetInput<int>();
                GCRoutineSettings.Instance.CombatRange = range;
                Log.Info($"[GCRoutine] Combat range is set to {range}");
                return MessageResult.Processed;
            }

            if (message.Id == "GetCombatRange")
            {
                message.AddOutput(this, GCRoutineSettings.Instance.CombatRange);
                return MessageResult.Processed;
            }

            if (message.Id == "SetFlaskHook")
            {
                var func = message.GetInput<Func<Rarity, int, bool>>();
                _flaskHook = func;
                Log.Info("[Alcor75CombatRoutine] Flask hook has been set.");
                return MessageResult.Processed;
            }

            return MessageResult.Unprocessed;
        }

        private bool IsCastableHelper(DreamPoeBot.Loki.RemoteMemoryObjects.Skill skill)
        {
            return skill != null && skill.IsCastable && !skill.IsTrap && !skill.IsMine;
        }

        public static double GetAngleBetweenPoints(Vector2 pt1, Vector2 pt2)
        {
            return Math.Atan2(pt2.Y - pt1.Y, pt2.X - pt1.X);
        }

        public static Vector2 getAveragePoint(List<Vector2> pts)
        {
            return new Vector2()
            {
                X = pts.Average(p => p.X),
                Y = pts.Average(p => p.Y)
            };
        }

        public static Vector2i GetPointOnCircle(int centerX, int centerY, double angle, int radius)
        {
            int xOncircle = centerX + (int)(radius * Math.Cos(angle));
            int yOncircle = centerY + (int)(radius * Math.Sin(angle));
            return new Vector2i(xOncircle, yOncircle);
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

        public static Vector2i CalcSafePositionFar(double escapeAngle, int safeDistance)
        {
            Vector2i result = new Vector2i();
            for (int angleModificator = 16; angleModificator < 20; angleModificator++)
            {
                //We prioritize a route as close to our escape angle as possible
                double angle = escapeAngle + (Math.Ceiling((double)angleModificator / 2) * 0.174533 *
                                              (angleModificator % 2 == 0 ? 1 : -1));
                Vector2i pos = GetPointOnCircle(LokiPoe.Me.Position.X, LokiPoe.Me.Position.Y, angle, safeDistance);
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

        public static Vector2i CalcSafePositionDanger(double escapeAngle, int safeDistance)
        {
            Vector2i result = new Vector2i();
            for (int angleModificator = 0; angleModificator < 36; angleModificator++)
            {
                //We prioritize a route as close to our escape angle as possible
                double angle = escapeAngle + (Math.Ceiling((double)angleModificator / 2) * 0.174533 *
                                              (angleModificator % 2 == 0 ? 1 : -1));
                Vector2i pos = GetPointOnCircle(LokiPoe.Me.Position.X, LokiPoe.Me.Position.Y, angle, safeDistance);
                bool skipPos = false;
                try
                {
                    skipPos = !ExilePather.IsWalkable(pos) ||
                              !ExilePather.CanObjectSee(LokiPoe.Me, pos, true) ||
                              ClosedDoorBetween(LokiPoe.Me, pos, 10, 10, true);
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

        public static Vector2i CalcSafePositionFromPool(int x, int y, double escapeAngle = 0, int safeDistance = 14)
        {
            Vector2i result = new Vector2i();
            for (int angleModificator = 0; angleModificator < 36; angleModificator++)
            {
                //We prioritize a route as close to our escape angle as possible
                double angle = escapeAngle + (Math.Ceiling((double)angleModificator / 2) * 0.174533 *
                                              (angleModificator % 2 == 0 ? 1 : -1));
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

        public void Start()
        {
            if (GCRoutineSettings.Instance.SingleTargetMeleeSlot == -1 &&
                GCRoutineSettings.Instance.SingleTargetRangedSlot == -1 &&
                GCRoutineSettings.Instance.AoeMeleeSlot == -1 &&
                GCRoutineSettings.Instance.AoeRangedSlot == -1 &&
                GCRoutineSettings.Instance.FallbackSlot == -1
               )
            {
                Log.ErrorFormat(
                    "[Start] Please configure the GCRoutine settings (Settings -> GCRoutine) before starting!");
                BotManager.Stop();
            }

            _needsUpdate = true;
        }

        public void Stop()
        {
        }

        public void Tick()
        {
            if (!LokiPoe.IsInGame)
                return;

            if (_needsUpdate)
            {
                _bloodRageSlot = -1;
                _berserkSlot = -1;
                _moltenShellSlot = -1;
                var br = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.Name == "Blood Rage");
                if (IsCastableHelper(br))
                {
                    _bloodRageSlot = br.Slot;
                }

                var bs = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.Name == "Berserk");
                if (IsCastableHelper(br))
                {
                    _berserkSlot = bs.Slot;
                }

                var mc = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.Name == "Molten Shell");
                if (IsCastableHelper(mc))
                {
                    _moltenShellSlot = mc.Slot;
                }
            }
        }

        // List of Routine specific Members and Methods:
        private static readonly ILog Log = Logger.GetLoggerInstanceForType();
        private int _currentLeashRange = -1;

        // The targeting class is an helper class that can Mantain and Update a list of Monster ordered and filtered by 2 events functions:
        // CombatTargetingOnInclusionCalcuation Fired by the CombatTargeting.Update() function, during the Routine execution, usually we decide if to add the object to the possible targets list.
        // CombatTargetingOnWeightCalculation Fired by the CombatTargeting.Update() function, during the Routine execution, here we assign a weight to this target based on the function logic.
        // Upon calling `CombatTargeting.Update()` the 2 events fire and create a Weight Ordered list of targets.
        // The List is retrived with the `CombatTargeting.Targets<Monster>()` function.
        public Targeting CombatTargeting => _combatTargeting;
        private readonly Targeting _combatTargeting = new Targeting();
        private bool _needsToDisableAlwaysHighlight;
        private Dictionary<string, Func<Tuple<object, string>[], object>> _exposedSettings;
        private readonly Dictionary<int, List<ushort>> _corpseSkillBlacklist = new Dictionary<int, List<ushort>>();
        private readonly List<int> _ignoreAnimatedItems = new List<int>();
        public List<NetworkObject> DangersPools = new List<NetworkObject>();

        private readonly string[] _aurasToIgnore = new[]
        {
            "shrine_godmode", // Ignore any mob near Divine Shrine
            "bloodlines_invulnerable", // Ignore Phylacteral Link
            "god_mode", // Ignore Animated Guardian
            "bloodlines_necrovigil",
        };

        // Flask hook, this is can be used by your Flask Plugin to know if the routine is about to attack something and eventuallu use a flask before to perform the attack.
        private Func<Rarity, int, bool> _flaskHook;

        // Lab variables
        private bool _figthIdols;

        public WorldItem BestAnimateGuardianTarget(Monster monster, int maxLevel)
        {
            var worldItems = LokiPoe.ObjectManager.GetObjectsByType<WorldItem>()
                .Where(wi => !_ignoreAnimatedItems.Contains(wi.Id) && wi.Distance < 30)
                .OrderBy(wi => wi.Distance);
            foreach (var wi in worldItems)
            {
                var item = wi.Item;
                if (item.RequiredLevel <= maxLevel &&
                    item.IsIdentified &&
                    !item.IsChromatic &&
                    item.SocketCount < 5 &&
                    item.MaxLinkCount < 5 &&
                    item.Rarity <= Rarity.Magic
                   )
                {
                    if (monster == null || monster.LeftHandWeaponVisual == "")
                    {
                        if (item.AnyMetadataFlags(MetadataFlags.Claws, MetadataFlags.OneHandAxes,
                                MetadataFlags.OneHandMaces,
                                MetadataFlags.OneHandSwords, MetadataFlags.OneHandThrustingSwords,
                                MetadataFlags.TwoHandAxes,
                                MetadataFlags.TwoHandMaces, MetadataFlags.TwoHandSwords))
                        {
                            _ignoreAnimatedItems.Add(wi.Id);
                            return wi;
                        }
                    }

                    if (monster == null || monster.ChestVisual == "")
                    {
                        if (item.HasMetadataFlags(MetadataFlags.BodyArmours))
                        {
                            _ignoreAnimatedItems.Add(wi.Id);
                            return wi;
                        }
                    }

                    if (monster == null || monster.HelmVisual == "")
                    {
                        if (item.HasMetadataFlags(MetadataFlags.Helmets))
                        {
                            _ignoreAnimatedItems.Add(wi.Id);
                            return wi;
                        }
                    }

                    if (monster == null || monster.BootsVisual == "")
                    {
                        if (item.HasMetadataFlags(MetadataFlags.Boots))
                        {
                            _ignoreAnimatedItems.Add(wi.Id);
                            return wi;
                        }
                    }

                    if (monster == null || monster.GlovesVisual == "")
                    {
                        if (item.HasMetadataFlags(MetadataFlags.Gloves))
                        {
                            _ignoreAnimatedItems.Add(wi.Id);
                            return wi;
                        }
                    }
                }
            }

            return null;
        }

        private WorldItem BestAnimateWeaponTarget(int maxLevel)
        {
            var worldItems = LokiPoe.ObjectManager.GetObjectsByType<WorldItem>()
                .Where(wi => !_ignoreAnimatedItems.Contains(wi.Id) && wi.Distance < 30)
                .OrderBy(wi => wi.Distance);
            foreach (var wi in worldItems)
            {
                var item = wi.Item;
                if (item.IsIdentified &&
                    item.RequiredLevel <= maxLevel &&
                    !item.IsChromatic &&
                    item.SocketCount < 5 &&
                    item.MaxLinkCount < 5 &&
                    item.Rarity <= Rarity.Magic &&
                    item.AnyMetadataFlags(MetadataFlags.Claws, MetadataFlags.OneHandAxes, MetadataFlags.OneHandMaces,
                        MetadataFlags.OneHandSwords, MetadataFlags.OneHandThrustingSwords, MetadataFlags.TwoHandAxes,
                        MetadataFlags.TwoHandMaces, MetadataFlags.TwoHandSwords, MetadataFlags.Daggers,
                        MetadataFlags.Staves))
                {
                    _ignoreAnimatedItems.Add(wi.Id);
                    return wi;
                }
            }

            return null;
        }

        private void BlacklistCorpseForSkill(int corpseId, ushort skillId)
        {
            if (!_corpseSkillBlacklist.ContainsKey(corpseId))
                _corpseSkillBlacklist.Add(corpseId, new List<ushort>());
            if (_corpseSkillBlacklist[corpseId].Any(x => x == skillId)) return;
            _corpseSkillBlacklist[corpseId].Add(skillId);
        }

        private Monster BestDeadTarget(ushort skillId)
        {
            var myPos = LokiPoe.MyPosition;
            var corpses = LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(x => x != null);
            List<Monster> monsters = new List<Monster>();
            foreach (var corpse in corpses)
            {
                try
                {
                    if (_corpseSkillBlacklist.ContainsKey(corpse.Id))
                    {
                        if (_corpseSkillBlacklist[corpse.Id].Any(x => x == skillId)) continue;
                    }

                    if (corpse.Components.PositionedComponent == null) continue;
                    if (!corpse.IsActiveDead) continue;
                    if (corpse.Rarity == Rarity.Unique) continue;
                    if (!corpse.CorpseUsable) continue;
                    if (corpse.Distance >= 35) continue;
                    if (!ExilePather.CanObjectSee(LokiPoe.Me, corpse)) continue;
                    if (ExilePather.PathDistance(myPos, corpse.Position) >= 35) continue;
                    monsters.Add(corpse);
                }
                catch (Exception)
                {
                }
            }

            return monsters.OrderBy(m => m.Distance)
                .FirstOrDefault();
        }

        private Monster BestSpecificDeadTarget(ushort skillId)
        {
            var myPos = LokiPoe.MyPosition;
            var corpses = LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(x => x != null);
            List<Monster> monsters = new List<Monster>();
            foreach (var corpse in corpses)
            {
                try
                {
                    if (_corpseSkillBlacklist.ContainsKey(corpse.Id))
                    {
                        if (_corpseSkillBlacklist[corpse.Id].Any(x => x == skillId)) continue;
                    }

                    if (corpse.Components.PositionedComponent == null) continue;
                    if (!corpse.IsActiveDead) continue;
                    if (corpse.Rarity == Rarity.Unique) continue;
                    if (!corpse.CorpseUsable) continue;
                    if (corpse.Distance >= 35) continue;
                    if (!ExilePather.CanObjectSee(LokiPoe.Me, corpse)) continue;
                    if (ExilePather.PathDistance(myPos, corpse.Position) >= 35) continue;
                    monsters.Add(corpse);
                }
                catch (Exception)
                {
                }
            }

            return monsters.OrderBy(m => m.Distance)
                .FirstOrDefault();
        }

        private async Task<LogicResult> CombatLogicEnd()
        {
            var res = LogicResult.Unprovided;

            if (await EnableAlwaysHiglight())
            {
                res = LogicResult.Provided;
            }

            return res;
        }

        private readonly Dictionary<int, int> _shrineTries = new Dictionary<int, int>();

        private async Task<bool> HandleShrines()
        {
            // If the user wants to avoid shrine logic due to stuck issues, simply return without doing anything.
            if (GCRoutineSettings.Instance.SkipShrines)
                return false;

            // TODO: Shrines need speical CR logic, because it's now the CRs responsibility for handling all combaat situations,
            // and shrines are now considered a combat situation due their nature.

            // Check for any active shrines.
            var shrines =
                LokiPoe.ObjectManager.Objects.OfType<Shrine>()
                    .Where(s => !Blacklist.Contains(s.Id) && !s.IsDeactivated && s.Distance < 50)
                    .OrderBy(s => s.Distance)
                    .ToList();

            if (!shrines.Any())
                return false;

            Log.InfoFormat("[HandleShrines]");

            // For now, just take the first shrine found.

            var shrine = shrines[0];
            int tries;

            if (!_shrineTries.TryGetValue(shrine.Id, out tries))
            {
                tries = 0;
                _shrineTries.Add(shrine.Id, tries);
            }

            if (tries > 10)
            {
                Blacklist.Add(shrine.Id, TimeSpan.FromHours(1), "Could not interact with the shrine.");

                return true;
            }

            // Handle Skeletal Shrine in a special way, or handle priority between multiple shrines at the same time.
            var skellyOverride = shrine.ShrineId == "Skeletons";

            // Try and only move to touch it when we have a somewhat navigable path.
            if ((NumberOfMobsBetween(LokiPoe.Me, shrine, 5, true) < 5 && NumberOfMobsNear(LokiPoe.Me, 20) < 3) ||
                skellyOverride)
            {
                var myPos = LokiPoe.MyPosition;

                var pos = ExilePather.FastWalkablePositionFor(shrine);

                // We need to filter out based on pathfinding, since otherwise, a large gap will lockup the bot.
                var pathDistance = ExilePather.PathDistance(myPos, pos);

                Log.DebugFormat("[HandleShrines] Now moving towards the Shrine {0} [pathPos: {1} pathDis: {2}].",
                    shrine.Id, pos,
                    pathDistance);

                if (pathDistance > 50)
                {
                    Log.DebugFormat(
                        "[HandleShrines] Not attempting to move towards Shrine [{0}] because the path distance is: {1}.",
                        shrine.Id, pathDistance);
                    return false;
                }

                // We're in distance when we're sure we're close to the position, but also that the path we need to take to the position
                // isn't too much further. This prevents problems with things on higher ground when we are on lower, and vice-versa.
                var inDistance = myPos.Distance(pos) < 10 && pathDistance < 15;
                if (inDistance)
                {
                    Log.DebugFormat("[HandleShrines] Now attempting to interact with the Shrine {0}.", shrine.Id);

                    await Coroutines.FinishCurrentAction(true);

                    await Coroutines.InteractWith(shrine);

                    _shrineTries[shrine.Id]++;
                }
                else
                {
                    //LokiPoe.ProcessHookManager.ClearAllKeyStates();
                    if (!PlayerMoverManager.Current.MoveTowards(pos))
                    {
                        Log.ErrorFormat("[HandleShrines] MoveTowards failed for {0}.", pos);

                        Blacklist.Add(shrine.Id, TimeSpan.FromHours(1), "Could not move towards the shrine.");

                        await Coroutines.FinishCurrentAction(false);
                    }
                }

                return true;
            }

            return false;
        }

        // This logic is now CR specific, because Strongbox gui labels interfere with targeting,
        // but not general movement using Move only.
        private async Task DisableAlwaysHiglight()
        {
            if (_needsToDisableAlwaysHighlight && LokiPoe.ConfigManager.IsAlwaysHighlightEnabled)
            {
                Log.InfoFormat("[DisableAlwaysHiglight] Now disabling Always Highlight to avoid skill use issues.");
                LokiPoe.Input.SimulateKeyEvent(LokiPoe.Input.Binding.highlight_toggle, true, false, false);
                await Coroutine.Sleep(LokiPoe.Random.Next(10, 12));
            }
        }

        // This logic is now CR specific, because Strongbox gui labels interfere with targeting,
        // but not general movement using Move only.
        private async Task<bool> EnableAlwaysHiglight()
        {
            if (!LokiPoe.ConfigManager.IsAlwaysHighlightEnabled)
            {
                Log.InfoFormat("[EnableAlwaysHiglight] Now enabling Always Highlight.");
                LokiPoe.Input.SimulateKeyEvent(LokiPoe.Input.Binding.highlight_toggle, true, false, false);
                await Coroutine.Sleep(LokiPoe.Random.Next(10, 12));
                return true;
            }

            return false;
        }

        private int EnsurceCast(int slot)
        {
            if (slot == -1)
                return slot;

            var slotSkill = LokiPoe.InGameState.SkillBarHud.Slot(slot);
            if (slotSkill == null)
            {
                return -1;
            }

            if (slotSkill.Name == "Flicker Strike" && (slotSkill.CanUse() || LokiPoe.Me.FrenzyCharges > 0))
            {
                return slot;
            }

            if (!slotSkill.CanUse())
            {
                return -1;
            }

            return slot;
        }

        private bool CombatTargetingOnInclusionCalcuation(NetworkObject entity)
        {
            try
            {
                var m = entity as Monster;
                if (m == null)
                    return false;

                if (Blacklist.Contains(m))
                    return false;

                // Do not consider inactive/dead mobs.
                if (!m.IsActive)
                    return false;

                // Ignore any mob that cannot die.
                if (m.CannotDie)
                    return false;

                // Always include Tukohama Shield Totem
                if (m.Metadata == "Metadata/Monsters/Tukohama/TukohamaShieldTotem")
                {
                    return true;
                }

                if (m.Metadata.Contains("Monsters/Totems/LabyrinthPopUpTotem"))
                    return false;

                // Ignore mobs that are too far to care about.
                if (m.Distance >
                    (_currentLeashRange != -1 ? _currentLeashRange : GCRoutineSettings.Instance.CombatRange))
                    return false;

                // Ignore mobs with special aura/buffs
                if (m.HasAura(_aurasToIgnore))
                    return false;

                if (m.Name == "Ryslatha's Brood Egg")
                    return false;

                if (m.Name == "Fire Fury")
                    return false;

                if (m.Name == "The Burning Man")
                    return false;

                //if (m.Name == "Wandering Eye")
                //    return false;

                //if (m.Name == "Eye Hatchery")
                //    return false;

                // Ignore these mobs when trying to transition in the dom fight.
                if (m.Name == "Miscreation")
                {
                    var dom = LokiPoe.ObjectManager.GetObjectByName<Monster>("Dominus, High Templar");
                    if (dom != null && !dom.IsDead &&
                        (dom.Components.TransitionableComponent.Flag1 == 6 ||
                         dom.Components.TransitionableComponent.Flag1 == 5))
                    {
                        Blacklist.Add(m.Id, TimeSpan.FromHours(1), "Miscreation");
                        return false;
                    }
                }

                // Ignore Piety's portals.
                if (m.Name == "Chilling Portal" || m.Name == "Burning Portal")
                {
                    Blacklist.Add(m.Id, TimeSpan.FromHours(1), "Piety portal");
                    return false;
                }

                if (m.Metadata.Contains("DoedreStonePillar"))
                {
                    Blacklist.Add(m.Id, TimeSpan.FromHours(1), "Doedre Pillar");
                    return false;
                }

                if (m.HasBestiaryCapturedAura || m.HasBestiaryDisappearingAura)
                    return false;
            }
            catch (Exception ex)
            {
                Log.Error("[CombatOnInclusionCalcuation]", ex);
                return false;
            }

            return true;
        }

        private void CombatTargetingOnWeightCalculation(NetworkObject entity, ref float weight)
        {
            var m = entity as Monster;
            if (m == null)
                return;

            // If the monster is the source of Allies Cannot Die, we really want to kill it fast.
            if (m.HasAura("monster_aura_cannot_die"))
                weight += 50;

            /*if (m.IsTargetingMe)
			{
				weight += 20;
			}*/

            weight -= m.Distance / 2;

            if (m.Rarity == Rarity.Magic)
            {
                weight += 15;
            }
            else if (m.Rarity == Rarity.Rare)
            {
                weight += 25;
            }
            else if (m.Rarity == Rarity.Unique)
            {
                weight += 70;
            }

            // Minions that get in the way.
            switch (m.Name)
            {
                case "Summoned Skeleton":
                    weight -= 15;
                    break;

                case "Raised Zombie":
                    weight -= 15;
                    break;
            }

            if (m.Rarity == Rarity.Normal && m.Type.Contains("/Totems/"))
            {
                weight -= 15;
            }

            // Necros
            if (m.ExplicitAffixes.Any(a => a.InternalName.Contains("RaisesUndead")) ||
                m.ImplicitAffixes.Any(a => a.InternalName.Contains("RaisesUndead")))
            {
                weight += 45;
            }

            // Ignore these mostly, as they just respawn.
            if (m.Type.Contains("TaniwhaTail"))
            {
                weight -= 30;
            }

            // Ignore mobs that expire and die
            if (m.Components.DiesAfterTimeComponent != null)
            {
                weight -= 15;
            }

            // Make sure hearts are targeted with highest priority.
            if (m.Type.Contains("/BeastHeart"))
            {
                weight += 75;
            }

            if (m.Metadata == "Metadata/Monsters/Tukohama/TukohamaShieldTotem")
            {
                weight += 75;
            }

            if (m.IsStrongboxMinion || m.IsHarbingerMinion)
            {
                weight += 30;
            }

            if (m.IsBreachMonster)
            {
                weight += 100;
            }

            if (m.IsCorruptedMissionBeast)
            {
                weight += 100;
            }

            if (m.IsMissionMob)
            {
                weight += 100;
            }

            if (m.Name == "Izaro")
            {
                weight += 500;
            }

            if (m.IsActive && (m.Name == "Crackling Essence" || m.Name == "Freezing Essence" ||
                               m.Name == "Burning Essence"))
            {
                weight += 1000;
            }

            if (m.IsActive && (m.Name == "Font of Elements" || m.Name == "Font of Fragility" ||
                               m.Name == "Font of Lethargy"))
            {
                weight += 1000;
            }

            if (m.IsActive && (m.Name == "Steel-Imbued Gargoyle" || m.Name == "Granite-Imbued Gargoyle" ||
                               m.Name == "Quicksilver-Imbued Gargoyle"))
            {
                weight += 1000;
            }

            if (m.IsActive && (m.Name == "Lieutenant of Rage" || m.Name == "Lieutenant of the Bow" ||
                               m.Name == "Lieutenant of the Mace"))
            {
                weight += 1000;
            }

            if (m.IsActive && (m.Name == "Threshold of Wrath" || m.Name == "Threshold of Hatred" ||
                               m.Name == "Threshold of Anger"))
            {
                weight += 1000;
            }

            if (m.IsActive && (m.Name == "Frost Idol" || m.Name == "Storm Idol" || m.Name == "Flame Idol"))
            {
                if (!_figthIdols || m.HealthPercent < 10)
                {
                    _figthIdols = false;
                    weight += -1000;
                }

                if (_figthIdols || m.HealthPercent > 60)
                {
                    _figthIdols = true;
                    weight += 1000;
                }
            }

            if (LokiPoe.InstanceInfo.Ritual.IsRitualActive)
            {
                var ritualLight =
                    LokiPoe.ObjectManager.Objects.Find(o => o.Metadata.Contains("RitualRuneInteractable"));
                if (ritualLight != null)
                {
                    if (m.Position.Distance(ritualLight.Position) > 95)
                        weight -= 10000;
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <param name="distanceFromPoint"></param>
        /// <param name="dontLeaveFrame">Should the current frame not be left?</param>
        /// <returns></returns>
        public static int NumberOfMobsBetween(NetworkObject start, NetworkObject end, int distanceFromPoint = 5,
            bool dontLeaveFrame = false)
        {
            // More lightweight check to just get an idea of what is around us, rather than the heavy IsActive.
            var mobPositions =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile).Select(m => m.Position)
                    .ToList();
            if (!mobPositions.Any())
                return 0;

            var path = ExilePather.GetPointsOnSegment(start.Position, end.Position, dontLeaveFrame);

            var count = 0;
            for (var i = 0; i < path.Count; i += 10)
            {
                foreach (var mobPosition in mobPositions)
                {
                    if (mobPosition.Distance(path[i]) <= distanceFromPoint)
                    {
                        ++count;
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// Checks for a closed door between start and end.
        /// </summary>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <param name="distanceFromPoint">How far to check around each point for a door object.</param>
        /// <param name="stride">The distance between points to check in the path.</param>
        /// <param name="dontLeaveFrame">Should the current frame not be left?</param>
        /// <returns>true if there's a closed door and false otherwise.</returns>
        public static bool ClosedDoorBetween(NetworkObject start, NetworkObject end, int distanceFromPoint = 10,
            int stride = 10, bool dontLeaveFrame = false)
        {
            return ClosedDoorBetween(start.Position, end.Position, distanceFromPoint, stride, dontLeaveFrame);
        }

        public static bool ClosedDoorBetween(Entity start, NetworkObject end, int distanceFromPoint = 10,
            int stride = 10, bool dontLeaveFrame = false)
        {
            return ClosedDoorBetween(start.Position, end.Position, distanceFromPoint, stride, dontLeaveFrame);
        }

        /// <summary>
        /// Checks for a closed door between start and end.
        /// </summary>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <param name="distanceFromPoint">How far to check around each point for a door object.</param>
        /// <param name="stride">The distance between points to check in the path.</param>
        /// <param name="dontLeaveFrame">Should the current frame not be left?</param>
        /// <returns>true if there's a closed door and false otherwise.</returns>
        public static bool ClosedDoorBetween(NetworkObject start, Vector2i end, int distanceFromPoint = 10,
            int stride = 10, bool dontLeaveFrame = false)
        {
            return ClosedDoorBetween(start.Position, end, distanceFromPoint, stride, dontLeaveFrame);
        }

        public static bool ClosedDoorBetween(Entity start, Vector2i end, int distanceFromPoint = 10, int stride = 10,
            bool dontLeaveFrame = false)
        {
            return ClosedDoorBetween(start.Position, end, distanceFromPoint, stride, dontLeaveFrame);
        }

        /// <summary>
        /// Checks for a closed door between start and end.
        /// </summary>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <param name="distanceFromPoint">How far to check around each point for a door object.</param>
        /// <param name="stride">The distance between points to check in the path.</param>
        /// <param name="dontLeaveFrame">Should the current frame not be left?</param>
        /// <returns>true if there's a closed door and false otherwise.</returns>
        public static bool ClosedDoorBetween(Vector2i start, NetworkObject end, int distanceFromPoint = 10,
            int stride = 10, bool dontLeaveFrame = false)
        {
            return ClosedDoorBetween(start, end.Position, distanceFromPoint, stride, dontLeaveFrame);
        }

        /// <summary>
        /// Checks for a closed door between start and end.
        /// </summary>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <param name="distanceFromPoint">How far to check around each point for a door object.</param>
        /// <param name="stride">The distance between points to check in the path.</param>
        /// <param name="dontLeaveFrame">Should the current frame not be left?</param>
        /// <returns>true if there's a closed door and false otherwise.</returns>
        public static bool ClosedDoorBetween(Vector2i start, Vector2i end, int distanceFromPoint = 10, int stride = 10,
            bool dontLeaveFrame = false)
        {
            // We need to store positions and not objects to avoid frame leaving issues.
            var doorPositions = LokiPoe.ObjectManager.AnyDoors.Where(d => !d.IsOpened).Select(d => d.Position).ToList();
            if (!doorPositions.Any())
                return false;

            var path = ExilePather.GetPointsOnSegment(start, end, dontLeaveFrame);

            for (var i = 0; i < path.Count; i += stride)
            {
                foreach (var doorPosition in doorPositions)
                {
                    if (doorPosition.Distance(path[i]) <= distanceFromPoint)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the number of mobs near a target.
        /// </summary>
        /// <param name="target"></param>
        /// <param name="distance"></param>
        /// <param name="dead"></param>
        /// <returns></returns>
        public static int NumberOfMobsNear(NetworkObject target, float distance, bool dead = false)
        {
            var mpos = target.Position;

            var mobPositions =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>()
                    .Where(d => d.IsAliveHostile && d.Id != target.Id && !d.IsHidden).Select(m => m.Position).ToList();
            if (!mobPositions.Any())
                return 0;

            var curCount = 0;

            foreach (var mobPosition in mobPositions)
            {
                if (ExilePather.PathDistance(mobPosition, LokiPoe.MyPosition) < distance)
                {
                    curCount++;
                }
            }

            return curCount;
        }

        private static int NumberOfMobsNear(Entity target, float distance, bool dead = false)
        {
            var mpos = target.Position;

            var mobPositions =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile && d.Id != target.Id)
                    .Select(m => m.Position).ToList();
            if (!mobPositions.Any())
                return 0;

            var curCount = 0;

            foreach (var mobPosition in mobPositions)
            {
                if (mobPosition.Distance(mpos) < distance)
                {
                    curCount++;
                }
            }

            return curCount;
        }

        public static int NumberOfMobsBetween(Entity start, NetworkObject end, int distanceFromPoint = 5,
            bool dontLeaveFrame = false)
        {
            // More lightweight check to just get an idea of what is around us, rather than the heavy IsActive.
            var mobPositions =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile).Select(m => m.Position)
                    .ToList();
            if (!mobPositions.Any())
                return 0;

            var path = ExilePather.GetPointsOnSegment(start.Position, end.Position, dontLeaveFrame);

            var count = 0;
            for (var i = 0; i < path.Count; i += 10)
            {
                foreach (var mobPosition in mobPositions)
                {
                    if (mobPosition.Distance(path[i]) <= distanceFromPoint)
                    {
                        ++count;
                    }
                }
            }

            return count;
        }

        private static KeyValuePair<int, Rarity> NumberOfMobsNearAndRarity(NetworkObject target, float distance,
            bool dead = false)
        {
            var mpos = target.Position;

            var mobs =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile && d.Id != target.Id)
                    .Select(m => new { m.Position, m.Rarity }).ToList();
            if (!mobs.Any())
                return new KeyValuePair<int, Rarity>(0, Rarity.Normal);

            var curCount = 0;
            Rarity curRarity = Rarity.Normal;
            foreach (var mob in mobs)
            {
                if (!(mob.Position.Distance(mpos) < distance)) continue;
                curCount++;
                if (mob.Rarity > curRarity)
                    curRarity = mob.Rarity;
            }

            return new KeyValuePair<int, Rarity>(curCount, curRarity);
        }

        private static KeyValuePair<int, Rarity> NumberOfMobsNearAndRarity(Entity target, float distance,
            bool dead = false)
        {
            var mpos = target.Position;

            var mobs =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile && d.Id != target.Id)
                    .Select(m => new { m.Position, m.Rarity }).ToList();
            if (!mobs.Any())
                return new KeyValuePair<int, Rarity>(0, Rarity.Normal);

            var curCount = 0;
            Rarity curRarity = Rarity.Normal;
            foreach (var mob in mobs)
            {
                if (!(mob.Position.Distance(mpos) < distance)) continue;
                curCount++;
                if (mob.Rarity > curRarity)
                    curRarity = mob.Rarity;
            }

            return new KeyValuePair<int, Rarity>(curCount, curRarity);
        }

        private async Task<KeyValuePair<int, bool>> FindSkillAndRange(bool aoe, bool melee)
        {
            var _slot = -1;
            var _melee = melee;
            if (aoe)
            {
                if (melee)
                {
                    if (GCRoutineSettings.Instance.AoeMeleeSlot != -1)
                    {
                        _slot = EnsurceCast(GCRoutineSettings.Instance.AoeMeleeSlot);
                    }

                    if (_slot == -1)
                    {
                        if (GCRoutineSettings.Instance.SingleTargetMeleeSlot != -1)
                        {
                            _slot = EnsurceCast(GCRoutineSettings.Instance.SingleTargetMeleeSlot);
                        }

                        if (_slot == -1)
                        {
                            if (GCRoutineSettings.Instance.AoeRangedSlot != -1)
                            {
                                _melee = false;
                                _slot = EnsurceCast(GCRoutineSettings.Instance.AoeRangedSlot);
                            }

                            if (_slot == -1)
                            {
                                if (GCRoutineSettings.Instance.SingleTargetRangedSlot != -1)
                                {
                                    _melee = false;
                                    _slot = EnsurceCast(GCRoutineSettings.Instance.SingleTargetRangedSlot);
                                }
                            }
                        }
                    }
                }
                else
                {
                    if (GCRoutineSettings.Instance.AoeRangedSlot != -1)
                    {
                        _slot = EnsurceCast(GCRoutineSettings.Instance.AoeRangedSlot);
                    }

                    if (_slot == -1)
                    {
                        if (GCRoutineSettings.Instance.SingleTargetRangedSlot != -1)
                        {
                            _slot = EnsurceCast(GCRoutineSettings.Instance.SingleTargetRangedSlot);
                        }

                        if (_slot == -1)
                        {
                            if (GCRoutineSettings.Instance.AoeMeleeSlot != -1)
                            {
                                _melee = true;
                                _slot = EnsurceCast(GCRoutineSettings.Instance.AoeMeleeSlot);
                            }

                            if (_slot == -1)
                            {
                                if (GCRoutineSettings.Instance.SingleTargetMeleeSlot != -1)
                                {
                                    _melee = true;
                                    _slot = EnsurceCast(GCRoutineSettings.Instance.SingleTargetMeleeSlot);
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                if (melee)
                {
                    if (GCRoutineSettings.Instance.SingleTargetMeleeSlot != -1)
                    {
                        _slot = EnsurceCast(GCRoutineSettings.Instance.SingleTargetMeleeSlot);
                    }

                    if (_slot == -1)
                    {
                        if (GCRoutineSettings.Instance.AoeMeleeSlot != -1)
                        {
                            _slot = EnsurceCast(GCRoutineSettings.Instance.AoeMeleeSlot);
                        }

                        if (_slot == -1)
                        {
                            if (GCRoutineSettings.Instance.SingleTargetRangedSlot != -1)
                            {
                                _melee = false;
                                _slot = EnsurceCast(GCRoutineSettings.Instance.SingleTargetRangedSlot);
                            }

                            if (_slot == -1)
                            {
                                if (GCRoutineSettings.Instance.AoeRangedSlot != -1)
                                {
                                    _melee = false;
                                    _slot = EnsurceCast(GCRoutineSettings.Instance.AoeRangedSlot);
                                }
                            }
                        }
                    }
                }
                else
                {
                    if (GCRoutineSettings.Instance.SingleTargetRangedSlot != -1)
                    {
                        _slot = EnsurceCast(GCRoutineSettings.Instance.SingleTargetRangedSlot);
                    }

                    if (_slot == -1)
                    {
                        if (GCRoutineSettings.Instance.AoeRangedSlot != -1)
                        {
                            _slot = EnsurceCast(GCRoutineSettings.Instance.AoeRangedSlot);
                        }

                        if (_slot == -1)
                        {
                            if (GCRoutineSettings.Instance.SingleTargetMeleeSlot != -1)
                            {
                                _melee = true;
                                _slot = EnsurceCast(GCRoutineSettings.Instance.SingleTargetMeleeSlot);
                            }

                            if (_slot == -1)
                            {
                                if (GCRoutineSettings.Instance.AoeMeleeSlot != -1)
                                {
                                    _melee = true;
                                    _slot = EnsurceCast(GCRoutineSettings.Instance.AoeMeleeSlot);
                                }
                            }
                        }
                    }
                }
            }

            return new KeyValuePair<int, bool>(_slot, _melee);
        }

        // This stufs under here create a Dictionary of all the Routine settings and let all other component of the bot request info or modify the settings trught the message system.
        // http://stackoverflow.com/a/824854
        private void RegisterExposedSettings()
        {
            if (_exposedSettings != null)
                return;

            _exposedSettings = new Dictionary<string, Func<Tuple<object, string>[], object>>();

            // Not a part of settings, so do it manually
            _exposedSettings.Add("SetLeash", param =>
            {
                _currentLeashRange = (int)param[0].Item1;
                return null;
            });

            _exposedSettings.Add("GetLeash", param => { return _currentLeashRange; });

            // Automatically handle all settings

            PropertyInfo[] properties =
                typeof(GCRoutineSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (PropertyInfo p in properties)
            {
                // Only work with ints
                if (p.PropertyType != typeof(int) && p.PropertyType != typeof(bool))
                {
                    continue;
                }

                // If not writable then cannot null it; if not readable then cannot check it's value
                if (!p.CanWrite || !p.CanRead)
                {
                    continue;
                }

                MethodInfo mget = p.GetGetMethod(false);
                MethodInfo mset = p.GetSetMethod(false);

                // Get and set methods have to be public
                if (mget == null)
                {
                    continue;
                }

                if (mset == null)
                {
                    continue;
                }

                Log.InfoFormat("Name: {0} ({1})", p.Name, p.PropertyType);

                _exposedSettings.Add("Set" + p.Name, param =>
                {
                    p.SetValue(GCRoutineSettings.Instance, param[0]);
                    return null;
                });

                _exposedSettings.Add("Get" + p.Name, param => { return p.GetValue(GCRoutineSettings.Instance); });
            }
        }
    }
}