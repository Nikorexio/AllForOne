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
using DreamPoeBot.Loki.Game;
using ExSettings = AllForOne.SimpleEXtensions.Settings;

namespace AllForOne.TryOutNew
{
    public class CheckForCurrency : ITask
    {
        //private static readonly GeneralSettings Settings = GeneralSettings.Instance;
        public static Dictionary<string, int> Currencies = new Dictionary<string, int>()
        {
            {CurrencyNames.Vaal, 0},
            {CurrencyNames.Regal, 0},
            {CurrencyNames.Chromatic, 0},
            {CurrencyNames.Fusing, 0},
            {CurrencyNames.Horizon, 0},
        };

        public async Task<bool> Run()
        {
            VendoringModule m = new CurrencyExchange();
            if (m.ShouldExecute)
                return false;

            //if (!(LokiPoe.Me.Metadata.Contains("Int") || LokiPoe.Me.Name.Contains("Pyssble")))
            //    return false;

            var area = World.CurrentArea;

            if (!area.IsTown && !area.IsHideoutArea)
                return false;

            string tabForExchange = "1";

            if (!await Inventories.OpenStashTab(tabForExchange))
            {
                GlobalLog.Error($"[CurrencyExchange] Fail to open stash tab \"{tabForExchange}\".");
            }
            
            InitDict();

            LogDict();

            CurrencyExchange.CheckCurrency(VendoringModule.Settings.WisdomExchange, CurrencyNames.Wisdom);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.PortalExchange, CurrencyNames.Portal);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.TransmuteExchange, CurrencyNames.Transmutation);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.AugmentExchange, CurrencyNames.Augmentation);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.AlterExchange, CurrencyNames.Alteration);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.JewelsExchange, CurrencyNames.Jeweller);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.ChanceExchange, CurrencyNames.Chance);
            CurrencyExchange.CheckCurrency(VendoringModule.Settings.ScouringsExchange, CurrencyNames.Scouring);

            if (CurrencyExchange.RegretExchangeAvailable)
            {
                GlobalLog.Warn($"[CheckForCurrency] regret exchange {CurrencyExchange.RegretExchangeAvailable}");
                CurrencyExchange.CheckCurrency(VendoringModule.Settings.RegretExchange, CurrencyNames.Regret);
            }

            if (CurrencyExchange.CurrencyToBuy.Count > 0)
                return true;

            return false;
        }

        private void InitDict()
        {
            Currencies[CurrencyNames.Vaal] =
                LokiPoe.InGameState.StashUi.InventoryControl.Inventory.GetTotalItemQuantityByMetadataFlags(MetadataFlags.CurrencyCorrupt);
            Currencies[CurrencyNames.Regal] =
                LokiPoe.InGameState.StashUi.InventoryControl.Inventory.GetTotalItemQuantityByMetadataFlags(MetadataFlags.CurrencyUpgradeMagicToRare);
            Currencies[CurrencyNames.Chromatic] =
                LokiPoe.InGameState.StashUi.InventoryControl.Inventory.GetTotalItemQuantityByMetadataFlags(MetadataFlags.CurrencyRerollSocketColours);
            Currencies[CurrencyNames.Fusing] =
                LokiPoe.InGameState.StashUi.InventoryControl.Inventory.GetTotalItemQuantityByMetadataFlags(MetadataFlags.CurrencyRerollSocketLinks);
            Currencies[CurrencyNames.Horizon] =
                LokiPoe.InGameState.StashUi.InventoryControl.Inventory.GetTotalItemQuantityByMetadataFlags(MetadataFlags.CurrencyRerollMapType);
        }

        private void LogDict()
        {
            foreach (var val in Currencies)
            {
                GlobalLog.Debug($"{val.Key} : {val.Value}");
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