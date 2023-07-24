using System;
using System.Linq;
using System.Threading;
using DreamPoeBot.BotFramework;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.Objects;

namespace AllForOne.DefaultSkillPlayerMover.Helpers
{
    static class SkillsHelpers
    {
        public static bool CastWirlingBlade(int moveSkillSlot, Vector2i skillTargetPoint)
        {
            const string skillName = "Whirling Blades";
            var skill = LokiPoe.InGameState.SkillBarHud.Slot(moveSkillSlot);
            var castTime = skill.CastTime;
            LokiPoe.InGameState.UseResult useResult = LokiPoe.InGameState.UseResult.None;
            if ((LokiPoe.ProcessHookManager.GetKeyState(skill.BoundKeys.Last()) & 0x8000) != 0)
            {
                MouseManager.SetMousePos("Mover.Logic", skillTargetPoint, false);
            }
            else
                useResult = LokiPoe.InGameState.SkillBarHud.BeginUseAt(moveSkillSlot, false, skillTargetPoint);
            Thread.Sleep(castTime);
            if (useResult != LokiPoe.InGameState.UseResult.None)
            {
                DefaultSkillPlayerMover.Log.WarnFormat("[SkillPlayerMover-CastWirlingBlade] {0} UseAt returned {1}.", skillName, useResult);
                return false;
            }
            return true;
        }

