using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AllForOne.SimpleEXtensions.CachedObjects;
using AllForOne.SimpleEXtensions.Global;
using AllForOne.SimpleEXtensions.Positions;
using DreamPoeBot.BotFramework;
using DreamPoeBot.Loki.Bot.Pathfinding;
using DreamPoeBot.Loki.Components;
using DreamPoeBot.Loki.Controllers;
using DreamPoeBot.Loki.Game.NativeWrappers;
using WorldItem = DreamPoeBot.Loki.Game.Objects.WorldItem;
using DreamPoeBot.Loki.Coroutine;
using System.Threading;

namespace AllForOne.SimpleEXtensions.CommonTasks
{
    public class LootItemTask : ITask
    {
        private const int MaxItemPickupAttempts = 10;
        private static readonly Interval LogInterval = new Interval(1000);
        private int attempts = 0;
        private bool blob = false;
        private static int timesScrolled = 0;

        public static bool IsPoeFiltered(WorldItem worldItem) =>
            worldItem.Components.RenderComponent.InteractCenterWorld == Vector3.Zero;

        public static List<CachedWorldItem> items;
        public static List<CachedWorldItem> validItems;
        int dangerRadius = 0;

        private CachedWorldItem _item;
        private static Dictionary<string, int> Threats = new Dictionary<string, int>
        {
            { "Metadata/Effects/Spells/monsters_effects/elemental_beacon_v2", 30 },
            { "Metadata/Projectiles/LightningTrap", 20 },
            { "MonsterTotemArchemesisObelisk", 20 },
            { "Metadata/Monsters/LeagueAffliction/Volatile/AfflictionVolatile", 20 },
            { "LegionMarakethBossSnipeProjectile", 20 },
            { "TrapFireRune", 20 },
            { "AfflictionDeamonPhysicalLeapSlam", 30 },
            { "LightningClone", 20 },
            { "Monsters/SaplingMonster/Objects/seed_Thorn", 20 },
            { "FlameBubbleVolatileSpawnDaemon", 20 },
            { "/LeagueArchnemesis/ToxicVolatile", 20 },
            { "Metadata/Monsters/VolatileCore/VolatileCoreArchnemesis", 20 },
            { "/super_blackhole/rig", 15 },
            { "/ao/meteor_fall.ao", 25 },
            { "/Hydra/frost_bolt/projectile.ao", 10 }
        };

        public async Task<bool> Run()
        {
            //if (!FollowBotSettings.Instance.ShouldLoot) return false;

            if (!World.CurrentArea.IsCombatArea)
                return false;
            List<MinimapIconWrapper> icons = new List<MinimapIconWrapper>();
            try
            {
                icons = LokiPoe.InstanceInfo.MinimapIcons.FindAll(i =>
                    i != null && i.NetworkObject != null && i.MinimapIcon != null &&
                    i.MinimapIcon.Name.Contains("LootFilterLargeRedStar"));
            }
            catch (ArgumentNullException exception)
            {
                GlobalLog.Warn(exception);
                throw;
            }

            items = CombatAreaCache.Current.Items;
            validItems = new List<CachedWorldItem>();
            var allItems = items.FindAll(i => i != null && !i.Ignored && !i.Unwalkable);
            if (allItems.Count == 0)
            {
                return false;
            }

            //var refPos = FollowBot.Leader != null ? FollowBot.Leader.Position : LokiPoe.Me.Position;
            await PlayerAction.EnableAlwaysHighlight();
            validItems = allItems.FindAll(i => i != null && !i.Ignored && !i.Unwalkable);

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

                    GlobalLog.Warn(
                        $"[LootItemTask] {itToFarCount} will be ignored B/C they are to far away. (Increase MaxLootDistance or bring the Leader closerto them.)");
                }

                return false;
            }

