using System;
using System.Threading.Tasks;
using log4net;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Common;
using System.Windows.Controls;
using DreamPoeBot.Loki.Game;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AllForOne.Archnemesis.Models;
using AllForOne.SimpleEXtensions;
using AllForOne.SimpleEXtensions.CachedObjects;
using DreamPoeBot.Loki.Coroutine;
using Newtonsoft.Json;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensions.Global;
using DreamPoeBot.Loki.Game.GameData;

namespace AllForOne.Archnemesis
{
    public class Archnemesis : IPlugin, ITask
    {
        // Adjust these to your needs
        #region Configuration

        private static bool Verbose => ArchnemesisSettings.Instance.VerboseLogging;
        
        // Name of the task we add ourself in front of (see Start())
        const string AddBeforeTaskName = "LootItemTask";

        #endregion
        
        private static readonly ILog Log = Logger.GetLoggerInstanceForType();
        static int curUncapFireRes = 0, curUncapColdRes = 0, curUncapLightningRes = 0, curUncapChaosRes = 0;
        static int maxFireRes = 75;
        static int maxColdRes = 75;
        static int maxLightningRes = 75;
        static int value = 0;
        static private Dictionary<StatTypeGGG, int> charStats = new Dictionary<StatTypeGGG, int>();
        private Gui _instance;
        //private static List<ArchnemesisMod> _modDB;

        private static readonly Interval ScanInterval = new Interval(1000);
        
        private static List<string> _modsToPickup = new List<string>();
        private bool _shouldUpdate = false;
        

        #region Recipe Altars

        // Call this function in your pickup evaluation
        public static bool ShouldPickup(string name)
        {
            AddModDropStats(name);
            return _modsToPickup.Contains(name);
        }

        private static void AddModDropStats(string name)
        {
            var area = LokiPoe.CurrentWorldArea.Name;
            if (!ArchnemesisSettings.Instance.ItemFinds.TryGetValue(name, out var locations))
            {
                locations = new Dictionary<string, int>();
            }

            if (!locations.ContainsKey(area))
                locations[area] = 0;

            locations[area]++;
            ArchnemesisSettings.Instance.ItemFinds[name] = locations;
            ArchnemesisSettings.Instance.Save();
        }

        private static bool ModInInv(string modName)
        {
            return LokiPoe.InstanceInfo.Archnemesis.AvailableArchnemesisMods.Exists(invComp => invComp.ArchnemesisMod.Mod.DisplayName == modName);
        }

        private static int ModsInInv(string modName)
        {
            return LokiPoe.InstanceInfo.Archnemesis.AvailableArchnemesisMods.Count(invComp => invComp.ArchnemesisMod.Mod.DisplayName == modName);
        }

        /// <summary>
        /// Wrapper to help keep track of a components role.
        /// </summary>
        private class ComponentWrapper
        {
            public ComponentWrapper(ArchnemesisMod component)
            {
                Name = component.Name;
                Tier = component.Tier();
            }

            public string Name { get; set; }
            /// <summary>
            /// This component is disposable and will be used after other recipes if possible.
            /// </summary>
            public bool Disposable { get; set; }
            /// <summary>
            /// This is a component of a disposable parent and will be kept for building Disposable mods.
            /// </summary>
            public bool DisposableComponent { get; set; }

            public int Tier { get; set; }

            public int RequiredQuantity { get; set; }
            public int MaxQuantity { get; set; }
            public int CurrentQuantity { get; set; }
        }

        
        #endregion

        #region Tangle Altars

