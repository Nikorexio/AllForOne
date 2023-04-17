using DreamPoeBot.Common;

namespace AllForOne.SkillPlayerMoverGC.Helpers
{
    public static class MoveHelper
    {
        public static bool SafePath(Vector2i destination, int combatRange)
        {
            return MiscHelpers.NumberOfMobsNearPosition(destination, combatRange) <= 0;
        }
        
        public static int GetSkillMinRange(string skillName)
        {
            switch (skillName)
            {
                case "Phase Run":
                    return SkillPlayerMoverGCSettings.Instance.PrMinDistValue;

                case "Frenzy":
                    return SkillPlayerMoverGCSettings.Instance.FrMinDistValue;

                case "Flame Dash":
                    return SkillPlayerMoverGCSettings.Instance.FdMinDistValue;
             
                case "Lightning Warp":
                    return SkillPlayerMoverGCSettings.Instance.LwMinDistValue;
                   
                case "Blink Arrow":
                    return SkillPlayerMoverGCSettings.Instance.BaMinDistValue;
                   
                case "Leap Slam":
                    return SkillPlayerMoverGCSettings.Instance.LsMinDistValue;
                   
                case "Whirling Blades":
                    return SkillPlayerMoverGCSettings.Instance.WbMinDistValue;

                case "Shield Charge":
                    return SkillPlayerMoverGCSettings.Instance.ScMinDistValue;

                case "Dash":
                    return SkillPlayerMoverGCSettings.Instance.DsMinDistValue;

                case "Withering Step":
                    return SkillPlayerMoverGCSettings.Instance.WsMinDistValue;

                case "Frostblink":
                    return SkillPlayerMoverGCSettings.Instance.FbMinDistValue;
				case "Bodyswap":
                    return SkillPlayerMoverGCSettings.Instance.BsMinDistValue;

                default:
                    return 1;
            }
        }
        public static int GetSkillMaxRange(string skillName)
        {
            switch (skillName)
            {
                case "Phase Run":
                    return SkillPlayerMoverGCSettings.Instance.PrMaxDistValue;

                case "Frenzy":
                    return SkillPlayerMoverGCSettings.Instance.FrMaxDistValue;

                case "Flame Dash":
                    return SkillPlayerMoverGCSettings.Instance.FdMaxDistValue;

                case "Lightning Warp":
                    return SkillPlayerMoverGCSettings.Instance.LwMaxDistValue;

                case "Blink Arrow":
                    return SkillPlayerMoverGCSettings.Instance.BaMaxDistValue;

                case "Leap Slam":
                    return SkillPlayerMoverGCSettings.Instance.LsMaxDistValue;

                case "Whirling Blades":
                    return SkillPlayerMoverGCSettings.Instance.WbMaxDistValue;

                case "Shield Charge":
                    return SkillPlayerMoverGCSettings.Instance.ScMaxDistValue;

                case "Dash":
                    return SkillPlayerMoverGCSettings.Instance.DsMaxDistValue;

                case "Withering Step":
                    return SkillPlayerMoverGCSettings.Instance.WsMaxDistValue;

                case "Frostblink":
                    return SkillPlayerMoverGCSettings.Instance.FbMaxDistValue;
				case "Bodyswap":
                    return SkillPlayerMoverGCSettings.Instance.BsMaxDistValue;

                default:
                    return 70;
            }
        }
    }
}
