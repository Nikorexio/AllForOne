using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Input;
using AllForOne.QuestBot;
using DreamPoeBot.BotFramework;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensions.CachedObjects;
using AllForOne.SimpleEXtensions.CommonTasks;
using AllForOne.SimpleEXtensions.Global;
using AllForOne.SimpleEXtensions.Positions;
using DialogUi = DreamPoeBot.Loki.Game.LokiPoe.InGameState.NpcDialogUi;
using InventoryUi = DreamPoeBot.Loki.Game.LokiPoe.InGameState.InventoryUi;
using RewardUi = DreamPoeBot.Loki.Game.LokiPoe.InGameState.RewardUi;
using SellUi = DreamPoeBot.Loki.Game.LokiPoe.InGameState.SellUi;

namespace AllForOne.SimpleEXtensions
{
    public static class TownNpcs
    {
        public static readonly List<string> DivToDestroy = new List<string>()
        {
            //В начале лиги убрать из фильтра и выключить здесь 100%
            "Rain of Chaos",
            "The Scholar",
            "Loyalty",
            "The Gemcutter",
            "Alivia's Grace",
            "Dialla's Subjugation",
            "Gemcutter's Promise",
            "Lost Worlds",
            "The Master",
            "The Surveyor",
            "The Trial",
            "The Doppelganger",

            "A Dab of Ink",
            "Audacity",
            "Birth of the Three",
            "Call to the First Ones",
            "Cursed Words",
            "Destined to Crumble",
            "Doedre's Madness",
            "Forbidden Power",
            "Grave Knowledge",
            "Lantador's Lost Love",
            "Lingering Remnants",
            "Might is Right",
            "Misery in Darkness",
            "Pride Before the Fall",
            "Prosperity",
            "Rain Tempter",
            "Rats",
            "Reckless Ambition",
            "Struck by Lightning",
            "The Adventuring Spirit",
            "The Arena Champion",
            "The Army of Blood",
            "The Avenger",
            "The Beast",
            "The Betrayal",
            "The Blazing Fire",
            "The Carrion Crow",
            "The Coming Storm",
            "The Conduit",
            "The Cursed King",
            "The Darkest Dream",
            "The Deceiver",
            "The Deep Ones",
            "The Demoness",
            "The Dragon",
            "The Drunken Aristocrat",
            "The Explorer",
            "The Fathomless Depths",
            "The Feast",
            "The Fletcher",
            "The Forsaken",
            "The Harvester",
            "The Hermit",
            "The Incantation",
            "The Inoculated",
            "The Insatiable",
            "The Journalist",
            "The King's Blade",
            "The Lich",
            "The Lunaris Priestess",
            "The Mad King",
            "The Metalsmith's Gift",
            "The Mountain",
            "The Oath",
            "The Opulent",
            "The Poet",
            "The Return of the Rat",
            "The Ruthless Ceinture",
            "The Scarred Meadow",
            "The Scavenger",
            "The Siren",
            "The Skeleton",
            "The Standoff",
            "The Summoner",
            "The Sun",
            "The Sword King's Salute",
            "The Thaumaturgist",
            "The Throne",
            "The Twins",
            "The Visionary",
            "The Warden",
            "The Watcher",
            "The Web",
            "The Witch",
            "The Wolf's Shadow",
            "Thirst for Knowledge",
            "Thunderous Skies",
            "Vile Power",
            "The Flora's Gift",
            "The Puzzle",
            "The Catalyst",
            "Her Mask",
            "Assassin's Favour",
            "Treasure Hunter",
            "Echoes of Love",
            "Etched in Blood",
            "The Wolverine",
            "Unchained",
            "The Wolf",
            "The Wind",
            "The Undisputed",
            "The Tyrant",
            "The Tumbleweed",
            "The Traitor",
            "The Tower",
            "The Stormcaller",
            "The Road to Power",
            "The Rite of Elements",
            "The Prince of Darkness",
            "The Lord of Celebration",
            "The Lion",
            "The Golden Era",
            "The Gentleman",
            "The Endurance",
            "Gift of the Gemling Queen",
            "The Calling",
            "The Brawny Battle Mage",
            "The Bear Woman",
            "The Battle Born",
            "The Archmage's Right Hand",
            "Shard of Fate",
            "Merciless Armament",
            "Buried Treasure",
            "The Master Artisan",
            "Three Voices",
            "Boon of Justice",
            "Coveted Possession",
            "The Survivalist",
            "The Tireless Extractor",
            "Hunter's Resolve",
            "Alone in the Darkness",
            "Astral Protection",
            "Atziri's Arsenal",
            "Dark Temptation",
            "Earth Drinker",
            "Haunting Shadows",
            "Scholar of the Seas",
            "The Wolf's Legacy",
            "The Realm",
            "The Penitent",
            "The Pact",
            "The Pack Leader",
            "The Messenger",
            "The Mercenary",
            "The Twilight Moon",
            "The King's Heart",
            "The Jester",
            "The Gladiator",
            "The Encroaching Darkness",
            "The Cache",
            "The Breach",
            "The Brittle Emperor",
            "The Cataclysm",
            "The Body",
            "The Bones",
            "The Blessing of Moosh",
            "The Aesthete",
            "Prejudice",
            "The Heroic Shot",
            "The Inventor",
            "Turn the Other Cheek",
            "The Unexpected Prize",
            "The Tinkerer's Table",
            "The Formless Sea",
            "The Enthusiasts",
            "The Dreamer",
            "A Mother's Parting Gift"
        };

