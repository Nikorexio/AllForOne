using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AllForOne.QuestBot.QuestHandlers;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensionsSimulacrum;
using AllForOne.SimpleEXtensionsSimulacrum.CachedObjects;
using DreamPoeBot.BotFramework;
using ExSettings = AllForOne.SimpleEXtensionsSimulacrum.Settings;
using DreamPoeBot.Loki.Game;
using static DreamPoeBot.Loki.Game.LokiPoe.InGameState;
using Message = DreamPoeBot.Loki.Bot.Message;

namespace AllForOne.Simulacrum
{
    public class SellMiscTask : ITask
    {
        private static readonly SimulacrumBotSettings Settings = SimulacrumBotSettings.Instance;
        private static bool Available = true;
        private bool AvailableMisc = true;
        private bool AvailableCards = true;
        private bool AvailableOils = true;
        private bool AvailableCatalysts = true;
        private bool AvailableEssences = true;
        private bool changeCatalysts = false;
        private bool changeEssences = false;

        private List<string> oilsNotToCount = new List<string>
        {
            "Tainted Oil",
            "Reflective Oil",
            "Golden Oil",
            "Silver Oil"
        };

        private string[] tabsForSale = {"1","2","METAMORPH","ESSENCE","FRAGMENTS"};

        public async Task<bool> Run()
        {
            if (SimulacrumBot.IsOnRun)
                return false;

            List<Item> itemsToSell = new List<Item>();
            List<Item> cardsToChange = new List<Item>();

            var area = World.CurrentArea;

            if (!area.IsTown && !area.IsHideoutArea)
                return false;

            if (!Available)
                return false;

            GlobalLog.Warn("misc after 1 available");
            if(AvailableMisc)
            {
                if (!await Inventories.OpenStashTab(tabsForSale[0]))
                {
                    GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[0]}\".");
                    return false;
                }
                if (Inventories.StashTabItems != null && Inventories.StashTabItems.Count != 0)
                {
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
                }
                if (itemsToSell.Count != 0)
                {
                    if (!await SellMisc(itemsToSell))
                    {
                        ErrorManager.ReportError("SOMETHING WENT WRONG ON SELLING MISC, Probably there is no space in inventory");
                    }
                }
                AvailableMisc = false;
                return true;
            }
            GlobalLog.Warn("misc after 2 available");
            if (AvailableCards || AvailableOils)
            {
                if (!await Inventories.OpenStashTab(tabsForSale[1]))
                {
                    GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[1]}\".");
                    return true;
                }

                var oils = new List<string>();
                if (Inventories.StashTabItems != null && Inventories.StashTabItems.Count != 0)
                {
                    if (AvailableCards)
                    {
                        cardsToChange = Inventories.StashTabItems
                            .Where(i => i.HasFullStack && i.Tags.Any(t => t.Contains("divination"))).ToList();
                    }

                    if (AvailableOils)
                    {
                        var items = Inventories.StashTabItems;
                        foreach (var item in items)
                        {
                            if (item.Name.Contains("Oil") && !oils.Contains(item.Name) &&
                                !oilsNotToCount.Contains(item.Name))
                            {
                                var id = item.LocalId;
                                var sum = item.StackCount;
                                foreach (var itemt in items)
                                {
                                    if (item.Name.Contains(itemt.Name) && (id != itemt.LocalId))
                                    {
                                        sum += itemt.StackCount;
                                    }
                                }

                                if (sum > 2)
                                    oils.Add(item.Name);

                            }
                        }
                    }

                }

                if (AvailableCards)
                {
                    if (cardsToChange.Count != 0)
                    {
                        if (!await ChangeCards(cardsToChange))
                        {
                            ErrorManager.ReportError(
                                "SOMETHING WENT WRONG ON CHANGING CARDS, Probably there is no space in inventory");
                        }
                    }

                    AvailableCards = false;
                    return true;
                }

                if (AvailableOils)
                {
                    if (oils.Count != 0)
                    {
                        if (!await ChangeOils(oils))
                        {
                            ErrorManager.ReportError(
                                "SOMETHING WENT WRONG ON CHANGING CARDS, Probably there is no space in inventory");
                        }
                    }

                    AvailableOils = false;
                    return true;
                }
            }
            GlobalLog.Warn("misc after 3 available");
            if (AvailableCatalysts)
            {
                if (!await Inventories.OpenStashTab(tabsForSale[2]))
                {
                    GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[2]}\".");
                    return false;
                }

                var catalysts = LokiPoe.InGameState.StashUi.MetamorphTab.AllCatalyst;
                foreach (var catalyst in catalysts)
                {
                    changeCatalysts = false;
                    if (catalyst.CustomTabItem != null)
                    {
                        if (catalyst.CustomTabItem.StackCount > 2 &&
                            !catalyst.CustomTabItem.Name.Contains("Prismatic") &&
                            !catalyst.CustomTabItem.Name.Contains("Unstable") &&
                            !catalyst.CustomTabItem.Name.Contains("Fertile") &&
                            !catalyst.CustomTabItem.Name.Contains("Accelerating"))
                        {
                            changeCatalysts = true;
                            break;
                        }
                    }
                }

                if (changeCatalysts)
                {
                    if (!await ChangeCatalysts())
                    {
                        ErrorManager.ReportError(
                            "SOMETHING WENT WRONG ON CHANGING CATALYSTS, Probably there is no space in inventory");
                    }
                }

                AvailableCatalysts = false;
                return true;
            }
            GlobalLog.Warn("misc after 4 available");
            if (AvailableEssences)
            {
                if (!await Inventories.OpenStashTab(tabsForSale[3]))
                {
                    GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[3]}\".");
                    return false;
                }

                await Wait.LatencySleep();
                var essences = LokiPoe.InGameState.StashUi.EssenceTab.OnlyEssences;
                foreach (var essence in essences)
                {
                    changeEssences = false;
                    if (essence.CustomTabItem != null)
                    {
                        if (essence.CustomTabItem != null &&
                            essence.CustomTabItem.StackCount > 2 &&
                            !essence.CustomTabItem.Name.Contains("Deafening") &&
                            !essence.CustomTabItem.Name.Contains("Remnant") &&
                            !essence.CustomTabItem.Name.Contains("Essence of Insanity") &&
                            !essence.CustomTabItem.Name.Contains("Essence of Horror") &&
                            !essence.CustomTabItem.Name.Contains("Essence of Delirium") &&
                            !essence.CustomTabItem.Name.Contains("Essence of Hysteria"))
                        {
                            changeEssences = true;
                            break;
                        }
                    }
                }

                if (changeEssences)
                {
                    if (!await ChangeEssences())
                    {
                        ErrorManager.ReportError(
                            "SOMETHING WENT WRONG ON CHANGING ESSENCES, Probably there is no space in inventory");
                    }
                }

                AvailableEssences = false;
            }
            GlobalLog.Warn("misc after 5 available");

            if (!AvailableMisc && !AvailableCards && !AvailableOils && !AvailableCatalysts && !AvailableEssences)
                Available = false;

            return true;
        }

        private async Task<bool> SellMisc(List<Item> items)
        {
            if (!await Inventories.OpenStashTab(tabsForSale[0]))
            {
                GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[0]}\".");
                return false;
            }

            foreach (var item in items)
            {
                if (!await Inventories.FastMoveFromStashTab(item.LocationTopLeft))
                {
                    ErrorManager.ReportError();
                    goto sell;
                }
            }

            sell:

            await Wait.LatencySleep();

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

            return true;
        }

        private async Task<bool> ChangeCards(List<Item> cards)
        {
            if (!await Inventories.OpenStashTab(tabsForSale[1]))
            {
                GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[0]}\".");
                return false;
            }

            foreach (var item in cards)
            {

                if (!await Inventories.FastMoveFromStashTab(item.LocationTopLeft))
                {
                    ErrorManager.ReportError();
                    goto sell1;
                }
            }

            sell1:

            await Wait.LatencySleep();

            var forChange = Inventories.InventoryItems.Where(i => i.HasFullStack 
                                                                  && i.Tags.Any(t=> t.Contains("divination"))).
                Select(m => m.LocationTopLeft).ToList();

            if (forChange.Count == 0)
                return false;

            if (!await TownNpcs.ChangeCards(forChange))
                ErrorManager.ReportError();

            return true;
        }

        private async Task<bool> ChangeOils(List<string> oils)
        {
            if (!await Inventories.OpenStashTab(tabsForSale[1]))
            {
                GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[0]}\".");
                return false;
            }

            var items = Inventories.StashTabItems;
            foreach (var item in items)
            {
                if(oils.Contains(item.Name))
                {
                    if (!await Inventories.FastMoveFromStashTab(item.LocationTopLeft))
                    {
                        ErrorManager.ReportError();
                        goto sell1;
                    }
                }
            }

            sell1:
            await Wait.LatencySleep();

            var forChange = Inventories.InventoryItems.Where(i => oils.Contains(i.Name)).
                Select(m => m.LocationTopLeft).ToList();

            if (forChange.Count == 0)
                return false;

            if (!await TownNpcs.SellItems(forChange))
                ErrorManager.ReportError();

            return true;
        }

        private async Task<bool> ChangeCatalysts()
        {
            if (!await Inventories.OpenStashTab(tabsForSale[2]))
            {
                GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[2]}\".");
                return false;
            }

            foreach (var catalyst in LokiPoe.InGameState.StashUi.MetamorphTab.AllCatalyst)
            {
                if (catalyst.CustomTabItem != null &&
                    catalyst.CustomTabItem.StackCount > 2 &&
                    !catalyst.CustomTabItem.Name.Contains("Prismatic") &&
                    !catalyst.CustomTabItem.Name.Contains("Unstable") &&
                    !catalyst.CustomTabItem.Name.Contains("Fertile") &&
                    !catalyst.CustomTabItem.Name.Contains("Accelerating"))
                {
                    while (catalyst.CustomTabItem != null)
                    {
                        //var k = (int)Math.Round(t+0.5f,0);
                        catalyst.FastMove();
                        await Coroutines.LatencyWait();
                    }
                }
            }

            await Wait.LatencySleep();

            var forChange = Inventories.InventoryItems.Where(i => i.Name.Contains("Catalyst")).
                Select(m => m.LocationTopLeft).ToList();

            if (forChange.Count == 0)
                return false;

            if (!await TownNpcs.SellItems(forChange))
                ErrorManager.ReportError();

            return true;
        }

        private async Task<bool> ChangeEssences()
        {
            if (!await Inventories.OpenStashTab(tabsForSale[3]))
            {
                GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[3]}\".");
                return false;
            }
            await Coroutines.LatencyWait(2);
            LokiPoe.InGameState.StashUi.EssenceTab.ClickUpgradeButton();
            await Coroutines.LatencyWait(2);
            foreach (var essence in LokiPoe.InGameState.StashUi.EssenceTab.OnlyEssences)
            {
                if (essence.CustomTabItem != null &&
                    essence.CustomTabItem.StackCount > 2 &&
                    !essence.CustomTabItem.Name.Contains("Deafening") &&
                    !essence.CustomTabItem.Name.Contains("Remnant") &&
                    !essence.CustomTabItem.Name.Contains("Essence of Insanity") &&
                    !essence.CustomTabItem.Name.Contains("Essence of Horror") &&
                    !essence.CustomTabItem.Name.Contains("Essence of Delirium") &&
                    !essence.CustomTabItem.Name.Contains("Essence of Hysteria"))
                {
                    MouseManager.SetMousePosition(
                        essence.SingleSlotUiElement.SlotClickLocation(new Vector2i(1, 1)));
                    await Coroutines.LatencyWait();
                    MouseManager.ClickLMB();
                    await Coroutines.LatencyWait();
                }
            }
            await Coroutines.LatencyWait(2);
            LokiPoe.Input.SimulateKeyEvent(Keys.Escape);

            return true;
        }

        public Vector2i GetFirstAvailablePos(Vector2i itemSize)
        {
            LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.CanFitItem(itemSize,out int x, out int y);
            return new Vector2i(x,y);		
        }

        #region Unused interface methods

        public MessageResult Message(Message message)
        {
            if (message.Id == Events.Messages.AreaChanged)
            {
                Available = true;
                AvailableMisc = true;
                AvailableCards = true;
                AvailableOils = true;
                AvailableCatalysts = true;
                AvailableEssences = true;
                return MessageResult.Processed;
            }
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