            if (_item == null)
            {
                _item = validItems.OrderBy(i => i.Position.DistanceSqr).First();
            }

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
                _item = null;
                return true;
            }

            if (!CanFit(_item.Size, Inventories.AvailableInventorySquares) &&
                _item.Position.Name == CurrencyNames.Mirror && _item.Position.Name == CurrencyNames.MirrorShard &&
                _item.Position.Name == CurrencyNames.Exalted && _item.Position.Name == CurrencyNames.Divine &&
                _item.Position.Name == CurrencyNames.FracturingOrb &&
                _item.Position.Name == CurrencyNames.FracturingShard &&
                (_item.Position.Name.ContainsIgnorecase("kalandra")))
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

                if (!await LokiPoe.InGameState.InventoryUi.InventoryControl_Main.PickItemToCursor(firstRarePos, false))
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
                    .Where(i => (i.Rarity == Rarity.Normal || i.Rarity == Rarity.Magic || i.Rarity == Rarity.Rare) &&
                                (i.Size.X >= _item.Size.X && i.Size.Y >= _item.Size.Y)).ToList()[0].LocationTopLeft;

                if (!await LokiPoe.InGameState.InventoryUi.InventoryControl_Main.PickItemToCursor(firstRarePos, false))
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
            //BASE IDEA OF DROPPING LESS VALUABLE CURRENCY TO PICKUP MORE VALUABLE ONE, REWORK, MAKE IT BETTER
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
                                (i.Size.X >= _item.Size.X && i.Size.Y >= _item.Size.Y)).ToList().FirstOrDefault().LocationTopLeft;


                if (!await LokiPoe.InGameState.InventoryUi.InventoryControl_Main.PickItemToCursor(firstRarePos, false))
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

            WorldItem itemObj = _item.Object;
            if (pos.PathDistance <= 70)
                itemObj = _item.Object;
            IEnumerable<CachedNetworkObject> surroundingObjects;
            {
                surroundingObjects = LokiPoe.ObjectManager.Objects
                    .Where(o => o.Distance <= 100)
                    .OrderBy(m => m.Distance)
                    .Select(o => new CachedNetworkObject()
                    {
                        Name = o.Name,
                        Distance = o.Distance,
                        Position = new Vector2i(o.Position.X, o.Position.Y),
                        Metadata = o.Metadata,
                        AnimatedPropertiesMetadata = o.AnimatedPropertiesMetadata
                    });
            }
            var dangerousObjects = surroundingObjects.Where(o =>
            {
                foreach (var variable in Threats.Keys)
                {
                    if (o.Metadata.ContainsIgnorecase(variable))
                        return true;
                    if (o.AnimatedPropertiesMetadata.ContainsIgnorecase(variable))
                        return true;
                }


                return false;
            });

            if (dangerousObjects.Any())
            {
                var nearestThreat = dangerousObjects.ClosestN();
                if (nearestThreat != null && nearestThreat.Distance <= 70)
                {
                    foreach (var VARIABLE in Threats)
                    {
                        if (nearestThreat.Metadata.ContainsIgnorecase(VARIABLE.Key))
                            dangerRadius = VARIABLE.Value;
                        if (nearestThreat.AnimatedPropertiesMetadata.ContainsIgnorecase(VARIABLE.Key))
                        {
                            dangerRadius = VARIABLE.Value;
                        }
                    }

                    if (nearestThreat.Distance <= dangerRadius ||
                        ExilePather.PathDistance(_item.Position.AsVector, nearestThreat.Position) <= dangerRadius)
                    {
                        return false;
                    }
                }
            }


            if (itemObj != null && ExilePather.CanObjectSee(LokiPoe.Me, itemObj) && pos.PathDistance <= 45)
            {
                LokiPoe.ProcessHookManager.ClearAllKeyStates();
                await Coroutines.FinishCurrentAction();
                {
                    if (await IsLabelCanBePointed(itemObj))
                    {
                        if (pos.PathDistance >= 26)
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(3, false, itemObj.Position, false);

                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                            }

                            goto pleps;
                        }
                        else if (pos.PathDistance >= 5 && pos.PathDistance <= 26)
                        {
                            var err1 = LokiPoe.InGameState.SkillBarHud.UseAt(4, false, itemObj.Position, false);

                            if (err1 != LokiPoe.InGameState.UseResult.None)
                            {
                            }

                            goto pleps;
                        }
                        else
                            goto pleps;
                    }
                }
            }


            if (pos.PathDistance >= 10)
                pos.Come();

            if (pos.IsFar || pos.IsFarByPath /*pos.Distance > 28 || pos.PathDistance > 32*/)
            {
                if (LogInterval.Elapsed)
                {
                    GlobalLog.Debug($"[LootItemTask] Items to pick up: {validItems.Count}");
                    GlobalLog.Debug($"[LootItemTask] Moving to {pos}");
                }

                // Cast Phase run if we have it.
                // FollowBot.PhaseRun();
                rofl:
                if (!PlayerMoverManager.MoveTowards(pos))
                {
                    if (_item.Object != null)
                    {
                        GlobalLog.Error($"[LootItemTask] Fail to move to {pos}. Marking this item as unwalkable.");
                        _item.Unwalkable = true;
                        _item = null;
                    }
                    else
                    {
                        GlobalLog.Error(
                            $"[LootItemTask] Fail to move to {pos}. item Object is null, removing item from the cache and reevaluating it.");
                        CombatAreaCache.Current.RemoveItemFromCache(_item);
                        _item = null;
                    }
                }

                StuckDetection.Tick();
                var d = LokiPoe.ObjectManager.AnyDoors.Closest();
                if (GCRoutine.GCRoutine.NumberOfMobsNear(LokiPoe.Me, 35) > 0 || LokiPoe.Me.IsDead ||
                    (d != null && d.PathDistance() < 20 && !d.IsOpened)) //||
                    //(_item.Object != null && !ExilePather.CanObjectSee(LokiPoe.Me, _item.Object)))
                {
                    return true;
                }
                else
                {
                    if (pos.PathDistance > 10)
                        goto rofl;
                }
            }

            itemObj = _item.Object;
            if (itemObj == null)
            {
                items.Remove(_item);
                _item = null;
                return true;
            }

            if (itemObj.PathDistance() >= 10)
                PlayerMoverManager.MoveTowards(itemObj.Position);

            if (attempts % 2 == 0)
            {
                await PlayerAction.DisableAlwaysHighlight();
            }
            pleps:
            await PlayerAction.EnableAlwaysHighlight();

            GlobalLog.Debug($"[LootItemTask] Now picking up {pos}");

            CachedItem cached = new CachedItem(itemObj.Item);

            int minTimeout = 200;
            int timeout = Math.Max(LatencyTracker.Average * 2, minTimeout);


            LokiPoe.ProcessHookManager.ClearAllKeyStates();
            await Coroutines.FinishCurrentAction();
            if (await FastInteraction(itemObj))
            {
                //await Coroutines.LatencyWait();
                if (await Wait.For(() => _item.Object == null, "item pick up", 30, timeout))
                {
                    items.Remove(_item);
                    _item = null;
                    GlobalLog.Info($"[Events] Item looted ({cached.Name})");
                    Utility.BroadcastMessage(this, Events.Messages.ItemLootedEvent, cached);
                }

                if (timesScrolled > 0)
                    for (int i = 0; i < timesScrolled + 1; i++)
                    {
                        MouseManager.ScrollMouseDown();
                        timesScrolled--;
                    }

                return true;
            }

            if (timesScrolled > 0)
                for (int i = 0; i < timesScrolled + 1; i++)
                {
                    MouseManager.ScrollMouseDown();
                    timesScrolled--;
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
                    GlobalLog.Error("[LootItemTask] All attempts to pick up an item have been spent. Now ignoring it.");
                    _item.Ignored = true;
                    _item = null;
                }

                return true;
            }


            return true;
        }

        private static async Task<bool> IsLabelCanBePointed(WorldItem item)
        {
            if (item == null) return false;
            var label = item.WorldItemLabel;
            var found = false;
            bool useHighlight = false;
            var point = Vector2i.Zero;
            for (int i = 1; i < 6; i++)
            {
                point = new Vector2i((int)(label.Coordinate.X + (label.Size.X / 7) * i),
                    (int)(label.Coordinate.Y + (label.Size.Y / 2)));
                MouseManager.SetMousePosition(point, false);
                await Wait.SleepSafe(13);
                if (GameController.Instance.Game.IngameState.FrameUnderCursor == item.Entity.Address)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                for (int i = 1; i < 6; i++)
                {
                    MouseManager.ScrollMouseUp();
                    timesScrolled++;
                    await Wait.SleepSafe(30);
                    label = item.WorldItemLabel;
                    point = new Vector2i((int)(label.Coordinate.X + (label.Size.X / 7) * i),
                        (int)(label.Coordinate.Y + (label.Size.Y / 2)));
                    MouseManager.SetMousePosition(point, false);
                    await Wait.SleepSafe(13);
                    if (GameController.Instance.Game.IngameState.FrameUnderCursor == item.Entity.Address)
                    {
                        found = true;
                        break;
                    }
                }


                if (!found)
                    return false;
            }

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
                LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.highlight_combo.Key, -32768,
                    LokiPoe.Input.Binding.highlight_combo.Modifier);
                useHighlight = true;
                await Wait.SleepSafe(13);
            }

            if (LokiPoe.Input.Binding.KeyPickup == LokiPoe.ConfigManager.KeyPickupType.UseBoundKey)
            {
                //GlobalLog.Info($"[FastInteraction] pressing UseBoundKey [{LokiPoe.Input.Binding.enable_key_pickup_combo.Modifier} + {LokiPoe.Input.Binding.enable_key_pickup_combo.Key}]");
                LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.enable_key_pickup_combo.Key, -32768,
                    LokiPoe.Input.Binding.enable_key_pickup_combo.Modifier);
                useBound = true;
                await Wait.SleepSafe(13);
            }

            for (int i = 1; i < 6; i++)
            {
                point = new Vector2i((int)(label.Coordinate.X + (label.Size.X / 7) * i),
                    (int)(label.Coordinate.Y + (label.Size.Y / 2)));
                MouseManager.SetMousePosition(point, false);
                await Wait.SleepSafe(13);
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
                    LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.highlight_combo.Key, 0,
                        LokiPoe.Input.Binding.highlight_combo.Modifier);
                    await Wait.SleepSafe(13);
                }

                for (int i = 1; i < 6; i++)
                {
                    MouseManager.ScrollMouseUp();
                    timesScrolled++;
                    await Wait.SleepSafe(30);
                    label = item.WorldItemLabel;
                    point = new Vector2i((int)(label.Coordinate.X + (label.Size.X / 7) * i),
                        (int)(label.Coordinate.Y + (label.Size.Y / 2)));
                    MouseManager.SetMousePosition(point, false);
                    await Wait.SleepSafe(13);
                    if (GameController.Instance.Game.IngameState.FrameUnderCursor == item.Entity.Address)
                    {
                        found = true;
                        break;
                    }
                }

                if (useBound)
                {
                    LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.enable_key_pickup_combo.Key, 0,
                        LokiPoe.Input.Binding.enable_key_pickup_combo.Modifier);
                    await Wait.SleepSafe(13);
                }

                if (!found)
                    return false;
            }

            MouseManager.ClickLMB(point.X, point.Y);
            await Wait.SleepSafe(13, 23);
            if (useHighlight)
            {
                LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.highlight_combo.Key, 0,
                    LokiPoe.Input.Binding.highlight_combo.Modifier);
                await Wait.SleepSafe(13);
            }

            if (useBound)
            {
                LokiPoe.ProcessHookManager.SetKeyState(LokiPoe.Input.Binding.enable_key_pickup_combo.Key, 0,
                    LokiPoe.Input.Binding.enable_key_pickup_combo.Modifier);
                await Wait.SleepSafe(13);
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