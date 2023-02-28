using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms.VisualStyles;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensionsSimulacrum;
using AllForOne.SimpleEXtensionsSimulacrum.CachedObjects;
using ExSettings = AllForOne.SimpleEXtensionsSimulacrum.Settings;
using LootItemTask = AllForOne.SimpleEXtensionsSimulacrum.CommonTasks.LootItemTask;
using static DreamPoeBot.Loki.Game.LokiPoe.InGameState;
using DreamPoeBot.Loki.Game;

namespace AllForOne.Simulacrum
{
    public class ApplyIncubators : ITask
    {
        public static bool Available = true;
        public static bool isAvailable = true;
        public async Task<bool> Run()
        {
            if (!LootItemTask.MustStash)
                return false;
            if (!isAvailable)
                return false;

            List<Item> incubators = Inventories.InventoryItems.FindAll(i => i.Metadata.Contains("CurrencyIncubation"));
            if (incubators.Count == 0)
                return false;

            var invControls = InventoryUi.AllInventoryControls;
            foreach (var invControl in invControls)
            {
                if ((invControl.Inventory.PageSlot != InventorySlot.Flasks) &&
                    (invControl.Inventory.PageSlot != InventorySlot.Main)
                    && (invControl.Inventory.Items.Count != 0))
                {
                    isAvailable = false;
                    if (!invControl.Inventory.Items.FirstOrDefault().HasIncubator)
                    {
                        isAvailable = true;
                        if (!InventoryUi.IsOpened)
                        {
                            await Inventories.OpenInventory();
                            await Coroutines.LatencyWait(3);
                        }
                        var pos = incubators.FirstOrDefault().LocationTopLeft;
                        await InventoryUi.InventoryControl_Main.PickItemToCursor(pos, true);
                        await Coroutines.LatencyWait(2);
                        await invControl.PlaceItemFromCursor(new Vector2i(0,0));
                        await Coroutines.LatencyWait(2);
                        incubators = Inventories.InventoryItems.FindAll(i => i.Metadata.Contains("CurrencyIncubation"));
                        if (incubators.Count == 0)
                        {
                            await Coroutines.CloseBlockingWindows();
                            return true;
                        }
                    }
                }
            }

            Available = false;
            LootItemTask.MustStash = true;
            return true;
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

        public string Name => "ApplyIncubators";
        public string Description => "Task for applying Incubators";
        public string Author => "Bibus";
        public string Version => "0.1";

        #endregion
    }
}