        // We will choose the option with the higher score that is > 0
        private static int OptionScore(TangleAltar.Option option)
        {
            int score = 0;
            int num;
            charStats = LokiPoe.Me.Stats;
            // List of mods:
            // https://poedb.tw/us/Siege_of_the_Atlas#PrimordialAltar
            
            // negative
            //var badMods = new string[]
            //{
            //    //"Penetrates", "Steal", "Chaos Resistance", "Scorch", "Meteor", "Extra Fire", "Extra Lightning", "Extra Cold",
            //    //"Implicit Modifier"

            //};
            //if (option.Text.Any(t => badMods.Any(t.Contains)))
            //    return -1;
            
            // positive
            var bestMods = new string[]
            {
                "Divine", "divine", "Divines", "divines"
            };

            var goodMods = new string[]
            {
                "Basic Currency Items dropped by slain Enemies have", "Unique Jewellery", "Eldritch Chaos Orb", "Divination Card which rewards Basic Currency"
            };
            var averageMods = new string[]
            {
                "Eldritch Orb of Annulment","Divination Cards which rewards Basic Currency", "Orb of Annulment","Exalted Orb", "Exalted Orbs", "Veiled", "veiled"
            };
            var goodGem = new string[]
            {
                "Divination Card which rewards Quality Gems", "Divination Card which rewards Gems", "Orbs of Annulment", 
            };
            var stdGem = new string[]
            {
                "Divination Cards which rewards Quality Gems", "Divination Cards which rewards Gems", "Corrupted"
            };
            var betterMods = new string[]
            {
                "Awakened","awakened"
            };
            var defaultMods = new string[]
            {
                "Chaos orbs", "Chaos orb", "Chaos Orbs", "Chaos Orb", "increased Quantity", "fus"
            };
            var badMods = new string[]
            {
                "Chaos Damage per second", "-3000 to Armour","-6000 to Armour", "Meteor"
            };

            if(charStats.TryGetValue(StatTypeGGG.UncappedFireDamageResistancePct, out value))
            {
                curUncapFireRes = charStats[StatTypeGGG.UncappedFireDamageResistancePct];
                GlobalLog.Warn($"CurUncappedFireRes{curUncapFireRes}");
            }      	
            if(charStats.TryGetValue(StatTypeGGG.UncappedColdDamageResistancePct, out value))
            {
                curUncapColdRes = charStats[StatTypeGGG.UncappedColdDamageResistancePct];
                GlobalLog.Warn($"CurUncappedColdRes{curUncapColdRes}");
            }
            if(charStats.TryGetValue(StatTypeGGG.UncappedLightningDamageResistancePct, out value))
            {
                curUncapLightningRes = charStats[StatTypeGGG.UncappedLightningDamageResistancePct];
                GlobalLog.Warn($"CurUncappedLightningRes{curUncapLightningRes}");
            }

            if (charStats.TryGetValue(StatTypeGGG.MaximumFireDamageResistancePct, out value))
            {
                maxFireRes = charStats[StatTypeGGG.MaximumFireDamageResistancePct];
            }
            if (charStats.TryGetValue(StatTypeGGG.MaximumColdDamageResistancePct, out value))
            {
                maxColdRes = charStats[StatTypeGGG.MaximumColdDamageResistancePct];
            }
            if (charStats.TryGetValue(StatTypeGGG.MaximumLightningDamageResistancePct, out value))
            {
                maxLightningRes = charStats[StatTypeGGG.MaximumLightningDamageResistancePct];
            }

            if (option.Text.Any(t => goodMods.Any(t.Contains)))
                score += 500;
            if (option.Text.Any(t => averageMods.Any(t.Contains)))
                score += 200;
            if (option.Text.Any(t => goodGem.Any(t.Contains)))
                score += 75;
            if (option.Text.Any(t => stdGem.Any(t.Contains)))
                score += 60;
            if (option.Text.Any(t => betterMods.Any(t.Contains)))
                score += 80;
            if (option.Text.Any(t => defaultMods.Any(t.Contains)))
                score += 65;
            if (option.Text.Any(t => badMods.Any(t.Contains)))
            {
                GlobalLog.Warn("Do not take, chaos damage");
                score = 0;
            }

            if (GetModType(option) == ModTypes.Player)
            {
                if (option.Text.Any(t => t.Contains("% to Fire Resistance") && t.Contains("-")))
                {
                    var str = option.Text.FirstOrDefault(s => s.Contains("% to Fire Resistance") && s.Contains("-"));
                    var success = int.TryParse(str.Substring(str.IndexOf("-")+1, str.IndexOf("%")-str.IndexOf("-")-1), out num);
                    if (success)
                    {
                        var deres = num;
                        curUncapFireRes -= deres;
                        if (curUncapFireRes < 50 && curUncapFireRes < maxFireRes)
                            score = 0;
                    }
                    else
                    {
                        GlobalLog.Warn("Somehow we are catched error in Archnemesis[234 line]");
                    }
                }

                if (option.Text.Any(t => t.Contains("% to Lightning Resistance") && t.Contains("-")))
                {
                    var str = option.Text.FirstOrDefault(s => s.Contains("% to Lightning Resistance") && s.Contains("-"));
                    var success = int.TryParse(str.Substring(str.IndexOf("-")+1, str.IndexOf("%")-str.IndexOf("-")-1), out num);
                    if (success)
                    {
                        var deres = num;
                        curUncapLightningRes -= deres;
                        if (curUncapLightningRes < 50 && curUncapLightningRes < maxLightningRes)
                            score = 0;
                    }
                    else
                    {
                        GlobalLog.Warn("Somehow we are catched error in Archnemesis[251 line]");
                    }
                }

                if (option.Text.Any(t => t.Contains("% to Cold Resistance") && t.Contains("-")))
                {
                    var str = option.Text.FirstOrDefault(s => s.Contains("% to Cold Resistance") && s.Contains("-"));
                    var success = int.TryParse(str.Substring(str.IndexOf("-")+1, str.IndexOf("%")-str.IndexOf("-")-1), out num);
                    if (success)
                    {
                        var deres = num;
                        curUncapColdRes -= deres;
                        if (curUncapColdRes < 50 && curUncapColdRes < maxColdRes)
                            score = 0;
                    }
                    else
                    {
                        GlobalLog.Warn("Somehow we are catched error in Archnemesis[268 line]");
                    }
                }
            }

            if (option.Text.Any(t => bestMods.Any(t.Contains)))
            {
                GlobalLog.Warn($"WOW DIVINES FINALLY");
                score += 10000;
                foreach (var text in option.Text)
                {
                    GlobalLog.Warn(text);
                }
            }
            if (GetModType(option) == ModTypes.Eldrich)
                score *= 2;

            return score;
        }

