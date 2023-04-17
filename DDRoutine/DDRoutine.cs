using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Controls;
using DreamPoeBot.BotFramework;
using DreamPoeBot.Common;
using DreamPoeBot.Loki;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Bot.Pathfinding;
using DreamPoeBot.Loki.Common;
using DreamPoeBot.Loki.Coroutine;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensionsSimulacrum;
using AllForOne.SimpleEXtensionsSimulacrum.CachedObjects;
using log4net;
using System.Threading;
//using AllForOne.SimpleEXtensions.CachedObjects;
using AllForOne.SimpleEXtensionsSimulacrum.Global;
using AllForOne.SimpleEXtensionsSimulacrum.Positions;
using ClassExtensions = AllForOne.SimpleEXtensionsSimulacrum.ClassExtensions;
//using AllForOne.SimpleEXtensions;

namespace AllForOne.DDRoutine
{
    public class DDRoutine: IRoutine
    {
        private DDRoutineGui _gui;

        private readonly Stopwatch _totemoneStopwatch = Stopwatch.StartNew();
        private readonly Stopwatch _fuelCartStopwatch = Stopwatch.StartNew();
        private readonly Stopwatch _isOnPlace = Stopwatch.StartNew();
        private Stopwatch suicideStopwatch = Stopwatch.StartNew();
        private const int BEACON_COOLDOWN = 1000;
        private const int SUICIDE_COOLDOWN = 1000;
        private const int SCAN_RADIUS = 60;
        int dangerRadius = 0;

        private WalkablePosition unWalkablePosition;
        private bool _needIgnore = false;
        public static readonly Dictionary<int, Stopwatch> TemporaryIgnoredObjects = new Dictionary<int, Stopwatch>();
        public static readonly TimeSpan IgnoringTime = TimeSpan.FromMilliseconds(500);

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
            { "/LeagueArchnemesis/ToxicVolatile", 20 }
        };
        public JsonSettings Settings => DDRoutineSettings.Instance;
        public UserControl Control => _gui ?? (_gui = new DDRoutineGui());
        public string Author => "Alcor75";
        public string Description => "An Example DD Routine";
        public string Name => "DDRoutine";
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

        public async Task<bool> TryUseAura(DreamPoeBot.Loki.RemoteMemoryObjects.Skill skill)
        {
            var doCast = true;

            while (skill.Slot == -1)
            {
                Log.InfoFormat("[TryUseAura] Now assigning {0} to the skillbar.", skill.Name);

                var sserr = LokiPoe.InGameState.SkillBarHud.SetSlot(13, skill);

                if (sserr != LokiPoe.InGameState.SetSlotResult.None)
                {
                    Log.ErrorFormat("[TryUseAura] SetSlot returned {0}.", sserr);

                    doCast = false;

                    break;
                }

                await Coroutines.LatencyWait();

                await Coroutine.Sleep(1000);
            }

            if (!doCast)
            {
                return false;
            }

            await Coroutines.FinishCurrentAction();

            await Coroutines.LatencyWait();
            var err1 = LokiPoe.InGameState.SkillBarHud.Use(skill.Slot, false);
            if (err1 == LokiPoe.InGameState.UseResult.None)
            {
                //await Coroutines.LatencyWait();

                //await Coroutines.FinishCurrentAction(false);

                //await Coroutines.LatencyWait();

                return true;
            }

            Log.ErrorFormat("[TryUseAura] Use returned {0} for {1}.", err1, skill.Name);

            return false;
        }

