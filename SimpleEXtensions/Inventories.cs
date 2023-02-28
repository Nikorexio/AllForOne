using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AllForOne.SimpleEXtensions.Global;
using AllForOne.SimpleEXtensions.Positions;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensions;
using Cursor = DreamPoeBot.Loki.Game.LokiPoe.InGameState.CursorItemOverlay;
using InventoryUi = DreamPoeBot.Loki.Game.LokiPoe.InGameState.InventoryUi;
using StashUi = DreamPoeBot.Loki.Game.LokiPoe.InGameState.StashUi;
using DreamPoeBot.BotFramework;
using static DreamPoeBot.Loki.Game.LokiPoe.InGameState;
using System.Threading;
using System.Windows.Forms;

namespace AllForOne.SimpleEXtensions
{
    public static class Inventories
    {
        public static List<Item> InventoryItems => LokiPoe.InstanceInfo.GetPlayerInventoryItemsBySlot(InventorySlot.Main);
        public static List<Item> StashTabItems => LokiPoe.InGameState.StashUi.InventoryControl.Inventory.Items;
        public static int AvailableInventorySquares => LokiPoe.InstanceInfo.GetPlayerInventoryBySlot(InventorySlot.Main).AvailableInventorySquares;

        public static async Task<bool> OpenStash()
        {
            if (LokiPoe.InGameState.StashUi.IsOpened)
                return true;

            WalkablePosition stashPos;
            if (World.CurrentArea.IsTown)
            {
                stashPos = StaticPositions.GetStashPosByAct();
            }
            else
            {
                var stashObj = LokiPoe.ObjectManager.Stash;
                if (stashObj == null)
                {
                    GlobalLog.Error("[OpenStash] Fail to find any Stash nearby.");
                    return false;
                }
                stashPos = stashObj.WalkablePosition();
            }

            await PlayerAction.EnableAlwaysHighlight();

            await stashPos.ComeAtOnce();

            if (!await PlayerAction.Interact(LokiPoe.ObjectManager.Stash, () => LokiPoe.InGameState.StashUi.IsOpened && LokiPoe.InGameState.StashUi.StashTabInfo != null, "stash opening"))
                return false;

            await Wait.SleepSafe(LokiPoe.Random.Next(200, 400));
            await Wait.Sleep(100);
            return true;
        }

        public static async Task<bool> OpenStashTab(string tabName)
        {
            if (!await OpenStash())
                return false;

            if (LokiPoe.InGameState.StashUi.TabControl.CurrentTabName != tabName)
            {
                GlobalLog.Debug($"[OpenStashTab] Now switching to tab \"{tabName}\".");

                var id = LokiPoe.InGameState.StashUi.StashTabInfo.InventoryId;

                var err = LokiPoe.InGameState.StashUi.TabControl.SwitchToTabKeyboard(tabName);
                if (err != SwitchToTabResult.None)
                {
                    GlobalLog.Error($"[OpenStashTab] Fail to switch to tab \"{tabName}\". Error \"{err}\".");
                    StuckDetection.HandleStuck();
                    return false;
                }

                await Wait.LatencySleep();

                if (!await Wait.For(() => LokiPoe.InGameState.StashUi.StashTabInfo != null && LokiPoe.InGameState.StashUi.StashTabInfo.InventoryId != id, "stash tab switching"))
                    return false;

                await Wait.SleepSafe(200);
            }
            return true;
        }

        public static async Task<bool> OpenInventory()
        {
            if (LokiPoe.InGameState.InventoryUi.IsOpened && !LokiPoe.InGameState.PurchaseUi.IsOpened && !LokiPoe.InGameState.SellUi.IsOpened)
                return true;

            await Coroutines.CloseBlockingWindows();

            LokiPoe.Input.SimulateKeyEvent(LokiPoe.Input.Binding.open_inventory_panel, true, false, false);

            if (!await Wait.For(() => LokiPoe.InGameState.InventoryUi.IsOpened, "inventory panel opening"))
                return false;

            if (Settings.Instance.ArtificialDelays)
                await Wait.ArtificialDelay();

            return true;
        }

        //public static async Task<bool> OpenLegacyUi()
        //{
        //    if (!LokiPoe.InGameState.ChallengesUi.IsOpened)
        //    {
        //        if (!await OpenChallenges())
        //            return false;
        //    }