        public static readonly List<string> DivNotToDestroy = new List<string>()
        {
            "Abandoned Wealth",
            "Alluring Bounty",
            "Brother's Gift",
            "Brother's Stash",
            "Brush, Paint and Palette",
            "Chaotic Disposition",
            "Choking Guilt",
            "Darker Half",
            "Deadly Joy",
            "Dementophobia",
            "Desecrated Virtue",
            "Divine Beauty",
            "Doryani's Epiphany",
            "Fire Of Unknown Origin",
            "House of Mirrors",
            "Love Through Ice",
            "Matryoshka",
            "Seven Years Bad Luck",
            "The Apothecary",
            "The Artist",
            "The Cartographer",
            "The Catalyst",
            "The Cheater",
            "The Chosen",
            "The Demon",
            "The Doctor",
            "The Dragon's Heart",
            "The Endless Darkness",
            "The Enlightened",
            "The Fiend",
            "The Fortunate",
            "The Immortal",
            "The Insane Cat",
            "The Inventor",
            "The Nurse",
            "The Patient",
            "The Price of Devotion",
            "The Price of Loyalty",
            "The Saint's Treasure",
            "The Scout",
            "The Samurai's Eye",
            "The Sephirot",
            "The Shieldbearer",
            "The Undaunted",
            "The Valkyrie",
            "Underground Forest",
            "Unrequited Love",
            "Wealth and Power",
            "The Destination",
            "Luminous Trove",
            "The One That Got Away",
            "Imperfect Memories",
            "The Enforcer",
            "The Destination",
            "Magnum Opus",
            "Beauty Through Death",
            "Broken Promises",
            "The Gulf",
            "Eternal Bonds",
            "A Fate Worse Than Death",
            "The Samurai's Eye",
            "Darker Half",
            "Winter's Embrace",
            "The Astromancer",
            "Succor of the Sinless",
            "Home"  
        };

        public static readonly TownNpc DyingExile = new TownNpc(new WalkablePosition("Dying Exile", 329, 660));

        public static readonly TownNpc Nessa = new TownNpc(new WalkablePosition("Nessa", 346, 270));
        public static readonly TownNpc Bestel = new TownNpc(new WalkablePosition("Bestel", 362, 247));
        public static readonly TownNpc Tarkleigh = new TownNpc(new WalkablePosition("Tarkleigh", 381, 183));

