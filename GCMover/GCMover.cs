using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;
using AllForOne.SimpleEXtensions;
using DreamPoeBot.BotFramework;
using DreamPoeBot.Common;
using log4net;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Bot.Pathfinding;
using DreamPoeBot.Loki.Common;
using DreamPoeBot.Loki.Game;
using Logger = DreamPoeBot.Loki.Common.Logger;
using AllForOne.SimpleEXtensions.CachedObjects;
using DreamPoeBot.Loki.Game.Objects;

namespace AllForOne.GCMover
{
    public class GCMover : IPlayerMover
    {
        public static readonly ILog Log = Logger.GetLoggerInstanceForType();

        private GCMoverGui _gui;

        private bool _useForceAdjustments;
        
        private bool _useAct3TownAdjustments;

        private PathfindingCommand _cmd;

        private static TaskManager _botTaskManager;

        private readonly Stopwatch _pathRefreshSw = new Stopwatch();

        private Vector2i _cachedPosition = Vector2i.Zero;

        private static readonly List<Vector2i> BlacklistedLocations = new List<Vector2i>();

        private LokiPoe.TerrainDataEntry[,] _tgts;
        
        private uint _tgtSeed;

        private const int BEACON_COOLDOWN = 1000;
        private const int SUICIDE_COOLDOWN = 1000;
        private const int SCAN_RADIUS = 60;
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
            { "/super_blackhole/rig", 15},
            { "/Hydra/frost_bolt/projectile.ao", 10}
        };

        private LokiPoe.TerrainDataEntry TgtUnderPlayer
        {
            get
            {
                var myPos = LokiPoe.LocalData.MyPosition;
                return _tgts[myPos.X / 23, myPos.Y / 23];
            }
        }

        /// <summary> The name of the plugin. </summary>
        public string Name => "GCMover";

        /// <summary> The description of the plugin. </summary>
        public string Description => "An example of IPlayerMover for Cycloner GC.";

        /// <summary>The author of the plugin.</summary>
        public string Author => "Bibus";

        /// <summary>The version of the plugin.</summary>
        public string Version => "1.0";

        /// <summary>Initializes this object.</summary>
        public void Initialize()
        {
        }
        /// <summary>Deinitializes this object. This is called when the object is being unloaded from the bot.</summary>
        public void Deinitialize()
        {
        }
        public JsonSettings Settings
        {
            get { return GCMoverSettings.Instance; }
        }

        /// <summary> The plugin's settings control. This will be added to the DreamPoeBot Settings tab.</summary>
        public UserControl Control
        {
            get { return (_gui ?? (_gui = new GCMoverGui())); }
        }
        /// <summary> The mover start callback. Do any initialization here. </summary>
        public void Start()
        {

        }
        /// <summary> The mover tick callback. Do any update logic here. </summary>
        public void Tick()
        {
            if (!LokiPoe.IsInGame)
                return;

            var cwa = LokiPoe.CurrentWorldArea;

            if (cwa.IsCombatArea && GCMoverSettings.Instance.ForceAdjustCombatAreas || GCMoverSettings.Instance.ForcedAdjustmentAreas.Any(e => e.Value.Equals(cwa.Name, StringComparison.OrdinalIgnoreCase)))
            {
                _useForceAdjustments = true;
            }
            else
            {
                _useForceAdjustments = false;
            }

            if (cwa.IsTown && cwa.Act == 3)
            {
                _useAct3TownAdjustments = true;
            }
            else
            {
                _useAct3TownAdjustments = false;
            }
        }
        /// <summary> The mover stop callback. Do any pre-dispose cleanup here. </summary>
        public void Stop()
        {
        }
        /// <summary>
        /// Implements the ability to handle a logic passed through the system.
        /// </summary>
        /// <param name="logic">The logic to be processed.</param>
        /// <returns>A LogicResult that describes the result..</returns>
        public async Task<LogicResult> Logic(Logic logic)
        {
            return LogicResult.Unprovided;
        }
        /// <summary>
        /// Implements logic to handle a message passed through the system.
        /// </summary>
        /// <param name="message">The message to be processed.</param>
        /// <returns>A tuple of a MessageResult and object.</returns>
        public MessageResult Message(Message message)
        {
            return MessageResult.Unprocessed;
        }
        /// <summary>Returns a string that represents the current object.</summary>
        /// <returns>A string that represents the current object.</returns>
        public override string ToString()
        {
            return Name + ": " + Description;
        }
        /// <summary>
        /// Returns the player mover's current PathfindingCommand being used.
        /// </summary>
        public PathfindingCommand CurrentCommand => _cmd;

