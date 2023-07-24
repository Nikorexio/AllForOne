using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AllForOne.SimpleEXtensionsSimulacrum.CachedObjects;
using AllForOne.SimpleEXtensionsSimulacrum;
using AllForOne.SimpleEXtensionsSimulacrum.Global;
using AllForOne.SimpleEXtensionsSimulacrum.Positions;
using DreamPoeBot.BotFramework;
using DreamPoeBot.Loki.Controllers;
using DreamPoeBot.Loki.Game.NativeWrappers;
using SpecialObjectTask = AllForOne.Simulacrum.SpecialObjectTask;
using DreamPoeBot.Loki.Models;

namespace AllForOne.SimpleEXtensionsSimulacrum.CommonTasks
{
	public class LootItemTask : ITask
	{
		private const int MaxItemPickupAttempts = 10;
		private static readonly Interval LogInterval = new Interval(1000);
        private int attempts = 0;
        private bool blob = false;
        public static bool MustStash = false;
        public static bool Looted = false;
        public static int timesScrolled = 0;

		public static bool IsPoeFiltered(WorldItem worldItem) =>
            worldItem.Components.RenderComponent.InteractCenterWorld == Vector3.Zero;

		private CachedWorldItem _item;

        public async Task<bool> Run()
        {
            //if (!FollowBotSettings.Instance.ShouldLoot) return false;

			if (!World.CurrentArea.IsCombatArea && !MustStash)
                return false;
            if (!SpecialObjectTask.MustLoot)
            {
                MustStash = false;
                return false;
            }
            var itemFilter = ItemEvaluator.Instance;
            GlobalLog.Warn("loot must loot");
            await Wait.SleepSafe(500);
            List<MinimapIconWrapper> icons = LokiPoe.InstanceInfo.MinimapIcons.FindAll(i => i.MinimapIcon.Name.Contains("LootFilterLargeRedStar"));
            List<CachedWorldItem> items = CombatAreaCache.Current.Items;
            List<CachedWorldItem> validItems = new List<CachedWorldItem>();

            var allItems = items.FindAll(i => !i.Ignored && !i.Unwalkable);
            if (allItems.Count == 0)
            {
                MustStash = true;
                SpecialObjectTask.Objects.Clear();
                SpecialObjectTask.MustLoot = false;
                return false;
            }
            //var refPos = FollowBot.Leader != null ? FollowBot.Leader.Position : LokiPoe.Me.Position;

            await PlayerAction.EnableAlwaysHighlight();
			validItems = allItems.FindAll(i => i != null && i.Object != null && !i.Ignored && !i.Unwalkable && itemFilter.Match(i.Object.Item, EvaluationType.PickUp));
			var itToFarCount = allItems.Count - validItems.Count;
            

            if (validItems.Count == 0)
            {
                if (itToFarCount > 0)
                {
                    foreach (var ittem in allItems)
                    {
                        items.Remove(ittem);
                        _item = null;
                    }
                    GlobalLog.Warn($"[LootItemTask] {itToFarCount} will be ignored B/C they are to far away. (Increase MaxLootDistance or bring the Leader closerto them.)");
                }
                SpecialObjectTask.MustLoot = false;
				return false;
            }

			//if (_item == null)
			//{
            //  _item = validItems.OrderBy(i => i.Position.DistanceSqr).First();
			//}
            
            foreach (var _item in validItems)
            {
                //if (_item.Position.AsVector.Distance(FollowBot.Leader != null
                //        ? FollowBot.Leader.Position
                //        : LokiPoe.Me.Position) > FollowBotSettings.Instance.MaxLootDistance)
                //{
                //    _item = null;
                //    return true;
                //}

                if (!CanFit(_item.Size, Inventories.AvailableInventorySquares) &&
                    _item.Position.Name != CurrencyNames.Mirror && _item.Position.Name != CurrencyNames.MirrorShard &&
                    _item.Position.Name != CurrencyNames.Exalted && _item.Position.Name != CurrencyNames.Divine &&
                    _item.Position.Name != CurrencyNames.FracturingOrb &&
                    _item.Position.Name != CurrencyNames.FracturingShard && _item.Rarity != Rarity.Quest &&
                    !(_item.Position.Name.ContainsIgnorecase("kalandra")))
                {
                    if (icons.Count != 0)
                    {
                        blob = true;
                        goto here;
                    }

                    GlobalLog.Warn($"[LootItemTask] No room in inventory for {_item.Position.Name}");
                    _item.Ignored = true;
                    //_item = null;
                    return true;
                }

                if (!CanFit(_item.Size, Inventories.AvailableInventorySquares) &&
                    _item.Position.Name == CurrencyNames.Mirror && _item.Position.Name == CurrencyNames.MirrorShard &&
                    _item.Position.Name == CurrencyNames.Exalted && _item.Position.Name == CurrencyNames.Divine &&
                    _item.Position.Name != CurrencyNames.FracturingOrb &&
                    _item.Position.Name != CurrencyNames.FracturingShard &&
                    !(_item.Position.Name.ContainsIgnorecase("kalandra")))
                {
                    await Coroutines.FinishCurrentAction();

                    if (!await Inventories.OpenInventory())
                    {
                        ErrorManager.ReportError();
                        return true;
                    }

                    var firstRarePos = Inventories.InventoryItems
                        .Where(i => i.Rarity == Rarity.Normal || i.Rarity == Rarity.Magic || i.Rarity == Rarity.Rare ||
                                    i.Name.ContainsIgnorecase("wisdom") || i.Name.ContainsIgnorecase("transmut") ||
                                    i.Name.ContainsIgnorecase("augment")).ToList()[0].LocationTopLeft;

                    if (!await LokiPoe.InGameState.InventoryUi.InventoryControl_Main.PickItemToCursor(firstRarePos,
                            false))
                    {
                        ErrorManager.ReportError();
                    }

                    await Coroutines.CloseBlockingWindows();

                    await Wait.For(() => !LokiPoe.InGameState.InventoryUi.IsOpened, "inventory panel closing");

                    await Wait.LatencySleep();

                    MouseManager.PressLMB();
                    await Coroutines.FinishCurrentAction();
                }

                if (!CanFit(_item.Size, Inventories.AvailableInventorySquares) && _item.Rarity == Rarity.Quest)
                {
                    await Coroutines.FinishCurrentAction();

                    if (!await Inventories.OpenInventory())
                    {
                        ErrorManager.ReportError();
                        return true;
                    }

                    var firstRarePos = Inventories.InventoryItems
                        .Where(i =>
                            (i.Rarity == Rarity.Normal || i.Rarity == Rarity.Magic || i.Rarity == Rarity.Rare) &&
                            (i.Size.X >= _item.Size.X && i.Size.Y >= _item.Size.Y)).ToList()[0].LocationTopLeft;

                    if (!await LokiPoe.InGameState.InventoryUi.InventoryControl_Main.PickItemToCursor(firstRarePos,
                            false))
                    {
                        ErrorManager.ReportError();
                    }

                    await Coroutines.CloseBlockingWindows();

                    await Wait.For(() => !LokiPoe.InGameState.InventoryUi.IsOpened, "inventory panel closing");

                    await Wait.LatencySleep();

                    MouseManager.PressLMB();
                    await Coroutines.FinishCurrentAction();
                }

                here:
                if (blob)
                {
                    await Coroutines.FinishCurrentAction();

                    if (!await Inventories.OpenInventory())
                    {
                        ErrorManager.ReportError();
                        return true;
                    }

                    var firstRarePos = Inventories.InventoryItems
                        .Where(i => (i.Rarity == Rarity.Normal || i.Rarity == Rarity.Magic || i.Rarity == Rarity.Rare ||
                                     (i.Rarity == Rarity.Unique && i.ItemType != InventoryType.Belt &&
                                      i.ItemType != InventoryType.PassiveTree)
                                     || i.Name.ContainsIgnorecase("wisdom") || i.Name.ContainsIgnorecase("transmut") ||
                                     i.Name.ContainsIgnorecase("augment") || i.Name.ContainsIgnorecase("chaos") ||
                                     i.Name.ContainsIgnorecase("vaal") || i.Name.ContainsIgnorecase("regal") ||
                                     i.Name.ContainsIgnorecase("regret") || i.Name.ContainsIgnorecase("horizon")
                                     || i.Name.ContainsIgnorecase("scouring")) &&
                                    (i.Size.X >= _item.Size.X && i.Size.Y >= _item.Size.Y)).ToList()[0].LocationTopLeft;

                    if (!await LokiPoe.InGameState.InventoryUi.InventoryControl_Main.PickItemToCursor(firstRarePos,
                            false))
                    {
                        ErrorManager.ReportError();
                    }

                    await Coroutines.CloseBlockingWindows();

                    await Wait.For(() => !LokiPoe.InGameState.InventoryUi.IsOpened, "inventory panel closing");

                    await Wait.LatencySleep();

                    MouseManager.PressLMB();
                    await Coroutines.FinishCurrentAction();
                    blob = false;
                }

                WalkablePosition pos = _item.Position;
                creck:
                if (pos.Distance > 5 || pos.PathDistance > 10)
                {
                    if (LogInterval.Elapsed)
                    {
                        GlobalLog.Debug($"[LootItemTask] Items to pick up: {validItems.Count}");
                        GlobalLog.Debug($"[LootItemTask] Moving to {pos}");
                    }

                    // Cast Phase run if we have it.
                    // FollowBot.PhaseRun();
                    
                    if (!PlayerMoverManager.MoveTowards(pos))
                    {
                        if (_item.Object != null)
                        {
                            GlobalLog.Error($"[LootItemTask] Fail to move to {pos}. Marking this item as unwalkable.");
                            _item.Unwalkable = true;
                            //_item = null;
                        }
                        else
                        {
                            GlobalLog.Error(
                                $"[LootItemTask] Fail to move to {pos}. item Object is null, removing item from the cache and reevaluating it.");
                            CombatAreaCache.Current.RemoveItemFromCache(_item);
                            //_item = null;
                        }
                    }
                }

                WorldItem itemObj = _item?.Object;
                if (itemObj == null)
                {
                    items.Remove(_item);
                    //_item = null;
                    return true;
                }

                if(itemObj.PathDistance() > 2)
                    PlayerMoverManager.MoveTowards(itemObj.Position);

                if (attempts % 2 == 0)
                {
                    MouseManager.ScrollMouseUp();
                    timesScrolled++;
                }

                if (attempts % 3 == 0)
                {
                    await PlayerAction.DisableAlwaysHighlight();
                }

                await PlayerAction.EnableAlwaysHighlight();

                GlobalLog.Debug($"[LootItemTask] Now picking up {pos}");

                CachedItem cached = new CachedItem(itemObj.Item);

                int minTimeout = 300;
                int timeout = Math.Max(LatencyTracker.Average * 2, minTimeout);
                PlayerMoverManager.MoveTowards(itemObj.Position);
                await Coroutines.FinishCurrentAction();
                LokiPoe.ProcessHookManager.ClearAllKeyStates();
                if (await FastInteraction(itemObj))
                {
                    await Coroutines.LatencyWait();
                    if (await Wait.For(() => _item.Object == null, "item pick up", 5, timeout))
                    {
                        items.Remove(_item);
                        //_item = null;
                        GlobalLog.Info($"[Events] Item looted ({cached.Name})");
                        Utility.BroadcastMessage(this, Events.Messages.ItemLootedEvent, cached);
                    }

                    //return true;
                }

                if (_item.Position.Name == CurrencyNames.Mirror)
                {
                    attempts = 0;
                }
                else
                {
                    attempts = ++_item.InteractionAttempts;
                }

                if (attempts > MaxItemPickupAttempts)
                {
                    if (_item.Position.Name == CurrencyNames.Mirror)
                    {
                        string errorName = "[LootItemTask] Fail to pick up the Mirror of Kalandra!!!!!!";
                        GlobalLog.Error(errorName);
                    }
                    else
                    {
                        GlobalLog.Error(
                            "[LootItemTask] All attempts to pick up an item have been spent. Now ignoring it.");
                        _item.Ignored = true;
                        //_item = null;
                    }

                    return true;
                }
                
            }
            Looted = true;
            return true;
        }

