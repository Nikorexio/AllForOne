using DreamPoeBot.Common;

namespace AllForOne.DefaultSkillPlayerMover.Helpers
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
                    return DefaultSkillPlayerMoverSettings.Instance.PrMinDistValue;

                case "Frenzy":
                    return DefaultSkillPlayerMoverSettings.Instance.FrMinDistValue;

                case "Flame Dash":
                    return DefaultSkillPlayerMoverSettings.Instance.FdMinDistValue;
             
                case "Lightning Warp":
                    return DefaultSkillPlayerMoverSettings.Instance.LwMinDistValue;
                   
                case "Blink Arrow":
                    return DefaultSkillPlayerMoverSettings.Instance.BaMinDistValue;
                   
                case "Leap Slam":
                    return DefaultSkillPlayerMoverSettings.Instance.LsMinDistValue;
                   
                case "Whirling Blades":
                    return DefaultSkillPlayerMoverSettings.Instance.WbMinDistValue;

                case "Shield Charge":
                    return DefaultSkillPlayerMoverSettings.Instance.ScMinDistValue;

                case "Dash":
                    return DefaultSkillPlayerMoverSettings.Instance.DsMinDistValue;

                case "Withering Step":
                    return DefaultSkillPlayerMoverSettings.Instance.WsMinDistValue;

                case "Frostblink":
                    return DefaultSkillPlayerMoverSettings.Instance.FbMinDistValue;

                case "Bodyswap":
                    return DefaultSkillPlayerMoverSettings.Instance.BsMinDistValue;

                default:
                    return 1;
            }
        }
        public static int GetSkillMaxRange(string skillName)
        {
            switch (skillName)
            {
                case "Phase Run":
                    return DefaultSkillPlayerMoverSettings.Instance.PrMaxDistValue;

                case "Frenzy":
                    return DefaultSkillPlayerMoverSettings.Instance.FrMaxDistValue;

                case "Flame Dash":
                    return DefaultSkillPlayerMoverSettings.Instance.FdMaxDistValue;

                case "Lightning Warp":
                    return DefaultSkillPlayerMoverSettings.Instance.LwMaxDistValue;

                case "Blink Arrow":
                    return DefaultSkillPlayerMoverSettings.Instance.BaMaxDistValue;

                case "Leap Slam":
                    return DefaultSkillPlayerMoverSettings.Instance.LsMaxDistValue;

                case "Whirling Blades":
                    return DefaultSkillPlayerMoverSettings.Instance.WbMaxDistValue;

                case "Shield Charge":
                    return DefaultSkillPlayerMoverSettings.Instance.ScMaxDistValue;

                case "Dash":
                    return DefaultSkillPlayerMoverSettings.Instance.DsMaxDistValue;

                case "Withering Step":
                    return DefaultSkillPlayerMoverSettings.Instance.WsMaxDistValue;

                case "Frostblink":
                    return DefaultSkillPlayerMoverSettings.Instance.FbMaxDistValue;

                case "Bodyswap":
                    return DefaultSkillPlayerMoverSettings.Instance.BsMaxDistValue;

                default:
                    return 70;
            }
        }
    }
}