        private static ModTypes GetModType(TangleAltar.Option option)
        {
            var line0 = option.Text.First();
            if (line0.Contains("Map boss gains"))
                return ModTypes.Boss;
            if (line0.Contains("Eldritch Minions gain"))
                return ModTypes.Eldrich;
            if (line0.Contains("Player gains:"))
                return ModTypes.Player;
            
            Log.Error($"[Tangles] Unknown tangle mod type: {line0}");
            return ModTypes.Unknown;
        }
        #endregion
        

        #region Meat

        /// <summary> The plugin start callback. Do any initialization here. </summary>
        public void Start()
        {
            Log.DebugFormat("[Tangle Altars] Start");

            var taskManager = BotStructure.TaskManager;
            taskManager.AddBefore(this, AddBeforeTaskName);
        }

        /// <summary> The plugin tick callback. Do any update logic here. </summary>
        public void Tick()
        {
            if (!LokiPoe.IsInGame || !LokiPoe.CurrentWorldArea.IsCombatArea)
                return;

            // find altars and tangle shrines
            if (ScanInterval.Elapsed)
            {
                //UpdateRecipes();

                // Mobs to insert items into
                var trapped = LokiPoe.ObjectManager.GetObjectsByType<ArchnemesisTrappedMonster>()
                    .Where(m => !CachedData.UseableAltars.ContainsKey(m.Id) && !CachedData.IgnoredAltars.ContainsKey(m.Id));
                foreach (var m in trapped)
                {
                    CachedData.UseableAltars.Add(m.Id, new CachedObject(m));
                }

                // "Remnants"
                foreach (var a in LokiPoe.ObjectManager.GetObjectsByType<TangleAltar>().Where(a => !CachedData.Tangles.ContainsKey(a.Id) && a.IsTargetable))
                {
                    CachedData.Tangles.Add(a.Id, new CachedObject(a));
                }
            }

        }

        public async Task<bool> Run()
        {
            var cache = CachedData;
            
            // activate altars
            var nextTangle = CachedData.Tangles.Where(a => !a.Value.Ignored).OrderBy(a => a.Value.Position.DistanceSqr).FirstOrDefault().Value;
            if (ArchnemesisSettings.Instance.ActivateRemnants && nextTangle != null)
            {
                // come close and make sure we are standing still
                if (nextTangle.Position.Distance > 20)
                {
                    if (!nextTangle.Position.TryCome())
                    {
                        nextTangle.Ignored = true;
                    }
                    return true;
                }
                await Coroutines.FinishCurrentAction();
                if (nextTangle.Position.Distance > 35)
                {
                    nextTangle.Position.TryCome();
                    return true;
                }

                var ta = nextTangle.Object as TangleAltar;
                var scores = ta.Options.Select(OptionScore).ToList();

                nextTangle.Ignored = scores.All(s => s <= 0);
                
                if (!nextTangle.Ignored)
                {
                    var best = scores.IndexOf(scores.Max());
                    ta.Options[best].Activate();
                    nextTangle.Ignored = true;
                    await Wait.LatencySleep();
                }
            }

            return false;
        }

