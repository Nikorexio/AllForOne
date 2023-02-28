using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensions;
using AllForOne.SimpleEXtensions.CachedObjects;
using ExSettings = AllForOne.SimpleEXtensions.Settings;

namespace AllForOne.TryOutNew
{
    public class SellMiscTask : ITask
    {
        private static readonly GeneralSettings Settings = GeneralSettings.Instance;

        private static bool Available = true;

        public async Task<bool> Run()
        {
            if (MapBot.IsOnRun)
                return false;

            List<Item> itemsToSell = new List<Item>();
            List<Item> itemsToChange = new List<Item>();

            var area = World.CurrentArea;

            if (!area.IsTown && !area.IsHideoutArea)
                return false;

            if (!Available)
                return false;

            string[] tabsForSale = {"2","3"};

            if (!await Inventories.OpenStashTab(tabsForSale[0]))
            {
                GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[0]}\".");
                return false;
            }

            if (Inventories.StashTabItems != null && Inventories.StashTabItems.Count != 0)
                itemsToSell = Inventories.StashTabItems.Where(i => i.IsSellable() &&
                                                                   (i.Rarity == Rarity.Unique &&
                                                                    i.ItemType != InventoryType.Belt &&
                                                                    i.ItemType != InventoryType.PassiveTree &&
                                                                    !i.FullName.ContainsIgnorecase("voidforg") &&
                                                                    !i.FullName.ContainsIgnorecase("dying")
                                                                    && !i.FullName.ContainsIgnorecase("kalandra")
                                                                    && !i.Name.ContainsIgnorecase("kalandra"))
                                                                   || (i.Rarity == Rarity.Rare && i.IsSellable())
                                                                   || (i.Rarity == Rarity.Normal && i.IsSellable())
                                                                   || (i.Rarity == Rarity.Magic && i.IsSellable())
                ).ToList();

            if (itemsToSell.Count == 0)
            {
                if (!await Inventories.OpenStashTab(tabsForSale[1]))
                {
                    GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[0]}\".");
                    return false;
                }

                if (Inventories.StashTabItems != null && Inventories.StashTabItems.Count != 0)
                    itemsToChange = Inventories.StashTabItems.Where(i => i.HasFullStack && i.Tags.Any(t=> t.Contains("divination"))).ToList();

                if (itemsToChange.Count == 0)
                    return false;

                goto sell2;
            }

            foreach (var item in itemsToSell)
            {
                if (!await Inventories.FastMoveFromStashTab(item.LocationTopLeft))
                {
                    ErrorManager.ReportError();
                    goto sell;
                }
            }

            sell:

            await Wait.SleepSafe(200);

            var forSell = Inventories.InventoryItems.Where(i => i.IsSellable() &&
                                                                (i.Rarity == Rarity.Unique && i.ItemType != InventoryType.Belt && i.ItemType != InventoryType.PassiveTree) 
                                                                || (i.Rarity == Rarity.Rare && i.IsSellable()) 
                                                                || (i.Rarity == Rarity.Normal && i.IsSellable()) 
                                                                || (i.Rarity == Rarity.Magic && i.IsSellable())
                                                                && !(i.FullName.ContainsIgnorecase("voidforg"))
                                                                && !(i.FullName.ContainsIgnorecase("dying"))
                                                                && !(i.FullName.ContainsIgnorecase("kalandra") 
                                                                     && !i.Name.ContainsIgnorecase("kalandra"))).Select(m => m.LocationTopLeft).ToList();

            if (forSell.Count == 0)
                return false;

            if (!await TownNpcs.SellItems(forSell))
                ErrorManager.ReportError();

            #region DivCards

            if (!await Inventories.OpenStashTab(tabsForSale[1]))
            {
                GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[0]}\".");
                return false;
            }

            if (Inventories.StashTabItems != null && Inventories.StashTabItems.Count != 0)
                itemsToChange = Inventories.StashTabItems.Where(i => i.HasFullStack && i.Tags.Any(t=> t.Contains("divination"))).ToList();

            if (itemsToChange.Count == 0)
                return false;

            sell2:

            foreach (var item in itemsToChange)
            {
                if (!await Inventories.FastMoveFromStashTab(item.LocationTopLeft))
                {
                    ErrorManager.ReportError();
                    goto sell1;
                }
            }

            sell1:

            await Wait.SleepSafe(200);

            var forChange = Inventories.InventoryItems.Where(i => i.HasFullStack 
                                                                  && i.Tags.Any(t=> t.Contains("divination"))).
                                                                  Select(m => m.LocationTopLeft).ToList();

            if (forChange.Count == 0)
                return false;

            if (!await TownNpcs.ChangeCards(forChange))
                ErrorManager.ReportError();
            #endregion

            #region Second

            //if (!await Inventories.OpenStashTab(tabsForSale[1]))
            //{
            //    GlobalLog.Error($"[SellMapTask] Fail to open stash tab \"{tabsForSale[1]}\".");
            //    return false;
            //}

            ////var maps = Inventories.StashTabItems
            ////    .Where(m => m.IsMap() && m.ShouldSell())
            ////    .OrderBy(m => m.Priority())
            ////    .ThenBy(m => m.MapTier)
            ////    .ToList();

            //if (Inventories.StashTabItems != null && Inventories.StashTabItems.Count != 0)
            //    itemsToSell = Inventories.StashTabItems;

            //if (itemsToSell == null || itemsToSell.Count == 0)
            //    return false;

            //foreach (var item in itemsToSell)
            //{
            //    //if (Inventories.AvailableInventorySquares < 3)
            //    //{
            //    //    GlobalLog.Error("[SellMapTask] Not enough inventory space.");
            //    //    break;
            //    //}
            //    if (item.IsSellable() && !item.Metadata.Contains("HeistCoin"))
            //    {
            //        GlobalLog.Debug($"ПРЕДМЕТ:{item.Name} РАЗМЕР ПРЕДМЕТА:{item.Size.ToString()}");

            //        if (!await Inventories.FastMoveFromStashTab(item.LocationTopLeft))
            //        {
            //            ErrorManager.ReportError();
            //            goto sell2;
            //        }
            //    }
            //}

            //sell2:

            //await Wait.SleepSafe(200);

            //forSell = Inventories.InventoryItems.Where(i => i.IsSellable() && !i.Metadata.Contains("HeistCoin")).Select(m => m.LocationTopLeft).ToList();

            //if (forSell.Count == 0)
            //    return false;

            //if (!await TownNpcs.SellItems(forSell))
            //    ErrorManager.ReportError();
            #endregion

            Available = false;

            return true;
        }

        public MessageResult Message(Message message)
        {
            if (message.Id == Events.Messages.AreaChanged)
            {
                Available = true;
            }
            return MessageResult.Unprocessed;
        }

        #region Unused interface methods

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

        public string Name => "SellMiscTask";
        public string Description => "Task for selling Trash";
        public string Author => "Bibus";
        public string Version => "0.1";

        #endregion
    }
}