        public static bool CastShieldCharge(int moveSkillSlot, Vector2i skillTargetPoint)
        {
            const string skillName = "Shield Charge";
            var skill = LokiPoe.InGameState.SkillBarHud.Slot(moveSkillSlot);
            var castTime = (int)Math.Round(skill.CastTime.TotalMilliseconds > 0 ? skill.CastTime.TotalMilliseconds / 3 : 0, 0);
            LokiPoe.InGameState.UseResult useResult = LokiPoe.InGameState.UseResult.None;
            if ((LokiPoe.ProcessHookManager.GetKeyState(skill.BoundKeys.Last()) & 0x8000) != 0)
            {
                MouseManager.SetMousePos("Mover.Logic", skillTargetPoint, false);
            }
            else
			{
				LokiPoe.ProcessHookManager.ClearAllKeyStates();
				useResult = LokiPoe.InGameState.SkillBarHud.BeginUseAt(moveSkillSlot, false, skillTargetPoint);
			}
            Thread.Sleep(castTime);
            if (useResult != LokiPoe.InGameState.UseResult.None)
            {
                DefaultSkillPlayerMover.Log.WarnFormat("[SkillPlayerMover-CastShieldCharge] {0} UseAt returned {1}.", skillName, useResult);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Use the movement skill at the given slot in an attempt to move toward the given position.
        /// In the case of Phase Run, Blink Arrow, and Lightning Warp, this is a multi-frame process that will internally break free of a framelock.
        /// </summary>
        /// <param name="skillSlot"></param>
        /// <param name="skillTargetPoint"></param>
        /// <returns>"true" if use of the given skill was successful, otherwise "false".</returns>
        public static bool UseSkillAwareMovementSkill(int skillSlot, Vector2i skillTargetPoint, Vector2i finalDestination, Vector2i myposition)
        {
            if (skillTargetPoint == Vector2i.Zero) return false;

            const string phaseRunSkillName = "Phase Run";
            const string blinkArrowSkillName = "Blink Arrow";
            const string lightningWarpSkillName = "Lightning Warp";
            const string bodyswapSkillName = "Bodyswap";

            var skill = LokiPoe.InGameState.SkillBarHud.Slot(skillSlot);
            var skillName = skill.Name;
			var castTime = skill.CastTime;
            if (skill.Name == phaseRunSkillName)
            {
                if (LokiPoe.Me.Auras.All(x => x.Name != phaseRunSkillName))
                {
                    DefaultSkillPlayerMover.Log.Debug($"[SkillPlayerMover:UseMovementSkill] Using skill {skill.Name} at position {skillTargetPoint}.");
                    LokiPoe.InGameState.SkillBarHud.Use(skillSlot, false);
                }

                return false;
            }

            //var inPlace = skill.Name == "Flame Dash" || skill.Name == lightningWarpSkillName;
            var inPlace = false;
            var maxRange = MoveHelper.GetSkillMaxRange(skillName);
            var myPosition = myposition;
            LokiPoe.InGameState.UseResult useResult = LokiPoe.InGameState.UseResult.None;
            if (LokiPoe.Me.HasCurrentAction && skillName != blinkArrowSkillName && skillName != lightningWarpSkillName && skillName != bodyswapSkillName && (LokiPoe.ProcessHookManager.GetKeyState(skill.BoundKeys.Last()) & 0x8000) != 0)//0x8000) != 0)
            {
                // If I'm close enough to use it, use it at the exact point... otherwise just move the mcursor
                if (myPosition.Distance(finalDestination) <= maxRange)
                {
                    LokiPoe.ProcessHookManager.ClearAllKeyStates();
                    DefaultSkillPlayerMover.Log.Debug($"[SkillPlayerMover:UseMovementSkill] Using skill {skillName} at position {skillTargetPoint}.");                        
                    useResult = LokiPoe.InGameState.SkillBarHud.UseAt(skillSlot, inPlace, skillTargetPoint);
                }
                else
                {
                    MouseManager.SetMousePos("Mover.Logic", skillTargetPoint, false);
                }
            }
            else
            {
                LokiPoe.ProcessHookManager.ClearAllKeyStates();
                if (skillName != blinkArrowSkillName && skillName != lightningWarpSkillName && skillName != bodyswapSkillName && myPosition.Distance(finalDestination) <= maxRange)
                {
                    DefaultSkillPlayerMover.Log.Debug($"[SkillPlayerMover:UseMovementSkill] Using skill {skillName} at position {skillTargetPoint}.");                        
                    useResult = LokiPoe.InGameState.SkillBarHud.BeginUseAt(skillSlot, inPlace, skillTargetPoint);
                }
                else
                {
                    DefaultSkillPlayerMover.Log.Debug($"[SkillPlayerMover:UseMovementSkill] Using skill {skillName} at position {skillTargetPoint}.");                        
                    useResult = LokiPoe.InGameState.SkillBarHud.UseAt(skillSlot, inPlace, skillTargetPoint);
                }
            }
            if (skillName != "Flame Dash") Thread.Sleep(castTime);
            //useResult = LokiPoe.InGameState.SkillBarHud.UseAt(skillSlot, true, skillTargetPoint);
            if (useResult != LokiPoe.InGameState.UseResult.None)
            {
                DefaultSkillPlayerMover.Log.Debug($"[SkillPlayerMover:UseMovementSkill] {skillName} UseAt returned {useResult}.");                    
                return false;
            }
            return true;            
        }

        public static int SkillReady(Vector2i movePos, bool ignorMana = false)
        {
            int moveSkillSlot = -1;
            var listskill = LokiPoe.Me.AvailableSkills.Where(s => (
                                                                      (s.Name == "Phase Run" && DefaultSkillPlayerMoverSettings.Instance.EnablePrValue) ||
                                                                      (s.Name == "Withering Step" && DefaultSkillPlayerMoverSettings.Instance.EnableWsValue) ||
                                                                      (s.Name == "Frenzy" && DefaultSkillPlayerMoverSettings.Instance.EnableFrValue) ||
                                                                      (s.Name == "Lightning Warp" && DefaultSkillPlayerMoverSettings.Instance.EnableLwValue) ||
                                                                      (s.Name == "Blink Arrow" && DefaultSkillPlayerMoverSettings.Instance.EnableBaValue) ||
                                                                      (s.Name == "Flame Dash" && DefaultSkillPlayerMoverSettings.Instance.EnableFdValue) ||
                                                                      (s.Name == "Dash" && DefaultSkillPlayerMoverSettings.Instance.EnableDsValue) ||
                                                                      (s.Name == "Leap Slam" && DefaultSkillPlayerMoverSettings.Instance.EnableLsValue) ||
                                                                      (s.Name == "Whirling Blades" && DefaultSkillPlayerMoverSettings.Instance.EnableWbValue) ||
                                                                      (s.Name == "Shield Charge" && DefaultSkillPlayerMoverSettings.Instance.EnableScValue) ||
                                                                      (s.Name == "Frostblink" && DefaultSkillPlayerMoverSettings.Instance.EnableFbValue) ||
                                                                      (s.Name == "Bodyswap" && DefaultSkillPlayerMoverSettings.Instance.EnableBsValue)
                                                                  ) &&
                                                                  s.IsOnSkillBar);
            foreach (var skill in listskill)
            {
                moveSkillSlot = skill.Slot;
                if (CanUseSkillToMove(movePos, moveSkillSlot, ignorMana))
                {
                    return moveSkillSlot;
                }

                moveSkillSlot = -1;
            }

            return moveSkillSlot;
        }
        private static bool CanUseSkillToMove(Vector2i movePos, int skillSlot, bool ignoreManaCost = false)
        {
            var skill = LokiPoe.InGameState.SkillBarHud.Slot(skillSlot);
            if (skill.Name.Equals("Bodyswap") && !LokiPoe.ObjectManager.GetObjectsByType<Monster>().Any(m => m.Position.Distance(movePos) < 15)) return false;
            if (skill.IsOnCooldown && skill.UsesAvailable <= 0) return false;
            if (LokiPoe.Me.EquippedItems.Any(x => x.FullName == "Soul Taker")) return true;
            if (DefaultSkillPlayerMoverSettings.Instance.UseBloodMagicValue) return true;

            if (!ignoreManaCost && (LokiPoe.Me.ManaReservedPercent >= 100 || LokiPoe.Me.ManaPercent < DefaultSkillPlayerMoverSettings.Instance.MoveMinManaValue))
                return false;

            return skill.CanUse();

        }

    }
}