        public async Task<LogicResult> Logic(Logic logic)
        {
            // Something, usually a specific task, requested the Routine to perform this Logic with a `hook_combat` id, here we can implement new id for differents porpose.
            if (logic.Id == "hook_combat")
            {
                // Here we can execute some combat setup actions, like trigger a Stance, cast a aura we absolutly need to be active 100% of the time, etc etc.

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

                foreach (var skill in LokiPoe.InGameState.SkillBarHud.Skills)
                {

                    if (skill.IsAurifiedCurse)
                    {
                        if (!skill.AmICursingWithThis && skill.CanUse())
                        {
                            if (NumberOfMobsNear(LokiPoe.Me, 60) != 0)
                                break;

                            if (await TryUseAura(skill))
                            {
                                return LogicResult.Provided;
                            }
                        }
                    }
                    else if (skill.IsConsideredAura)
                    {
                        if (!skill.AmIUsingConsideredAuraWithThis && skill.CanUse())
                        {
                            if (NumberOfMobsNear(LokiPoe.Me, 60) != 0)
                                break;

                            if (await TryUseAura(skill))
                            {
                                return LogicResult.Provided;
                            }
                        }
                    }
                    else if ((skill.SkillTags.Contains("aura") && !skill.SkillTags.Contains("vaal") && !skill.InternalName.Contains("CastAuraDamageOverTime")) || IsAuraName(skill.Name))
                    {
                        if (!LokiPoe.Me.HasAura(skill.Name) && skill.CanUse())
                        {
                            if (NumberOfMobsNear(LokiPoe.Me, 60) != 0)
                                break;

                            if (await TryUseAura(skill))
                            {
                                return LogicResult.Provided;
                            }
                        }
                    }
                }

                // TODO: _currentLeashRange of -1 means we need to use a cached location system to prevent back and forth issues of mobs despawning.

                // This is pretty important. Otherwise, components can go invalid and exceptions are thrown.
                int max = 15;
                IEnumerable<Monster> bestTargets = CombatTargeting.Targets<Monster>();
                Monster bestTarget = bestTargets.FirstOrDefault();
                var skillk = LokiPoe.InGameState.SkillBarHud.Slot(_vaalBlightSlot);
                var skill1 = LokiPoe.InGameState.SkillBarHud.Slot(_vaalDetonateDeadSlot);
                if (skillk.CanUse()||skill1.CanUse())
                {
                    foreach (var target in bestTargets)
                    {
                        if (NumberOfMobsNear(target, 20) >= max || target.Rarity == Rarity.Unique)
                        {
                            max = NumberOfMobsNear(target, 20);
                            if (!IsTemporaryIgnored(target.Id))
                                bestTarget = target;

                            if (target.Rarity == Rarity.Unique)
                            {
                                bestTarget = target;
                                break;
                            }
                        }
                    }

                }

                if (bestTarget != null && IsTemporaryIgnored(bestTarget.Id))
                    bestTarget = null;

                #region deashOut
                if (NumberOfMobsNear(LokiPoe.Me, 25) >= 20 && (!skillk.CanUse() || !skill1.CanUse()))
                {
                    Vector2i newPos = CalcSafePositionDanger(0, 35);
                    Log.Warn($"Safe position {newPos}");
                    if (newPos != LokiPoe.Me.Position)
                    {
                        //PlayerMoverManager
                        //    .MoveTowards(newPos); // Does not seem to work when the character is busy.
                        //if (_detonateDeadSlot != -1)
                        //{
                        //    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_detonateDeadSlot);
                        //    if (skill.CanUse())
                        //    {
                        //        var err2 = LokiPoe.InGameState.SkillBarHud.UseAt(_detonateDeadSlot, true,
                        //            LokiPoe.MyPosition,
                        //            false);

                        //        if (err2 != LokiPoe.InGameState.UseResult.None)
                        //        {
                        //            return LogicResult.Unprovided;
                        //        }
                        //    }
                        //}
                        if (_witheringStepSlot != -1)
                        {
                            var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                            if (skill.CanUse())
                            {
                                var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                                if (err1 == LokiPoe.InGameState.UseResult.None)
                                {
                                    return LogicResult.Unprovided;
                                }
                            }
                        }
                        Move.Towards(newPos,"EXIT OUT");
                        //PlayerMoverManager.Current.MoveTowards(newPos);
                        
                        //var dash = LokiPoe.InGameState.SkillBarHud.Slot(6);
                        //if (dash.CanUse())
                        //{
                        //    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(6, true, newPos,
                        //        false);

                        //    if (err1 != LokiPoe.InGameState.UseResult.None)
                        //    {
                        //        return LogicResult.Unprovided;
                        //    }
                        //}

                    }
                }
                #endregion

                #region Starter
                //if (LokiPoe.LocalData.WorldArea.Id == "2_6_14")
                //{
                //    var fuelCarts = LokiPoe.ObjectManager
                //        .GetObjectsByMetadata("Metadata/QuestObjects/Act6/BeaconPayload").ToList();
                //    if (fuelCarts.Count != 0)
                //    {
                //        //foreach (var fuelCart in fuelCarts)
                //        //{
                //        var fuelCart = fuelCarts.Closest();
                //        var cartPos = fuelCart.Position;
                //        //if (fuelCart.Components.TransitionableComponent.Flag1 == 1 && fuelCart.Distance < 15)
                //        //{
                //        //    if (_fuelCartStopwatch.ElapsedMilliseconds > 2500) // Allow 1,5s of combat
                //        //    {
                //        //        _fuelCartStopwatch.Restart();
                //        //    }
                //        //    else
                //        //    {
                //        //        PlayerMoverManager.Current.MoveTowards(cartPos);
                //        //        return LogicResult.Unprovided;
                //        //    }
                //        //}

                //        if (fuelCart.Components.TransitionableComponent.Flag1 == 1)
                //        {
                //            if (fuelCart.Distance > 20)
                //            {
                //                if (_fuelCartStopwatch.ElapsedMilliseconds > 2500) // Allow 1,5s of combat
                //                {
                //                    _fuelCartStopwatch.Restart();
                //                }
                //                else
                //                {
                //                    PlayerMoverManager.Current.MoveTowards(cartPos);
                //                    return LogicResult.Unprovided;
                //                }
                //            }
                //        }
                //    }
                //}
                #endregion
                //}

                // No monsters, we can execute non-critical combat logic, like buffs, auras, etc...
                // For this example, just going to continue executing bot logic.
                if (bestTarget == null)
                {
                    //if (_plagueBearerSlot != -1)
                    //{
                    //    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_plagueBearerSlot);
                    //    if (skill.CanUse() && LokiPoe.Me.HasBuff(BuffDefinitionsEnum.plague))
                    //    {
                    //        if (LokiPoe.Me.Auras.FirstOrDefault(a => a.Name.Contains("Plague Bearer")) != null &&
                    //            LokiPoe.Me.Auras.FirstOrDefault(a => a.Name.Contains("Plague Bearer")).IsPlagueActive)
                    //        {
                    //            var err1 = LokiPoe.InGameState.SkillBarHud.Use(_plagueBearerSlot, false);
                    //            if (err1 == LokiPoe.InGameState.UseResult.None)
                    //            {
                    //                return LogicResult.Provided;
                    //            }
                    //        }
                    //    }
                    //}

                    if (await HandleShrines())
                    {
                        return LogicResult.Provided;
                    }

                    return await CombatLogicEnd();
                }

                IEnumerable<CachedNetworkObject> surroundingObjects;
                var cachedTargetId = bestTarget.Id;
                var cachedTargetName = bestTarget.Name;
                var cachedTargetPosition = bestTarget.Position;
                var cachedTargetDistance = bestTarget.Distance;
                var cachedNumberOfMobsNearTarget = NumberOfMobsNear(bestTarget, 20);
                var cachedProxShield = bestTarget.HasProximityShield || bestTarget.Metadata == "Metadata/Monsters/Tukohama/TukohamaShieldTotem";
                {
                    surroundingObjects = LokiPoe.ObjectManager.Objects
                        .Where(o => o.Distance <= SCAN_RADIUS)
                        .OrderBy(m => m.Distance)
                        .Select(o => new CachedNetworkObject()
                        {
                            Name = o.Name,
                            Distance = o.Distance,
                            Position = new Vector2i(o.Position.X, o.Position.Y),
                            Metadata = o.Metadata
                        });
                }
                var dangerousObjects = surroundingObjects.Where(o =>
                {
                    foreach (var variable in Threats.Keys)
                    {
                        if (o.Metadata.ContainsIgnorecase(variable))
                            return true;
                    }

                    return false;
                });

                var pathDistance = ExilePather.PathDistance(myPos, cachedTargetPosition, false, false);

                var canMove = true;

                if (await HandleShrines())
                {
                    //if (_plagueBearerSlot != -1)
                    //{
                    //    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_plagueBearerSlot);
                    //    if (skill.CanUse() && LokiPoe.Me.HasBuff(BuffDefinitionsEnum.plague) &&
                    //        cachedTargetDistance > 30)
                    //    {
                    //        if (LokiPoe.Me.Auras.FirstOrDefault(a => a.Name.Contains("Plague Bearer")) != null &&
                    //            LokiPoe.Me.Auras.FirstOrDefault(a => a.Name.Contains("Plague Bearer")).IsPlagueActive)
                    //        {
                    //            var err1 = LokiPoe.InGameState.SkillBarHud.Use(_plagueBearerSlot, false);
                    //            if (err1 == LokiPoe.InGameState.UseResult.None)
                    //            {
                    //                return LogicResult.Provided;
                    //            }
                    //        }
                    //    }
                    //}
                    return LogicResult.Provided;
                }

                var canSee = ExilePather.CanObjectSee(LokiPoe.Me, bestTarget, false);
                var blockedByDoor = ClosedDoorBetween(LokiPoe.Me, bestTarget, 10, 10, false);

                //var skipPathing = bestTarget.Rarity == Rarity.Unique &&
                //                  (bestTarget.Metadata.Contains("KitavaBoss/Kitava") || bestTarget.Metadata.Contains("VaalSpiderGod/Arakaali"));

                var rangelocation = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(cachedTargetPosition, cachedTargetDistance / 2);

                //var ranged = true;
                
                if (pathDistance.CompareTo(float.MaxValue) == 0 /*&& !skipPathing*/)
                {
                    Log.ErrorFormat(
                        "[Logic] Could not determine the path distance to the best target. Now blacklisting it.");
                    Blacklist.Add(bestTarget.Id, TimeSpan.FromMinutes(1), "Unable to pathfind to.");
                    return LogicResult.Provided;
                }

                // Prevent combat loops from happening by preventing combat outside CombatRange.

                #region MoveRegion

                //if ((!canSee && !skipPathing) || blockedByDoor)
                //{
                //    if (!canMove)
                //    {
                //        Log.InfoFormat("[Logic] Not moving towards the target because we should not move currently.");

                //        return LogicResult.Unprovided;
                //    }
                //    //else
                //    //{
                //    //    Log.InfoFormat(
                //    //        "[Logic] Now moving towards the monster {0} because [canSee: {1}][pathDistance: {2}][blockedByDoor: {3}]",
                //    //        cachedTargetName, canSee, pathDistance, blockedByDoor);
                //    //    LokiPoe.ProcessHookManager.ClearAllKeyStates();
                //    //    var moveSuccess = PlayerMoverManager.Current.MoveTowards(cachedTargetPosition);
                //    //    if (!moveSuccess)
                //    //    {
                //    //        Log.ErrorFormat("[Logic] MoveTowards failed for {0}.", cachedTargetPosition);
                //    //        await Coroutines.FinishCurrentAction();
                //    //    }
                //    //    return LogicResult.Provided;
                //    //}
                //}

                //int movementskill = -1;
                //var moveskillrange = DDRoutineSettings.Instance.MoveSkillRange;

                //var movement = false;
                //if (DDRoutineSettings.Instance.MovementSlot != -1)
                //{
                //    movement = true;
                //}
                
                //if (cachedTargetDistance > DDRoutineSettings.Instance.MaxMeleeRange)
                //{
                //    if (movement && !LokiPoe.Me.HasKaruiSpirit && cachedTargetDistance > moveskillrange && canSee)
                //    {
                //        movementskill = EnsurceCast(DDRoutineSettings.Instance.MovementSlot);

                //        {
                //            var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(movementskill, true, cachedTargetPosition);

                //            if (err1 != LokiPoe.InGameState.UseResult.None)
                //            {
                //            }

                //            return LogicResult.Provided;
                //        }
                //    }
                //    else
                //    {
                //        {
                //            if (!PlayerMoverManager.MoveTowards(cachedTargetPosition))
                //            {
                //            }

                //            return LogicResult.Provided;
                //        }
                //    }
                //}

                //if (cachedTargetDistance > 10 && cachedProxShield)
                //{
                //    if (movement && !LokiPoe.Me.HasKaruiSpirit && cachedTargetDistance > moveskillrange)
                //    {
                //        movementskill = EnsurceCast(DDRoutineSettings.Instance.MovementSlot);

                //        var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(movementskill, true, cachedTargetPosition);

                //        if (err1 != LokiPoe.InGameState.UseResult.None)
                //        {
                //        }

                //        return LogicResult.Provided;

                //    }
                //    else
                //    {
                //        if (!PlayerMoverManager.MoveTowards(cachedTargetPosition))
                //        {
                //        }

                //        return LogicResult.Provided;
                //    }
                //}

                #endregion

                if (_vaalBlightSlot != -1)
                {
                    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_vaalBlightSlot);

                    if (skill.CanUse() && (NumberOfMobsNear(LokiPoe.Me,35) >= 15 || NumberOfMobsNear(bestTarget,35) >= 15 ||
                                           bestTarget.Rarity == Rarity.Unique ) && (bestTarget.Distance <= 40) && cachedTargetDistance < DDRoutineSettings.Instance.CombatRange)
                    {
                        var err1 = LokiPoe.InGameState.SkillBarHud.Use(_vaalBlightSlot, true, true);
                        await Coroutines.FinishCurrentAction();
                        if (err1 != LokiPoe.InGameState.UseResult.None)
                        {
                            return LogicResult.Unprovided;
                        }
                        //return LogicResult.Provided;
                    }
                }

                if (_vaalDetonateDeadSlot != -1)
                {
                    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_vaalDetonateDeadSlot);
                    if (skill.CanUse() && (NumberOfMobsNear(LokiPoe.Me,35) >= 15 || NumberOfMobsNear(bestTarget,35) >= 15 ||
                                           bestTarget.Rarity == Rarity.Unique ) && cachedTargetDistance < DDRoutineSettings.Instance.CombatRange)
                    {
                        //if (bestTarget.Rarity == Rarity.Unique)
                        //{
                            if (_desecrateSlot != -1)
                            {
                                var skill2 = LokiPoe.InGameState.SkillBarHud.Slot(_desecrateSlot);
                                if (skill2.CanUse() && cachedTargetDistance < DDRoutineSettings.Instance.CombatRange)
                                {
                                    var err3 = LokiPoe.InGameState.SkillBarHud.UseAt(_desecrateSlot, true, bestTarget.Position);
                                    if (err3 != LokiPoe.InGameState.UseResult.None)
                                    {
                                        return LogicResult.Unprovided;
                                    }
                                    await Coroutines.FinishCurrentAction();
                                }
                            }
                            //}
                        var err2 = LokiPoe.InGameState.SkillBarHud.Use(_vaalDetonateDeadSlot, true, true);
                        if (err2 != LokiPoe.InGameState.UseResult.None)
                        {
                            return LogicResult.Unprovided;
                        }
                        await Coroutines.FinishCurrentAction();
                        //return LogicResult.Provided;
                    }
                }
                