        //    if (LokiPoe.InGameState.ChallengesUi.IsLegacyTabSelected)
        //        return true;

        //    var err = LokiPoe.InGameState.ChallengesUi.SwitchToLegacyTab();
        //    if (err != SwitchToTabResult.None)
        //    {
        //        GlobalLog.Error($"[OpenLegacyUi] Switch to legacy tab error: \"{err}\".");
        //        return false;
        //    }

        //    if (!await Wait.For(() => LokiPoe.InGameState.ChallengesUi.IsLegacyTabSelected, "switching to legacy tab"))
        //        return false;

        //    if (Settings.Instance.ArtificialDelays)
        //        await Wait.ArtificialDelay();

        //    return true;
        //}

        public static IEnumerable<Item> GetExcessCurrency(string name)
        {
            var currency = InventoryItems.FindAll(c => c.Name == name);

            if (currency.Count <= 1)
                return Enumerable.Empty<Item>();

            return currency.OrderByDescending(c => c.StackCount).Skip(1).ToList();
        }

        public static bool StashTabCanFitItem(Vector2i itemPos)
        {
            var item = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.FindItemByPos(itemPos);
            if (item == null)
            {
                GlobalLog.Error($"[StashCanFitItem] Fail to find item at {itemPos} in player's inventory.");
                return false;
            }

            var tabType = LokiPoe.InGameState.StashUi.StashTabInfo.TabType;
            if (tabType == InventoryTabType.Currency)
            {
                var name = item.Name;
                var stackCount = item.StackCount;
                var control = GetCurrencyControl(name);

                if (control != null && control.CanFit(name, stackCount))
                    return true;

                return LokiPoe.InGameState.StashUi.CurrencyTab.NonCurrency.Any(miscControl => miscControl.CanFit(name, stackCount));
            }
            if (tabType == InventoryTabType.Essence)
            {
                var name = item.Name;
                var stackCount = item.StackCount;
                var control = LokiPoe.InGameState.StashUi.EssenceTab.GetInventoryControlForMetadata(item.Metadata);

                if (control != null && control.CanFit(name, stackCount))
                    return true;

                return LokiPoe.InGameState.StashUi.EssenceTab.NonEssences.Any(miscControl => miscControl.CanFit(name, stackCount));
            }
            if (tabType == InventoryTabType.Divination)
            {
                var control = LokiPoe.InGameState.StashUi.DivinationTab.GetInventoryControlForMetadata(item.Metadata);
                return control != null && control.CanFit(item.Name, item.StackCount);
            }
            if (tabType == InventoryTabType.Fragment)
            {
                var control = LokiPoe.InGameState.StashUi.FragmentTab.GetInventoryControlForMetadata(item.Metadata);
                return control != null && control.CanFit(item.Name, item.StackCount);
            }
            if (tabType == InventoryTabType.Map)
            {
                GlobalLog.Error("[StashTabCanFitItem] Map tab is unsupported. Returning false.");
                return false;
            }
            return LokiPoe.InGameState.StashUi.InventoryControl.Inventory.CanFitItem(item.Size);
        }

        public static int GetCurrencyAmountInStashTab(string currencyName)
        {
            int total = 0;
            var tabType = LokiPoe.InGameState.StashUi.StashTabInfo.TabType;

            if (tabType == InventoryTabType.Currency)
            {
                var control = GetCurrencyControl(currencyName);
                if (control != null)
                {
                    var item = control.CustomTabItem;
                    if (item != null)
                        total += item.StackCount;
                }
                foreach (var miscControl in LokiPoe.InGameState.StashUi.CurrencyTab.NonCurrency)
                {
                    var item = miscControl.CustomTabItem;
                    if (item != null && item.Name == currencyName)
                        total += item.StackCount;
                }
                return total;
            }
            if (tabType == InventoryTabType.Essence)
            {
                foreach (var miscControl in LokiPoe.InGameState.StashUi.EssenceTab.NonEssences)
                {
                    var item = miscControl.CustomTabItem;
                    if (item != null && item.Name == currencyName)
                        total += item.StackCount;
                }
                return total;
            }

            if (tabType == InventoryTabType.Divination ||
                tabType == InventoryTabType.Map ||
                tabType == InventoryTabType.Fragment)
                return 0;

            foreach (var item in StashTabItems)
            {
                if (item.Name == currencyName)
                    total += item.StackCount;
            }
            return total;
        }

