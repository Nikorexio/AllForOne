using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.Common;
using AllForOne.QuestBot;
using AllForOne.SimpleEXtensions.CommonTasks;
using DreamPoeBot.Loki;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Common;
using DreamPoeBot.Loki.Components;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using Newtonsoft.Json;

namespace AllForOne.SimpleEXtensions
{
    public class Settings : JsonSettings
    {
        private static Settings _instance;
        public static Settings Instance => _instance ?? (_instance = new Settings());

        private Settings()
            : base(GetSettingsFilePath(Configuration.Instance.Name, "SimpleEXtensions.json"))
        {
            InitGeneralStashingRules();
            InitCurrencyStashingRules();
            InitChestEntries(ref _chests, GetDefaultChestList);
            InitChestEntries(ref _strongboxes, GetDefaultStrongboxList);
            InitChestEntries(ref _shrines, GetDefaultShrineList);

            if (InventoryCurrencies == null)
            {
                InventoryCurrencies = new ObservableCollection<InventoryCurrency>
                {
                    new InventoryCurrency(CurrencyNames.Wisdom, 5, 12, 39),
                    new InventoryCurrency(CurrencyNames.Portal, 5, 11, 39),
                };
            }

            if (Head == null)
            {
                Head = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (LeftHand == null)
            {
                LeftHand = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (RightHand == null)
            {
                RightHand = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (Chest == null)
            {
                Chest = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (Gloves == null)
            {
                Gloves = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (Boots == null)
            {
                Boots = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (Belt == null)
            {
                Belt = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (Neck == null)
            {
                Neck = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (LeftRing == null)
            {
                LeftRing = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (RightRing == null)
            {
                RightRing = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (Flask_1 == null)
            {
                Flask_1 = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (Flask_2 == null)
            {
                Flask_2 = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (Flask_3 == null)
            {
                Flask_3 = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (Flask_4 == null)
            {
                Flask_4 = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }
            if (Flask_5 == null)
            {
                Flask_5 = new ObservableCollection<EquippedItem>
                {
                    new EquippedItem(),
                };
            }

            if (GemsEquipped == null)
            {
                GemsEquipped = new ObservableCollection<GemsInItems>();
            }

            if (GemsToBuy_before_submerged == null)
            {
                GemsToBuy_before_submerged = new ObservableCollection<GemsBuy>
                {
                    new GemsBuy(GemItemNames.Dash,4),
                    new GemsBuy(GemItemNames.WarBanner,4),
                };
            }

            if (GemsToBuy_before_fairgraves == null)
            {
                GemsToBuy_before_fairgraves = new ObservableCollection<GemsBuy>
                {
                    new GemsBuy(GemItemNames.FasterAttacks,8),
                    new GemsBuy(GemItemNames.Precision,10),
                    new GemsBuy(GemItemNames.Vitality,10),
                    new GemsBuy(GemItemNames.Maim,8),
                    new GemsBuy(GemItemNames.EnduringCry,1),
                };
            }

            if (GemsToBuy_when_Intruders == null)
            {
                GemsToBuy_when_Intruders = new ObservableCollection<GemsBuy>
                {
                    new GemsBuy(GemItemNames.BloodRage,16),
                };
            }

            if (GemsToBuy_after_Piety == null)
            {
                GemsToBuy_after_Piety = new ObservableCollection<GemsBuy>
                {
                    new GemsBuy(GemItemNames.Pride,24),
                };
            }

            if (GemsToBuy_main == null)
            {
                GemsToBuy_after_Piety = new ObservableCollection<GemsBuy>
                {
                    new GemsBuy(GemItemNames.Pride,24),
                };
            }

            if (GemsMustEquipped_After_Hillock == null)
            {
                GemsMustEquipped_After_Hillock = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.GroundSlam,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                };
            }
            if (GemsMustEquipped_After_Hailrake == null)
            {
                GemsMustEquipped_After_Hailrake = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.GroundSlam,1, SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.ChanceToBleed,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralProtector,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Steelskin,4,SocketColor.Red),
                    //new GemsInItems(GemItemNames.Dash,4,SocketColor.Green),
                    new GemsInItems(GemItemNames.WarBanner,4,SocketColor.Red),
                };
            }
            if (GemsMustEquipped_After_Dweller == null)
            {
                GemsMustEquipped_After_Dweller = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.GroundSlam,1, SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.ChanceToBleed,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralProtector,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Steelskin,4,SocketColor.Red),
                    //new GemsInItems(GemItemNames.Dash,4,SocketColor.Green),
                    new GemsInItems(GemItemNames.WarBanner,4,SocketColor.Red),
                    //new GemsInItems(GemItemNames.Lifetap,8,SocketColor.Red),
                };
            }
            if (GemsMustEquipped_After_Brutus == null)
            {
                GemsMustEquipped_After_Brutus = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.GroundSlam,1, SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.ChanceToBleed,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralProtector,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Maim,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.Steelskin,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.LeapSlam,10,SocketColor.Red),
                    new GemsInItems(GemItemNames.WarBanner,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Lifetap,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.FasterAttacks,8,SocketColor.Green),
                    new GemsInItems(GemItemNames.Precision,10,SocketColor.Green),
                    new GemsInItems(GemItemNames.Vitality,10,SocketColor.Red),
                };
            }
            if (GemsMustEquipped_After_Cavern_of_Wraith == null)
            {
                GemsMustEquipped_After_Cavern_of_Wraith = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.Sunder,12, SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.ChanceToBleed,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralProtector,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Maim,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.Steelskin,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.LeapSlam,10,SocketColor.Red),
                    new GemsInItems(GemItemNames.WarBanner,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Lifetap,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.FasterAttacks,8,SocketColor.Green),
                    new GemsInItems(GemItemNames.Precision,10,SocketColor.Green),
                    new GemsInItems(GemItemNames.Vitality,10,SocketColor.Red),
                };
            }
            if (GemsMustEquipped_After_Fedelitas == null)
            {
                GemsMustEquipped_After_Fedelitas = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.Sunder,12, SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.ChanceToBleed,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralProtector,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Maim,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.Steelskin,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.LeapSlam,10,SocketColor.Red),
                    new GemsInItems(GemItemNames.HeraldOfAsh,16,SocketColor.Red),
                    new GemsInItems(GemItemNames.Lifetap,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.FasterAttacks,8,SocketColor.Green),
                    new GemsInItems(GemItemNames.Precision,10,SocketColor.Green),
                    new GemsInItems(GemItemNames.Vitality,10,SocketColor.Red),
                    new GemsInItems(GemItemNames.BloodRage,16,SocketColor.Green),
                };
            }
            if (GemsMustEquipped_After_Weaver == null)
            {
                GemsMustEquipped_After_Weaver = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.Sunder,12, SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.ChanceToBleed,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralProtector,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Maim,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.Steelskin,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.LeapSlam,10,SocketColor.Red),
                    new GemsInItems(GemItemNames.HeraldOfAsh,16,SocketColor.Red),
                    new GemsInItems(GemItemNames.Lifetap,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.FasterAttacks,8,SocketColor.Green),
                    new GemsInItems(GemItemNames.Precision,10,SocketColor.Green),
                    new GemsInItems(GemItemNames.Vitality,10,SocketColor.Red),
                    new GemsInItems(GemItemNames.BloodRage,16,SocketColor.Green),
                    new GemsInItems(GemItemNames.MeleePhysicalDamage,18,SocketColor.Red),
                };
            }
            if (GemsMustEquipped_After_Piety == null)
            {
                GemsMustEquipped_After_Piety = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.Sunder,12, SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.ChanceToBleed,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralProtector,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Maim,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.Steelskin,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.LeapSlam,10,SocketColor.Red),
                    new GemsInItems(GemItemNames.Determination,24,SocketColor.Red),
                    new GemsInItems(GemItemNames.Lifetap,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.FasterAttacks,8,SocketColor.Green),
                    new GemsInItems(GemItemNames.Precision,10,SocketColor.Green),
                    new GemsInItems(GemItemNames.BloodRage,16,SocketColor.Green),
                    new GemsInItems(GemItemNames.MeleePhysicalDamage,18,SocketColor.Red),
                };
            }
            if (GemsMustEquipped_After_Gravicious == null)
            {
                GemsMustEquipped_After_Gravicious = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.Sunder,12, SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.ChanceToBleed,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralProtector,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Maim,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.Steelskin,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.LeapSlam,10,SocketColor.Red),
                    new GemsInItems(GemItemNames.Determination,24,SocketColor.Red),
                    new GemsInItems(GemItemNames.Lifetap,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.FasterAttacks,8,SocketColor.Green),
                    new GemsInItems(GemItemNames.Precision,10,SocketColor.Green),
                    new GemsInItems(GemItemNames.BloodRage,16,SocketColor.Green),
                    new GemsInItems(GemItemNames.MeleePhysicalDamage,18,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralWarchief,28,SocketColor.Red),
                    new GemsInItems(GemItemNames.Pride,24,SocketColor.Red),
                    new GemsInItems(GemItemNames.EnduringCry,10,SocketColor.Red),
                };
            }
            if (GemsMustEquipped_After_Dominous == null)
            {
                GemsMustEquipped_After_Dominous = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.Sunder,12, SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.ChanceToBleed,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralProtector,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.Maim,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.Steelskin,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.LeapSlam,10,SocketColor.Red),
                    new GemsInItems(GemItemNames.Determination,24,SocketColor.Red),
                    new GemsInItems(GemItemNames.Lifetap,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.FasterAttacks,8,SocketColor.Green),
                    new GemsInItems(GemItemNames.Precision,10,SocketColor.Green),
                    new GemsInItems(GemItemNames.BloodRage,16,SocketColor.Green),
                    new GemsInItems(GemItemNames.MeleePhysicalDamage,18,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralWarchief,28,SocketColor.Red),
                    new GemsInItems(GemItemNames.Pride,24,SocketColor.Red),
                    new GemsInItems(GemItemNames.EnduringCry,10,SocketColor.Red),
                };
            }
            if (GemsMustEquipped_main == null)
            {
                GemsMustEquipped_main = new ObservableCollection<GemsInItems>
                {
                    new GemsInItems(GemItemNames.Boneshatter,12, SocketColor.Red),
                    new GemsInItems(GemItemNames.Brutality,38,SocketColor.Red),
                    new GemsInItems(GemItemNames.Ruthless,1,SocketColor.Red),
                    new GemsInItems(GemItemNames.MeleePhysicalDamage,18,SocketColor.Red),
                    new GemsInItems(GemItemNames.Impale,31,SocketColor.Green),
                    new GemsInItems(GemItemNames.CloseCombat,18,SocketColor.Green),
                    new GemsInItems(GemItemNames.MoltenShell,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.CastWhenDamageTaken,38,SocketColor.Red),
                    new GemsInItems(GemItemNames.Vulnerability,24,SocketColor.Red),
                    new GemsInItems(GemItemNames.Lifetap,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.Determination,24,SocketColor.Red),
                    new GemsInItems(GemItemNames.Pride,24,SocketColor.Red),
                    new GemsInItems(GemItemNames.WarBanner,4,SocketColor.Red),
                    //new GemsInItems(GemItemNames.Precision,10,SocketColor.Red),
                    //new GemsInItems(GemItemNames.Arrogance,31,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralCry,16,SocketColor.Red),
                    new GemsInItems(GemItemNames.LeapSlam,10,SocketColor.Red),
                    new GemsInItems(GemItemNames.Lifetap,8,SocketColor.Red),
                    new GemsInItems(GemItemNames.BloodRage,16,SocketColor.Green),
                    new GemsInItems(GemItemNames.FasterAttacks,8,SocketColor.Green),
                    new GemsInItems(GemItemNames.AncestralProtector,4,SocketColor.Red),
                    new GemsInItems(GemItemNames.AncestralWarchief,28,SocketColor.Red),
                    new GemsInItems(GemItemNames.MultipleTotems,38,SocketColor.Red),
                    new GemsInItems(GemItemNames.SummonStoneGolem,34,SocketColor.Red),
                    new GemsInItems(GemItemNames.Maim,8,SocketColor.Red),
                };
            }

            //brab
            if (ColorGroup_After_Hillock == null)
            {
                ColorGroup_After_Hillock = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(2,2,0,0),
                };
            }
            if (ColorGroup_After_Hailrake == null)
            {
                ColorGroup_After_Hailrake = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(3,3,0,0),
                    new ColorGroupSockets(1,1,0,0),
                    new ColorGroupSockets(1,1,0,0),
                    new ColorGroupSockets(1,0,1,0),
                    new ColorGroupSockets(1,1,1,0),
                };
            }
            if (ColorGroup_After_Dweller == null)
            {
                ColorGroup_After_Dweller = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(3,3,0,0),
                    new ColorGroupSockets(1,1,0,0),
                    new ColorGroupSockets(1,1,0,0),
                    new ColorGroupSockets(2,1,1,0),
                    new ColorGroupSockets(1,1,0,0),
                };
            }
            if (ColorGroup_After_Brutus == null)
            {
                ColorGroup_After_Brutus = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(3,3,0,0),
                    new ColorGroupSockets(2,2,0,0),
                    new ColorGroupSockets(1,1,0,0),
                    new ColorGroupSockets(3,2,1,0),
                    new ColorGroupSockets(1,2,1,0),
                };
            }
            if (ColorGroup_After_Cavern_of_Wraith == null)
            {
                ColorGroup_After_Cavern_of_Wraith = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(3,3,0,0),
                    new ColorGroupSockets(2,2,0,0),
                    new ColorGroupSockets(1,1,0,0),
                    new ColorGroupSockets(3,2,1,0),
                    new ColorGroupSockets(1,2,1,0),
                };
            }
            if (ColorGroup_After_Fedelitas == null)
            {
                ColorGroup_After_Fedelitas = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(3,3,0,0),
                    new ColorGroupSockets(2,2,0,0),
                    new ColorGroupSockets(2,1,1,0),
                    new ColorGroupSockets(3,2,1,0),
                    new ColorGroupSockets(3,2,1,0),
                };
            }
            if (ColorGroup_After_Weaver == null)
            {
                ColorGroup_After_Weaver = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(4,4,0,0),
                    new ColorGroupSockets(2,2,0,0),
                    new ColorGroupSockets(2,1,1,0),
                    new ColorGroupSockets(3,2,1,0),
                    new ColorGroupSockets(3,2,1,0),
                };
            }
            if (ColorGroup_After_Piety == null)
            {
                ColorGroup_After_Piety = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(4,4,0,0),
                    new ColorGroupSockets(2,2,0,0),
                    new ColorGroupSockets(2,1,1,0),
                    new ColorGroupSockets(3,2,1,0),
                    new ColorGroupSockets(2,1,1,0),
                };
            }
            if (ColorGroup_After_Gravicious == null)
            {
                ColorGroup_After_Gravicious = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(4,4,0,0),
                    new ColorGroupSockets(2,3,0,0),
                    new ColorGroupSockets(2,1,1,0),
                    new ColorGroupSockets(3,2,1,0),
                    new ColorGroupSockets(2,2,1,0),
                };
            }
            if (ColorGroup_After_Dominous == null)
            {
                ColorGroup_After_Dominous = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(4,4,0,0),
                    new ColorGroupSockets(2,3,0,0),
                    new ColorGroupSockets(2,2,1,0),
                    new ColorGroupSockets(3,2,1,0),
                    new ColorGroupSockets(2,2,1,0),
                };
            }
            if (ColorGroup_main == null)
            {
                ColorGroup_main = new ObservableCollection<ColorGroupSockets>
                {
                    new ColorGroupSockets(6,4,2,0),
                    new ColorGroupSockets(4,4,0,0),
                    new ColorGroupSockets(1,3,0,0),
                    new ColorGroupSockets(3,2,1,0),
                    new ColorGroupSockets(3,4,0,0),
                };
            }
        }

        #region Stashing

        public List<StashingRule> GeneralStashingRules { get; set; } = new List<StashingRule>();
        public List<TogglableStashingRule> CurrencyStashingRules { get; private set; } = new List<TogglableStashingRule>();

        public readonly List<FullTabInfo> FullTabs = new List<FullTabInfo>();

        public static class StashingCategory
        {
            public const string Flasks = "Flasks";
            public const string Currency = "Currency";
            public const string Rare = "Rares";
            public const string Unique = "Uniques";
            public const string Gem = "Gems";
            public const string Card = "Cards";
            //public const string Prophecy = "Prophecies";
            public const string Essence = "Essences";
            public const string Jewel = "Jewels";
            public const string Map = "Maps";
            public const string Fragment = "Fragments";
            public const string Leaguestone = "Leaguestones";
            public const string Other = "Other";
        }

        public static class CurrencyGroup
        {
            public const string Sextant = "Sextants";
            public const string Breach = "Breach";
        }

        public List<string> GetTabsForCategory(string categoryName)
        {
            var rule = GeneralStashingRules.Find(r => r.Name == categoryName);
            if (rule == null)
            {
                GlobalLog.Error($"[EXtensions] Stashing rule requested for unknown name: \"{categoryName}\".");
                return GeneralStashingRules.Find(r => r.Name == StashingCategory.Other).TabList;
            }
            return rule.TabList;
        }

        public List<string> GetTabsForCurrency(string currencyName)
        {
            if (currencyName.EndsWith("Sextant"))
                return GetIndividualOrDefault(CurrencyGroup.Sextant);

            if (BreachCurrency.Contains(currencyName))
                return GetIndividualOrDefault(CurrencyGroup.Breach);

            if (CurrencyNames.ShardToCurrencyDict.TryGetValue(currencyName, out var notShard))
                currencyName = notShard;

            return GetIndividualOrDefault(currencyName);
        }

        private List<string> GetIndividualOrDefault(string currencyName)
        {
            var rule = CurrencyStashingRules.Find(r => r.Enabled && r.Name == currencyName);
            if (rule != null) return rule.TabList;
            return GeneralStashingRules.Find(r => r.Name == StashingCategory.Currency).TabList;
        }

        public bool IsTabFull(string tabName, string itemMetadata)
        {
            foreach (var tab in FullTabs)
            {
                if (tab.Name != tabName)
                    continue;

                var metadata = tab.ControlsMetadata;
                return metadata.Count == 0 || metadata.Contains(itemMetadata);
            }
            return false;
        }
        public bool IsTabFull(string tabName)
        {
            foreach (var tab in FullTabs)
            {
                if (tab.Name != tabName)
                    continue;
            }
            return false;
        }

        public void MarkTabAsFull(string tabName, string itemMetadata)
        {
            var tab = FullTabs.Find(t => t.Name == tabName);
            if (tab == null)
            {
                FullTabs.Add(new FullTabInfo(tabName, itemMetadata));
                GlobalLog.Debug($"[MarkTabAsFull] New tab added. Name: \"{tabName}\". Metadata: \"{itemMetadata ?? "null"}\".");
            }
            else if (itemMetadata != null)
            {
                tab.ControlsMetadata.Add(itemMetadata);
                GlobalLog.Debug($"[MarkTabAsFull] Existing tab updated. Name: \"{tabName}\". Metadata: \"{itemMetadata}\".");
            }
            else
            {
                GlobalLog.Debug($"[MarkTabAsFull] \"{tabName}\" is already marked as full.");
            }
        }

        public List<StashingRule> GetDefaultGeneralStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Currency, "1"),
                new StashingRule(StashingCategory.Rare, "2"),
                new StashingRule(StashingCategory.Unique, "2"),
                new StashingRule(StashingCategory.Gem, "3"),
                new StashingRule(StashingCategory.Flasks, "3"),
                new StashingRule(StashingCategory.Card, "3"),
                //new StashingRule(StashingCategory.Prophecy, "1"),
                new StashingRule(StashingCategory.Essence, "3"),
                new StashingRule(StashingCategory.Jewel, "2"),
                new StashingRule(StashingCategory.Map, "4"),
                new StashingRule(StashingCategory.Fragment, "4"),
                new StashingRule(StashingCategory.Leaguestone, "4"),
                new StashingRule(StashingCategory.Other, "2"),
            };
        }

        public List<StashingRule> GetCurrencyStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Currency, "1")
            };
        }
        public List<StashingRule> GetRareStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Rare, "2")
            };
        }
        public List<StashingRule> GetUniqueStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Unique, "2")
            };
        }
        public List<StashingRule> GetGemStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Gem, "3")
            };
        }
        public List<StashingRule> GetFlaskStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Flasks, "3")
            };
        }
        public List<StashingRule> GetCardStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Card, "3")
            };
        }
        public List<StashingRule> GetEssenseStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Essence, "3")
            };
        }
        public List<StashingRule> GetJewelStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Jewel, "2")
            };
        }
        public List<StashingRule> GetMapStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Map, "4")
            };
        }
        public List<StashingRule> GetFragmentStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Fragment, "4")
            };
        }
        public List<StashingRule> GetLeagueStashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Leaguestone, "4")
            };
        }
        public List<StashingRule> GetOthertashingRules()
        {
            return new List<StashingRule>
            {
                new StashingRule(StashingCategory.Jewel, "2")
            };
        }

        public static List<TogglableStashingRule> GetDefaultCurrencyStashingRules()
        {
            return new List<TogglableStashingRule>
            {
                new TogglableStashingRule(CurrencyGroup.Breach, "1"),
                new TogglableStashingRule(CurrencyGroup.Sextant, "1"),
                //new TogglableStashingRule(CurrencyNames.SilverCoin, "1"),
                //new TogglableStashingRule(CurrencyNames.PerandusCoin, "1"),
                new TogglableStashingRule(CurrencyNames.Wisdom, "1"),
                new TogglableStashingRule(CurrencyNames.Portal, "1"),
                new TogglableStashingRule(CurrencyNames.Transmutation, "1"),
                new TogglableStashingRule(CurrencyNames.Augmentation, "1"),
                new TogglableStashingRule(CurrencyNames.Alteration, "1"),
                new TogglableStashingRule(CurrencyNames.Scrap, "1"),
                new TogglableStashingRule(CurrencyNames.Whetstone, "1"),
                new TogglableStashingRule(CurrencyNames.Glassblower, "1"),
                new TogglableStashingRule(CurrencyNames.Chisel, "1"),
                new TogglableStashingRule(CurrencyNames.Chromatic, "1"),
                new TogglableStashingRule(CurrencyNames.Chance, "1"),
                new TogglableStashingRule(CurrencyNames.Alchemy, "1"),
                new TogglableStashingRule(CurrencyNames.Jeweller, "1"),
                new TogglableStashingRule(CurrencyNames.Scouring, "1"),
                new TogglableStashingRule(CurrencyNames.Fusing, "1"),
                new TogglableStashingRule(CurrencyNames.Blessed, "1"),
                new TogglableStashingRule(CurrencyNames.Regal, "1"),
                new TogglableStashingRule(CurrencyNames.Chaos, "1"),
                new TogglableStashingRule(CurrencyNames.Vaal, "1"),
                new TogglableStashingRule(CurrencyNames.Regret, "1"),
                new TogglableStashingRule(CurrencyNames.Gemcutter, "1"),
                new TogglableStashingRule(CurrencyNames.Divine, "1"),
                new TogglableStashingRule(CurrencyNames.Exalted, "1"),
                new TogglableStashingRule(CurrencyNames.Eternal, "1"),
                new TogglableStashingRule(CurrencyNames.Mirror, "1"),
                new TogglableStashingRule(CurrencyNames.Annulment, "1"),
                new TogglableStashingRule(CurrencyNames.Binding, "1"),
                new TogglableStashingRule(CurrencyNames.Horizon, "1"),
                new TogglableStashingRule(CurrencyNames.Harbinger, "1"),
                new TogglableStashingRule(CurrencyNames.Engineer, "1"),
                new TogglableStashingRule(CurrencyNames.Ancient, "1"),
                new TogglableStashingRule(CurrencyNames.FracturingOrb, "1"),
            };
        }

        private void InitGeneralStashingRules()
        {
            if (GeneralStashingRules.Count == 0)
            {
                GeneralStashingRules = GetDefaultGeneralStashingRules();
            }
            else
            {
                var defaultRules = GetDefaultGeneralStashingRules();
                foreach (var defaultRule in defaultRules)
                {
                    var jsonRule = GeneralStashingRules.Find(c => c.Name == defaultRule.Name);
                    if (jsonRule != null) defaultRule.CopyContents(jsonRule);
                }
                GeneralStashingRules = defaultRules;
            }
            foreach (var rule in GeneralStashingRules)
            {
                rule.FillTabList();
            }
        }

        private void InitCurrencyStashingRules()
        {
            if (CurrencyStashingRules.Count == 0)
            {
                CurrencyStashingRules = GetDefaultCurrencyStashingRules();
            }
            else
            {
                var defaultRules = GetDefaultCurrencyStashingRules();
                foreach (var defaultRule in defaultRules)
                {
                    var jsonRule = CurrencyStashingRules.Find(c => c.Name == defaultRule.Name);
                    if (jsonRule != null) defaultRule.CopyContents(jsonRule);
                }
                CurrencyStashingRules = defaultRules;
            }
            foreach (var rule in CurrencyStashingRules)
            {
                rule.FillTabList();
            }
        }

        public class StashingRule
        {
            public string Name { get; }

            // ReSharper disable once InconsistentNaming
            protected string _tabs;

            public string Tabs
            {
                get => _tabs;
                set
                {
                    if (value == _tabs) return;
                    _tabs = value;
                    FillTabList();
                    StashTask.RequestInvalidTabCheck();
                }
            }

            [JsonIgnore]
            public List<string> TabList { get; set; }

            public StashingRule(string name, string tabs)
            {
                Name = name;
                _tabs = tabs;
                TabList = new List<string>();
            }

            public void FillTabList()
            {
                try
                {
                    Parse(_tabs, TabList);
                }
                catch (Exception ex)
                {
                    if (BotManager.IsRunning)
                    {
                        GlobalLog.Error($"Parsing error in \"{_tabs}\".");
                        GlobalLog.Error(ex.Message);
                        BotManager.Stop();
                    }
                    else
                    {
                        GlobalLog.Error($"Parsing error in \"{_tabs}\".\n{ex.Message}");
                    }
                }
            }

            private static void Parse(string str, ICollection<string> list)
            {
                if (str == string.Empty)
                    throw new Exception("Stashing setting cannot be empty.");

                list.Clear();

                var commaParams = str.Split(',');
                foreach (var param in commaParams)
                {
                    var trimmed = param.Trim();
                    if (trimmed == string.Empty)
                        throw new Exception("Remove double commas and/or commas from the start/end of the string.");

                    if (!ParseRange(trimmed, list))
                    {
                        list.Add(trimmed);
                    }
                }
            }

            private static bool ParseRange(string str, ICollection<string> list)
            {
                var hyphenParams = str.Split('-');
                if (hyphenParams.Length == 2)
                {
                    var start = hyphenParams[0].Trim();
                    var end = hyphenParams[1].Trim();

                    if (!int.TryParse(start, out var first))
                        throw new Exception($"Invalid parameter \"{start}\". Only numeric values are supported with range delimiter.");

                    if (!int.TryParse(end, out var last))
                        throw new Exception($"Invalid parameter \"{end}\". Only numeric values are supported with range delimiter.");

                    list.Add(start);

                    for (int i = first + 1; i < last; ++i)
                    {
                        list.Add(i.ToString());
                    }
                    list.Add(end);
                    return true;
                }
                if (hyphenParams.Length == 1) return false;
                throw new Exception($"Invalid range string: \"{str}\". Supported format: \"X-Y\".");
            }

            internal void CopyContents(StashingRule other)
            {
                _tabs = other._tabs;
            }
        }

        public class TogglableStashingRule : StashingRule
        {
            public bool Enabled { get; set; }

            public TogglableStashingRule(string name, string tabs, bool enabled = false)
                : base(name, tabs)
            {
                Enabled = enabled;
            }

            internal void CopyContents(TogglableStashingRule other)
            {
                _tabs = other._tabs;
                Enabled = other.Enabled;
            }
        }

        public class FullTabInfo
        {
            public readonly string Name;
            public readonly List<string> ControlsMetadata = new List<string>();

            public FullTabInfo(string name, string metadata)
            {
                Name = name;
                if (metadata != null)
                    ControlsMetadata.Add(metadata);
            }
        }

        #endregion

        #region Vendoring

        public bool CardsEnabled { get; set; }
        public int MinCardSets { get; set; } = 5;
        public int MaxCardSets { get; set; } = 15;

        public bool GcpEnabled { get; set; } = false;
        public int GcpMaxQ { get; set; } = 20;
        public int GcpMaxLvl { get; set; } = 19;

        public string CurrencyExchangeAct { get; set; } = "10";

        public ExchangeSettings WisdomExchange { get; set; } = new ExchangeSettings(90, 20);
        public ExchangeSettings PortalExchange { get; set; } = new ExchangeSettings(70, 20);
        public ExchangeSettings TransmuteExchange { get; set; } = new ExchangeSettings(160, 0);
        public ExchangeSettings AugmentExchange { get; set; } = new ExchangeSettings(120, 0);
        public ExchangeSettings AlterExchange { get; set; } = new ExchangeSettings(100, 0);
        public ExchangeSettings JewelsExchange { get; set; } = new ExchangeSettings(100, 0);
        public ExchangeSettings ChanceExchange { get; set; } = new ExchangeSettings(100, 0);
        public ExchangeSettings ScouringsExchange { get; set; } = new ExchangeSettings(30, 30);
        public ExchangeSettings RegretExchange { get; set; } = new ExchangeSettings(10, 80);

        public class ExchangeSettings
        {
            public bool Enabled { get; set; } = true;
            public int Min { get; set; }
            public int Save { get; set; }

            public ExchangeSettings(int min, int save)
            {
                Min = min;
                Save = save;
            }
        }

        #endregion

        #region Chests

        public int ChestOpenRange { get; set; } = 0;
        public int StrongboxOpenRange { get; set; } = -1;
        public int ShrineOpenRange { get; set; } = -1;
        public Rarity MaxStrongboxRarity { get; set; } = Rarity.Unique;

        private readonly List<ChestEntry> _chests = new List<ChestEntry>();
        private readonly List<ChestEntry> _strongboxes = new List<ChestEntry>();
        private readonly List<ChestEntry> _shrines = new List<ChestEntry>();

        public List<ChestEntry> Chests => _chests;
        public List<ChestEntry> Strongboxes => _strongboxes;
        public List<ChestEntry> Shrines => _shrines;

        private static List<ChestEntry> GetDefaultChestList()
        {
            // !OpensOnDamage only
            return new List<ChestEntry>
            {
                new ChestEntry("Chest"),
                new ChestEntry("Bone Chest"),
                new ChestEntry("Golden Chest"),
                new ChestEntry("Tribal Chest"),
                new ChestEntry("Sarcophagus"),
                new ChestEntry("Boulder"),
                new ChestEntry("Trunk"),
                new ChestEntry("Cocoon"),
                new ChestEntry("Corpse"),
                new ChestEntry("Bound Corpse"),
                new ChestEntry("Crucified Corpse"),
                new ChestEntry("Impaled Corpse"),
                new ChestEntry("Armour Rack"),
                new ChestEntry("Weapon Rack"),
                new ChestEntry("Scribe's Rack")
            };
        }

        private static List<ChestEntry> GetDefaultStrongboxList()
        {
            return new List<ChestEntry>
            {
                new ChestEntry("Arcanist's Strongbox"),
                new ChestEntry("Armourer's Strongbox"),
                new ChestEntry("Artisan's Strongbox"),
                new ChestEntry("Blacksmith's Strongbox"),
                new ChestEntry("Cartographer's Strongbox"),
                new ChestEntry("Diviner's Strongbox"),
                new ChestEntry("Gemcutter's Strongbox"),
                new ChestEntry("Jeweller's Strongbox"),
                new ChestEntry("Large Strongbox"),
                new ChestEntry("Ornate Strongbox"),
                new ChestEntry("Strongbox")
            };
        }

        private static List<ChestEntry> GetDefaultShrineList()
        {
            return new List<ChestEntry>
            {
                new ChestEntry("Acceleration Shrine"),
                new ChestEntry("Brutal Shrine"),
                new ChestEntry("Diamond Shrine"),
                new ChestEntry("Divine Shrine", false),
                new ChestEntry("Echoing Shrine"),
                new ChestEntry("Freezing Shrine"),
                new ChestEntry("Impenetrable Shrine"),
                new ChestEntry("Lightning Shrine"),
                new ChestEntry("Massive Shrine"),
                new ChestEntry("Replenishing Shrine"),
                new ChestEntry("Resistance Shrine"),
                new ChestEntry("Shrouded Shrine"),
                new ChestEntry("Skeletal Shrine")
            };
        }

        private static void InitChestEntries(ref List<ChestEntry> jsonList, Func<List<ChestEntry>> getDefaulList)
        {
            if (jsonList.Count == 0)
            {
                jsonList = getDefaulList();
            }
            else
            {
                var defaultList = getDefaulList();
                foreach (var defaultEntry in defaultList)
                {
                    var jsonEntry = jsonList.Find(c => c.Name == defaultEntry.Name);
                    if (jsonEntry != null) defaultEntry.Enabled = jsonEntry.Enabled;
                }
                jsonList = defaultList;
            }
        }

        public class ChestEntry
        {
            public string Name { get; }
            public bool Enabled { get; set; }

            public ChestEntry(string name, bool enabled = true)
            {
                Name = name;
                Enabled = enabled;
            }
        }

        #endregion

        #region Stuck detection

        public bool StuckDetectionEnabled { get; set; } = true;
        public int MaxStucksPerInstance { get; set; } = 3;
        public int MaxStuckCountSmall { get; set; } = 8;
        public int MaxStuckCountMedium { get; set; } = 15;
        public int MaxStuckCountLong { get; set; } = 30;

        #endregion

        #region Misc

        public bool SellExcessPortals { get; set; } = false;
        public bool LootVisibleItems { get; set; }
        public bool UseChatForHideout { get; set; }
        public int MinInventorySquares { get; set; } = 0;

        public bool ArtificialDelays { get; set; } = true;
        public int MinArtificialDelay { get; set; } = 200;
        public int MaxArtificialDelay { get; set; } = 300;
        public bool AutoDnd { get; set; }
        public string DndMessage { get; set; }
        public ObservableCollection<InventoryCurrency> InventoryCurrencies { get; set; }
        public ObservableCollection<EquippedItem> Head { get; set; }
        public ObservableCollection<EquippedItem> LeftHand { get; set; }
        public ObservableCollection<EquippedItem> RightHand { get; set; }
        public ObservableCollection<EquippedItem> Chest { get; set; }
        public ObservableCollection<EquippedItem> Gloves { get; set; }
        public ObservableCollection<EquippedItem> Boots { get; set; }
        public ObservableCollection<EquippedItem> Belt { get; set; }
        public ObservableCollection<EquippedItem> Neck { get; set; }
        public ObservableCollection<EquippedItem> LeftRing { get; set; }
        public ObservableCollection<EquippedItem> RightRing { get; set; }
        public ObservableCollection<EquippedItem> Flask_1 { get; set; }
        public ObservableCollection<EquippedItem> Flask_2 { get; set; }
        public ObservableCollection<EquippedItem> Flask_3 { get; set; }
        public ObservableCollection<EquippedItem> Flask_4 { get; set; }
        public ObservableCollection<EquippedItem> Flask_5 { get; set; }
        public ObservableCollection<GemsBuy> GemsToBuy_before_submerged { get; set; }
        public ObservableCollection<GemsBuy> GemsToBuy_before_fairgraves { get; set; }
        public ObservableCollection<GemsBuy> GemsToBuy_when_Intruders { get; set; }
        public ObservableCollection<GemsBuy> GemsToBuy_after_Piety { get; set; }
        public ObservableCollection<GemsBuy> GemsToBuy_main { get; set; }
        public ObservableCollection<GemsInItems> GemsEquipped { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_After_Hillock { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_After_Hailrake { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_After_Dweller { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_After_Brutus { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_After_Cavern_of_Wraith { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_After_Fedelitas { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_After_Weaver { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_After_Piety { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_After_Gravicious { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_After_Dominous { get; set; }
        public ObservableCollection<GemsInItems> GemsMustEquipped_main { get; set; }

        public ObservableCollection<ColorGroupSockets> ColorGroup_After_Hillock { get; set; }
        public ObservableCollection<ColorGroupSockets> ColorGroup_After_Hailrake { get; set; }
        public ObservableCollection<ColorGroupSockets> ColorGroup_After_Dweller { get; set; }
        public ObservableCollection<ColorGroupSockets> ColorGroup_After_Brutus { get; set; }
        public ObservableCollection<ColorGroupSockets> ColorGroup_After_Cavern_of_Wraith { get; set; }
        public ObservableCollection<ColorGroupSockets> ColorGroup_After_Fedelitas { get; set; }
        public ObservableCollection<ColorGroupSockets> ColorGroup_After_Weaver { get; set; }
        public ObservableCollection<ColorGroupSockets> ColorGroup_After_Piety { get; set; }
        public ObservableCollection<ColorGroupSockets> ColorGroup_After_Gravicious { get; set; }
        public ObservableCollection<ColorGroupSockets> ColorGroup_After_Dominous { get; set; }
        public ObservableCollection<ColorGroupSockets> ColorGroup_main { get; set; }

        public class GemsInItems
        {
            private string _name;
            private bool _available;
            private int _lvltoequip;
            private int _socketcolor;

            private readonly Dictionary<int,SocketColor> _inverter = new Dictionary<int,SocketColor>
            {
                {1, SocketColor.Red},
                {2, SocketColor.Green},
                {3, SocketColor.Blue},
                {0, SocketColor.None},
            };

            private readonly Dictionary<SocketColor, int> _converter = new Dictionary<SocketColor, int>
            {
                { SocketColor.Red, 1 },
                { SocketColor.Green, 2 },
                { SocketColor.Blue, 3 },
                { SocketColor.None, 0 },
            };

            public string Name
            {
                get => _name;
                set => _name = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            }

            public bool Available
            {
                get => _available;
                set => _available = value;
            }

            public int LevelToEquip
            {
                get => _lvltoequip;
                set => _lvltoequip = value;
            }

            public SocketColor Color
            {
                get => _inverter[_socketcolor];
                set => _socketcolor = _converter[value];
            }

        public GemsInItems()
            {
                Name = "Gem";
                Available = false;
                LevelToEquip = 1;
                Color = SocketColor.None;
            }

            public GemsInItems(string name,int lvltoequip, SocketColor color = SocketColor.None, bool available = true)
            {
                Name = name;
                Available = available;
                LevelToEquip = lvltoequip;
                Color = color;
            }
        }
        
        public class EquippedItem
        {
            private double _score;
            private int _links;
            private int _redSockets;
            private int _greenSockets;
            private int _blueSockets;

            public double Score
            {
                get => _score;
                set => _score = value;
            }
            public int Links
            {
                get => _links;
                set => _links = value;
            }
            public int RedSockets
            {
                get => _redSockets;
                set => _redSockets = value;
            }
            public int GreenSockets
            {
                get => _greenSockets;
                set => _greenSockets = value;
            }
            public int BlueSockets
            {
                get => _blueSockets;
                set => _blueSockets = value;
            }
            public EquippedItem()
            {
                Score = 0;
                Links = 0;
                RedSockets = 0;
                GreenSockets = 0;
                BlueSockets = 0;
            }

            public EquippedItem(double score,int links,int redSockets, int greenSockets, int blueSockets)
            {
                Score = score;
                Links = links;
                RedSockets = redSockets;
                GreenSockets = greenSockets;
                BlueSockets = blueSockets;
            }
        }

        public class ColorGroupSockets
        {
            private bool _isHead;
            private bool _isLeftHand;
            private bool _isRightHand;
            private bool _isChest;
            private bool _isGloves;
            private bool _isBoots;
            private bool _available;
            private int _links;
            private int _redSockets;
            private int _greenSockets;
            private int _blueSockets;

            public bool IsBoots
            {
                get => _isBoots;
                set => _isBoots = value;
            }
            public bool IsGloves
            {
                get => _isGloves;
                set => _isGloves = value;
            }
            public bool IsChest
            {
                get => _isChest;
                set => _isChest = value;
            }
            public bool IsRightHand
            {
                get => _isRightHand;
                set => _isRightHand = value;
            }
            public bool IsLeftHand
            {
                get => _isLeftHand;
                set => _isLeftHand = value;
            }
            public bool IsHead
            {
                get => _isHead;
                set => _isHead = value;
            }
            public bool Available
            {
                get => _available;
                set => _available = value;
            }
            public int Links
            {
                get => _links;
                set => _links = value;
            }
            public int RedSockets
            {
                get => _redSockets;
                set => _redSockets = value;
            }
            public int GreenSockets
            {
                get => _greenSockets;
                set => _greenSockets = value;
            }
            public int BlueSockets
            {
                get => _blueSockets;
                set => _blueSockets = value;
            }
            public ColorGroupSockets()
            {
                Links = 0;
                RedSockets = 0;
                GreenSockets = 0;
                BlueSockets = 0;
                Available = false;
                IsHead = false;
                IsLeftHand = false;
                IsRightHand = false;
                IsChest = false;
                IsGloves = false;
                IsBoots = false;
            }

            public ColorGroupSockets(int links,int redSockets, int greenSockets,
                int blueSockets, bool isHead = false, bool isLeftHand = false,
                bool isRightHand = false, bool isChest = false, bool isGloves = false, bool isBoots = false, bool available = false)
            {
                Links = links;
                Available = available;
                RedSockets = redSockets;
                GreenSockets = greenSockets;
                BlueSockets = blueSockets;
                IsHead = isHead;
                IsLeftHand = isLeftHand;
                IsRightHand = isRightHand;
                IsChest = isChest;
                IsGloves = isGloves;
                IsBoots = isBoots;
            }
        }

        public class GemsBuy
        {
            private string _name;
            private bool _available;
            private int _lvltoequip;
            private bool _bought;
            public string Name
            {
                get => _name;
                set => _name = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            }

            public bool Available
            { 
                get => _available;
                set => _available = value;
            }

            public int LevelToEquip
            {
                get => _lvltoequip;
                set => _lvltoequip = value;
            }
            public bool Bought
            {
                get => _bought;
                set => _bought = value;
            }

            public GemsBuy()
            {
                Name = "Gem";
                Available = false;
                Bought = true;
                LevelToEquip = 1;
            }

            public GemsBuy(string name, int lvltoequip, bool available = true, bool bought = false)
            {
                Name = name;
                Available = available;
                Bought = bought;
                LevelToEquip = lvltoequip;
            }
        }
        
        public class InventoryCurrency
        {
            public const string DefaultName = "CurrencyName";

            private string _name;
            private int _row;
            private int _column;

            public string Name
            {
                get => _name;
                set => _name = string.IsNullOrWhiteSpace(value) ? DefaultName : value.Trim();
            }

            public int Row
            {
                get => _row;
                set
                {
                    if (value == 0)
                    {
                        _row = _row == 1 ? -1 : 1;
                    }
                    else
                    {
                        _row = value;
                    }
                }
            }

            public int Column
            {
                get => _column;
                set
                {
                    if (value == 0)
                    {
                        _column = _column == 1 ? -1 : 1;
                    }
                    else
                    {
                        _column = value;
                    }
                }
            }

            public int Restock { get; set; }

            public InventoryCurrency()
            {
                Name = DefaultName;
                Row = -1;
                Column = -1;
                Restock = -1;
            }

            public InventoryCurrency(string name, int row, int column, int restock = 1)
            {
                Name = name;
                Row = row;
                Column = column;
                Restock = restock;
            }
        }

        #endregion

        [JsonIgnore]
        public static readonly Rarity[] Rarities = {Rarity.Normal, Rarity.Magic, Rarity.Rare, Rarity.Unique};

        [JsonIgnore]
        public static readonly string[] CurrencyExchangeActs = {"3", "4", "5", "6", "7", "8", "9", "10", "11", "Random"};

        [JsonIgnore]
        private static readonly HashSet<string> BreachCurrency = new HashSet<string>
        {
            "Splinter of Xoph",
            "Splinter of Tul",
            "Splinter of Esh",
            "Splinter of Uul-Netol",
            "Splinter of Chayula",
            "Blessing of Xoph",
            "Blessing of Tul",
            "Blessing of Esh",
            "Blessing of Uul-Netol",
            "Blessing of Chayula",
        };
    }
}