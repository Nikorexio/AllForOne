using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AllForOne.SimpleEXtensions;
using AllForOne.SimpleEXtensions.CachedObjects;
using DreamPoeBot.BotFramework;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Game.Objects;
using DreamPoeBot.Loki.Game;
using static DreamPoeBot.Loki.Game.LokiPoe.InGameState;

namespace AllForOne.TryOutNew
{
    public class CheckPolaricTask : ITask
    {
        private static bool Available = false;
        //public static bool IsAvailable = true;

        public async Task<bool> Run()
        {
            if (MapBot.IsOnRun)
                return false;
            
            var area = World.CurrentArea;

            if (!area.IsHideoutArea)
                return false;

            if (!Available)
                return false;
            
            var fragmentTab = "Frag";
             
            if (!await Inventories.OpenStashTab(fragmentTab))
            {
                ErrorManager.ReportError();
                Available = false;
                return true;
            }
            var invit = LokiPoe.InGameState.StashUi.FragmentTab.EldrichMaven.EldrichInventory.Inventory.Items.Find(x =>
                x.Metadata.ContainsIgnorecase("MapFragments/Primordial/CurrencyCleansingFireKey"));
            await Coroutines.LatencyWait();

            if (invit == null)
            {
                Available = false;
                return false;
            }

            int ID = invit.LocalId;

            var err = LokiPoe.InGameState.StashUi.FragmentTab.EldrichMaven.EldrichInventory.FastMove(ID);
            await Coroutines.LatencyWait();
            if (err != FastMoveResult.None)
            {
                GlobalLog.Error("ПИЗДОС");
                return false;
            }



            GlobalLog.Warn("[CheckPolaricTask] Fail to find a Invit in fragment tab. Continue running maps");
            return false;
        }

        private static List<Item> FindFragments()
        {
            var fragments = Inventories.StashTabItems.FindAll(i => i.IsShaperFragment());

            if (fragments.Count == 0)
                return null;

            foreach (Item piece in fragments)
            {
            }

            return fragments;
        }

        private static void FarmRealm()
        {
            OpenShaperRealmTask.Enabled = true;
            GlobalLog.Warn($"[CheckFragmentTask] Now going to open Shaper Realm!!!.");
        }

        public void Start()
        {
        }

        public MessageResult Message(Message message)
        {
            if (message.Id == Events.Messages.ItemStashedEvent || message.Id == Events.Messages.ItemLootedEvent)
            {
                var item = message.GetInput<CachedItem>();
                if (item.Metadata.ContainsIgnorecase("MapFragments/Primordial/CurrencyCleansingFireKey"))
                {
                    Available = true;
                    return MessageResult.Processed;
                }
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

        public string Description => "Just check for polaric Invitations in stash";

        public string Name => "CheckInvitationsTask";

        public string Version => "0.2";

        #endregion
    }
}