        public static readonly TownNpc Greust = new TownNpc(new WalkablePosition("Greust", 203, 268));
        public static readonly TownNpc Eramir = new TownNpc(new WalkablePosition("Eramir", 159, 278));
        public static readonly TownNpc Yeena = new TownNpc(new WalkablePosition("Yeena", 153, 338));
        public static readonly TownNpc Silk = new TownNpc(new WalkablePosition("Silk", 179, 338));
        public static readonly TownNpc Helena = new TownNpc(new WalkablePosition("Helena", 167, 247));

        public static readonly TownNpc Clarissa = new TownNpc(new WalkablePosition("Clarissa", 248, 445));
        public static readonly TownNpc Hargan = new TownNpc(new WalkablePosition("Hargan", 372, 471));
        public static readonly TownNpc Maramoa = new TownNpc(new WalkablePosition("Maramoa", 374, 419));
        public static readonly TownNpc Grigor = new TownNpc(new WalkablePosition("Grigor", 218, 502));

        public static readonly TownNpc Kira = new TownNpc(new WalkablePosition("Kira", 160, 506));
        public static readonly TownNpc PetarusAndVanja = new TownNpc(new WalkablePosition("Petarus and Vanja", 213, 552));
        public static readonly TownNpc Tasuni = new TownNpc(new WalkablePosition("Tasuni", 407, 447));
        public static readonly TownNpc Dialla = new TownNpc(new WalkablePosition("Lady Dialla", 555, 505));
        public static readonly TownNpc Oyun = new TownNpc(new WalkablePosition("Oyun", 559, 498));

        public static readonly TownNpc Utula = new TownNpc(new WalkablePosition("Utula", 352, 318));
        public static readonly TownNpc Lani = new TownNpc(new WalkablePosition("Lani", 370, 310));
        public static readonly TownNpc Vilenta = new TownNpc(new WalkablePosition("Vilenta", 413, 316));
        public static readonly TownNpc Bannon = new TownNpc(new WalkablePosition("Bannon", 411, 341));

        public static readonly TownNpc Bestel_A6 = new TownNpc(new WalkablePosition("Bestel", 360, 385));
        public static readonly TownNpc Tarkleigh_A6 = new TownNpc(new WalkablePosition("Tarkleigh", 390, 321));
        public static readonly TownNpc LillyRoth = new TownNpc(new WalkablePosition("Lilly Roth", 336, 395));

        public static readonly TownNpc Yeena_A7 = new TownNpc(new WalkablePosition("Yeena", 566, 632));
        public static readonly TownNpc Eramir_A7 = new TownNpc(new WalkablePosition("Eramir", 573, 572));
        public static readonly TownNpc Helena_A7 = new TownNpc(new WalkablePosition("Helena", 586, 626));
        public static readonly TownNpc WeylamRoth = new TownNpc(new WalkablePosition("Weylam Roth", 532, 410));

        public static readonly TownNpc ClarissaA8 = new TownNpc(new WalkablePosition("Clarissaa", 239, 451));
        public static readonly TownNpc Hargan_A8 = new TownNpc(new WalkablePosition("Hargan", 373, 471));
        public static readonly TownNpc Maramoa_A8 = new TownNpc(new WalkablePosition("Maramoa", 373, 418));

        public static readonly TownNpc Tasuni_A9 = Tasuni;
        public static readonly TownNpc PetarusAndVanja_A9 = new TownNpc(new WalkablePosition("Petarus and Vanja", 160, 527));
        public static readonly TownNpc Irasha = new TownNpc(new WalkablePosition("Irasha", 182, 558));

        public static readonly TownNpc Lani_A10 = new TownNpc(new WalkablePosition("Lani", 431, 274));
        public static readonly TownNpc LillyRoth_A10 = new TownNpc(new WalkablePosition("Lilly Roth", 448, 364));
        public static readonly TownNpc WeylamRoth_A10 = new TownNpc(new WalkablePosition("Weylam Roth", 457, 356));