        public static async Task<WithdrawResult> WithdrawCurrency(string name)
        {
            foreach (var tab in Settings.Instance.GetTabsForCurrency(name))
            {
                GlobalLog.Debug($"[WithdrawCurrency] Looking for \"{name}\" in \"{tab}\" tab.");

                if (!await OpenStashTab(tab))
                    return WithdrawResult.Error;

                var tabType = LokiPoe.InGameState.StashUi.StashTabInfo.TabType;

                if (tabType == InventoryTabType.Currency)
                {
                    var control = GetControlWithCurrency(name);
                    if (control == null)
                    {
                        GlobalLog.Debug($"[WithdrawCurrency] There are no \"{name}\" in \"{tab}\" tab.");
                        continue;
                    }

                    if (!await FastMoveFromPremiumStashTab(control))
                        return WithdrawResult.Error;

                    GlobalLog.Debug($"[WithdrawCurrency] \"{name}\" have been successfully taken from \"{tab}\" tab.");
                    return WithdrawResult.Success;
                }
                if (tabType == InventoryTabType.Essence)
                {
                    var control = LokiPoe.InGameState.StashUi.EssenceTab.NonEssences.FirstOrDefault(c => c.CustomTabItem?.Name == name);
                    if (control == null)
                    {
                        GlobalLog.Debug($"[WithdrawCurrency] There are no \"{name}\" in \"{tab}\" tab.");
                        continue;
                    }

                    if (!await FastMoveFromPremiumStashTab(control))
                        return WithdrawResult.Error;

                    GlobalLog.Debug($"[WithdrawCurrency] \"{name}\" have been successfully taken from \"{tab}\" tab.");
                    return WithdrawResult.Success;
                }
                if (tabType == InventoryTabType.Divination ||
                    tabType == InventoryTabType.Map ||
                    tabType == InventoryTabType.Fragment)
                {
                    GlobalLog.Error($"[WithdrawCurrency] Unsupported behavior. Current stash tab is {tabType}.");
                    continue;
                }
                var item = StashTabItems.Where(i => i.Name == name).OrderByDescending(i => i.StackCount).FirstOrDefault();
                if (item == null)
                {
                    GlobalLog.Debug($"[WithdrawCurrency] There are no \"{name}\" in \"{tab}\" tab.");
                    continue;
                }

                if (!await FastMoveFromStashTab(item.LocationTopLeft))
                    return WithdrawResult.Error;

                GlobalLog.Debug($"[WithdrawCurrency] \"{name}\" have been successfully taken from \"{tab}\" tab.");
                return WithdrawResult.Success;
            }
            return WithdrawResult.Unavailable;
        }

        public static async Task<bool> FindTabWithCurrency(string name)
        {
            var tabs = new List<string>(Settings.Instance.GetTabsForCurrency(name));

            // Moving currently opened stash tab to the front of the list, so bot does search in it first
            if (tabs.Count > 1 && LokiPoe.InGameState.StashUi.IsOpened)
            {
                var currentTab = LokiPoe.InGameState.StashUi.StashTabInfo.DisplayName;
                var index = tabs.IndexOf(currentTab);
                if (index > 0)
                {
                    var tab = tabs[index];
                    tabs.RemoveAt(index);
                    tabs.Insert(0, tab);
                }
            }

            foreach (var tab in tabs)
            {
                GlobalLog.Debug($"[FindTabWithCurrency] Looking for \"{name}\" in \"{tab}\" tab.");

                if (!await OpenStashTab(tab))
                {
                    ErrorManager.ReportError();
                    continue;
                }
                if (LokiPoe.InGameState.StashUi.StashTabInfo.IsPublicFlagged)
                {
                    GlobalLog.Error($"[FindTabWithCurrency] Stash tab \"{tab}\" is public. Cannot use currency from it.");
                    continue;
                }
                var amount = GetCurrencyAmountInStashTab(name);
                if (amount > 0)
                {
                    GlobalLog.Debug($"[FindTabWithCurrency] Found {amount} \"{name}\" in \"{tab}\" tab.");
                    return true;
                }
                GlobalLog.Debug($"[FindTabWithCurrency] There are no \"{name}\" in \"{tab}\" tab.");
            }
            return false;
        }