        #region Override of IMover

        /// <summary>
        /// Attempts to move towards a position. This function will perform pathfinding logic and take into consideration move distance
        /// to try and smoothly move towards a point.
        /// </summary>
        /// <param name="position">The position to move towards.</param>
        /// <param name="user">A user object passed.</param>
        /// <returns>true if the position was moved towards, and false if there was a pathfinding error.</returns>
        public bool MoveTowards(Vector2i position, params dynamic[] user)
        {
            var myPosition = LokiPoe.MyPosition;

            if (_cmd == null || // No command yet
                _cmd.Path == null ||
                _cmd.EndPoint != position || // Moving to a new position
                LokiPoe.CurrentWorldArea.IsTown || // In town, always generate new paths
                (_pathRefreshSw.IsRunning && _pathRefreshSw.ElapsedMilliseconds > GCMoverSettings.Instance.PathRefreshRateMs) || // New paths on interval
                _cmd.Path.Count <= 2 || // Not enough points
                _cmd.Path.All(p => myPosition.Distance(p) > 7))
            // Try and find a better path to follow since we're off course
            {
                _cmd = new PathfindingCommand(myPosition, position, 3, GCMoverSettings.Instance.AvoidWallHugging);
                if (!ExilePather.FindPath(ref _cmd))
                {
                    _pathRefreshSw.Restart();
                    Log.ErrorFormat("[Alcor75PlayerMoverSettings.MoveTowards] ExilePather.FindPath failed from {0} to {1}.",
                        myPosition, position);
                    return false;
                }
                _pathRefreshSw.Restart();
            }
            var canUseMoveSkill = true;

            IEnumerable<CachedNetworkObject> surroundingObjects;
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
                }

