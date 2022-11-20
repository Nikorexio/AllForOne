using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensions;
using AllForOne.SimpleEXtensions.CachedObjects;

using StashUi = DreamPoeBot.Loki.Game.LokiPoe.InGameState.StashUi;
using ExSettings = AllForOne.SimpleEXtensions.Settings;

namespace AllForOne.TryOutNew
{
    public class CheckFragmentTask : ITask
    {
        private static int piece1, piece2, piece3, piece4 = piece1 = piece2 = piece3 = 0;
        public async Task<bool> Run()
        {
            if (MapBot.IsOnRun)
                return false;

            var area = World.CurrentArea;

            if (!area.IsTown && !area.IsHideoutArea)
                return false;

            var fragmentTabs = ExSettings.Instance.GetTabsForCategory(ExSettings.StashingCategory.Fragment);

            List<Item> fragments = new List<Item>();
            foreach (var tab in fragmentTabs)
            {
                if (!await Inventories.OpenStashTab(tab))
                {
                    ErrorManager.ReportError();
                    return true;
                }
                //if (StashUi.StashTabInfo.IsPremiumMap)
                //{
                //    GlobalLog.Error("Map stash tab is unsupported and there are no plans to support it in the future. Please remove it from stashing settings.");
                //    BotManager.Stop();
                //    return true;
                //}

                await Wait.LatencySleep();
                await Wait.SleepSafe(200, 500);
                if ((fragments = FindFragments()) != null)
                    goto hasFragments;

                GlobalLog.Debug($"[CheckFragmentTask] Fail to find shaper fragments in \"{tab}\" tab.");
            }

            GlobalLog.Error("[CheckFragmentTask] Fail to find a fragments in all tabs. Continue running maps");
            return false;

            hasFragments:
            GlobalLog.Info($"[CheckFragmentTask] have each type of shaper fragments");
            SwitchBot("ShaperBot");
            //BotManager.Stop();
            //Item fragmentItem;
            //foreach (Item fragment in fragments)
            //{
            //    if (!await Inventories.FastMoveFromStashTab(fragment.LocationTopLeft))
            //    {
            //        ErrorManager.ReportError();
            //        return true;
            //    }

            //    if (!await Wait.For(() => (fragmentItem = Inventories.InventoryItems.Find(i => i.IsShaperFragment())) != null,
            //        "fragment appear in inventory"))
            //    {
            //        GlobalLog.Error(
            //        "[CheckFragmentTask] Unexpected error. Fragment did not appear in player's inventory after fast move from stash.");
            //        return true;
            //    }
            //}

            //FarmRealm();

            return false;
        }

        private static List<Item> FindFragments()
        {
            var fragments = Inventories.StashTabItems.FindAll(i => i.IsShaperFragment());

            if (fragments.Count == 0)
                return null;

            foreach (Item piece in fragments)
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

            if (piece1 < 1 || piece2 < 1 || piece3 < 1 || piece4 < 1)
            {
                piece4 = piece1 = piece2 = piece3 = 0;
                return null;
            }

            piece4 = piece1 = piece2 = piece3 = 0;
            return fragments;
        }

        private static void FarmRealm()
        {
            OpenShaperRealmTask.Enabled = true;
            GlobalLog.Warn($"[CheckFragmentTask] Now going to open Shaper Realm!!!.");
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
                    GlobalLog.Debug($"[SwitchBotTask] waiting 5s before bot switching");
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
                        GlobalLog.Debug($"[SwitchBotTask] from: {currentName} to {bot.Name}");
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

        private static IEnumerable<InventoryControlWrapper> ShaperControls => new[]
        {
            StashUi.FragmentTab.General.FragmentoftheHydra,
            StashUi.FragmentTab.General.FragmentoftheChimera,
            StashUi.FragmentTab.General.FragmentofthePhoenix,
            StashUi.FragmentTab.General.FragmentoftheMinotaur
        };

        public void Start()
        {

        }

        public MessageResult Message(Message message)
        {
            if (message.Id == Events.Messages.ItemStashedEvent)
            {
                var item = message.GetInput<CachedItem>();
                piece4 = piece1 = piece2 = piece3 = 0;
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

        public string Description => "Just check for shaper fragments in stash";

        public string Name => "CheckFragmentTask";

        public string Version => "0.2";

        #endregion
    }
}