        public static InventoryControlWrapper GetControlWithCurrency(string currencyName)
        {
            var control = GetCurrencyControl(currencyName);

            if (control?.CustomTabItem != null)
                return control;

            return LokiPoe.InGameState.StashUi.CurrencyTab.NonCurrency.FirstOrDefault(c => c.CustomTabItem?.Name == currencyName);
        }

        public static List<InventoryControlWrapper> GetControlsWithCurrency(string currencyName)
        {
            var controls = new List<InventoryControlWrapper>();

            var control = GetCurrencyControl(currencyName);

            if (control?.CustomTabItem != null)
                controls.Add(control);

            foreach (var miscControl in LokiPoe.InGameState.StashUi.CurrencyTab.NonCurrency)
            {
                if (miscControl.CustomTabItem?.Name == currencyName)
                    controls.Add(miscControl);
            }
            return controls;
        }

        #region Fast moving

        public static async Task<bool> FastMoveFromInventory(Vector2i itemPos)
        {
            var item = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.FindItemByPos(itemPos);
            if (item == null)
            {
                GlobalLog.Error($"[FastMoveFromInventory] Fail to find item at {itemPos} in player's inventory.");
                return false;
            }

            var itemName = item.FullName;
            GlobalLog.Debug($"[FastMoveFromInventory] Fast moving \"{itemName}\" at {itemPos} from player's inventory.");

            var err = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.FastMove(item.LocalId);
            if (err != FastMoveResult.None)
            {
                GlobalLog.Error($"[FastMoveFromInventory] Fast move error: \"{err}\".");
                return false;
            }

            if (await Wait.For(() => LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.FindItemByPos(itemPos) == null, "fast move"))
            {
                GlobalLog.Debug($"[FastMoveFromInventory] \"{itemName}\" at {itemPos} has been successfully fast moved from player's inventory.");

                if (Settings.Instance.ArtificialDelays)
                    await Wait.ArtificialDelay();

                return true;
            }
            GlobalLog.Error($"[FastMoveFromInventory] Fast move timeout for \"{itemName}\" at {itemPos} in player's inventory.");
            return false;
        }

        public static async Task<bool> FastMoveToTrade(Vector2i itemPos)
        {
            var item = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.FindItemByPos(itemPos);
            if (item == null)
            {
                GlobalLog.Error($"[FastMoveToVendor] Fail to find item at {itemPos} in player's inventory.");
                return false;
            }

            var itemName = item.FullName;
            GlobalLog.Debug($"[FastMoveToVendor] Fast moving \"{itemName}\" at {itemPos} from player's inventory.");

            var err = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.FastMove(item.LocalId);
            if (err != FastMoveResult.None)
            {
                GlobalLog.Error($"[FastMoveToVendor] Fast move error: \"{err}\".");
                return false;
            }

            if (await Wait.For(() =>
                {
                    var movedItem =
                        LokiPoe.InGameState.CardTradeUi.InventoryControl.Inventory.FindItemByFullName(itemName);
                    //var movedItem = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.FindItemByPos(itemPos);
                    if (movedItem == null)
                    {
                        GlobalLog.Error("[FastMoveToVendor] Unexpected error. Item became null instead of transparent.");
                        return false;
                    }
                    return movedItem != null;
                }, "fast move"))
            {
                GlobalLog.Debug($"[FastMoveToVendor] \"{itemName}\" at {itemPos} has been successfully fast moved from player's inventory.");

                if (Settings.Instance.ArtificialDelays)
                    await Wait.ArtificialDelay();

                return true;
            }
            GlobalLog.Error($"[FastMoveToVendor] Fast move timeout for \"{itemName}\" at {itemPos} in player's inventory.");
            return false;
        }

