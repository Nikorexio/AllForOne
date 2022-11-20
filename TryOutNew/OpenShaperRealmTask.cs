using System.Linq;
using System.Threading.Tasks;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensions;

namespace AllForOne.TryOutNew
{
    public class OpenShaperRealmTask : ITask
    {
        internal static bool Enabled;
        private static int piece1, piece2, piece3, piece4 = piece1 = piece2 = piece3 = 0;
        public async Task<bool> Run()
        {
            if (!Enabled)
                return false;

            var area = World.CurrentArea;

            // This is more complicated after 3.0 because GGG added stairs to laboratory
            //if (!area.IsHideoutArea && !area.IsMapRoom)
            //    return false;

            if (area.IsHideoutArea)
                goto inProperArea;

            if (area.IsMapRoom)
            {
                if (await DeviceAreaTask.HandleStairs(true))
                    return true;

                goto inProperArea;
            }

            return false;

            inProperArea:
            //var map = Inventories.InventoryItems.Find(i => i.IsMap());
            var farm = Inventories.InventoryItems.FindAll(i => i.IsShaperFragment());
            //if (map == null)
            //{
            //    GlobalLog.Error("[OpenMapTask] There is no map in inventory.");
            //    Enabled = false;
            //    return true;
            //}
            if (farm.Count == 0)
            {
                GlobalLog.Error("[OpenMapTask] There is no fragments in inventory.");
                Enabled = false;
                return true;
            }
            //var mapPos = map.LocationTopLeft;

            if (!await PlayerAction.TryTo(OpenDevice, "Open Map Device", 3, 2000))
            {
                ErrorManager.ReportError();
                return true;
            }
            if (!await ClearDevice())
            {
                ErrorManager.ReportError();
                return true;
            }
            if (farm.Count != 0)
            {
                //one task to count pieces
                foreach (Item piece in farm)
                {
                    if (piece.Metadata.Contains("1"))
                    {
                        piece1++;
                    }
                    else if (piece.Metadata.Contains("2"))
                    {
                        piece2++;
                    }
                    else if (piece.Metadata.Contains("3"))
                    {
                        piece3++;
                    }
                    else if (piece.Metadata.Contains("4"))
                    {
                        piece4++;
                    }
                }

                //fastmove 4,3,1,2
                if (piece1 > 0 && piece2 > 0 && piece3 > 0 && piece4 > 0)
                {
                    if (!await PlayerAction.TryTo(
                            () => PlaceIntoDevice(farm.Find(p => p.Metadata.Contains("4")).LocationTopLeft),
                            "Place 1st piece into device", 3))
                    {
                        ErrorManager.ReportError();
                        return true;
                    }

                    if (!await PlayerAction.TryTo(
                            () => PlaceIntoDevice(farm.Find(p => p.Metadata.Contains("3")).LocationTopLeft),
                            "Place 2nd piece into device", 3))
                    {
                        ErrorManager.ReportError();
                        return true;
                    }

                    if (!await PlayerAction.TryTo(
                            () => PlaceIntoDevice(farm.Find(p => p.Metadata.Contains("1")).LocationTopLeft),
                            "Place 3rd piece into device", 3))
                    {
                        ErrorManager.ReportError();
                        return true;
                    }

                    if (!await PlayerAction.TryTo(
                            () => PlaceIntoDevice(farm.Find(p => p.Metadata.Contains("2")).LocationTopLeft),
                            "Place 4th piece into device", 3))
                    {
                        ErrorManager.ReportError();
                        return true;
                    }
                }

            }

            if (!await PlayerAction.TryTo(ActivateDevice, "Activate Map Device", 3))
            {
                ErrorManager.ReportError();
                return true;
            }

            await Wait.SleepSafe(500);
            await Wait.LatencySleep();

            var portal = LokiPoe.ObjectManager.Objects.Closest<Portal>();

            if (!await Wait.For(() =>
                    {
                        var p = portal.Fresh();
                        return p.IsTargetable && p.LeadsTo(a => a.Name.Contains("Shaper"));
                    },
                    "new Realm portals spawning", 500, 15000))
            {
                ErrorManager.ReportError();
                return true;
            }

            if (portal == null)
            {
                GlobalLog.Error("[OpenMapTask] Unknown error. Fail to find any portal near map device.");
                ErrorManager.ReportError();
                return true;
            }

            if (!await TakeMapPortal(portal))
                ErrorManager.ReportError();

            //var isTargetable = portal.IsTargetable;
            //if (isTargetable)
            //{
            //    if (!await Wait.For(() => !portal.Fresh().IsTargetable, "old map portals despawning", 200, 10000))
            //    {
            //        ErrorManager.ReportError();
            //        return true;
            //    }
            //}
            return true;
        }