        public static readonly TownNpc Lani_A11 = new TownNpc(new WalkablePosition("Lani", 804, 870));

        public static TownNpc GetSellVendor()
        {
            var area = World.CurrentArea;

            if (area.IsHideoutArea)
            {
                var npc = LokiPoe.ObjectManager.Objects.Closest<Npc>(n => n.IsTargetable && n.Name != "Alva Valai");
                if (npc == null)
                {
                    GlobalLog.Error("[GetSellVendor] Fail to find any targetable NPC in hideout.");
                    return null;
                }
                return new TownNpc(npc.WalkablePosition());
            }
            if (area.IsTown)
            {
                switch (area.Act)
                {
                    case 11: return Lani_A11;
                    case 10: return Lani_A10;
                    case 9: return PetarusAndVanja_A9;
                    case 8: return ClarissaA8;
                    case 7: return Yeena_A7;
                    case 6: return Bestel_A6;
                    case 5: return Lani;
                    case 4: return Kira;
                    case 3: return Clarissa;
                    case 2: return Greust;
                    case 1: return Nessa;
                }
            }
            GlobalLog.Error($"[GetSellVendor] Unsupported area for sell vendor \"{area.Name}\".");
            return null;
        }

        public static TownNpc GetVendor()
        {
            var area = World.CurrentArea;

            if (area.IsHideoutArea)
            {
                var npc = LokiPoe.ObjectManager.Objects.Closest<Npc>(n => n.IsTargetable && n.Name == "Lilly Roth");
                if (npc == null)
                {
                    GlobalLog.Error("[GetSellVendor] Fail to find any targetable NPC in hideout.");
                    return null;
                }
                return new TownNpc(npc.WalkablePosition());
            }

            GlobalLog.Error($"[GetSellVendor] Unsupported area for sell vendor \"{area.Name}\".");
            return null;
        }
        public static TownNpc GetCurrencyVendor()
        {
            var area = World.CurrentArea;

            if (area.IsHideoutArea)
            {
                GlobalLog.Error("[GetCurrencyVendor] Cannot buy currency in hideout.");
                return null;
            }
            if (area.IsTown)
            {
                switch (area.Act)
                {
                    case 11: return Lani_A11;
                    case 10: return Lani_A10;
                    case 9: return PetarusAndVanja_A9;
                    case 8: return ClarissaA8;
                    case 7: return Yeena_A7;
                    case 6: return Bestel_A6;
                    case 5: return Lani;
                    case 4: return PetarusAndVanja;
                    case 3: return Clarissa;
                    case 2: return Yeena;
                    case 1: return Nessa;
                }
            }
            GlobalLog.Error($"[GetCurrencyVendor] Unsupported area for currency vendor \"{area.Name}\".");
            return null;
        }

        public static TownNpc GetGemsVendor()
        {
            var area = World.CurrentArea;

            if (area.IsHideoutArea)
            {
                GlobalLog.Error("[GetCurrencyVendor] Cannot buy currency in hideout.");
                return null;
            }
            if (area.IsTown)
            {
                switch (area.Act)
                {
                    case 11: return Lani_A11;
                    case 10: return Lani_A10;
                    case 9: return PetarusAndVanja_A9;
                    case 8: return ClarissaA8;
                    case 7: return Yeena_A7;
                    case 6: return LillyRoth;
                    case 5: return Lani;
                    case 4: return PetarusAndVanja;
                    case 3: return Clarissa;
                    case 2: return Yeena;
                    case 1: return Nessa;
                }
            }
            GlobalLog.Error($"[GetCurrencyVendor] Unsupported area for currency vendor \"{area.Name}\".");
            return null;
        }