        private static async Task<bool> FastInteraction(WorldItem item)
        {
            if (item == null) return false;
            var label = item.WorldItemLabel;
            //if (label.Coordinate.X < LokiPoe.ClientWindowInfo.Client.Left ||
            //    label.Coordinate.Y < LokiPoe.ClientWindowInfo.Client.Top) return false;

            //if (label.Coordinate.X + label.Size.X > LokiPoe.ClientWindowInfo.Client.Right ||
            //    label.Coordinate.Y + label.Size.Y > LokiPoe.ClientWindowInfo.Client.Bottom * 0.85) return false;
            var found = false;
            var point = Vector2i.Zero;
            bool useHighlight = false;
            bool useBound = false;
			if (LokiPoe.Input.Binding.KeyPickup == LokiPoe.ConfigManager.KeyPickupType.UseHighlightKey)
            {
                //GlobalLog.Info($"[FastInteraction] pressing UseHighlightKey Key [{LokiPoe.Input.Binding.highlight_combo.Modifier} + {LokiPoe.Input.Binding.highlight_combo.Key}]");
				LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.highlight_combo.Key, -32768, LokiPoe.Input.Binding.highlight_combo.Modifier);
                useHighlight = true;
                await Wait.SleepSafe(10);
            }
            if (LokiPoe.Input.Binding.KeyPickup == LokiPoe.ConfigManager.KeyPickupType.UseBoundKey)
            {
                //GlobalLog.Info($"[FastInteraction] pressing UseBoundKey [{LokiPoe.Input.Binding.enable_key_pickup_combo.Modifier} + {LokiPoe.Input.Binding.enable_key_pickup_combo.Key}]");
				LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.enable_key_pickup_combo.Key, -32768, LokiPoe.Input.Binding.enable_key_pickup_combo.Modifier);
                useBound = true;
				await Wait.SleepSafe(10);
			}