                return false;
            });
            //var pools = surroundingObjects.Where(o =>
            //{
            //    foreach (var variable in Threats.Keys)
            //    {
            //        if(o.AnimatedPropertiesMetadata.ContainsIgnorecase(variable))
            //            return true;
            //    }

            //    return false;
            //});
            var cwa = LokiPoe.CurrentWorldArea;
            var specialMoveRange = GCMoverSettings.Instance.MoveRange;
            if (cwa.IsTown)
                specialMoveRange = 19;
            if (cwa.IsTown && cwa.Act == 3)
                specialMoveRange = 15;
            if (cwa.Id == "Labyrinth_Airlock")//Aspirant's Plaza
                specialMoveRange = 15;
            while (_cmd.Path.Count > 1)
            {
                if (BlacklistedLocations.Contains(_cmd.Path[0]) ||
                    ExilePather.PathDistance(_cmd.Path[0], myPosition) < specialMoveRange)
                {
                    _cmd.Path.RemoveAt(0);
                }
                else
                {
                    break;
                }
            }
            var point = _cmd.Path[0];

            point += new Vector2i(LokiPoe.Random.Next(-2, 3), LokiPoe.Random.Next(-2, 3));

            if (_useForceAdjustments)
            {
                var negX = 0;
                var posX = 0;

                var tmp1 = point;
                var tmp2 = point;

                for (var i = 0; i < 10; i++)
                {
                    tmp1.X--;
                    if (!ExilePather.IsWalkable(tmp1))
                    {
                        negX++;
                    }

                    tmp2.X++;
                    if (!ExilePather.IsWalkable(tmp2))
                    {
                        posX++;
                    }
                }

                if (negX > 5 && posX == 0)
                {
                    point.X += 10;
                    //Log.WarnFormat("[Alcor75PlayerMover.MoveTowards] X-Adjustments being made!");
                    _cmd.Path[0] = point;
                }
                else if (posX > 5 && negX == 0)
                {
                    point.X -= 10;
                   // Log.WarnFormat("[Alcor75PlayerMover.MoveTowards] X-Adjustments being made!");
                    _cmd.Path[0] = point;
                }

                var negY = 0;
                var posY = 0;

                tmp1 = point;
                tmp2 = point;

                for (var i = 0; i < 10; i++)
                {
                    tmp1.Y--;
                    if (!ExilePather.IsWalkable(tmp1))
                    {
                        negY++;
                    }

                    tmp2.Y++;
                    if (!ExilePather.IsWalkable(tmp2))
                    {
                        posY++;
                    }
                }

                if (negY > 5 && posY == 0)
                {
                    point.Y += 10;
                   // Log.WarnFormat("[Alcor75PlayerMover.MoveTowards] Y-Adjustments being made!");
                    _cmd.Path[0] = point;
                }
                else if (posY > 5 && negY == 0)
                {
                    point.Y -= 10;
                   // Log.WarnFormat("[Alcor75PlayerMover.MoveTowards] Y-Adjustments being made!");
                    _cmd.Path[0] = point;
                }
            }
            // Le sigh...
            if (_useAct3TownAdjustments)
            {
                var seed = LokiPoe.LocalData.AreaHash;
                if (_tgtSeed != seed || _tgts == null)
                {
                    Log.InfoFormat("[Alcor75PlayerMover.MoveTowards] Now building TGT info.");
                    _tgts = LokiPoe.TerrainData.TgtEntries;
                    _tgtSeed = seed;
                }
                if (TgtUnderPlayer.TgtName.Equals("Art/Models/Terrain/Act3Town/Act3_town_01_01_c16r7.tgt"))
                {
                    Log.InfoFormat("[Alcor75PlayerMover.MoveTowards] Act 3 Town force adjustment being made!");
                    point.Y += 5;
                }
            }
            //used to check if there are objects on path
            var pathCheck = ExilePather.Raycast(myPosition, point, out var hitPoint);
            if (!pathCheck)
            {
                BlacklistedLocations.Add(point);
                BlacklistedLocations.Add(hitPoint);
            }

            if (dangerousObjects.Any())
            {
                var nearestThreat = dangerousObjects.ClosestN();
                    if (nearestThreat != null && nearestThreat.Distance <= 70)
                    {
                        foreach (var VARIABLE in Threats)
                        {
                            if (nearestThreat.Metadata.ContainsIgnorecase(VARIABLE.Key))
                                dangerRadius = VARIABLE.Value;
                            if (nearestThreat.AnimatedPropertiesMetadata.ContainsIgnorecase(VARIABLE.Key))
                                dangerRadius = VARIABLE.Value;
                        }
                        Log.Warn("[GCMOVER] " +
                                 $"Name: {nearestThreat.Name}, " +
                                 $"Metadata: {nearestThreat.Metadata}, " +
                                 $"Position: {nearestThreat.Position}, " +
                                 $"Safe Distance: {dangerRadius}");
                        if (nearestThreat.Distance <= dangerRadius)
                        {
                            List<Vector2> positions = dangerousObjects.Select(o => o.Position.ToVector2()).ToList();
                            Vector2 dangerCenter = getAveragePoint(positions);
                            Log.Warn($"Danger center {dangerCenter}");
                            double escapeAngle = GetAngleBetweenPoints(dangerCenter, LokiPoe.Me.Position.ToVector2());
                            Vector2i newPosition = CalcSafePositionDanger(escapeAngle, dangerRadius+3);
                            Log.Warn($"Safe position {newPosition}");
                            if (newPosition != LokiPoe.Me.Position)
                            {
                                //PlayerMoverManager.MoveTowards(newPosition);// Does not seem to work when the character is busy.
                                var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, newPosition, false);

                                if (err1 != LokiPoe.InGameState.UseResult.None)
                                {
                                }

                                point = newPosition;
                                //Log.InfoFormat("[DangerDodger] Kiting towards a safer position. CurrentPosition: [{0}], NewPosition: [{1}]", LokiPoe.Me.Position, newPosition);
                                //PlayerMoverManager.Current.MoveTowards(newPosition);
                            }
                        }
                    }
            }

            //if (pools.Any())
            //{
            //    var nearestPool = pools.ClosestN();
            //        if (nearestPool != null && nearestPool.Distance <= 40)
            //        {
            //            foreach (var VARIABLE in Threats)
            //            {
            //                if (nearestPool.AnimatedPropertiesMetadata.ContainsIgnorecase(VARIABLE.Key))
            //                    dangerRadius = VARIABLE.Value;
            //            }
            //            Log.Warn("[GCMOVER] " +
            //                     $"Name: {nearestPool.Name}, " +
            //                     $"Metadata: {nearestPool.Metadata}, " +
            //                     $"Position: {nearestPool.Position}, " +
            //                     $"Safe Distance: {dangerRadius}");
            //            if (nearestPool.Distance <= dangerRadius)
            //            {
            //                List<Vector2i> positions = pools.Select(o => o.Position).ToList();
            //                foreach (var VARIABLE in positions)
            //                {
            //                    ExilePather.PolyPathfinder.AddObstacle(VARIABLE,dangerRadius);
            //                    ExilePather.PolyPathfinder.UpdateObstacles();
            //                }
            //                foreach (var varObstacle in ExilePather.PolyPathfinder.Obstacles)
            //                {
            //                    if (!positions.Contains(varObstacle.Key))
            //                    {
            //                        ExilePather.PolyPathfinder.RemoveObstacle(varObstacle.Key);
            //                    }
            //                }
            //                //Vector2 dangerCenter = GetAveragePoint(positions);
            //                //Log.Warn($"Danger center {dangerCenter}");
            //                //double escapeAngle = GetAngleBetweenPoints(dangerCenter, LokiPoe.Me.Position.ToVector2());
            //                //Vector2i newPosition = CalcSafePositionDanger(escapeAngle, dangerRadius+3);
            //                //Log.Warn($"Safe position {newPosition}");
            //                //if (newPosition != LokiPoe.Me.Position)
            //                //{
            //                //    //PlayerMoverManager.MoveTowards(newPosition);// Does not seem to work when the character is busy.
            //                //    var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, newPosition, false);

            //                //    if (err1 != LokiPoe.InGameState.UseResult.None)
            //                //    {
            //                //    }

            //                //    point = newPosition;
            //                //    //Log.InfoFormat("[DangerDodger] Kiting towards a safer position. CurrentPosition: [{0}], NewPosition: [{1}]", LokiPoe.Me.Position, newPosition);
            //                //    //PlayerMoverManager.Current.MoveTowards(newPosition);
            //                //}
            //            }
            //        }
            //}

            // check Act6/BeaconPayload, This is an example of how to check game Object and react to theyr state.
            if (LokiPoe.LocalData.WorldArea.Id == "2_6_14")
            {
                // If we're close by a fuel cart that is being moved, we don't want the CR to move away from it.
                // This is an ugly hack to solve a problem introduced in 3.1.0+.
                var fuelCarts = LokiPoe.ObjectManager.GetObjectsByMetadata("Metadata/QuestObjects/Act6/BeaconPayload").ToList();
                foreach (var fuelCart in fuelCarts)
                {
                    if (fuelCart.Components.TransitionableComponent.Flag1 == 1 && fuelCart.Distance < 30)
                    {
                        break;
                    }
                }
            }

            // Cache actual position, in case we have a stuck logic that can later use it...
            _cachedPosition = myPosition;

            return BasicMove(myPosition, point);
        }

        #endregion

        private static bool BasicMove(Vector2i myPosition, Vector2i point)
        {
            var move = LokiPoe.InGameState.SkillBarHud.Slot5;
            var submove = LokiPoe.InGameState.SkillBarHud.Slot8;
            string skillname = "";
            if (move == null)
            {
                Log.ErrorFormat("[Alcor75PlayerMover.MoveTowards] Please assign the \"Move\" skill to your skillbar, do not use mouse button, use q,w,e,r,t!");

                BotManager.Stop();

                return false;
            }


            //hack: to use basic move in hideout/town
            if (LokiPoe.LocalData.WorldArea.IsCombatArea)
            {
                move = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.InternalName == "CycloneChannelled" && s.IsOnSkillBar);
                skillname = "CycloneChannelled";
                if (submove.CanUse() && !submove.IsOnCooldown)
                {
                    var err1 = LokiPoe.InGameState.SkillBarHud.Use(submove.Slot, false, false);
                    if (err1 == LokiPoe.InGameState.UseResult.None)
                    {
                        //Log.Debug("Something went wrong...GC LOL");
                    }
                }
            }
            else
            {
                move = LokiPoe.InGameState.SkillBarHud.Skills.FirstOrDefault(s => s.Name == "Move" && s.IsOnSkillBar);
                skillname = "Move";
            }

            // In this example we check the current state of the key assigned to the move skill.
            if ( ((LokiPoe.ProcessHookManager.GetKeyState(move.BoundKeys.Last()) & 0x8000) != 0)
                &&
                LokiPoe.Me.HasCurrentAction && LokiPoe.Me.CurrentAction.Skill != null
                &&
                (LokiPoe.Me.CurrentAction.Skill.InternalName.Equals(skillname) || LokiPoe.Me.CurrentAction.Skill.InternalName.Equals("DoubleCry")))
            {
                // If the key is pressed, but next moving point is less that SingleUseDistance setted, we need to reset keys and press the move skill once.
                //if (myPosition.Distance(point) <= ExampleMoverSettings.Instance.SingleUseDistance)
                //{
                    //LokiPoe.ProcessHookManager.ClearAllKeyStates();
                    //LokiPoe.InGameState.SkillBarHud.BeginUseAt(move.Slots.Last(), false, point);
                    //Log.WarnFormat("FIRSTIF[SkillBarHud.UseAt] {0}", point);
                    MouseManager.SetMousePos("Alcor75PlayerMoverSettings.MoveTowards", point, true);
                    //Log.WarnFormat("FIRSTmovingonlymouse");
                //}
                //// Otherwise we just move the mouse to the next moving position, for a fast and smooth natural movement.
                //else
                //{
                //    MouseManager.SetMousePos("Alcor75PlayerMoverSettings.MoveTowards", point, false);



                //    Log.WarnFormat("FIRSTELSE");
                //}
            }
            else
            {

                /*If the key was not pressed, we clear all keys state(we newer know what keys other component might have pressed but for sure we now just want to move!)
                    Then decide if to perform a single key press of to press the key and keep it pressed based on next position distance and configuration.
                   LokiPoe.ProcessHookManager.ClearAllKeyStates();
                if (myPosition.Distance(point) <= ExampleMoverSettings.Instance.SingleUseDistance)
                {
                    LokiPoe.InGameState.SkillBarHud.BeginUseAt(move.Slots.Last(), false, point);
                    Log.WarnFormat("SECONDIF[SkillBarHud.UseAt] {0}", point);
                }
                else
                */
                LokiPoe.InGameState.SkillBarHud.BeginUseAt(move.Slots.Last(), false, point);
                //Log.WarnFormat("SECOND[BeginUseAt] {0}", point);

            }
            return true;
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

        public static bool ClosedDoorBetween(NetworkObject start, Vector2i end, int distanceFromPoint = 10, int stride = 10, bool dontLeaveFrame = false)
        {
            return ClosedDoorBetween(start.Position, end, distanceFromPoint, stride, dontLeaveFrame);
        }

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

        //private static TaskManager GetCurrentBotTaskManager()
        //{
        //    var bot = BotManager.Current;

        //    var msg = new Message("GetTaskManager");
        //    bot.Message(msg);
        //    var taskManager = msg.GetOutput<TaskManager>();

        //    return taskManager;
        //}
    }
}