        /// <summary> The plugin stop callback. Do any pre-dispose cleanup here. </summary>
        public void Stop()
        {
            Log.DebugFormat("[Tangle Altars] Stop");
        }

        #endregion

       
        #region Implementation of IEnableable

        /// <summary> The plugin is being enabled.</summary>
        public void Enable()
        {
            Log.DebugFormat("[Tangle Altars] Enable");
        }

        /// <summary> The plugin is being disabled.</summary>
        public void Disable()
        {
            Log.DebugFormat("[Tangle Altars] Disable");
        }
        
        #endregion
        
        
        #region Implementation of ILogic
        
#pragma warning disable 1998
        public async Task<LogicResult> Logic(Logic logic) {
#pragma warning restore 1998
            if (!LokiPoe.IsInGame || LokiPoe.Me.IsDead || LokiPoe.Me.IsInTown || LokiPoe.Me.IsInHideout)
                return LogicResult.Unprovided;

            
            return LogicResult.Unprovided;
        }
        #endregion
        
        #region Implementation of IAuthored

        /// <summary> The name of the plugin. </summary>
        public string Name => "Tangle altars";

        /// <summary>The author of the plugin.</summary>
        public string Author => "Bibus";

        /// <summary> The description of the plugin. </summary>
        public string Description => "A plugin to handle tangle altars.";

        /// <summary>The version of the plugin.</summary>
        public string Version => "1.0.0";

        #endregion

        #region Implementation of IBase

        /// <summary>Initializes this plugin.</summary>
        public void Initialize()
        {
            Log.DebugFormat("[Tangle Altars] Initialize");
        }

        /// <summary>Deinitializes this object. This is called when the object is being unloaded from the bot.</summary>
        public void Deinitialize()
        {
            Log.DebugFormat("[Tangle Altars] Deinitialize");
        }

        #endregion

        #region Implementation of IConfigurable

        /// <summary>The settings object. This will be registered in the current configuration.</summary>
        public JsonSettings Settings => ArchnemesisSettings.Instance;

        /// <summary> The plugin's settings control. This will be added to the Exilebuddy Settings tab.</summary>
        public UserControl Control => (_instance ?? (_instance = new Gui()));

        #endregion

        #region Override of Object

        /// <summary>Returns a string that represents the current object.</summary>
        /// <returns>A string that represents the current object.</returns>
        public override string ToString()
        {
            return Name + ": " + Description;
        }

        public MessageResult Message(Message message)
        {
            return MessageResult.Unprocessed;
        }

        #endregion
        
        private enum ModTypes
        {
            Boss, Eldrich, Player, Unknown
        }
        
        private class ArchnemesisData {
            public Dictionary<int, CachedObject> UseableAltars = new Dictionary<int, CachedObject>();
            public Dictionary<int, CachedObject> IgnoredAltars = new Dictionary<int, CachedObject>();
            public Dictionary<int, CachedObject> Tangles = new Dictionary<int, CachedObject>();

            // contains the componenets if we have all to complete a recipe
            public List<string> Completable = null;
            public List<string> Completable2 = null;

            // Keep track of what components are used this instannce so that we can consider more recipes or extra components
            // when the first recipe is done.
            public List<string> UsedComponents = new List<string>();

            //public void RegisterUsedComponent(string name, List<string> listToRemoveFrom)
            //{
            //    listToRemoveFrom.Remove(name);
            //    UsedComponents.Add(name);

            //    var log = $"[Archnemesis] Component {name} of {string.Join(", ", listToRemoveFrom)} is registered as used and removed. " +
            //        $"[Completable]: {Completable.Count} [Completable2]: {Completable2?.Count} " +
            //        $"[UsedComponents]: {UsedComponents.Count} [CanFitMore]: {CanFitMore}";

            //    if (Verbose)
            //    {
            //        Log.Info(log);
            //    }
            //}

            // Returns true if we have completed a recipe with less than 4 components.
            public bool CanFitMore =>
                UsedComponents.Count < 4 &&
                UsedComponents.Count > 0 &&
                Completable?.Count == 0;
        }

        private static ArchnemesisData CachedData
        {
            get
            {
                if (CombatAreaCache.Current.Storage["ArchnemesisData"] is ArchnemesisData data) 
                    return data;
                data = new ArchnemesisData();
                CombatAreaCache.Current.Storage["ArchnemesisData"] = data;
                return data;
            }
        }
    }
}