                // Here we decide what skil to use based on configuration and current situation:
                var aip = false;
                var aoe = false;
                var melee = false;
                int slot = -1;

                // Logic for figuring out if we should use an AoE skill instead.
                if (myPos.Distance(cachedTargetPosition) < DDRoutineSettings.Instance.MaxMeleeRange)
                {
                    melee = true;
                    if (cachedNumberOfMobsNearTarget >= DDRoutineSettings.Instance.AoePackSize)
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

                if (DDRoutineSettings.Instance.AlwaysAttackInPlace)
                    aip = true;

                if (slot == -1)
                {
                    slot = DDRoutineSettings.Instance.FallbackSlot;
                    melee = true;
                }

                if (slot == -1)
                {
                    Vector2i newPosition = CalcSafePositionDanger(0, 35);
                    Log.Warn($"Safe position {newPosition}");
                    if (newPosition != LokiPoe.Me.Position)
                    {
                        //PlayerMoverManager
                        //    .MoveTowards(newPosition); // Does not seem to work when the character is busy.
                        var dash = LokiPoe.InGameState.SkillBarHud.Slot(6);
                        if (dash.CanUse())
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(6, true, newPosition,
                                false);

                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                                return LogicResult.Unprovided;
                            }
                        }

                        Log.ErrorFormat("[Logic] There is no slot configured to use.");
                        return LogicResult.Provided;
                    }
                }

                if (cachedProxShield)
                {
                    var dist = LokiPoe.MyPosition.Distance(cachedTargetPosition);
                    if (dist > 20)
                    {
                        //if (skipPathing)
                        //{
                        //    Log.Info($"[Logic] Cannot move towards {cachedTargetName}. We will rely on QuestBot to bring us close to him.");

                        //    return LogicResult.Unprovided;
                        //}

                        if (!canMove)
                        {
                            Log.InfoFormat("[Logic] Not moving towards the target because we should not move currently.");

                            return LogicResult.Unprovided;
                        }

                        Log.InfoFormat("[Logic] Now moving towards {0} because [Target has ProxShield]", cachedTargetPosition);
                        LokiPoe.ProcessHookManager.ClearAllKeyStates();
                        bestTargets = CombatTargeting.Targets<Monster>();
                        bestTarget = bestTargets.FirstOrDefault();
                        //goto skip1;
                        //skillk = LokiPoe.InGameState.SkillBarHud.Slot(_vaalBlightSlot);
                        //skill1 = LokiPoe.InGameState.SkillBarHud.Slot(_vaalDetonateDeadSlot);
                        //if (skillk.CanUse()||skill1.CanUse())
                        //{
                        //    foreach (var target in bestTargets)
                        //    {
                        //        if (NumberOfMobsNear(target, 20) >= max)
                        //        {
                        //            max = NumberOfMobsNear(target, 20);
                        //            if (!IsTemporaryIgnored(target.Id))
                        //                bestTarget = target;
                        //        }
                        //    }

                        //}

                        //if (bestTarget != null && IsTemporaryIgnored(bestTarget.Id))
                        //    bestTarget = null;
                        if (_witheringStepSlot != -1)
                        {
                            var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                            if (skill.CanUse())
                            {
                                var err = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                                if (err == LokiPoe.InGameState.UseResult.None)
                                {
                                    return LogicResult.Unprovided;
                                }
                            }
                        }
                        if (!PlayerMoverManager.Current.MoveTowards(bestTarget.Position))
                        {
                            Log.ErrorFormat("[Logic] MoveTowards failed for {0}.", bestTarget.Position);
                            //await Coroutines.FinishCurrentAction();
                        }
                        //var err1 = LokiPoe.InGameState.SkillBarHud.BeginUseAt(slot, aip, bestTarget.Position);
                        //if (err1 != LokiPoe.InGameState.UseResult.None)
                        //{
                        //    Log.WarnFormat("[Logic] BeginUseAt returned {0}.", err1);
                        //}
                        //return LogicResult.Provided;
                    }
                }
                //skip1:
                if (melee)
                {
                    var dist = LokiPoe.MyPosition.Distance(cachedTargetPosition);
                    if (dist > DDRoutineSettings.Instance.MaxMeleeRange)
                    {
                        //if (skipPathing)
                        //{
                        //    Log.Info($"[Logic] Cannot move towards {cachedTargetName}. We will rely on QuestBot to bring us close to him.");
                        //    return LogicResult.Unprovided;
                        //}

                        if (!canMove)
                        {
                            Log.InfoFormat("[Logic] Not moving towards the target because we should not move currently.");
                            return LogicResult.Unprovided;
                        }

                        Log.InfoFormat("[Logic] Now moving towards {0} because [dist ({1}) > MaxMeleeRange ({2})]",
                            cachedTargetPosition, dist, DDRoutineSettings.Instance.MaxMeleeRange);
                        bestTargets = CombatTargeting.Targets<Monster>();
                        bestTarget = bestTargets.FirstOrDefault();
                        LokiPoe.ProcessHookManager.ClearAllKeyStates();
                        if (_witheringStepSlot != -1)
                        {
                            var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                            if (skill.CanUse())
                            {
                                var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                                if (err1 != LokiPoe.InGameState.UseResult.None)
                                {
                                    return LogicResult.Unprovided;
                                }
                            }
                        }
                        if (!PlayerMoverManager.Current.MoveTowards(bestTarget.Position))
                        {
                            Log.ErrorFormat("[Logic] MoveTowards failed for {0}.", bestTarget.Position);
                            //await Coroutines.FinishCurrentAction();
                        }

                        //goto pop;
                        return LogicResult.Provided;
                    }
                }
                else
                {
                    var dist = LokiPoe.MyPosition.Distance(cachedTargetPosition);
                    if (dist > DDRoutineSettings.Instance.MaxRangeRange)
                    {
                        //if (skipPathing)
                        //{
                        //    Log.Info($"[Logic] Cannot move towards {cachedTargetName}. We will rely on QuestBot to bring us close to him.");
                        //    return LogicResult.Unprovided;
                        //}

                        if (!canMove)
                        {
                            Log.InfoFormat("[Logic] Not moving towards the target because we should not move currently.");
                            return LogicResult.Unprovided;
                        }

                        Log.InfoFormat("[Logic] Now moving towards {0} because [dist ({1}) > MaxRangeRange ({2})]",
                            rangelocation, dist, DDRoutineSettings.Instance.MaxRangeRange);
                        LokiPoe.ProcessHookManager.ClearAllKeyStates();

                        //bestTargets = CombatTargeting.Targets<Monster>();
                        //bestTarget = bestTargets.FirstOrDefault();
                        var findID = CombatAreaCache.Current.Monsters.ClosestValid().Id;
                        bestTarget = LokiPoe.ObjectManager.GetObjectById<Monster>(findID);
                        if (bestTarget == null)
                        {
                            bestTargets = CombatTargeting.Targets<Monster>();
                            bestTarget = bestTargets.FirstOrDefault();
                        }

                        if (_witheringStepSlot != -1)
                        {
                            var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                            if (skill.CanUse())
                            {
                                var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                                if (err1 != LokiPoe.InGameState.UseResult.None)
                                {
                                    return LogicResult.Unprovided;
                                }
                            }
                        }
                        if (!PlayerMoverManager.Current.MoveTowards(bestTarget.Position))
                        {
                            Log.ErrorFormat("[Logic] MoveTowards failed for {0}.", bestTarget.Position);
                            //await Coroutines.FinishCurrentAction();
                        }
                        //rangelocation = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position, bestTarget.Distance / 2);
                        //if (ExilePather.IsWalkable(rangelocation))
                        //{
                        //    if (rangelocation.Distance(bestTarget.Position) <
                        //        LokiPoe.MyPosition.Distance(bestTarget.Position))
                        //    {
                        //        if (_witheringStepSlot != -1)
                        //        {
                        //            var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                        //            if (skill.CanUse())
                        //            {
                        //                var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                        //                if (err1 != LokiPoe.InGameState.UseResult.None)
                        //                {
                        //                    return LogicResult.Unprovided;
                        //                }
                        //            }
                        //        }
                        //        if (!PlayerMoverManager.Current.MoveTowards(rangelocation))
                        //        {
                        //            Log.ErrorFormat("[Logic] MoveTowards failed for {0}.", rangelocation);
                        //            //await Coroutines.FinishCurrentAction();
                        //        }
                        //    }
                        //}
                        //else
                        //{
                        //    var posit = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position, 5);
                        //    var corpses = BestDeadTarget(bestTarget);

                        //    if (corpses == null)
                        //    {
                        //        if (_desecrateSlot != -1)
                        //        {
                        //            var skill = LokiPoe.InGameState.SkillBarHud.Slot(_desecrateSlot);
                        //            if (skill.CanUse() && cachedTargetDistance < DDRoutineSettings.Instance.CombatRange)
                        //            {
                        //                var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(_desecrateSlot, true, posit);
                        //                await Coroutines.FinishCurrentAction();
                        //            }
                        //        }
                        //    }

                        //    var err = LokiPoe.InGameState.SkillBarHud.UseAt(slot, aip, posit);
                        //    if (err != LokiPoe.InGameState.UseResult.None)
                        //    {
                        //        Log.WarnFormat("[Logic] BeginUseAt returned {0}.", err);
                        //    }

                        //    if (bestTarget.Distance > DDRoutineSettings.Instance.MaxRangeRange)
                        //    {

                        //    }
                        //}
                        //goto pop;
                        //return LogicResult.Provided;
                    }
                }

                if (pathDistance > DDRoutineSettings.Instance.CombatRange /*&& !skipPathing*/)
                {
                    await EnableAlwaysHiglight();
                    Move.Towards(bestTarget.Position,"MMM");
                    return LogicResult.Unprovided;
                }

                await DisableAlwaysHiglight();

                var slotSkill = LokiPoe.InGameState.SkillBarHud.Slot(slot);
                if (slotSkill == null)
                {
                    Log.ErrorFormat("[Logic] There is no skill in the slot configured to use.");
                    return LogicResult.Provided;
                }

                LokiPoe.ProcessHookManager.ClearAllKeyStates();

                //if (bestTarget.Distance > 5 && NumberOfMobsNear(LokiPoe.Me,10) < 4 && NumberOfMobsBetween(LokiPoe.Me,bestTarget) < 4) 
                //{
                pop:
                if (!IsTemporaryIgnored(bestTarget.Id))
                {
                    cachedTargetPosition = bestTarget.Position;
                    cachedTargetDistance = bestTarget.Distance;
                    var randomPos = cachedTargetPosition +
                                    new Vector2i(LokiPoe.Random.Next(-5, 5), LokiPoe.Random.Next(-5, 5));

                    var corpses = BestDeadTarget(bestTarget);

                    if (corpses == null)
                    {
                        if (_desecrateSlot != -1)
                        {
                            var skill = LokiPoe.InGameState.SkillBarHud.Slot(_desecrateSlot);
                            if (skill.CanUse() && cachedTargetDistance < DDRoutineSettings.Instance.CombatRange)
                            {
                                var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(_desecrateSlot, true, randomPos);
                                if (err1 != LokiPoe.InGameState.UseResult.None)
                                    return LogicResult.Unprovided;
                                await Coroutines.FinishCurrentAction();
                            }
                        }
                    }

                    var err = LokiPoe.InGameState.SkillBarHud.UseAt(slot, aip, randomPos);
                    if (err != LokiPoe.InGameState.UseResult.None)
                    {
                        Log.WarnFormat("[Logic] BeginUseAt returned {0}.", err);
                        IgnoreMobsNear(bestTarget,20);
                    }

                    await Coroutines.FinishCurrentAction();

                    #region Dodger
                if (dangerousObjects.Any())
                {
                    foreach (var dangerousObject in dangerousObjects)
                    {
                        Log.Warn($"Name: {dangerousObject.Name}, " +
                                 $"Metadata: {dangerousObject.Metadata}, " +
                                 $"Position: {dangerousObject.Position}");
                    }
                    Log.Warn("End of collection");
                    var nearestThreat = dangerousObjects.ClosestN();
                    if (nearestThreat != null && nearestThreat.Distance <= 70)
                    {
                        foreach (var VARIABLE in Threats)
                        {
                            if (nearestThreat.Metadata.ContainsIgnorecase(VARIABLE.Key))
                                dangerRadius = VARIABLE.Value;
                        }
                        Log.Warn($"Name: {nearestThreat.Name}, " +
                                 $"Metadata: {nearestThreat.Metadata}, " +
                                 $"Position: {nearestThreat.Position}, " +
                                 $"Safe Distance: {dangerRadius}");
                        if (nearestThreat.Distance <= dangerRadius)
                        {
                            List<Vector2> positions = dangerousObjects.Select(o => o.Position.ToVector2()).ToList();
                            Vector2 dangerCenter = GetAveragePoint(positions);
                            Log.Warn($"Danger center {dangerCenter}");
                            double escapeAngle = GetAngleBetweenPoints(dangerCenter, LokiPoe.Me.Position.ToVector2());
                            Vector2i newPosition = CalcSafePositionDanger(escapeAngle, dangerRadius+2);
                            Log.Warn($"Safe position {newPosition}");
                            if (newPosition != LokiPoe.Me.Position)
                            {

                                //PlayerMoverManager.MoveTowards(newPosition);// Does not seem to work when the character is busy.
                                //if (movement)
                                //{
                                //    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(movementskill, false, newPosition, false);

                                //    if (err1 != LokiPoe.InGameState.UseResult.None)
                                //    {
                                //        return LogicResult.Unprovided;
                                //    }
                                //}
                                
                                //Log.InfoFormat("[DangerDodger] Kiting towards a safer position. CurrentPosition: [{0}], NewPosition: [{1}]", LokiPoe.Me.Position, newPosition);
                                if (_witheringStepSlot != -1)
                                {
                                    var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                                    if (skill.CanUse())
                                    {
                                        var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                                        if (err1 != LokiPoe.InGameState.UseResult.None)
                                        {
                                            return LogicResult.Unprovided;
                                        }
                                    }
                                }
                                PlayerMoverManager.Current.MoveTowards(newPosition);
                                //return LogicResult.Provided;
                            }
                        }
                    }
                }
                #endregion
                
                    if (bestTarget.HasCurrentAction && (bestTarget.Rarity == Rarity.Unique))
                    {
                        if (bestTarget.CurrentAction != null && bestTarget.CurrentAction.Skill != null)
                            await Evading(bestTarget);
                    }
                    #region defaultDodge
                    if (bestTarget.HasCurrentAction && (bestTarget.Rarity != Rarity.Unique))
                    {
                        double escapeAngle1 = GetAngleBetweenPoints(bestTarget.CurrentAction.Destination.ToVector2(),
                            LokiPoe.Me.Position.ToVector2());
                        Vector2i point2 = GetPointOnCircle(bestTarget.Position.X, bestTarget.Position.Y, escapeAngle1,
                            LokiPoe.Random.Next(20, 33));
                        //if (ExilePather.IsWalkable(point2))
                        //{
                        //Log.Debug($"Where we going... {point2}");
                        if (_witheringStepSlot != -1)
                        {
                            var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                            if (skill.CanUse())
                            {
                                var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                                if (err1 == LokiPoe.InGameState.UseResult.None)
                                {
                                    return LogicResult.Unprovided;
                                }
                            }
                        }
                        Move.Towards(point2,"Where we going...");
                        //}
                    }
                    #endregion

                    //}
                    //else
                    //{
                    //    var randomPos = LokiPoe.Me.Position + new Vector2i(LokiPoe.Random.Next(-5, 5), LokiPoe.Random.Next(-5, 5));
                    //    MouseManager.SetMousePosition(randomPos);
                    //    MouseManager.ClickRMB();
                    //    //var err = LokiPoe.InGameState.SkillBarHud.BeginUseAt(slot, aip, randomPos);
                    //    //if (err != LokiPoe.InGameState.UseResult.None)
                    //    //{
                    //    //    Log.WarnFormat("[Logic] BeginUseAt returned {0}.", err);
                    //    //}
                    //
                    bestTargets = CombatTargeting.Targets<Monster>();
                    bestTarget = bestTargets.FirstOrDefault();
                    skillk = LokiPoe.InGameState.SkillBarHud.Slot(_vaalBlightSlot);
                    skill1 = LokiPoe.InGameState.SkillBarHud.Slot(_vaalDetonateDeadSlot);
                    //_needIgnore = false;
                    foreach (var target in bestTargets)
                    {
                        if (NumberOfMobsNear(target, 20) >= max || target.Rarity == Rarity.Unique)
                        {
                            max = NumberOfMobsNear(target, 20);
                            if (!IsTemporaryIgnored(target.Id))
                                bestTarget = target;

                            if (target.Rarity == Rarity.Unique)
                            {
                                bestTarget = target;
                                break;
                            }
                        }
                    }
                    if (_witheringStepSlot != -1)
                    {
                        var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                        if (skill.CanUse())
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                                return LogicResult.Unprovided;
                            }
                        }
                    }
                    _needIgnore = false;
                    if (bestTarget != null)
                    {
                        if (!(bestTarget.Position.X <= 0 || bestTarget.Position.Y <= 0 ||
                              bestTarget.Position.X >= 10000 || bestTarget.Position.Y >= 10000))
                        {
                            if ((bestTarget.PathDistance() < 60) && NumberOfMobsBetween(LokiPoe.Me, bestTarget) < 40)
                            {
                                var p = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(bestTarget.Position,
                                    bestTarget.Distance + 12);
                                Move.Towards(p,"target");
                                _needIgnore = true;
                            }
                        }
                        else
                        {
                            //var p = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(cachedTargetPosition,
                            //    cachedTargetDistance + 15);
                            //if (!(p.X <= 0 || p.Y <= 0 ||
                            //      p.X >= 10000 || p.Y >= 10000))
                            //{
                            //    Move.Towards(p,"targeT");
                            //}
                            //else
                            //{
                            //    p = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(LokiPoe.MyPosition,
                            //        15);
                            //    if (!(p.X <= 0 || p.Y <= 0 ||
                            //          p.X >= 10000 || p.Y >= 10000))
                            //    {
                            //        Move.Towards(p,"targeTP");
                            //    }
                            //}
                            //await CombatAreaCache.Current.Explorer.Execute();
                        }
                    }
                    else
                    {
                        //var p = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(cachedTargetPosition,
                        //    cachedTargetDistance + 10);
                        //if (!(p.X <= 0 || p.Y <= 0 ||
                        //      p.X >= 10000 || p.Y >= 10000))
                        //{
                        //    Move.Towards(p,"targeT");
                        //}
                        //else
                        //{
                        //    p = LokiPoe.MyPosition.GetPointAtDistanceAfterThis(LokiPoe.MyPosition,
                        //        15);
                        //    if (!(p.X <= 0 || p.Y <= 0 ||
                        //          p.X >= 10000 || p.Y >= 10000))
                        //    {
                        //        Move.Towards(p,"targeTP");
                        //    }
                        //}
                        //await CombatAreaCache.Current.Explorer.Execute();

                    }

                    //await CombatAreaCache.Current.Explorer.Execute();
                    //await Coroutines.FinishCurrentAction();
                }

                if (!_needIgnore)
                {
                    await CombatAreaCache.Current.Explorer.Execute();
                    //_needIgnore = false;
                }

                return LogicResult.Provided;
            }
            return LogicResult.Unprovided;
        }

        public static async Task<bool> Evading(Monster m)
        {
            if (m.Name.Contains("Omniphobia"))
            {
                if (!m.CurrentAction.Skill.InternalName.ContainsIgnorecase("dash"))
                {
                    again:
                    double escapeAngle1 = GetAngleBetweenPoints(m.CurrentAction.Destination.ToVector2(),
                        LokiPoe.Me.Position.ToVector2());
                    Vector2i point2 = GetPointOnCircle(m.Position.X, m.Position.Y, escapeAngle1,
                        LokiPoe.Random.Next(15, 20));
                    if (point2.Distance(m.CurrentAction.Destination) <= 11)
                        goto again;
                    Log.Debug($"Where we going... {point2}");
                    if (_witheringStepSlot != -1)
                    {
                        var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                        if (skill.CanUse())
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                                return false;
                            }
                        }
                    }

                    PlayerMoverManager.Current.MoveTowards(point2);
                    return true;
                }
                else
                {
                    again:
                    double escapeAngle1 = GetAngleBetweenPoints(m.CurrentAction.Destination.ToVector2(),
                        LokiPoe.Me.Position.ToVector2());
                    Vector2i point2 = GetPointOnCircle(m.Position.X, m.Position.Y, escapeAngle1,
                        LokiPoe.Random.Next(21, 31));
                    if (point2.Distance(m.CurrentAction.Destination) <= 15)
                        goto again;
                    Log.Debug($"Where we going... {point2}");
                    if (_witheringStepSlot != -1)
                    {
                        var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                        if (skill.CanUse())
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                                return false;
                            }
                        }
                    }

                    if (!PlayerMoverManager.Current.MoveTowards(point2))
                    {
                        var skill = LokiPoe.InGameState.SkillBarHud.Slot(6);
                        if (skill.CanUse())
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.Use(6, true, false);
                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                                return false;
                            }
                        }
                        return true;
                    }
                    return true;
                }
            }

            if (m.Name.Contains("Kosis"))
            {
                if (m.CurrentAction.Skill.InternalName.Contains("teleport"))
                {
                    again:
                    double escapeAngle1 = GetAngleBetweenPoints(m.CurrentAction.Destination.ToVector2(),
                        LokiPoe.Me.Position.ToVector2());
                    Vector2i point2 = GetPointOnCircle(m.Position.X, m.Position.Y, escapeAngle1,
                        LokiPoe.Random.Next(30, 35));
                    if (point2.Distance(m.CurrentAction.Destination) <= 15)
                        goto again;
                    Log.Debug($"Where we going... {point2}");
                    if (_witheringStepSlot != -1)
                    {
                        var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                        if (skill.CanUse())
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                                return false;
                            }
                        }
                    }

                    if (!PlayerMoverManager.Current.MoveTowards(point2))
                    {
                        var skill = LokiPoe.InGameState.SkillBarHud.Slot(6);
                        if (skill.CanUse())
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.Use(6, true, false);
                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                                return false;
                            }
                        }
                        return true;
                    }
                    return true;
                }
                else
                {
                    GlobalLog.Warn(m.CurrentAction.Skill.InternalName);
                    GlobalLog.Warn(m.CurrentAction.Skill.Name);
                    again:
                    double escapeAngle1 = GetAngleBetweenPoints(m.CurrentAction.Destination.ToVector2(),
                        LokiPoe.Me.Position.ToVector2());
                    Vector2i point2 = GetPointOnCircle(m.Position.X, m.Position.Y, escapeAngle1,
                        LokiPoe.Random.Next(15, 20));
                    if (point2.Distance(m.CurrentAction.Destination) <= 11)
                        goto again;
                    Log.Debug($"Where we going... {point2}");
                    if (_witheringStepSlot != -1)
                    {
                        var skill = LokiPoe.InGameState.SkillBarHud.Slot(_witheringStepSlot);
                        if (skill.CanUse())
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.Use(_witheringStepSlot, false, false);
                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                                return false;
                            }
                        }
                    }

                    PlayerMoverManager.Current.MoveTowards(point2);
                    return true;
                }
            }
            return true;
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
                DDRoutineSettings.Instance.CombatRange = range;
                Log.Info($"[ExampleRoutine] Combat range is set to {range}");
                return MessageResult.Processed;
            }
            if (message.Id == "GetCombatRange")
            {
                message.AddOutput(this, DDRoutineSettings.Instance.CombatRange);
                return MessageResult.Processed;
            }
            return MessageResult.Unprocessed;
        }

        public static double GetAngleBetweenPoints(Vector2 pt1, Vector2 pt2)
        {
            return Math.Atan2(pt2.Y - pt1.Y, pt2.X - pt1.X);
        }

        public static Vector2 GetAveragePoint(List<Vector2> pts)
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

        public static Vector2i CalcSafePositionFar(double escapeAngle, int safeDistance)
        {
            Vector2i result = new Vector2i();
            for (int angleModificator = 16; angleModificator < 20; angleModificator++)
            {
                //We prioritize a route as close to our escape angle as possible
                double angle = escapeAngle + (Math.Ceiling((double)angleModificator / 2) * 0.174533 * (angleModificator % 2 == 0 ? 1 : -1));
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

        public static Vector2i CalcSafePositionDanger(double escapeAngle, int safeDistance)
        {
            Vector2i result = new Vector2i();
            for (int angleModificator = 0; angleModificator < 36; angleModificator++)
            {
                //We prioritize a route as close to our escape angle as possible
                double angle = escapeAngle + (Math.Ceiling((double)angleModificator / 2) * 0.174533 * (angleModificator % 2 == 0 ? 1 : -1));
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

        public void Start()
        {

            _needsUpdate = true;
            if (DDRoutineSettings.Instance.SingleTargetMeleeSlot == -1 &&
                DDRoutineSettings.Instance.SingleTargetRangedSlot == -1 &&
                DDRoutineSettings.Instance.AoeMeleeSlot == -1 &&
                DDRoutineSettings.Instance.AoeRangedSlot == -1 &&
                DDRoutineSettings.Instance.FallbackSlot == -1
            )
            {
                Log.ErrorFormat(
                    "[Start] Please configure the ExampleRoutine settings (Settings -> ExampleRoutine) before starting!");
                BotManager.Stop();
            }
        }

        private bool IsCastableHelper(DreamPoeBot.Loki.RemoteMemoryObjects.Skill skill)
        {
            return skill != null && skill.IsCastable && !skill.IsTrap && !skill.IsMine;
        }

        private bool IsAuraName(string name)
        {
            var auraNames = new string[]
            {
                "Anger", "Clarity", "Determination", "Discipline", "Grace", "Haste", "Hatred", "Purity of Elements",
                "Purity of Fire", "Purity of Ice", "Purity of Lightning", "Vitality", "Wrath", "Envy" ,"Skitterbots",
                "Herald Of Agony", "Tempest Shield"
            };

            return auraNames.Contains(name);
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
                _witheringStepSlot = -1;
                _detonateDeadSlot = -1;
                _desecrateSlot = -1;
                _vaalDetonateDeadSlot = -1;
                _vaalBlightSlot = -1;
                //_vaalGraceSlot = -1;

                var wss = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.InternalName == "Slither");
                if (IsCastableHelper(wss))
                {
                    _witheringStepSlot = wss.Slot;
                }

                var dd = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.InternalName == "DetonateDeadNew");
                if (IsCastableHelper(dd))
                {
                    _detonateDeadSlot = dd.Slot;
                }

                var ds = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.InternalName == "Desecrate");
                if (IsCastableHelper(ds))
                {
                    _desecrateSlot = ds.Slot;
                }

                var vdd = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.InternalName == "RepeatingVaalDetonateDead");
                if (IsCastableHelper(vdd))
                {
                    _vaalDetonateDeadSlot = vdd.Slot;
                }

                var vb = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.InternalName == "VaalBlight");
                if (IsCastableHelper(vb))
                {
                    _vaalBlightSlot = vb.Slot;
                }
                //add later
                //var vgs = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.InternalName == "Focus");
                //if (IsCastableHelper(fs))
                //{
                //    _vaalGraceSlot = vgs.Slot;
                //}

                _needsUpdate = false;
            }
        }

        // List of Routine specific Members and Methods:
        private static readonly ILog Log = Logger.GetLoggerInstanceForType();
        private int _currentLeashRange = -1;
        
        private bool _needsUpdate;

        private static int _witheringStepSlot = -1;
        private int _detonateDeadSlot = -1;
        private int _desecrateSlot = -1;
        private int _vaalDetonateDeadSlot = -1;
        private int _vaalBlightSlot = -1;

        //add later
        //private int _vaalGraceSlot = -1;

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
        private readonly string[] _aurasToIgnore = new[]
        {
            "shrine_godmode", // Ignore any mob near Divine Shrine
            "bloodlines_invulnerable", // Ignore Phylacteral Link
            "god_mode", // Ignore Animated Guardian
            "bloodlines_necrovigil",
        };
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
                        if (item.AnyMetadataFlags(MetadataFlags.Claws, MetadataFlags.OneHandAxes, MetadataFlags.OneHandMaces,
                            MetadataFlags.OneHandSwords, MetadataFlags.OneHandThrustingSwords, MetadataFlags.TwoHandAxes,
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
                        MetadataFlags.TwoHandMaces, MetadataFlags.TwoHandSwords, MetadataFlags.Daggers, MetadataFlags.Staves))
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
        private Monster BestDeadTarget(Monster monster)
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
                        //if (_corpseSkillBlacklist[corpse.Id].Any(x => x == skillId))
                        continue;
                    }
                    if (corpse.Components.PositionedComponent == null) continue;
                    if (!corpse.IsActiveDead) continue;
                    if (corpse.Rarity == Rarity.Unique) continue;
                    if (!corpse.CorpseUsable) continue;
                    if (corpse.Distance >= 35) continue;
                    if (!ExilePather.CanObjectSee(LokiPoe.Me, corpse)) continue;
                    if (ExilePather.PathDistance(myPos, corpse.Position) >= 40) continue;
                    if (ExilePather.PathDistance(monster.Position,corpse.Position) > 15) continue;

                    monsters.Add(corpse);
                }
                catch (Exception)
                {
                    GlobalLog.Debug("Error in DDroutine");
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
            if (DDRoutineSettings.Instance.SkipShrines)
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
            if ((NumberOfMobsBetween(LokiPoe.Me, shrine, 5, true) < 5 && NumberOfMobsNear(LokiPoe.Me, 20) < 3) || skellyOverride)
            {
                var myPos = LokiPoe.MyPosition;

                var pos = ExilePather.FastWalkablePositionFor(shrine);

                // We need to filter out based on pathfinding, since otherwise, a large gap will lockup the bot.
                var pathDistance = ExilePather.PathDistance(myPos, pos);

                Log.DebugFormat("[HandleShrines] Now moving towards the Shrine {0} [pathPos: {1} pathDis: {2}].", shrine.Id, pos,
                    pathDistance);

                if (pathDistance > 50)
                {
                    Log.DebugFormat("[HandleShrines] Not attempting to move towards Shrine [{0}] because the path distance is: {1}.",
                        shrine.Id, pathDistance);
                    return false;
                }

                // We're in distance when we're sure we're close to the position, but also that the path we need to take to the position
                // isn't too much further. This prevents problems with things on higher ground when we are on lower, and vice-versa.
                var inDistance = myPos.Distance(pos) < 20 && pathDistance < 25;
                if (inDistance)
                {
                    Log.DebugFormat("[HandleShrines] Now attempting to interact with the Shrine {0}.", shrine.Id);

                    await Coroutines.FinishCurrentAction();

                    await Coroutines.InteractWith(shrine);

                    _shrineTries[shrine.Id]++;
                }
                else
                {
                    LokiPoe.ProcessHookManager.ClearAllKeyStates();
                    if (!PlayerMoverManager.Current.MoveTowards(pos))
                    {
                        Log.ErrorFormat("[HandleShrines] MoveTowards failed for {0}.", pos);

                        Blacklist.Add(shrine.Id, TimeSpan.FromHours(1), "Could not move towards the shrine.");

                        await Coroutines.FinishCurrentAction();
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
                await Coroutine.Sleep(16);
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
                await Coroutine.Sleep(16);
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
                if (m.Distance > (_currentLeashRange != -1 ? _currentLeashRange : DDRoutineSettings.Instance.CombatRange))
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

                if (m.Name.Contains("Hatred"))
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
                        (dom.Components.TransitionableComponent.Flag1 == 6 || dom.Components.TransitionableComponent.Flag1 == 5))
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

            //if (m.IsTargetingMe)
            //{
            //	weight += 20;
            //}

            weight -= m.Distance;// 2;

            if (m.Rarity == Rarity.Magic)
            {
                weight += 25;
            }
            else if (m.Rarity == Rarity.Rare)
            {
                weight += 25;
            }
            else if (m.Rarity == Rarity.Unique)
            {
                weight += 500;
            }

            if (m.Name.Contains("Kosis"))
            {
                weight += 500;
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
                weight += 100;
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
            if (m.IsActive && (m.Name == "Crackling Essence" || m.Name == "Freezing Essence" || m.Name == "Burning Essence"))
            {
                weight += 1000;
            }
            if (m.IsActive && (m.Name == "Font of Elements" || m.Name == "Font of Fragility" || m.Name == "Font of Lethargy"))
            {
                weight += 1000;
            }
            if (m.IsActive && (m.Name == "Steel-Imbued Gargoyle" || m.Name == "Granite-Imbued Gargoyle" || m.Name == "Quicksilver-Imbued Gargoyle"))
            {
                weight += 1000;
            }
            if (m.IsActive && (m.Name == "Lieutenant of Rage" || m.Name == "Lieutenant of the Bow" || m.Name == "Lieutenant of the Mace"))
            {
                weight += 1000;
            }
            if (m.IsActive && (m.Name == "Threshold of Wrath" || m.Name == "Threshold of Hatred" || m.Name == "Threshold of Anger"))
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
                var ritualLight = LokiPoe.ObjectManager.Objects.Find(o => o.Metadata.Contains("RitualRuneInteractable"));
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
		public static int NumberOfMobsBetween(NetworkObject start, NetworkObject end, int distanceFromPoint = 5, bool dontLeaveFrame = false)
        {
            // More lightweight check to just get an idea of what is around us, rather than the heavy IsActive.
            var mobPositions =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile).Select(m => m.Position).ToList();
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
        public static bool ClosedDoorBetween(NetworkObject start, NetworkObject end, int distanceFromPoint = 10, int stride = 10, bool dontLeaveFrame = false)
        {
            return ClosedDoorBetween(start.Position, end.Position, distanceFromPoint, stride, dontLeaveFrame);
        }
        public static bool ClosedDoorBetween(Entity start, NetworkObject end, int distanceFromPoint = 10, int stride = 10, bool dontLeaveFrame = false)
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
        public static bool ClosedDoorBetween(NetworkObject start, Vector2i end, int distanceFromPoint = 10, int stride = 10, bool dontLeaveFrame = false)
        {
            return ClosedDoorBetween(start.Position, end, distanceFromPoint, stride, dontLeaveFrame);
        }
        public static bool ClosedDoorBetween(Entity start, Vector2i end, int distanceFromPoint = 10, int stride = 10, bool dontLeaveFrame = false)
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
        public static bool ClosedDoorBetween(Vector2i start, NetworkObject end, int distanceFromPoint = 10, int stride = 10, bool dontLeaveFrame = false)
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
        public static bool ClosedDoorBetween(Vector2i start, Vector2i end, int distanceFromPoint = 10, int stride = 10, bool dontLeaveFrame = false)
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
        private static int NumberOfMobsNear(NetworkObject target, float distance, bool dead = false)
        {
            var mpos = target.Position;

            var mobPositions =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile && d.Id != target.Id).Select(m => m.Position).ToList();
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

        private static void IgnoreMobsNear(NetworkObject target, float distance, bool dead = false)
        {
            var mpos = target.Position;

            var mobs =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile /*&& d.Id != target.Id*/)/*.Select(m => m.Position)*/.ToList();
            if (!mobs.Any())
                return;

            //var curCount = 0;

            foreach (var mob in mobs)
            {
                if ((mob.Position.Distance(mpos) < distance)&&(mob.Rarity != Rarity.Unique) && !IsTemporaryIgnored(mob.Id))
                {
                    TemporaryIgnore(mob.Id);
                }
            }

        }

        private static int NumberOfMobsNear(Entity target, float distance, bool dead = false)
        {
            var mpos = target.Position;

            var mobPositions =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile && d.Id != target.Id).Select(m => m.Position).ToList();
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
        public static int NumberOfMobsBetween(Entity start, NetworkObject end, int distanceFromPoint = 5, bool dontLeaveFrame = false)
        {
            // More lightweight check to just get an idea of what is around us, rather than the heavy IsActive.
            var mobPositions =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile).Select(m => m.Position).ToList();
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
        private static KeyValuePair<int, Rarity> NumberOfMobsNearAndRarity(NetworkObject target, float distance, bool dead = false)
        {
            var mpos = target.Position;

            var mobs =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile && d.Id != target.Id).Select(m => new { m.Position, m.Rarity }).ToList();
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
        private static KeyValuePair<int, Rarity> NumberOfMobsNearAndRarity(Entity target, float distance, bool dead = false)
        {
            var mpos = target.Position;

            var mobs =
                LokiPoe.ObjectManager.GetObjectsByType<Monster>().Where(d => d.IsAliveHostile && d.Id != target.Id).Select(m => new { m.Position, m.Rarity }).ToList();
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
                    if (DDRoutineSettings.Instance.AoeMeleeSlot != -1)
                    {
                        _slot = EnsurceCast(DDRoutineSettings.Instance.AoeMeleeSlot);
                    }
                    if (_slot == -1)
                    {
                        if (DDRoutineSettings.Instance.SingleTargetMeleeSlot != -1)
                        {
                            _slot = EnsurceCast(DDRoutineSettings.Instance.SingleTargetMeleeSlot);
                        }
                        if (_slot == -1)
                        {
                            if (DDRoutineSettings.Instance.AoeRangedSlot != -1)
                            {
                                _melee = false;
                                _slot = EnsurceCast(DDRoutineSettings.Instance.AoeRangedSlot);
                            }
                            if (_slot == -1)
                            {
                                if (DDRoutineSettings.Instance.SingleTargetRangedSlot != -1)
                                {
                                    _melee = false;
                                    _slot = EnsurceCast(DDRoutineSettings.Instance.SingleTargetRangedSlot);
                                }
                            }
                        }
                    }
                }
                else
                {
                    if (DDRoutineSettings.Instance.AoeRangedSlot != -1)
                    {
                        _slot = EnsurceCast(DDRoutineSettings.Instance.AoeRangedSlot);
                    }
                    if (_slot == -1)
                    {
                        if (DDRoutineSettings.Instance.SingleTargetRangedSlot != -1)
                        {
                            _slot = EnsurceCast(DDRoutineSettings.Instance.SingleTargetRangedSlot);
                        }
                        if (_slot == -1)
                        {
                            if (DDRoutineSettings.Instance.AoeMeleeSlot != -1)
                            {
                                _melee = true;
                                _slot = EnsurceCast(DDRoutineSettings.Instance.AoeMeleeSlot);
                            }
                            if (_slot == -1)
                            {
                                if (DDRoutineSettings.Instance.SingleTargetMeleeSlot != -1)
                                {
                                    _melee = true;
                                    _slot = EnsurceCast(DDRoutineSettings.Instance.SingleTargetMeleeSlot);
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
                    if (DDRoutineSettings.Instance.SingleTargetMeleeSlot != -1)
                    {
                        _slot = EnsurceCast(DDRoutineSettings.Instance.SingleTargetMeleeSlot);
                    }
                    if (_slot == -1)
                    {
                        if (DDRoutineSettings.Instance.AoeMeleeSlot != -1)
                        {
                            _slot = EnsurceCast(DDRoutineSettings.Instance.AoeMeleeSlot);
                        }
                        if (_slot == -1)
                        {
                            if (DDRoutineSettings.Instance.SingleTargetRangedSlot != -1)
                            {
                                _melee = false;
                                _slot = EnsurceCast(DDRoutineSettings.Instance.SingleTargetRangedSlot);
                            }
                            if (_slot == -1)
                            {
                                if (DDRoutineSettings.Instance.AoeRangedSlot != -1)
                                {
                                    _melee = false;
                                    _slot = EnsurceCast(DDRoutineSettings.Instance.AoeRangedSlot);
                                }
                            }
                        }
                    }
                }
                else
                {
                    if (DDRoutineSettings.Instance.SingleTargetRangedSlot != -1)
                    {
                        _slot = EnsurceCast(DDRoutineSettings.Instance.SingleTargetRangedSlot);
                    }
                    if (_slot == -1)
                    {
                        if (DDRoutineSettings.Instance.AoeRangedSlot != -1)
                        {
                            _slot = EnsurceCast(DDRoutineSettings.Instance.AoeRangedSlot);
                        }
                        if (_slot == -1)
                        {
                            if (DDRoutineSettings.Instance.SingleTargetMeleeSlot != -1)
                            {
                                _melee = true;
                                _slot = EnsurceCast(DDRoutineSettings.Instance.SingleTargetMeleeSlot);
                            }
                            if (_slot == -1)
                            {
                                if (DDRoutineSettings.Instance.AoeMeleeSlot != -1)
                                {
                                    _melee = true;
                                    _slot = EnsurceCast(DDRoutineSettings.Instance.AoeMeleeSlot);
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

            _exposedSettings.Add("GetLeash", param =>
            {
                return _currentLeashRange;
            });

            // Automatically handle all settings

            PropertyInfo[] properties = typeof(DDRoutineSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance);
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
                    p.SetValue(DDRoutineSettings.Instance, param[0]);
                    return null;
                });

                _exposedSettings.Add("Get" + p.Name, param =>
                {
                    return p.GetValue(DDRoutineSettings.Instance);
                });
            }
        }
	}
}
