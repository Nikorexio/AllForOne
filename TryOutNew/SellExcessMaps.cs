using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensions;
using ExSettings = AllForOne.SimpleEXtensions.Settings;

namespace AllForOne.TryOutNew
{
    //ЗАДАЧА ДЛЯ БОССРАША/ПРОДАЖИ НЕ НУЖНЫХ МАП(ДИМА ПРОСИЛ)
    public class SellExcessMapsTask : ITask
    {
        private static readonly GeneralSettings Settings = GeneralSettings.Instance;
        //private static bool Enabled = true;

        List<string> _neededMaps = new List<string>()
        {
            "Carcass",
            "Dunes",
            "Atoll",
            "Tower",
            "Channel",
            "Promenade",
            "Underground Sea",
            "Cemetery",
            "Spider Forest",
            "Crimson Temple",
            "Putrid Cloister",
            "Twilight Temple",
            "Coward Trial",
            "City Square",
            "Pit Of Chimera",
            "Forge Of Phoenix",
            "Maze Of Minotaur",
            "Lair Of Hydra"
        };

        private bool Check(Item map)
        {
            if (map.MapArea != null && map.MapArea.Name != null)
                return _neededMaps.Contains(map.MapArea.Name);
            return true;
        }

        public async Task<bool> Run()
        {
            if (MapBot.IsOnRun)
                return false;

            var area = World.CurrentArea;

            if (!area.IsTown && !area.IsHideoutArea)
                return false;

            var firstMapTab = ExSettings.Instance.GetTabsForCategory(ExSettings.StashingCategory.Map).First();

            if (!await Inventories.OpenStashTab(firstMapTab))
            {
                GlobalLog.Error($"[SellExcessMapTask] Fail to open stash tab \"{firstMapTab}\".");
                return false;
            }

            var maps = new List<Item>();

            maps = Inventories.StashTabItems
                .Where(m => !Check(m)
                            && !m.ImplicitStats.TryGetValue(StatTypeGGG.MapElderBossVariation, out _)
                            && !m.ImplicitStats.TryGetValue(StatTypeGGG.MapContainsCitadel, out _)
                            && !m.Metadata.ContainsIgnorecase("SynthesisedWorld")).ToList();


            if (Inventories.AvailableInventorySquares < maps.Count)
            {
                GlobalLog.Error("[SellExcessMapTask] Not enough inventory space.");
                return false;
            }

            if (maps.Count == 0)
                return false;

            await Wait.SleepSafe(200);
            foreach (var map in maps)
            {
                if (!await Inventories.FastMoveFromStashTab(map.LocationTopLeft))
                {
                    ErrorManager.ReportError();
                    return true;
                }
            }

            var forSell = Inventories.InventoryItems.Where(i => i.IsMap()).Select(m => m.LocationTopLeft).ToList();

            if (forSell.Count == 0)
                return false;

            if (!await TownNpcs.SellItems(forSell))
                ErrorManager.ReportError();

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

        public string Name => "SellExcessMapTask";
        public string Description => "Task for selling maps which we don't need to farm";
        public string Author => "Bibus";
        public string Version => "1.0";

        #endregion
    }
}