        public static async Task<bool> FastMoveToVendor(Vector2i itemPos)
        {
            var item = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.FindItemByPos(itemPos);
            if (item == null)
            {
                GlobalLog.Error($"[FastMoveToVendor] Fail to find item at {itemPos} in player's inventory.");
                return false;
            }

            var itemName = item.FullName;
            GlobalLog.Debug($"[FastMoveToVendor] Fast moving \"{itemName}\" at {itemPos} from player's inventory.");

            var err = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.FastMove(item.LocalId);
            if (err != FastMoveResult.None && err != FastMoveResult.ItemTransparent)
            {
                GlobalLog.Error($"[FastMoveToVendor] Fast move error: \"{err}\".");
                return false;
            }

            if (await Wait.For(() =>
            {
                var movedItem = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.FindItemByPos(itemPos);
                if (movedItem == null)
                {
                    GlobalLog.Error("[FastMoveToVendor] Unexpected error. Item became null instead of transparent.");
                    return false;
                }
                return LokiPoe.InGameState.InventoryUi.InventoryControl_Main.IsItemTransparent(movedItem.LocalId);
            }, "fast move"))
            {
                GlobalLog.Debug($"[FastMoveToVendor] \"{itemName}\" at {itemPos} has been successfully fast moved from player's inventory.");

                if (Settings.Instance.ArtificialDelays)
                    await Wait.ArtificialDelay();

                return true;
            }
            GlobalLog.Error($"[FastMoveToVendor] Fast move timeout for \"{itemName}\" at {itemPos} in player's inventory.");
            return false;
        }

        public static async Task<bool> FastMoveFromStashTab(Vector2i itemPos)
        {
            var tabName = LokiPoe.InGameState.StashUi.TabControl.CurrentTabName;
            var item = LokiPoe.InGameState.StashUi.InventoryControl.Inventory.FindItemByPos(itemPos);
            if (item == null)
            {
                GlobalLog.Error($"[FastMoveFromStashTab] Fail to find item at {itemPos} in \"{tabName}\" tab.");
                return false;
            }

            var itemName = item.FullName;
            var stackCount = item.StackCount;
            GlobalLog.Debug($"[FastMoveFromStashTab] Fast moving \"{itemName}\" at {itemPos} from \"{tabName}\" tab.");

            var err = LokiPoe.InGameState.StashUi.InventoryControl.FastMove(item.LocalId);
            if (err != FastMoveResult.None)
            {
                GlobalLog.Error($"[FastMoveFromStashTab] Fast move error: \"{err}\".");
                return false;
            }

            if (await Wait.For(() =>
            {
                var i = LokiPoe.InGameState.StashUi.InventoryControl.Inventory.FindItemByPos(itemPos);
                return i == null || i.StackCount < stackCount;
            }, "fast move"))
            {
                GlobalLog.Debug($"[FastMoveFromStashTab] \"{itemName}\" at {itemPos} has been successfully fast moved from \"{tabName}\" tab.");

                if (Settings.Instance.ArtificialDelays)
                    await Wait.ArtificialDelay();

                return true;
            }
            GlobalLog.Error($"[FastMoveFromStashTab] Fast move timeout for \"{itemName}\" at {itemPos} in \"{tabName}\" tab.");
            return false;
        }

        public static async Task<bool> FastMoveFromPremiumStashTab(InventoryControlWrapper control)
        {
            if (control == null)
            {
                GlobalLog.Error("[FastMoveFromPremiumStashTab] Inventory control is null.");
                return false;
            }
            var item = control.CustomTabItem;
            if (item == null)
            {
                GlobalLog.Error("[FastMoveFromPremiumStashTab] Inventory control has no item.");
                return false;
            }

            var itemName = item.Name;
            var stackCount = item.StackCount;
            var tabName = LokiPoe.InGameState.StashUi.TabControl.CurrentTabName;

            GlobalLog.Debug($"[FastMoveFromPremiumStashTab] Fast moving \"{itemName}\" from \"{tabName}\" tab.");

            var moved = control.FastMove();
            if (moved != FastMoveResult.None)
            {
                GlobalLog.Error($"[FastMoveFromPremiumStashTab] Fast move error: \"{moved}\".");
                return false;
            }
            if (await Wait.For(() =>
            {
                var i = control.CustomTabItem;
                return i == null || i.StackCount < stackCount;
            }, "fast move"))
            {
                GlobalLog.Debug($"[FastMoveFromPremiumStashTab] \"{itemName}\" has been successfully fast moved from \"{tabName}\" tab.");

                if (Settings.Instance.ArtificialDelays)
                    await Wait.ArtificialDelay();

                return true;
            }
            GlobalLog.Error($"[FastMoveFromPremiumStashTab] Fast move timeout for \"{itemName}\" in \"{tabName}\" tab.");
            return false;
        }