        public static async Task<bool> SellItems(List<Vector2i> itemPositions)
        {
            if (itemPositions == null)
            {
                GlobalLog.Error("[SellItems] Item list for sell is null.");
                return false;
            }
            if (itemPositions.Count == 0)
            {
                GlobalLog.Error("[SellItems] Item list for sell is empty.");
                return false;
            }

            var vendor = GetSellVendor();

            if (vendor == null)
                return false;

            if (!await vendor.OpenSellPanel())
                return false;

            itemPositions.Sort(Position.Comparer.Instance);

            var soldItems = new List<CachedItem>(itemPositions.Count);

            foreach (var itemPos in itemPositions)
            {
                var item = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.FindItemByPos(itemPos);
                if (item == null)
                {
                    GlobalLog.Error($"[SellItems] Fail to find item at {itemPos}. Skipping it.");
                    continue;
                }

                soldItems.Add(new CachedItem(item));

                if (!LokiPoe.InGameState.SellUi.TradeControl.InventoryControl_YourOffer.Inventory.CanFitItem(item.Size))
                    break;

                if (!await Inventories.FastMoveToVendor(itemPos))
                    return false;
                await Wait.LatencySleep();
                await Wait.ArtificialDelay();
            }

            var gainedItems = new List<CachedItem>();

            foreach (var item in LokiPoe.InGameState.SellUi.TradeControl.InventoryControl_OtherOffer.Inventory.Items)
            {
                gainedItems.Add(new CachedItem(item));
            }

            var accepted = LokiPoe.InGameState.SellUi.TradeControl.Accept();
            if (accepted != TradeResult.None)
            {
                GlobalLog.Error($"[SellItems] Fail to accept sell. Error: \"{accepted}\".");
                return false;
            }
            if (!await Wait.For(() => !LokiPoe.InGameState.SellUi.IsOpened, "sell panel closing"))
            {
                await Coroutines.CloseBlockingWindows();
                return false;
            }

            // game needs some time do despawn sold items from inventory
            await Wait.SleepSafe(200);

            GlobalLog.Info($"[Events] Items sold ({soldItems.Count})");
            Utility.BroadcastMessage(null, Events.Messages.ItemsSoldEvent, soldItems, gainedItems);
            return true;
        }

        public static async Task<bool> ChangeCards(List<Vector2i> itemPositions)
        {
            if (itemPositions == null)
            {
                GlobalLog.Error("[SellItems] Item list for sell is null.");
                return false;
            }
            if (itemPositions.Count == 0)
            {
                GlobalLog.Error("[SellItems] Item list for sell is empty.");
                return false;
            }

            var vendor = GetVendor();

            if (vendor == null)
                return false;

            if (!await vendor.OpenTradePanel())
                return false;

            itemPositions.Sort(Position.Comparer.Instance);

            var changeItems = new List<CachedItem>(itemPositions.Count);

            foreach (var itemPos in itemPositions)
            {
                var item = LokiPoe.InGameState.InventoryUi.InventoryControl_Main.Inventory.FindItemByPos(itemPos);
                if (item == null)
                {
                    GlobalLog.Error($"[SellItems] Fail to find item at {itemPos}. Skipping it.");
                    continue;
                }

                changeItems.Add(new CachedItem(item));

                if (LokiPoe.InGameState.CardTradeUi.InventoryControl.Inventory.Items.Count != 0)
                {
                    if (LokiPoe.InGameState.CardTradeUi.InventoryControl.Inventory.Items.FirstOrDefault().Tags
                        .Any(t => t.Contains("divination")))
                    {
                        GlobalLog.Warn($"[TownNpcs~476] {LokiPoe.InGameState.CardTradeUi.InventoryControl.Inventory.Items.FirstOrDefault().FullName} is in DivToDestroy list {DivToDestroy.Contains(LokiPoe.InGameState.CardTradeUi.InventoryControl.Inventory.Items.FirstOrDefault().FullName)}");
                        if (DivToDestroy.Contains(LokiPoe.InGameState.CardTradeUi.InventoryControl.Inventory.Items
                                .FirstOrDefault().FullName))
                        {
                            var err0 =LokiPoe.InGameState.CardTradeUi.InventoryControl.Pickup();
                            if (err0 != PickupResult.None)
                                GlobalLog.Debug("Somehow didn't pickup card from vendor to destroy it");
                            await Wait.LatencySleep();
                            var err1 = LokiPoe.InGameState.ChatPanel.Commands.destroy();
                            if (err1 != LokiPoe.InGameState.ChatResult.None)
                                GlobalLog.Debug("Item didn't destroyed, FAIL");
                        }
                        else
                        {
                            await Wait.LatencySleep();
                            var err0 = LokiPoe.InGameState.CardTradeUi.InventoryControl.FastMove();
                            if (err0 != FastMoveResult.None)
                                GlobalLog.Debug("Somehow didn't fastmoved card from vendor");
                        }
                    }
                    else
                    {
                        await Wait.LatencySleep();
                        var err0 = LokiPoe.InGameState.CardTradeUi.InventoryControl.FastMove();
                        if (err0 != FastMoveResult.None)
                            GlobalLog.Debug("Somehow didn't fastmoved item from vendor");
                    }
                }

                await Wait.LatencySleep();

                if (!await Inventories.FastMoveToTrade(itemPos))
                    return false;

                await Wait.LatencySleep();

                if(LokiPoe.InGameState.CardTradeUi.Activate() != LokiPoe.InGameState.ActivateResult.None)
                    ErrorManager.ReportError();

                await Wait.LatencySleep();

                if (LokiPoe.InGameState.CardTradeUi.InventoryControl.FastMove() != FastMoveResult.None)
                    ErrorManager.ReportError();

                await Wait.LatencySleep();
            }

            if (!await Wait.For(() => !LokiPoe.InGameState.SellUi.IsOpened, "sell panel closing"))
            {
                await Coroutines.CloseBlockingWindows();
                return false;
            }

            // game needs some time do despawn sold items from inventory
            await Wait.SleepSafe(200);

            GlobalLog.Info($"[Events] Cards changed ({changeItems.Count})");
            return true;
        }
    }

