using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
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
using static AllForOne.TryOutNew.SellMiscTask;
using System;

namespace AllForOne.Simulacrum
{
    public class SellMiscTask : ITask
    {
        private static readonly SimulacrumBotSettings Settings = SimulacrumBotSettings.Instance;
        private static IEnumerable<Item> StashGems => Inventories.StashTabItems.Where(i => i.Components.SkillGemComponent != null);
        private static List<int> GemQualitiesInCurrentTab => StashGems.Where(QGemFitsForSelling).Select(g => g.Quality).ToList();
        private static List<int> GemZeroQualitiesInCurrentTab => StashGems.Where(QZeroGemFitsForSelling).Select(g => g.Quality).ToList();
        private static GemSet _gcpSet;
        private static bool Available = true;
        private bool AvailableMisc = true;
        private bool AvailableCards = true;
        private bool AvailableOils = true;
        private bool AvailableCatalysts = true;
        private bool AvailableEssences = true;
        private bool changeCatalysts = false;
        //private bool changeEssences = false;
        private bool AvailableGems = true;

        private List<string> oilsNotToCount = new List<string>
        {
            "Tainted Oil",
            "Reflective Oil",
            "Golden Oil",
            "Silver Oil"
        };

        private static string[] tabsForSale = {"1","2","METAMORPH","ESSENCE","FRAGMENTS"};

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
                                                                        (i.ItemType != InventoryType.Belt 
                                                                         || i.ItemType == InventoryType.Belt && 
                                                                         (!i.FullName.ContainsIgnorecase("Mageblood") || !i.FullName.ContainsIgnorecase("Headhunter")))
                                                                        && (i.ItemType != InventoryType.PassiveTree || i.FullName.Contains("Megalomaniac")) 
                                                                       || (i.Rarity == Rarity.Rare && i.IsSellable()) 
                                                                       || (i.Rarity == Rarity.Normal && i.IsSellable()) 
                                                                       || (i.Rarity == Rarity.Magic && i.IsSellable())
                                                                       && !(i.FullName.ContainsIgnorecase("voidforg"))
                                                                       && !(i.FullName.ContainsIgnorecase("dying"))
                                                                       && !(i.FullName.ContainsIgnorecase("Ultimatum Aspect"))
                                                                       && !(i.FullName.ContainsIgnorecase("Greatwolf"))
                                                                       && !(i.FullName.ContainsIgnorecase("Aegis"))
                                                                       && !(i.FullName.ContainsIgnorecase("Marohi"))
                                                                       && !(i.FullName.ContainsIgnorecase("Soul Taker"))
                                                                       && !(i.FullName.ContainsIgnorecase("Covenant"))
                                                                       && !(i.FullName.ContainsIgnorecase("kalandra") 
                                                                       && !i.Name.ContainsIgnorecase("kalandra")))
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
            if (AvailableCards || AvailableOils || AvailableGems)
            {
                if (!await Inventories.OpenStashTab(tabsForSale[1]))
                {
                    GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[1]}\".");
                    return true;
                }

                var oils = new List<string>();
                List<int> qualities = new List<int>();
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

                    if (AvailableGems)
                    {
                        qualities = GemQualitiesInCurrentTab;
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

                if (AvailableGems)
                {
                    GlobalLog.Warn(qualities);
                    if (qualities.Count != 0)
                    {
                        if (!await SellGcp(qualities))
                        {
                            ErrorManager.ReportError(
                                "SOMETHING WENT WRONG ON SELLING GCP, Probably there is no space in inventory");
                        }
                    }
                    //else
                    //{
                    //    qualities = GemZeroQualitiesInCurrentTab;
                    //    if (qualities.Count != 0)
                    //    {
                    //        if (!await SellGcp(qualities))
                    //        {
                    //            ErrorManager.ReportError(
                    //                "SOMETHING WENT WRONG ON SELLING zero quality gems, Probably there is no space in inventory");
                    //        }
                    //    }
                    //}

                    AvailableGems = false;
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


            //if (AvailableEssences)
            //{
            //    if (!await Inventories.OpenStashTab(tabsForSale[3]))
            //    {
            //        GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[3]}\".");
            //        return false;
            //    }

            //    await Wait.LatencySleep();
            //    var essences = LokiPoe.InGameState.StashUi.EssenceTab.OnlyEssences;
            //    foreach (var essence in essences)
            //    {
            //        changeEssences = false;
            //        if (essence.CustomTabItem != null)
            //        {
            //            if (essence.CustomTabItem != null &&
            //                essence.CustomTabItem.StackCount > 2 &&
            //                !essence.CustomTabItem.Name.Contains("Deafening") &&
            //                !essence.CustomTabItem.Name.Contains("Remnant") &&
            //                !essence.CustomTabItem.Name.Contains("Essence of Insanity") &&
            //                !essence.CustomTabItem.Name.Contains("Essence of Horror") &&
            //                !essence.CustomTabItem.Name.Contains("Essence of Delirium") &&
            //                !essence.CustomTabItem.Name.Contains("Essence of Hysteria"))
            //            {
            //                changeEssences = true;
            //                break;
            //            }
            //        }
            //    }

            //    if (changeEssences)
            //    {
            //        if (!await ChangeEssences())
            //        {
            //            ErrorManager.ReportError(
            //                "SOMETHING WENT WRONG ON CHANGING ESSENCES, Probably there is no space in inventory");
            //        }
            //    }

                AvailableEssences = false;
            //}
            GlobalLog.Warn("misc after 5 available");

            if (!AvailableMisc && !AvailableCards && !AvailableOils && !AvailableCatalysts && !AvailableEssences && !AvailableGems)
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
                                                                (i.Rarity == Rarity.Unique && 
                                                                 (i.ItemType != InventoryType.Belt 
                                                                  || i.ItemType == InventoryType.Belt && 
                                                                  (!i.FullName.ContainsIgnorecase("Mageblood") || !i.FullName.ContainsIgnorecase("Headhunter")))
                                                                 && (i.ItemType != InventoryType.PassiveTree || i.FullName.Contains("Megalomaniac")))  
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

        private async Task<bool> SellGcp(List<int> items)
        {
            if (!await Inventories.OpenStashTab(tabsForSale[1]))
            {
                GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[0]}\".");
                return false;
            }

            var finder = new GemSetFinder(items);
            _gcpSet = finder.BestSet;
            if (_gcpSet != null)
            {
                GlobalLog.Debug($"[SellMiscTask] Found gem set for gcp recipe {_gcpSet}");
            }
            else
            {
                GlobalLog.Debug("[SellMiscTask] Gem set for gcp recipe was not found.");
            }

            GlobalLog.Info("[SellMiscTask] Now going to sell quality skill gems for Gemcutter's Prism.");

            if (!await TakeGcpSets())
            {
                GlobalLog.Error($"[SellMiscTask] Fail to take Gcp sets");
                return false;
            }
            if (!await TakeQ20Gems())
            {
                GlobalLog.Error($"[SellMiscTask] Fail to take MaxQ gems");
                return false;
            }
            if (!await SellGems())
                GlobalLog.Error($"[SellMiscTask] Fail to take sell gems");

            return true;
        }

        public Vector2i GetFirstAvailablePos(Vector2i itemSize)
        {
            LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.CanFitItem(itemSize,out int x, out int y);
            return new Vector2i(x,y);		
        }

        #region Helper Tasks for Gem selling

        private static async Task<bool> TakeGcpSets()
        {
            if (!await Inventories.OpenStashTab(tabsForSale[1]))
                return false;

            while (true)
            {
                if (_gcpSet == null)
                {
                    var qualities = GemQualitiesInCurrentTab;
                    if (qualities.Count == 0)
                    {
                        GlobalLog.Info($"[TakeGcpSets] No quality gems were found in \"{tabsForSale[1]}\" tab.");
                        return true;
                    }

                    var finder = new GemSetFinder(qualities);
                    _gcpSet = finder.BestSet;

                    if (_gcpSet == null)
                    {
                        GlobalLog.Info($"[TakeGcpSets] No more gem sets for gcp recipe were found in \"{tabsForSale[1]}\" tab.");
                        return true;
                    }
                }

                if (!_gcpSet.CanFit)
                {
                    GlobalLog.Warn("[TakeGcpSets] Not enough inventory space for current gcp set.");
                    _gcpSet = null;
                    return true;
                }

                GlobalLog.Warn($"[TakeGcpSets] Now taking gcp set {_gcpSet}");

                foreach (int q in _gcpSet.Qualities)
                {
                    var gem = StashGems.FirstOrDefault(g => QGemFitsForSelling(g) && g.Quality == q);
                    if (gem == null)
                    {
                        GlobalLog.Error($"[TakeGcpSets] Unexpected error. Fail to find gem with quality {q} as a part of {_gcpSet} gcp set.");
                        _gcpSet = null;
                        return false;
                    }

                    if (!await Inventories.FastMoveFromStashTab(gem.LocationTopLeft))
                        return false;
                }
                _gcpSet = null;
            }
        }

        private static async Task<bool> TakeQ20Gems()
        {
            if (!LokiPoe.InGameState.StashUi.IsOpened)
            {
                GlobalLog.Error("[TakeQ20Gems] Unexpected error. Stash is closed.");
                return false;
            }

            while (true)
            {
                var gem = StashGems.FirstOrDefault(Q20GemFitsForSelling);

                if (gem == null)
                    return true;

                if (Inventories.AvailableInventorySquares == 0)
                {
                    GlobalLog.Warn("[TakeQ20Gems] Inventory is full.");
                    return true;
                }

                GlobalLog.Warn($"[TakeQ20Gems] Now taking \"{gem.Name}\".");

                if (!await Inventories.FastMoveFromStashTab(gem.LocationTopLeft))
                    return false;
            }
        }

        private static async Task<bool> SellGems()
        {
            var inventoryGems = Inventories.InventoryItems.Where(i => i.Components.SkillGemComponent != null).Select(i => i.LocationTopLeft).ToList();
            if (inventoryGems.Count == 0)
            {
                GlobalLog.Error("[SellGems] Unexpected error. Fail to find any skill gem in inventory.");
                return false;
            }
            return await TownNpcs.SellItems(inventoryGems);
        }

        #endregion

        #region Helper classes for Gem selling

        public class GemSet : IComparable<GemSet>
        {
            public readonly List<int> Qualities;
            public readonly int TotalQuality;

            public bool CanFit => Qualities.Count <= Inventories.AvailableInventorySquares;

            public GemSet(List<int> qualities, int totalQuality)
            {
                Qualities = qualities;
                TotalQuality = totalQuality;
            }

            public int CompareTo(GemSet other)
            {
                int diff = TotalQuality - other.TotalQuality;
                if (diff == 0) return Qualities.Count - other.Qualities.Count;
                return diff;
            }

            public override string ToString()
            {
                return $"({TotalQuality})-[{string.Join("+", Qualities)}]";
            }
        }

        public class GemSetFinder
        {
            private readonly List<int> _numbers;
            private readonly List<GemSet> _sets;
            private GemSet _perfectSet;

            public GemSet BestSet
            {
                get
                {
                    if (_perfectSet != null)
                        return _perfectSet;

                    if (_sets.Count > 0)
                    {
                        _sets.Sort();
                        return _sets[0];
                    }
                    return null;
                }
            }

            public GemSetFinder(List<int> numbers)
            {
                _numbers = numbers;
                _sets = new List<GemSet>();
                FindSets(new bool[numbers.Count], 0, 0);
            }

            // http://algorithms.tutorialhorizon.com/dynamic-programming-subset-sum-problem/
            private void FindSets(bool[] solution, int currentSum, int index)
            {
                if (currentSum == 40)
                {
                    _perfectSet = CreateGemSet(solution, currentSum);
                    return;
                }
                if (currentSum > 40)
                {
                    if (currentSum <= 45)
                    {
                        _sets.Add(CreateGemSet(solution, currentSum));
                    }
                    return;
                }

                if (_perfectSet != null || index == _numbers.Count)
                    return;

                solution[index] = true;
                currentSum += _numbers[index];
                FindSets(solution, currentSum, index + 1);

                solution[index] = false;
                currentSum -= _numbers[index];
                FindSets(solution, currentSum, index + 1);
            }

            private GemSet CreateGemSet(bool[] solution, int sum)
            {
                var list = new List<int>();
                for (int i = 0; i < solution.Length; ++i)
                {
                    if (solution[i])
                    {
                        list.Add(_numbers[i]);
                    }
                }
                return new GemSet(list, sum);
            }
        }

        #endregion
        
        #region Helper functions for Gem Selling

        private static bool QGemFitsForSelling(Item gem)
        {
            var q = gem.Quality;
            return q > 0 && q <= Math.Min(19, 20) &&
                   gem.SkillGemLevel <= 19 && !IsRareGem(gem);
        }
        private static bool QZeroGemFitsForSelling(Item gem)
        {
            var q = gem.Quality;
            return q == 0 && gem.SkillGemLevel <= 19 && !IsRareGem(gem);
        }
        private static bool Q20GemFitsForSelling(Item gem)
        {
            var q = gem.Quality;
            return q >= 20 && q <= 20 &&
                   gem.SkillGemLevel <= 19 && !IsRareGem(gem);
        }
        private static bool IsRareGem(Item gem)
        {
            var n = gem.Name;
            return n == "Enlighten Support" || n == "Empower Support" || n == "Enhance Support";
        }
        #endregion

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