        private static async Task<bool> OpenDevice()
        {
            if (MapDevice.IsOpen) return true;

            var device = LokiPoe.ObjectManager.MapDevice;
            if (device == null)
            {
                if (World.CurrentArea.IsHideoutArea)
                {
                    GlobalLog.Error("[OpenMapTask] Fail to find Map Device in hideout.");
                }
                else
                {
                    GlobalLog.Error("[OpenMapTask] Unknown error. Fail to find Map Device in Templar Laboratory.");
                }
                GlobalLog.Error("[OpenMapTask] Now stopping the bot because it cannot continue.");
                BotManager.Stop();
                return false;
            }

            GlobalLog.Debug("[OpenMapTask] Now going to open Map Device.");

            await device.WalkablePosition().ComeAtOnce();

            if (await PlayerAction.Interact(device, () => MapDevice.IsOpen, "Map Device opening"))
            {
                GlobalLog.Debug("[OpenMapTask] Map Device has been successfully opened.");
                return true;
            }
            GlobalLog.Debug("[OpenMapTask] Fail to open Map Device.");
            return false;
        }

        private static async Task<bool> ClearDevice()
        {
            var itemPositions = MapDevice.InventoryControl.Inventory.Items.Select(i => i.LocationTopLeft).ToList();
            if (itemPositions.Count == 0)
                return true;

            GlobalLog.Error("[OpenMapTask] Map Device is not empty. Now going to clean it.");

            foreach (var itemPos in itemPositions)
            {
                if (!await PlayerAction.TryTo(() => FastMoveFromDevice(itemPos), null, 2))
                    return false;
            }
            GlobalLog.Debug("[OpenMapTask] Map Device has been successfully cleaned.");
            return true;
        }

        private static async Task<bool> PlaceIntoDevice(Vector2i itemPos)
        {
            var oldCount = MapDevice.InventoryControl.Inventory.Items.Count;

            if (!await Inventories.FastMoveFromInventory(itemPos))
                return false;

            if (!await Wait.For(() => MapDevice.InventoryControl.Inventory.Items.Count == oldCount + 1, "item amount change in Map Device"))
                return false;

            await Wait.SleepSafe(200, 250);
            return true;
        }