    public class TownNpc
    {
        private readonly NetworkObject _obj;

        public readonly WalkablePosition Position;

        public NetworkObject NpcObject
        {
            get => _obj ?? LokiPoe.ObjectManager.Objects.Find(o => o is Npc && Position.Name.Contains(o.Name));
        }

        public TownNpc(WalkablePosition position)
        {
            Position = position;
        }

        // Use NetworkObject.AsTownNpc()
        internal TownNpc(NetworkObject obj)
        {
            _obj = obj;
            Position = obj.WalkablePosition();
        }

        public async Task<bool> Talk()
        {
            await Position.TryComeAtOnce();

            var npcObj = NpcObject;

            if (npcObj == null)
            {
                GlobalLog.Error($"[Talk] Fail to find NPC with name \"{Position.Name}\".");
                return false;
            }
            return await PlayerAction.Interact(npcObj, () => DialogUi.IsOpened || LokiPoe.InGameState.RewardUi.IsOpened, "dialog panel opening");
        }

        public async Task<bool> OpenDialogPanel()
        {
            if (!await Talk())
                return false;

            if (LokiPoe.InGameState.RewardUi.IsOpened || DialogUi.DialogDepth != 1)
            {
                const int attempts = 15;
                for (int i = 1; i <= attempts; ++i)
                {
                    GlobalLog.Debug($"[OpenDialogPanel] Pressing ESC to close the topmost NPC dialog ({i}/{attempts}).");

                    LokiPoe.Input.SimulateKeyEvent(Keys.Escape, true, false, false);
                    await Wait.SleepSafe(200);

                    if (!LokiPoe.InGameState.RewardUi.IsOpened && DialogUi.DialogDepth == 1)
                        return true;
                }
                GlobalLog.Error("[OpenDialogPanel] Fail to bring dialog panel to the top.");
                return false;
            }

            if (Settings.Instance.ArtificialDelays)
                await Wait.LatencySleep();
            await Wait.LatencySleep();

            return true;
        }

