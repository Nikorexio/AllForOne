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

        public async Task<bool> Run()
        {
            if (MapBot.IsOnRun)
                return false;

            List<Item> itemsToSell = new List<Item>();

            var area = World.CurrentArea;

            if (!area.IsTown && !area.IsHideoutArea)
                return false;

            string[] tabsForSale = {"2","4"};

            if (!await Inventories.OpenStashTab(tabsForSale[0]))
            {
                GlobalLog.Error($"[SellMapTask] Fail to open stash tab \"{tabsForSale[0]}\".");
                return false;
            }

            //var maps = Inventories.StashTabItems
            //    .Where(m => m.IsMap() && m.ShouldSell())
            //    .OrderBy(m => m.Priority())
            //    .ThenBy(m => m.MapTier)
            //    .ToList();
       
            if (Inventories.StashTabItems != null && Inventories.StashTabItems.Count != 0)
                itemsToSell = Inventories.StashTabItems;

            if (itemsToSell == null || itemsToSell.Count == 0)
                return false;
            
            foreach (var item in itemsToSell)
            {
                //if (Inventories.AvailableInventorySquares < 3)
                //{
                //    GlobalLog.Error("[SellMapTask] Not enough inventory space.");
                //    break;
                //}
                GlobalLog.Debug($"ПРЕДМЕТ:{item.Name} РАЗМЕР ПРЕДМЕТА:{item.Size.ToString()}");

                if (!await Inventories.FastMoveFromStashTab(item.LocationTopLeft))
                {
                    ErrorManager.ReportError();
                    goto sell;
                }
            }

            sell:

            await Wait.SleepSafe(200);

            var forSell = Inventories.InventoryItems.Where(i => i.IsSellable()).Select(m => m.LocationTopLeft).ToList();

            if (forSell.Count == 0)
                return false;

            if (!await TownNpcs.SellItems(forSell))
                ErrorManager.ReportError();

            if (!await Inventories.OpenStashTab(tabsForSale[1]))
            {
                GlobalLog.Error($"[SellMapTask] Fail to open stash tab \"{tabsForSale[1]}\".");
                return false;
            }

            //var maps = Inventories.StashTabItems
            //    .Where(m => m.IsMap() && m.ShouldSell())
            //    .OrderBy(m => m.Priority())
            //    .ThenBy(m => m.MapTier)
            //    .ToList();

            if (Inventories.StashTabItems != null && Inventories.StashTabItems.Count != 0)
                itemsToSell = Inventories.StashTabItems;

            if (itemsToSell == null || itemsToSell.Count == 0)
                return false;

            foreach (var item in itemsToSell)
            {
                //if (Inventories.AvailableInventorySquares < 3)
                //{
                //    GlobalLog.Error("[SellMapTask] Not enough inventory space.");
                //    break;
                //}
                if (item.IsSellable())
                {
                    GlobalLog.Debug($"ПРЕДМЕТ:{item.Name} РАЗМЕР ПРЕДМЕТА:{item.Size.ToString()}");

                    if (!await Inventories.FastMoveFromStashTab(item.LocationTopLeft))
                    {
                        ErrorManager.ReportError();
                        goto sell2;
                    }
                }
            }

            sell2:

            await Wait.SleepSafe(200);

            forSell = Inventories.InventoryItems.Where(i => i.IsSellable()).Select(m => m.LocationTopLeft).ToList();

            if (forSell.Count == 0)
                return false;

            if (!await TownNpcs.SellItems(forSell))
                ErrorManager.ReportError();


            return true;
        }

        //private class TrashItem : CachedItem
        //{
        //    public Vector2i Position { get; }

        //    public TrashItem(Item item) : base(item)
        //    {
        //        Position = item.LocationTopLeft;
        //    }
        //}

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

        public string Name => "SellMiscTask";
        public string Description => "Task for selling Trash";
        public string Author => "Bibus";
        public string Version => "0.1";

        #endregion
    }
}