        private static async Task<bool> ActivateDevice()
        {
            GlobalLog.Debug("[OpenMapTask] Now going to activate the Map Device.");

            await Wait.SleepSafe(500); // Additional delay to ensure Activate button is targetable

            var map = MapDevice.InventoryControl.Inventory.Items.Find(i => i.Class == ItemClasses.Map);
            if (map == null)
            {
                GlobalLog.Error("[OpenMapTask] Unexpected error. There is no map in the Map Device.");
                return false;
            }

            LokiPoe.InGameState.ActivateResult activated;

            if (World.CurrentArea.IsHideoutArea)
            {
                if (MapSettings.Instance.MapDict.TryGetValue(map.CleanName(), out var data) && data.ZanaMod > 0)
                {
                    //var modIndex = data.ZanaMod;
                    //var deviceOptions = LokiPoe.InGameState.MasterDeviceUi.ZanaMods;
                    //var maxIndex = deviceOptions.Count - 1;

                    //if (modIndex > maxIndex)
                    //{
                    //    GlobalLog.Error($"[OpenMapTask] Invalid Zana mod index {modIndex}. Map Device has only {maxIndex} indexes. Please correct your map settings.");
                    //    activated = LokiPoe.InGameState.MasterDeviceUi.Activate();
                    //}
                    //else if (deviceOptions[modIndex])
                    //{
                    //    GlobalLog.Warn("[OpenMapTask] Not enough currency to pay for Zana mod activation.");
                    //    activated = LokiPoe.InGameState.MasterDeviceUi.Activate();
                    //}
                    //else
                    //{
                    //    GlobalLog.Warn($"[OpenMapTask] Opening {map.Name} with {deviceOptions[modIndex].Item1} mod.");
                    //    activated = LokiPoe.InGameState.MasterDeviceUi.ActivateWithOption(modIndex);
                    //
                    //}
                    var devicesMods = LokiPoe.InGameState.MasterDeviceUi.ZanaMods;
                    var usedMod = LokiPoe.InGameState.MasterDeviceUi.ZanaMods[0];
                    LokiPoe.InGameState.MasterDeviceUi.SelectZanaMod(usedMod);
                    activated = LokiPoe.InGameState.MasterDeviceUi.Activate();

                }
                else
                {
                    activated = LokiPoe.InGameState.MasterDeviceUi.Activate();
                }
            }
            else
            {
                activated = LokiPoe.InGameState.MapDeviceUi.Activate();
            }

            if (activated != LokiPoe.InGameState.ActivateResult.None)
            {
                GlobalLog.Error($"[OpenMapTask] Fail to activate the Map Device. Error: \"{activated}\".");
                return false;
            }
            if (await Wait.For(() => !MapDevice.IsOpen, "Map Device closing"))
            {
                GlobalLog.Debug("[OpenMapTask] Map Device has been successfully activated.");
                return true;
            }
            GlobalLog.Error("[OpenMapTask] Fail to activate the Map Device.");
            return false;
        }

        private static async Task<bool> FastMoveFromDevice(Vector2i itemPos)
        {
            var item = MapDevice.InventoryControl.Inventory.FindItemByPos(itemPos);
            if (item == null)
            {
                GlobalLog.Error($"[FastMoveFromDevice] Fail to find item at {itemPos} in Map Device.");
                return false;
            }

            var itemName = item.FullName;

            GlobalLog.Debug($"[FastMoveFromDevice] Fast moving \"{itemName}\" at {itemPos} from Map Device.");

            var moved = MapDevice.InventoryControl.FastMove(item.LocalId);
            if (moved != FastMoveResult.None)
            {
                GlobalLog.Error($"[FastMoveFromDevice] Fast move error: \"{moved}\".");
                return false;
            }
            if (await Wait.For(() => MapDevice.InventoryControl.Inventory.FindItemByPos(itemPos) == null, "fast move"))
            {
                GlobalLog.Debug($"[FastMoveFromDevice] \"{itemName}\" at {itemPos} has been successfully fast moved from Map Device.");
                return true;
            }
            GlobalLog.Error($"[FastMoveFromDevice] Fast move timeout for \"{itemName}\" at {itemPos} in Map Device.");
            return false;
        }

        private static async Task<bool> TakeMapPortal(Portal portal, int attempts = 3)
        {
            for (int i = 1; i <= attempts; ++i)
            {
                if (!LokiPoe.IsInGame || World.CurrentArea.IsMap)
                    return true;

                GlobalLog.Debug($"[OpenMapTask] Take portal to map attempt: {i}/{attempts}");

                if (await PlayerAction.TakePortal(portal))
                    return true;

                await Wait.SleepSafe(1000);
            }
            return false;
        }

        public MessageResult Message(Message message)
        {
            if (message.Id == MapBot.Messages.NewMapEntered)
            {
                Enabled = false;
                return MessageResult.Processed;
            }
            return MessageResult.Unprocessed;
        }

        private static class MapDevice
        {
            public static bool IsOpen => World.CurrentArea.IsHideoutArea
                ? LokiPoe.InGameState.MasterDeviceUi.IsOpened
                : LokiPoe.InGameState.MapDeviceUi.IsOpened;

            public static InventoryControlWrapper InventoryControl => World.CurrentArea.IsHideoutArea
                ? LokiPoe.InGameState.MasterDeviceUi.InventoryControl
                : LokiPoe.InGameState.MapDeviceUi.InventoryControl;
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

        public string Name => "OpenShaperRealmTask";
        public string Description => "Task for opening realms via Map Device.";
        public string Author => "ExVault";
        public string Version => "1.0";

        #endregion
    }
}