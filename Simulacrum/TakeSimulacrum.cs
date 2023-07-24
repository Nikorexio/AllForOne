using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensionsSimulacrum;
using AllForOne.SimpleEXtensionsSimulacrum.CachedObjects;

using InventoryUi = DreamPoeBot.Loki.Game.LokiPoe.InGameState.InventoryUi;
using StashUi = DreamPoeBot.Loki.Game.LokiPoe.InGameState.StashUi;
using ExSettings = AllForOne.SimpleEXtensionsSimulacrum.Settings;

namespace AllForOne.Simulacrum
{
    public class TakeSimulacrum : ITask
    {
        public async Task<bool> Run()
        {
            if (SimulacrumBot.IsOnRun)
                return false;

            var area = World.CurrentArea;

            if (!area.IsTown && !area.IsHideoutArea)
                return false;
            //var portal = LokiPoe.ObjectManager.Objects.Closest<Portal>();
            //if (portal != null)
            //{
            //    SimulacrumBot.IsOnRun = true;
            //    return true;
            //}

            var fragmentTabs = ExSettings.Instance.GetTabsForCategory(ExSettings.StashingCategory.Map);

            List<Item> fragments = new List<Item>();
            foreach (var tab in fragmentTabs)
            {
                if (!await Inventories.OpenStashTab(tab))
                {
                    ErrorManager.ReportError();
                    return false;
                }

                await Wait.LatencySleep();
                await Wait.SleepSafe(200, 500);
                if ((fragments = FindMap()) != null)
                    goto hasFragments;

                GlobalLog.Debug($"[TakeSimulacrum] Fail to find simulacrum in \"{tab}\" tab.");
            }

            GlobalLog.Error("[TakeSimulacrum] Fail to find simulacrum in map tab. Now changing the bot to Mapping because it cannot continue.");
            SwitchBot("Mapping");
            BotManager.Stop();
            return true;

            hasFragments:
            GlobalLog.Info($"[TakeSimulacrum] we have simulacrum!");

            Item fragmentItem = fragments.FirstOrDefault();
            if (!await Inventories.FastMoveFromStashTab(fragmentItem.LocationTopLeft))
            {
                ErrorManager.ReportError();
                return false;
            }

            if (!await Wait.For(() => (fragmentItem = Inventories.InventoryItems.Find(i => i.IsSimulacrumMap())) != null,
                "simulacrum appear in inventory"))
            {
                GlobalLog.Error(
                "[TakeSimulacrum] Unexpected error. Simulacrum did not appear in player's inventory after fast move from stash.");
                return false;
            }
            Statistics.Instance.OnMapFinish();

            FarmRealm();

            return false;
        }

        private static List<Item> FindMap()
        {
            var fragments = Inventories.StashTabItems.FindAll(i => i.IsSimulacrumMap());

            if (fragments.Count == 0)
                return null;

            return fragments;
        }

        private static void FarmRealm()
        {
            OpenSimulacrumTask.Enabled = true;
            GlobalLog.Warn($"[TakeSimulacrum] Now going to open Simulacrum!!!.");
        }

        public void SwitchBot(string to)
        {
            BackgroundWorker bg = new BackgroundWorker();
            bg.DoWork += (sender, args) =>
            {
                var sw = Stopwatch.StartNew();
                while (BotManager.IsRunning)
                {
                    if (sw.ElapsedMilliseconds > 5100)
                        break;
                }
                if (!BotManager.IsRunning)
                {
                    GlobalLog.Debug($"[TakeSimulacrum] waiting 5s before bot switching");
                    foreach (var botsBot in BotManager.Bots)
                    {
                        GlobalLog.Debug($"{botsBot} it's Name: {botsBot.Name}");
                    }
                    
                    var bot = BotManager.Bots.FirstOrDefault(b => b.Name == to);
                    Thread.Sleep(5000);
                    
                    if (bot != null)
                    {
                        var currentName = BotManager.Current.Name;
                        BotManager.Current = bot;
                        GlobalLog.Debug($"[TakeSimulacrum] from: {currentName} to {bot.Name}");
                        BotManager.Start();
                        Utility.BroadcastMessage(this, "botswitch_event", $"from: {currentName} to {bot.Name}");
                    }
                    else
                    {
                        GlobalLog.Error("cant switch bot, just stopping");
                    }
                }
            };
            bg.RunWorkerAsync();
            BotManager.Stop();
        }

        public void Start()
        {
            
        }

        public MessageResult Message(Message message)
        {
            if (message.Id == Events.Messages.ItemStashedEvent)
            {
                var item = message.GetInput<CachedItem>();
                return MessageResult.Processed;
            }
            return MessageResult.Unprocessed;
        }

        #region Unused interface methods

        public void Stop()
        {
            
        }

        public void Tick()
        {
            
        }
        public async Task<LogicResult> Logic(Logic logic)
        {
            return LogicResult.Unprovided;
        }
        public string Author => "Bibus";

        public string Description => "Just check for simulacrum in stash";

        public string Name => "TakeSimulacrum";

        public string Version => "0.2";

        #endregion
    }
}
