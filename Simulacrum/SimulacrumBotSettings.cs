using System;
using DreamPoeBot.Loki;
using DreamPoeBot.Loki.Common;

namespace AllForOne.Simulacrum
{
    public class SimulacrumBotSettings : JsonSettings
    {
        private static SimulacrumBotSettings _instance;
        public static SimulacrumBotSettings Instance => _instance ?? (_instance = new SimulacrumBotSettings());

        private SimulacrumBotSettings()
            : base(GetSettingsFilePath(Configuration.Instance.Name, "SimulacrumBot" , "SimulacrumBotSettings.json"))
        {

        }

        //private bool _shouldEnableHooks;
        //private bool _shouldEnableCombat;

        public bool UseHideout { get; set; }
        public bool IgnoreHiddenAuras { get; set; }
        public int MobRemaining { get; set; } = 20;
        public bool StrictMobRemaining { get; set; }
        public int ExplorationPercent { get; set; } = 90;
        public bool StrictExplorationPercent { get; set; }
        public bool TrackMob { get; set; } = true;
        public bool FastTransition { get; set; } = true;

        //public bool ShouldEnableHooks
        //{
        //    get { return _shouldEnableHooks; }
        //    set
        //    {
        //        _shouldEnableHooks = value;
        //        NotifyPropertyChanged(() => ShouldEnableHooks);
        //    }
        //}
        //public bool ShouldEnableCombat
        //{
        //    get { return _shouldEnableCombat; }
        //    set
        //    {
        //        _shouldEnableCombat = value;
        //        NotifyPropertyChanged(() => ShouldEnableCombat);
        //    }
        //}
    }
}