        public async Task<bool> Converse(string partialDialogName)
        {
            //if (!await OpenDialogPanel())
            //    return false;

            //var dialog = DialogUi.DialogEntries.Find(d => d.Text.ContainsIgnorecase(partialDialogName))?.Text;
            //QuestManager.UpdateStatesAndWaypoints();
            //var err = DialogUi.Converse(dialog);
            //if (err != LokiPoe.InGameState.ConverseResult.None)
            //{
            //    GlobalLog.Error($"[Converse] Fail to converse \"{dialog}\". Error: \"{err}\".");
            //    if (dialog == null)
            //    {
            //        QuestManager.UpdateStatesAndWaypoints();

            //        await Wait.LatencySleep();
            //        await Wait.LatencySleep();
            //        await Wait.SleepSafe(2000, 3000);
            //        QuestManager.UpdateStatesAndWaypoints();
            //        GlobalLog.Error($"[Converse] Fail to find any dialog with \"{partialDialogName}\" in it.");
            //        var err1 = LokiPoe.EscapeState.LogoutToTitleScreen();
            //        if (err1 == LokiPoe.EscapeState.LogoutError.None)
            //        {
            //            if (!await Wait.For(() => LokiPoe.IsInLoginScreen, "log out", 200, 5000))

            //                GlobalLog.Debug("[Logout] Player has been successfully logged out.");
            //            return true;
            //        }
            //        GlobalLog.Error($"[Logout] Fail to log out. Error: \"{err1}\".");
            //        await Wait.SleepSafe(2000, 3000);
            //        return false;
            //    }
            //    return false;
            //}

            //if (Settings.Instance.ArtificialDelays)
            //    await Wait.ArtificialDelay();

            //return true;
            if (!await OpenDialogPanel())
                return false;

            var dialog = DialogUi.DialogEntries.Find(d => d.Text.ContainsIgnorecase(partialDialogName))?.Text;
            if (dialog == null)
            {
                GlobalLog.Error($"[Converse] Fail to find any dialog with \"{partialDialogName}\" in it.");
                StuckDetection.HandleStuck();
                return false;
            }
            var err = DialogUi.Converse(dialog);
            if (err != LokiPoe.InGameState.ConverseResult.None)
            {
                GlobalLog.Error($"[Converse] Fail to converse \"{dialog}\". Error: \"{err}\".");
                return false;
            }

            if (Settings.Instance.ArtificialDelays)
                await Wait.ArtificialDelay();

            QuestManager.ClearStatesAndWaypoints();
            QuestManager.UpdateStatesAndWaypoints();
            await Coroutines.LatencyWait();

            return true;
        }

        private async Task<bool> OpenRewardPanel(string partialDialogName = null)
        {
            if (partialDialogName == null)
                partialDialogName = "reward";

            if (!await Converse(partialDialogName))
                return false;

            if (!await Wait.For(() => LokiPoe.InGameState.RewardUi.IsOpened, "reward panel opening"))
                return false;

            if (Settings.Instance.ArtificialDelays)
                await Wait.ArtificialDelay();

            return true;
        }

