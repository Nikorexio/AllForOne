using System;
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
using DreamPoeBot.Loki.Game;

namespace AllForOne.TryOutNew
{
    public class SellMiscTask : ITask
    {
        private static readonly GeneralSettings Settings = GeneralSettings.Instance;

        private static IEnumerable<Item> StashGems => Inventories.StashTabItems.Where(i => i.Components.SkillGemComponent != null);
        private static List<int> GemQualitiesInCurrentTab => StashGems.Where(QGemFitsForSelling).Select(g => g.Quality).ToList();
        private static List<int> GemZeroQualitiesInCurrentTab => StashGems.Where(QZeroGemFitsForSelling).Select(g => g.Quality).ToList();
        private static GemSet _gcpSet;

        private static bool Available = true;
        //private bool AvailableMisc = true;
        //private bool AvailableCards = true;
        private bool AvailableGems = true;

        private static string[] tabsForSale = {"2","3"};

        public async Task<bool> Run()
        {
            if (MapBot.IsOnRun)
                return false;
            
            List<Item> itemsToSell = new List<Item>();
            List<Item> cardsToChange = new List<Item>();

            var area = World.CurrentArea;

            if (!area.IsTown && !area.IsHideoutArea)
                return false;

            if (!Available)
                return false;
            //GlobalLog.Warn("misc after 1 available");
            //if(AvailableMisc)
            //{
            //    bool once = false;
            //    again:
            //    if (!await Inventories.OpenStashTab(tabsForSale[0]))
            //    {
            //        GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[0]}\".");
            //        return false;
            //    }
            //    if (Inventories.StashTabItems != null && Inventories.StashTabItems.Count != 0)
            //    {
            //        itemsToSell = Inventories.StashTabItems.Where(i => i.IsSellable() &&
            //                                                           (i.Rarity == Rarity.Unique && 
            //                                                            (i.ItemType != InventoryType.Belt 
            //                                                             || i.ItemType == InventoryType.Belt && 
            //                                                             (!i.FullName.ContainsIgnorecase("Mageblood") || !i.FullName.ContainsIgnorecase("Headhunter")))
            //                                                            && i.ItemType != InventoryType.PassiveTree
            //                                                            && !(i.FullName.ContainsIgnorecase("Greatwolf"))
            //                                                            && !(i.FullName.ContainsIgnorecase("Aegis"))
            //                                                            && !(i.FullName.ContainsIgnorecase("Marohi"))
            //                                                            && !(i.FullName.ContainsIgnorecase("Soul Taker"))
            //                                                            && !(i.FullName.ContainsIgnorecase("Covenant"))
            //                                                            && !(i.FullName.ContainsIgnorecase("kalandra") 
            //                                                            && !i.Name.ContainsIgnorecase("kalandra"))
            //                                                            && !(i.FullName.ContainsIgnorecase("devastation"))
            //                                                            && !(i.FullName.ContainsIgnorecase("struggle"))) 
            //                                                           || (i.Rarity == Rarity.Rare && i.IsSellable()) 
            //                                                           || (i.Rarity == Rarity.Normal && i.IsSellable()) 
            //                                                           || (i.Rarity == Rarity.Magic && i.IsSellable())
            //                                                           && !(i.FullName.ContainsIgnorecase("voidforg"))
            //                                                           && !(i.FullName.ContainsIgnorecase("dying"))
            //                                                           && !(i.FullName.ContainsIgnorecase("Ultimatum Aspect"))
            //        ).ToList();
            //    }
            //    if (itemsToSell.Count != 0)
            //    {
            //        if (!await SellMisc(itemsToSell))
            //        {
            //            ErrorManager.ReportError("SOMETHING WENT WRONG ON SELLING MISC, Probably there is no space in inventory");
            //            if (!once)
            //            {
            //                once = true;
            //                goto again;
            //            }
            //        }
            //    }
            //    AvailableMisc = false;
            //    return true;
            //}
            GlobalLog.Warn("misc after 2 available");
            if (/*AvailableCards || */AvailableGems)
            {
                if (!await Inventories.OpenStashTab(tabsForSale[1]))
                {
                    GlobalLog.Error($"[SellMiscTask] Fail to open stash tab \"{tabsForSale[1]}\".");
                    return true;
                }

                List<int> qualities = new List<int>();
                if (Inventories.StashTabItems != null && Inventories.StashTabItems.Count != 0)
                {
                    //if (AvailableCards)
                    //{
                    //    cardsToChange = Inventories.StashTabItems
                    //        .Where(i => i.HasFullStack && i.Tags.Any(t => t.Contains("divination"))).ToList();
                    //}

                    if (AvailableGems)
                    {
                        qualities = GemQualitiesInCurrentTab;
                    }
                }

                //if (AvailableCards)
                //{
                //    if (cardsToChange.Count != 0)
                //    {
                //        if (!await ChangeCards(cardsToChange))
                //        {
                //            ErrorManager.ReportError(
                //                "SOMETHING WENT WRONG ON CHANGING CARDS, Probably there is no space in inventory");
                //        }
                //    }

                //    AvailableCards = false;
                //    return true;
                //}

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

            if (/*!AvailableMisc && !AvailableCards && */ !AvailableGems)
                Available = false;

            return true;
        }

        private async Task<bool> SellMisc(List<Item> items)
        {
            var flag = false;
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
                    flag = true;
                    goto sell;
                }
            }

            sell:

            await Wait.LatencySleep();

            var forSell = Inventories.InventoryItems.Where(i => i.IsSellable() && !i.Metadata.Contains("QuestContracts") &&
                                                                (i.Rarity == Rarity.Unique && 
                                                                 (i.ItemType != InventoryType.Belt 
                                                                     || i.ItemType == InventoryType.Belt && 
                                                                     (!i.FullName.ContainsIgnorecase("Mageblood") || !i.FullName.ContainsIgnorecase("Headhunter")))
                                                                  && i.ItemType != InventoryType.PassiveTree && !(i.FullName.ContainsIgnorecase("kalandra")) 
                                                                 && !(i.Name.ContainsIgnorecase("kalandra"))
                                                                 && !(i.FullName.ContainsIgnorecase("devastation"))
                                                                 && !(i.FullName.ContainsIgnorecase("struggle"))) 
                                                                || (i.Rarity == Rarity.Rare && i.IsSellable()) 
                                                                || (i.Rarity == Rarity.Normal && i.IsSellable()) 
                                                                || (i.Rarity == Rarity.Magic && i.IsSellable())
                                                                && !(i.FullName.ContainsIgnorecase("voidforg"))
                                                                && !(i.FullName.ContainsIgnorecase("Ultimatum Aspect"))
                                                                && !(i.FullName.ContainsIgnorecase("dying"))).Select(m => m.LocationTopLeft).ToList();

            if (forSell.Count == 0)
                return false;

            if (!await TownNpcs.SellItems(forSell))
                ErrorManager.ReportError();

            if (!flag)
                return true;

            return false;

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

        public MessageResult Message(Message message)
        {
            if (message.Id == Events.Messages.ItemStashedEvent)
            {
                Available = true; 
                //AvailableMisc = true;
                //AvailableCards = true;
                AvailableGems = true;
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