        public static FastMoveResult FastMoveFromInvNoAffinity(int itemLocalId)
        {
            if (!LokiPoe.ProcessHookManager.IsEnabled)
            {
                return FastMoveResult.ProcessHookManagerNotEnabled;
            }

            LokiPoe.ProcessHookManager.ClearAllKeyStates();

            var inventorySlotUiElement = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.InventorySlotUiElement;
            var slot = inventorySlotUiElement.PlacementGraph.FirstOrDefaultS(s => s.Value.LocalId == itemLocalId);
            var clickPos = inventorySlotUiElement.SlotClickLocation(slot.Key);

            MouseManager.SetMousePosition(clickPos);
            LokiPoe.ProcessHookManager.SetKeyState(Keys.ControlKey, short.MinValue);
            LokiPoe.ProcessHookManager.SetKeyState(Keys.ShiftKey, short.MinValue);
            Thread.Sleep(20);
            MouseManager.ClickLMB(0, 0);
            Thread.Sleep(5);
            LokiPoe.ProcessHookManager.SetKeyState(Keys.ControlKey, 0);
            LokiPoe.ProcessHookManager.SetKeyState(Keys.ShiftKey, 0);

            return FastMoveResult.None;
        }

        public static FastMoveResult FastMoveFromVendorNoAffinity(int itemLocalId)
        {
            if (!LokiPoe.ProcessHookManager.IsEnabled)
            {
                return FastMoveResult.ProcessHookManagerNotEnabled;
            }

            LokiPoe.ProcessHookManager.ClearAllKeyStates();

            var inventorySlotUiElement = PurchaseUi.InventoryControl.InventorySlotUiElement;
            var slot = inventorySlotUiElement.PlacementGraph.FirstOrDefaultS(s => s.Value.LocalId == itemLocalId);
            var clickPos = inventorySlotUiElement.SlotClickLocation(slot.Key);

            MouseManager.SetMousePosition(clickPos);
            LokiPoe.ProcessHookManager.SetKeyState(Keys.ControlKey, short.MinValue);
            LokiPoe.ProcessHookManager.SetKeyState(Keys.ShiftKey, short.MinValue);
            Thread.Sleep(20);
            MouseManager.ClickLMB(0, 0);
            Thread.Sleep(5);
            LokiPoe.ProcessHookManager.SetKeyState(Keys.ControlKey, 0);
            LokiPoe.ProcessHookManager.SetKeyState(Keys.ShiftKey, 0);

            return FastMoveResult.None;
        }

        #endregion

        #region Extension methods

        public static int ItemAmount(this Inventory inventory, string itemName)
        {
            int amount = 0;
            foreach (var item in inventory.Items)
            {
                if (item.Name == itemName)
                    amount += item.StackCount;
            }
            return amount;
        }

        public static async Task<bool> PickItemToCursor(this InventoryControlWrapper inventory, Vector2i itemPos, bool rightClick = false)
        {
            var item = inventory.Inventory.FindItemByPos((Vector2i) itemPos);
            if (item == null)
            {
                GlobalLog.Error($"[PickItemToCursor] Cannot find item at {itemPos}");
                return false;
            }

            GlobalLog.Debug($"[PickItemToCursor] Now going to pick \"{item.Name}\" at {itemPos} to cursor.");
            int id = item.LocalId;

            if (rightClick)
            {
                var err = inventory.UseItem(id);
                if (err != UseItemResult.None)
                {
                    GlobalLog.Error($"[PickItemToCursor] Fail to pick item to cursor. Error: \"{err}\".");
                    return false;
                }
            }
            else
            {
                var err = inventory.Pickup(id);
                if (err != PickupResult.None)
                {
                    GlobalLog.Error($"[PickItemToCursor] Fail to pick item to cursor. Error: \"{err}\".");
                    return false;
                }
            }
            return await Wait.For(() => Cursor.Item != null, "item appear under cursor");
        }

        public static async Task<bool> PickItemToCursor(this InventoryControlWrapper inventory, bool rightClick = false)
        {
            var item = inventory.CustomTabItem;
            if (item == null)
            {
                GlobalLog.Error("[PickItemToCursor] Custom inventory control is empty.");
                return false;
            }

            GlobalLog.Debug($"[PickItemToCursor] Now going to pick \"{item.Name}\" to cursor.");
            if (rightClick)
            {
                var err = inventory.UseItem();
                if (err != UseItemResult.None)
                {
                    GlobalLog.Error($"[PickItemToCursor] Fail to pick item to cursor. Error: \"{err}\".");
                    return false;
                }
            }
            else
            {
                var err = inventory.Pickup();
                if (err != PickupResult.None)
                {
                    GlobalLog.Error($"[PickItemToCursor] Fail to pick item to cursor. Error: \"{err}\".");
                    return false;
                }
            }
            return await Wait.For(() => Cursor.Item != null, "item appear under cursor");
        }