        public async Task<bool> TakeReward(string reward = null, string dialogName = null)
        {
            GlobalLog.Debug($"[TakeReward] Now going to take \"{reward ?? "Any"}\" from {Position.Name}.");

            if (!await OpenRewardPanel(dialogName))
                return false;
            
            if (reward != null && reward.Contains("Any"))
                reward = null;
            
            var inventoryControls = RewardUi.InventoryControls;
            InventoryControlWrapper inv = null;
            foreach (var inventoryControl in inventoryControls)
            {
                var graphValues = inventoryControl.InventorySlotUiElement.PlacementGraph.Values;
                foreach (var graphItem in graphValues)
                {
                    if (graphItem == null)
                        continue;
                    if (reward == null)
                    {
                        reward = graphItem.FullName;
                    }
                    if (graphItem.FullName == reward)
                    {
                        inv = inventoryControl;
                        break;
                    }
                }
            }

            var itemCount = Inventories.InventoryItems.Count;

            var item = inv.Inventory.Items.FirstOrDefault<Item>(i => i.FullName == reward);
            var itemMetadata = item.Metadata;
            inv.FastMove(item.LocalId);
            CheckForGemTask.Available = true;
            if (!await Wait.For(() => Inventories.InventoryItems.Count == itemCount + 1, "quest reward appear in inventory"))
                return false;

            if (reward != null && reward.Contains("Book"))
            {
                await Coroutines.FinishCurrentAction();
                if (!await Inventories.OpenInventory())
                {
                    ErrorManager.ReportError();
                    return false;
                }
                await Helpers.UseQuestItem(itemMetadata);
                //var bookId = Inventories.InventoryItems
                //    .FirstOrDefault<Item>(i => i.FullName == reward).LocalId;

                //var res = InventoryUi.InventoryControl_Main.UseItem(bookId);
                //GlobalLog.Warn(res);

                await Wait.LatencySleep();
            }

            await Wait.SleepSafe(750); //give a quest state time to update

            await Wait.LatencySleep();
            await Wait.SleepSafe(1000);

            //var state = QuestManager.GetState(QuestManager._currentQuest);
            //GlobalLog.Warn($"Состояние квеста до обновления: {QuestManager._currentQuestState}");
            //QuestManager.UpdateStatesAndWaypoints();

            await Wait.LatencySleep();

            //GlobalLog.Warn($"Состояние квеста перед его сдачей: {QuestManager._currentQuestState}");
            //state = QuestManager.GetState(QuestManager._currentQuest);
           // GlobalLog.Warn($"Состояние квеста после его сдачи: {state}");
            //if (QuestManager._currentQuestState == state && !reward.ContainsIgnorecase("mirage"))
            //{
              //  GlobalLog.Warn("Состояния совпадают, перелогиниваемся");
             //   StuckDetection.HandleStuck();
            //   GlobalLog.Warn($"Состояние квеста после релога: {QuestManager.GetState(QuestManager._currentQuest)}");
           // }

            return true;
        }

        public async Task<bool> OpenTradePanel()
        {
            if (LokiPoe.InGameState.CardTradeUi.IsOpened)
                return true;

            GlobalLog.Debug($"[OpenTradePanel] Now going to open card trade dialog with {Position.Name}.");

            if (!await Converse("Trade Divination Cards"))
                return false;

            if (!await Wait.For(() => LokiPoe.InGameState.CardTradeUi.IsOpened, "card trade panel opening"))
                return false;

            GlobalLog.Debug("[OpenTradePanel] card trade panel has been successfully opened.");

            if (Settings.Instance.ArtificialDelays)
                await Wait.ArtificialDelay();

            return true;
        }

        public async Task<bool> OpenSellPanel()
        {
            if (LokiPoe.InGameState.SellUi.IsOpened)
                return true;

            GlobalLog.Debug($"[OpenSellPanel] Now going to open sell dialog with {Position.Name}.");

            if (!await Converse("Sell Items"))
                return false;

            if (!await Wait.For(() => LokiPoe.InGameState.SellUi.IsOpened, "sell panel opening"))
                return false;

            GlobalLog.Debug("[OpenSellPanel] Sell panel has been successfully opened.");

            if (Settings.Instance.ArtificialDelays)
                await Wait.ArtificialDelay();

            return true;
        }

        public async Task<bool> OpenPurchasePanel()
        {
            if (LokiPoe.InGameState.PurchaseUi.IsOpened)
                return true;

            GlobalLog.Debug($"[OpenPurchasePanel] Now going to open purchase dialog with {Position.Name}.");

            if (!await Converse("Purchase Items"))
                return false;

            if (!await Wait.For(() => LokiPoe.InGameState.PurchaseUi.IsOpened, "purchase panel opening"))
                return false;

            GlobalLog.Debug("[OpenPurchasePanel] Purchase panel has been successfully opened.");

            if (Settings.Instance.ArtificialDelays)
                await Wait.ArtificialDelay();

            return true;
        }
    }
}