			for (int i = 1; i < 6; i++)
            {
                point = new Vector2i((int)(label.Coordinate.X + (label.Size.X / 7) * i), (int)(label.Coordinate.Y + (label.Size.Y / 2)));
                MouseManager.SetMousePosition(point, false);
                await Wait.SleepSafe(10);
				if (GameController.Instance.Game.IngameState.FrameUnderCursor == item.Entity.Address)
                {
					found = true;
                    break;
                }
            }

            if (!found)
            {
				if (useHighlight)
                {
                    LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.highlight_combo.Key, 0, LokiPoe.Input.Binding.highlight_combo.Modifier);
                    await Wait.SleepSafe(10);
				}

                //for (int i = 1; i < 6; i++)
                //{
                    
                //    await Wait.SleepSafe(30);
                //    label = item.WorldItemLabel;
                //    point = new Vector2i((int)(label.Coordinate.X + (label.Size.X / 7) * i), (int)(label.Coordinate.Y + (label.Size.Y / 2)));
                //    MouseManager.SetMousePosition(point, false);
                //    await Wait.SleepSafe(10);
                //    if (GameController.Instance.Game.IngameState.FrameUnderCursor == item.Entity.Address)
                //    {
                //        found = true;
                //        break;
                //    }
                //}

                if (useBound)
                {
                    LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.enable_key_pickup_combo.Key, 0, LokiPoe.Input.Binding.enable_key_pickup_combo.Modifier);
                    await Wait.SleepSafe(5);
				}
                return false;
            }
            MouseManager.ClickLMB(point.X, point.Y);
			await Wait.SleepSafe(10, 23);
			if (useHighlight)
            {
                LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.highlight_combo.Key, 0, LokiPoe.Input.Binding.highlight_combo.Modifier);
                await Wait.SleepSafe(10);
			}

            if (useBound)
            {
                LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.enable_key_pickup_combo.Key, 0, LokiPoe.Input.Binding.enable_key_pickup_combo.Modifier);
                await Wait.SleepSafe(10);
			}
            return true;
		}
		private static async Task<bool> MoveAway(int min, int max)
		{
			WorldPosition pos = WorldPosition.FindPathablePositionAtDistance(min, max, 5);
			if (pos == null)
			{
				GlobalLog.Debug("[LootItemTask] Fail to find any pathable position at distance.");
				return false;
			}
			await Move.AtOnce(pos, "distant position", 10);
			return true;
		}

		private static bool CanFit(Vector2i size, int availableSquares)
		{
            return LokiPoe.InstanceInfo.GetPlayerInventoryBySlot(InventorySlot.Main).CanFitItem(size);
		}

		public MessageResult Message(Message message)
		{
			string id = message.Id;
			if (id == Events.Messages.AreaChanged)
			{
				_item = null;
                return MessageResult.Processed;
			}
			if (id == "GetCurrentItem")
			{
				message.AddOutput(this, _item);
				return MessageResult.Processed;
			}
			if (id == "SetCurrentItem")
			{
				_item = message.GetInput<CachedWorldItem>();
				return MessageResult.Processed;
			}
			if (id == "ResetCurrentItem")
			{
				_item = null;
				return MessageResult.Processed;
			}

			return MessageResult.Unprocessed;
		}

        #region Unused interface methods

		public async Task<LogicResult> Logic(Logic logic)
		{
			return LogicResult.Unprovided;
		}

		public void Tick()
		{
		}

		public void Start()
		{
		}

		public void Stop()
		{
		}

		public string Name => "LootItemTask";
		public string Description => "Task that handles item looting.";
		public string Author => "Alcor75 Original idea by EXvault";
		public string Version => "3.0";

		#endregion
	}
}
