using System.Collections.Generic;
using System.Linq;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensionsShaper;

namespace AllForOne.Simulacrum
{
    public static class MapExtensions
    {
        private static readonly SimulacrumBotSettings GeneralSettings = SimulacrumBotSettings.Instance;
        private static readonly Dictionary<string, MapData> MapDict = MapSettings.Instance.MapDict;

        public static bool IsMap(this Item item)
        {
            return item.Class == ItemClasses.Map;
        }

        public static bool IsSellable(this Item item)
        {
            return item.Class != ItemClasses.Map && item.Class != ItemClasses.MapFragment && item.Class != ItemClasses.StackableCurrency && item.Class != ItemClasses.QuestItem && item.Class != ItemClasses.PantheonSoul && !item.Metadata.Contains("QuestContracts") && item.Class != ItemClasses.Map && item.Class != ItemClasses.MapFragment && !item.Metadata.Contains("MemoryLine");
        }

        public static string CleanName(this Item map)
        {
            return map.RarityLite() == Rarity.Unique ? map.FullName : map.MapArea.Name;
        }

        public static bool Ignored(this Item map)
        {
            return !MapDict.TryGetValue(map.CleanName(), out MapData data) || data.Ignored;
        }

        public static bool IsSimulacrumMap(this Item item)
        {
            return item.Metadata.Contains("CurrencyAfflictionFragment");
        }

        public static bool IsShaperFragment(this Item item)
        {
            return item.Metadata.Contains("CurrencyShaperFragment");
        }

        internal class AtlasData
        {
            private static readonly HashSet<string> BonusCompletedAreas = new HashSet<string>();
            private static readonly HashSet<string> ShaperInfluencedAreas = new HashSet<string>();
            private static readonly HashSet<string> ElderInfluencedAreas = new HashSet<string>();

            internal static bool IsCompleted(string name)
            {
                return BonusCompletedAreas.Contains(name);
            }

            internal static bool IsShaperInfluenced(string name)
            {
                return ShaperInfluencedAreas.Contains(name);
            }

            internal static bool IsElderInfluenced(string name)
            {
                return ElderInfluencedAreas.Contains(name);
            }

            internal static void Update()
            {
                BonusCompletedAreas.Clear();
                ShaperInfluencedAreas.Clear();
                ElderInfluencedAreas.Clear();

                foreach (var area in LokiPoe.InstanceInfo.Atlas.BonusCompletedAreas)
                {
                    BonusCompletedAreas.Add(area.Name);
                }
                //foreach (var area in LokiPoe.InstanceInfo.Atlas.ShaperInfluencedAreas)
                //{
                //    ShaperInfluencedAreas.Add(area.Name);
                //}
                //foreach (var area in LokiPoe.InstanceInfo.Atlas.ElderInfluencedAreas)
                //{
                //    ElderInfluencedAreas.Add(area.Name);
                //}
            }
        }
    }
}