        public static async Task<bool> PlaceItemFromCursor(this InventoryControlWrapper inventory, Vector2i pos)
        {
            var cursorItem = Cursor.Item;
            if (cursorItem == null)
            {
                GlobalLog.Error("[PlaceItemFromCursor] Cursor item is null.");
                return false;
            }

            GlobalLog.Debug($"[PlaceItemFromCursor] Now going to place \"{cursorItem.Name}\" from cursor to {pos}.");

            //apply item on another item, if we are in VirtualUse mode
            if (Cursor.Mode == LokiPoe.InGameState.CursorItemModes.VirtualUse)
            {
                var destItem = inventory.Inventory.FindItemByPos(pos);
                if (destItem == null)
                {
                    GlobalLog.Error("[PlaceItemFromCursor] Destination item is null.");
                    return false;
                }
                int destItemId = destItem.LocalId;
                var applied = inventory.ApplyCursorTo(destItem.LocalId);
                if (applied != ApplyCursorResult.None)
                {
                    GlobalLog.Error($"[PlaceItemFromCursor] Fail to place item from cursor. Error: \"{applied}\".");
                    return false;
                }
                //wait for destination item change, it cannot become null, ID should change
                return await Wait.For(() =>
                {
                    var item = inventory.Inventory.FindItemByPos(pos);
                    return item != null && item.LocalId != destItemId;
                }, "destination item change");
            }

            //in other cases, place item to empty inventory slot or swap it with another item
            int cursorItemId = cursorItem.LocalId;
            var placed = inventory.PlaceCursorInto(pos.X, pos.Y, true);
            if (placed != PlaceCursorIntoResult.None)
            {
                GlobalLog.Error($"[PlaceItemFromCursor] Fail to place item from cursor. Error: \"{placed}\".");
                return false;
            }

            //wait for cursor item change, if we placed - it should become null, if we swapped - ID should change
            if (!await Wait.For(() =>
            {
                var item = Cursor.Item;
                return item == null || item.LocalId != cursorItemId;
            }, "cursor item change")) return false;

            if (Settings.Instance.ArtificialDelays)
                await Wait.ArtificialDelay();

            return true;
        }

        #endregion

        #region Helpers/private

        private static bool CanFit(this InventoryControlWrapper control, string itemName, int amount)
        {
            var item = control.CustomTabItem;

            if (item == null)
                return true;

            return item.Name == itemName && item.StackCount + amount <= 5000;
        }

        private static InventoryControlWrapper GetCurrencyControl(string currencyName)
        {
            return CurrencyControlDict.TryGetValue(currencyName, out var getControl) ? getControl() : null;
        }

        private static async Task<bool> OpenChallenges()
        {
            await Coroutines.CloseBlockingWindows();
            LokiPoe.Input.SimulateKeyEvent(LokiPoe.Input.Binding.open_challenges_panel, true, false, false);

            if (!await Wait.For(() => LokiPoe.InGameState.ChallengesUi.IsOpened, "challenges panel opening"))
                return false;

            if (Settings.Instance.ArtificialDelays)
                await Wait.ArtificialDelay();

            return true;
        }

