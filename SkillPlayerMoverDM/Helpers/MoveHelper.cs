using DreamPoeBot.Common;

namespace AllForOne.SkillPlayerMoverDM.Helpers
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
                    return SkillPlayerMoverDMSettings.Instance.PrMinDistValue;

                case "Frenzy":
                    return SkillPlayerMoverDMSettings.Instance.FrMinDistValue;

                case "Flame Dash":
                    return SkillPlayerMoverDMSettings.Instance.FdMinDistValue;
             
                case "Lightning Warp":
                    return SkillPlayerMoverDMSettings.Instance.LwMinDistValue;
                   
                case "Blink Arrow":
                    return SkillPlayerMoverDMSettings.Instance.BaMinDistValue;
                   
                case "Leap Slam":
                    return SkillPlayerMoverDMSettings.Instance.LsMinDistValue;
                   
                case "Whirling Blades":
                    return SkillPlayerMoverDMSettings.Instance.WbMinDistValue;

                case "Shield Charge":
                    return SkillPlayerMoverDMSettings.Instance.ScMinDistValue;

                case "Dash":
                    return SkillPlayerMoverDMSettings.Instance.DsMinDistValue;

                case "Withering Step":
                    return SkillPlayerMoverDMSettings.Instance.WsMinDistValue;

                case "Frostblink":
                    return SkillPlayerMoverDMSettings.Instance.FbMinDistValue;

                case "Bodyswap":
                    return SkillPlayerMoverDMSettings.Instance.BsMinDistValue;

                default:
                    return 1;
            }
        }
        public static int GetSkillMaxRange(string skillName)
        {
            switch (skillName)
            {
                case "Phase Run":
                    return SkillPlayerMoverDMSettings.Instance.PrMaxDistValue;

                case "Frenzy":
                    return SkillPlayerMoverDMSettings.Instance.FrMaxDistValue;

                case "Flame Dash":
                    return SkillPlayerMoverDMSettings.Instance.FdMaxDistValue;

                case "Lightning Warp":
                    return SkillPlayerMoverDMSettings.Instance.LwMaxDistValue;

                case "Blink Arrow":
                    return SkillPlayerMoverDMSettings.Instance.BaMaxDistValue;

                case "Leap Slam":
                    return SkillPlayerMoverDMSettings.Instance.LsMaxDistValue;

                case "Whirling Blades":
                    return SkillPlayerMoverDMSettings.Instance.WbMaxDistValue;

                case "Shield Charge":
                    return SkillPlayerMoverDMSettings.Instance.ScMaxDistValue;

                case "Dash":
                    return SkillPlayerMoverDMSettings.Instance.DsMaxDistValue;

                case "Withering Step":
                    return SkillPlayerMoverDMSettings.Instance.WsMaxDistValue;

                case "Frostblink":
                    return SkillPlayerMoverDMSettings.Instance.FbMaxDistValue;

                case "Bodyswap":
                    return SkillPlayerMoverDMSettings.Instance.BsMaxDistValue;

                default:
                    return 70;
            }
        }
    }
}
