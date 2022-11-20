using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensions;
using AllForOne.SimpleEXtensions.CachedObjects;
using AllForOne.SimpleEXtensions.CommonTasks.VendoringModules;
using ExSettings = AllForOne.SimpleEXtensions.Settings;

namespace AllForOne.TryOutNew
{
    public class CheckForCurrency : ITask
    {
        //private static readonly GeneralSettings Settings = GeneralSettings.Instance;

        public async Task<bool> Run()
        {
            VendoringModule m = new CurrencyExchange();
            if (m.ShouldExecute)
                return false;

            var area = World.CurrentArea;

            if (!area.IsTown && !area.IsHideoutArea)
                return false;

            string tabForExchange = "1";

            if (!await Inventories.OpenStashTab(tabForExchange))
            {
                GlobalLog.Error($"[CurrencyExchange] Fail to open stash tab \"{tabForExchange}\".");
            }

            CurrencyExchange.CheckCurrency(VendoringModule.Settings.WisdomExchange, CurrencyNames.Wisdom);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.PortalExchange, CurrencyNames.Portal);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.TransmuteExchange, CurrencyNames.Transmutation);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.AugmentExchange, CurrencyNames.Augmentation);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.AlterExchange, CurrencyNames.Alteration);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.JewelsExchange, CurrencyNames.Jeweller);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.ChanceExchange, CurrencyNames.Chance);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.ScouringsExchange, CurrencyNames.Scouring);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.RegretExchange, CurrencyNames.Regret);

            if (CurrencyExchange.CurrencyToBuy.Count > 0)
                return true;

            return false;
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