        private static readonly Dictionary<string, Func<InventoryControlWrapper>> CurrencyControlDict = new Dictionary<string, Func<InventoryControlWrapper>>
        {
            [CurrencyNames.ScrollFragment] = () => LokiPoe.InGameState.StashUi.CurrencyTab.ScrollFragment,
            [CurrencyNames.TransmutationShard] = () => LokiPoe.InGameState.StashUi.CurrencyTab.TransmutationShard,
            [CurrencyNames.AlterationShard] = () => LokiPoe.InGameState.StashUi.CurrencyTab.AlterationShard,
            [CurrencyNames.AlchemyShard] = () => LokiPoe.InGameState.StashUi.CurrencyTab.AlchemyShard,
            [CurrencyNames.AnnulmentShard] = () => LokiPoe.InGameState.StashUi.CurrencyTab.AnnulmentShard,
            [CurrencyNames.ChaosShard] = () => LokiPoe.InGameState.StashUi.CurrencyTab.ChaosShard,
            [CurrencyNames.RegalShard] = () => LokiPoe.InGameState.StashUi.CurrencyTab.RegalShard,
            [CurrencyNames.ExaltedShard] = () => LokiPoe.InGameState.StashUi.CurrencyTab.ExaltedShard,
            [CurrencyNames.MirrorShard] = () => LokiPoe.InGameState.StashUi.CurrencyTab.MirrorShard,
            [CurrencyNames.Wisdom] = () => LokiPoe.InGameState.StashUi.CurrencyTab.ScrollOfWisdom,
            [CurrencyNames.Portal] = () => LokiPoe.InGameState.StashUi.CurrencyTab.PortalScroll,
            [CurrencyNames.Transmutation] = () => LokiPoe.InGameState.StashUi.CurrencyTab.OrbOfTransmutation,
            [CurrencyNames.Augmentation] = () => LokiPoe.InGameState.StashUi.CurrencyTab.OrbOfAugmentation,
            [CurrencyNames.Alteration] = () => LokiPoe.InGameState.StashUi.CurrencyTab.OrbOfAlteration,
            [CurrencyNames.Scrap] = () => LokiPoe.InGameState.StashUi.CurrencyTab.ArmourersScrap,
            [CurrencyNames.Whetstone] = () => LokiPoe.InGameState.StashUi.CurrencyTab.BlacksmithsWhetstone,
            [CurrencyNames.Glassblower] = () => LokiPoe.InGameState.StashUi.CurrencyTab.GlassblowersBauble,
            [CurrencyNames.Chisel] = () => LokiPoe.InGameState.StashUi.CurrencyTab.CartographersChisel,
            [CurrencyNames.Chromatic] = () => LokiPoe.InGameState.StashUi.CurrencyTab.ChromaticOrb,
            [CurrencyNames.Chance] = () => LokiPoe.InGameState.StashUi.CurrencyTab.OrbOfChance,
            [CurrencyNames.Alchemy] = () => LokiPoe.InGameState.StashUi.CurrencyTab.OrbOfAlchemy,
            [CurrencyNames.Jeweller] = () => LokiPoe.InGameState.StashUi.CurrencyTab.JewellersOrb,
            [CurrencyNames.Fusing] = () => LokiPoe.InGameState.StashUi.CurrencyTab.OrbOfFusing,
            [CurrencyNames.Scouring] = () => LokiPoe.InGameState.StashUi.CurrencyTab.OrbOfScouring,
            [CurrencyNames.Blessed] = () => LokiPoe.InGameState.StashUi.CurrencyTab.BlessedOrb,
            [CurrencyNames.Regal] = () => LokiPoe.InGameState.StashUi.CurrencyTab.RegalOrb,
            [CurrencyNames.Chaos] = () => LokiPoe.InGameState.StashUi.CurrencyTab.ChaosOrb,
            [CurrencyNames.Vaal] = () => LokiPoe.InGameState.StashUi.CurrencyTab.VaalOrb,
            [CurrencyNames.Regret] = () => LokiPoe.InGameState.StashUi.CurrencyTab.OrbOfRegret,
            [CurrencyNames.Gemcutter] = () => LokiPoe.InGameState.StashUi.CurrencyTab.GemcuttersPrism,
            [CurrencyNames.Divine] = () => LokiPoe.InGameState.StashUi.CurrencyTab.DivineOrb,
            [CurrencyNames.Exalted] = () => LokiPoe.InGameState.StashUi.CurrencyTab.ExaltedOrb,
            [CurrencyNames.Mirror] = () => LokiPoe.InGameState.StashUi.CurrencyTab.MirrorOfKalandra,
            //[CurrencyNames.SilverCoin] = () => LokiPoe.InGameState.StashUi.CurrencyTab.SilverCoin,
            //[CurrencyNames.SextantApprentice] = () => LokiPoe.InGameState.StashUi.CurrencyTab.ApprenticeCartographersSextant,
            //[CurrencyNames.SextantJourneyman] = () => LokiPoe.InGameState.StashUi.CurrencyTab.JourneymanCartographersSextant,
            [CurrencyNames.AwakenedSextant] = () => LokiPoe.InGameState.StashUi.CurrencyTab.AwakenedSextant,
            [CurrencyNames.Annulment] = () => LokiPoe.InGameState.StashUi.CurrencyTab.OrbOfAnnulment,
        };

        #endregion
    }
}