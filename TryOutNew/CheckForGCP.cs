using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensions;
using AllForOne.SimpleEXtensions.CachedObjects;
using AllForOne.SimpleEXtensions.CommonTasks.VendoringModules;
using ExSettings = AllForOne.SimpleEXtensions.Settings;

namespace TryOutNew
{
    public class CheckForGCP : ITask
    {
        //private static readonly GeneralSettings Settings = GeneralSettings.Instance;


        public async Task<bool> Run()
        {
            if (MapBot.IsOnRun)
                return false;

            VendoringModule m = new GcpRecipe();
            if (m.ShouldExecute)
                return false;

            var area = World.CurrentArea;

            if (!area.IsTown && !area.IsHideoutArea)
                return false;

            string tabForExchange = "3";

            if (!await Inventories.OpenStashTab(tabForExchange))
            {
                GlobalLog.Error($"[GCP] Fail to open stash tab \"{tabForExchange}\".");
            }

            var qualities = GcpRecipe.GemQualitiesInCurrentTab;

            GlobalLog.Warn("WE ARE HERE");
            GlobalLog.Warn(qualities);

            if (qualities.Count == 0)
                return false;

            var finder = new GcpRecipe.GemSetFinder(qualities);
            GcpRecipe._gcpSet = finder.BestSet;

            if (GcpRecipe._gcpSet != null)
            {
                GlobalLog.Info($"[OnQGemStash] Found gem set for gcp recipe {GcpRecipe._gcpSet}");
                GcpRecipe._tabWithGcpSet = LokiPoe.InGameState.StashUi.TabControl.CurrentTabName;
                return true;
            }
            else
            {
                GlobalLog.Info("[OnQGemStash] Gem set for gcp recipe was not found.");
                return false;
            }
        }


        #region Unused interface methods

        public MessageResult Message(Message message)
        {
            return MessageResult.Unprocessed;
        }

        public async Task<LogicResult> Logic(Logic logic)
        {
            return LogicResult.Unprovided;
        }

        public void Start()
        {
        }

        public void Tick()
        {
        }

        public void Stop()
        {
        }

        public string Name => "CheckForCurrency";
        public string Description => "Task for Checking currency to exchange";
        public string Author => "Bibus";
        public string Version => "0.1";

        #endregion
    }
}