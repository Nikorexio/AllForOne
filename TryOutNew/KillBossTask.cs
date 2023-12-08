using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensions;
using AllForOne.SimpleEXtensions.CachedObjects;
using AllForOne.SimpleEXtensions.Global;
using AllForOne.SimpleEXtensions.Positions;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot.Pathfinding;

namespace AllForOne.TryOutNew
{
    public class KillBossTask : ITask
    {
        private static int MaxKillAttempts = 100;

        private static readonly Interval LogInterval = new Interval(1000);
        private static readonly Interval TickInterval = new Interval(200);

        public static bool BossKilled { get; private set; }

        private static readonly List<CachedBoss> CachedBosses = new List<CachedBoss>();

        private static CachedBoss _currentTarget;
        private static int _bossesKilled;

        private static bool _multiPhaseBoss;
        private static bool _teleportingBoss;
        private static string _priorityBossName;
        private static int _bossRange;

        private static Func<Monster, bool> _isMapBoss = DefaultBossSelector;

        public async Task<bool> Run()
        {
            if (BossKilled || MapExplorationTask.MapCompleted)
                return false;

            var area = World.CurrentArea;

            if (!area.IsMap)
                return false;

            if (_currentTarget == null)
            {
                if ((_currentTarget = CachedBosses.ClosestValid(b => !b.IsDead)) == null)
                    return false;
            }

            if (Blacklist.Contains(_currentTarget.Id))
            {
                GlobalLog.Warn("[KillBossTask] Boss is in global blacklist. Now marking it as killed.");
                _currentTarget.IsDead = true;
                _currentTarget = null;
                RegisterDeath();
                return true;
            }
           

            if (_priorityBossName != null && _currentTarget.Position.Name != _priorityBossName)
            {
                var priorityBoss = CachedBosses.ClosestValid(b => !b.IsDead && b.Position.Name == _priorityBossName);
                if (priorityBoss != null)
                {
                    GlobalLog.Debug($"[KillBossTask] Switching current target to \"{priorityBoss}\".");
                    _currentTarget = priorityBoss;
                    return true;
                }
            }

            StuckDetection.Reset();

            if (_currentTarget.IsDead)
            {
                var newBoss = CachedBosses.Valid().FirstOrDefault(b => !b.IsDead);
                if (newBoss != null) _currentTarget = newBoss;
            }

            var pos = _currentTarget.Position;
            if (pos.Distance <= 120 && pos.PathDistance <= 120)
            {
                var bossObj = _currentTarget.Object as Monster;
                if (bossObj == null)
                {
                    if (_teleportingBoss)
                    {
                        CachedBosses.Remove(_currentTarget);
                        _currentTarget = null;
                        return true;
                    }
                    GlobalLog.Debug("[KillBossTask] We are close to last know position of map boss, but boss object does not exist anymore.");
                    GlobalLog.Debug("[KillBossTask] Most likely this boss does not spawn a corpse or was shattered/exploded.");
                    _currentTarget.IsDead = true;
                    _currentTarget = null;
                    RegisterDeath();
                    return true;
                }
            }


            if (pos.Distance > _bossRange)
            {
                if (LogInterval.Elapsed)
                {
                    GlobalLog.Debug($"[KillBossTask] Going to {pos}");
                }
                if (!await pos.TryCome())
                {
                    GlobalLog.Error(MapData.Current.Type == MapType.Regular
                        ? $"[KillBossTask] Unexpected error. Fail to move to map boss ({pos.Name}) in a regular map."
                        : $"[KillBossTask] Fail to move to the map boss \"{pos.Name}\". Will try again after area transition.");
                    if (World.CurrentArea.Name != MapNames.PitOfChimera)
                    {
                        _currentTarget.Unwalkable = true;
                        _currentTarget = null;
                    }
                }
                return true;
            }

            var attempts = ++_currentTarget.InteractionAttempts;

            // Helps to trigger Gorge and Underground River bosses
            if (attempts == MaxKillAttempts / 4)
            {
                GlobalLog.Debug("[KillBossTask] Trying to move around to trigger a boss.");
                var distantPos = WorldPosition.FindPathablePositionAtDistance(40, 70, 5);
                if (distantPos != null)
                {
                    await Move.AtOnce(distantPos, "distant position", 10);
                }
            }
            if (attempts > MaxKillAttempts)
            {
                GlobalLog.Error("[KillBossTask] Boss did not become active. Now ignoring it.");
                _currentTarget.Ignored = true;
                _currentTarget = null;
                RegisterDeath();
                return true;
            }
            if (World.CurrentArea.Name != MapNames.PitOfChimera)
                await Coroutines.FinishCurrentAction();
            GlobalLog.Debug($"[KillBossTask] Waiting for map boss to become active ({attempts}/{MaxKillAttempts})");
            await Wait.SleepSafe(200);
            return true;
        }

        public void Tick()
        {
            if (BossKilled || MapExplorationTask.MapCompleted)
                return;

            if (!TickInterval.Elapsed)
                return;

            if (!LokiPoe.IsInGame || !World.CurrentArea.IsMap)
                return;

            foreach (var obj in LokiPoe.ObjectManager.Objects)
            {
                var mob = obj as Monster;

                if (mob == null || !_isMapBoss(mob) || mob.Name == "The Maven")
                    continue;

                var id = mob.Id;
                var cached = CachedBosses.Find(b => b.Id == id);

                if (!mob.IsDead)
                {
                    var pos = mob.WalkablePosition(5, 20);
                    if (cached != null)
                    {
                        cached.Position = pos;
                    }
                    else
                    {
                        CachedBosses.Add(new CachedBoss(id, pos, false));
                        GlobalLog.Warn($"[KillBossTask] Registering {pos}");
                    }
                }
                else
                {
                    if (cached == null)
                    {
                        GlobalLog.Warn($"[KillBossTask] Registering dead map boss \"{mob.Name}\".");
                        CachedBosses.Add(new CachedBoss(id, mob.WalkablePosition(), true));
                        RegisterDeath();
                    }
                    else if (!cached.IsDead)
                    {
                        GlobalLog.Warn($"[KillBossTask] Registering death of \"{mob.Name}\".");
                        cached.IsDead = true;
                        if (!_multiPhaseBoss) _currentTarget = null;
                        RegisterDeath();
                    }
                }
            }

        }

        private static void SetMaxKillAttempts()
        {
            MaxKillAttempts = 500;
        }

        private static void RegisterDeath()
        {
            ++_bossesKilled;
            var total = BossAmountForMap;
            GlobalLog.Warn($"[KillBossTask] Bosses killed: {_bossesKilled} out of {total}.");
            if (_bossesKilled >= BossAmountForMap)
            {
                BossKilled = true;
            }
        }

        private static int BossAmountForMap
        {
            get
            {
                int bosscount;
                List<string> bosses;

                if (!MapBossesDict.TryGetValue(World.CurrentArea.Name, out bosses))
                {
                    bosscount = -1;
                }
                else
                {
                    bosscount = bosses.Count;
                }

                //2 blöde maps
                if (World.CurrentArea.Name == MapNames.Precinct)
                    bosscount = 1;

                if (World.CurrentArea.Name == MapNames.AcidCaverns)
                    bosscount = 2;

                LokiPoe.LocalData.MapMods.TryGetValue(StatTypeGGG.MapSpawnTwoBosses, out int twoBossesFlag);
                if (twoBossesFlag == 1)
                {
                    return bosscount * 2;
                }
                return Math.Max(bosscount, CachedBosses.Count);
            }
        }

        private static readonly Dictionary<string, int> BossesPerMap = new Dictionary<string, int>
        {
            [MapNames.Arcade] = 2,
            [MapNames.CrystalOre] = 3,
            [MapNames.VaalPyramid] = 3,
            [MapNames.Canyon] = 2,
            [MapNames.Racecourse] = 3,
            [MapNames.Strand] = 2,
            [MapNames.Arcade] = 2,
            [MapNames.Arena] = 3,
            [MapNames.TropicalIsland] = 3,
            [MapNames.Coves] = 2,
            [MapNames.Promenade] = 2,
            [MapNames.Courtyard] = 3,
            [MapNames.Port] = 5,
            [MapNames.Excavation] = 2,
            [MapNames.Plateau] = 2,
            [MapNames.OvergrownRuin] = 2,
            [MapNames.MineralPools] = 2,
            [MapNames.Palace] = 2,
            [MapNames.Core] = 4,
            [MapNames.CitySquare] = 3,
            [MapNames.Courthouse] = 3,
            [MapNames.Graveyard] = 3,
            [MapNames.Basilica] = 2,

            [MapNames.MaelstromOfChaos] = 2,
            [MapNames.WhakawairuaTuahu] = 2,
            [MapNames.OlmecSanctum] = 5,
        };

        public MessageResult Message(Message message)
        {
            var id = message.Id;
            if (id == MapBot.Messages.NewMapEntered)
            {
                GlobalLog.Info("[KillBossTask] Reset.");
                var areaName = message.GetInput<string>();
                _bossesKilled = 0;
                _currentTarget = null;
                BossKilled = false;
                _multiPhaseBoss = false;
                _teleportingBoss = false;
                CachedBosses.Clear();
                SetBossSelector(areaName);
                SetPriorityBossName(areaName);
                SetBossRange(areaName);

                if (areaName == MapNames.VaultsOfAtziri)
                {
                    BossKilled = true;
                    GlobalLog.Info($"[KillBossTask] BossKilled is set to true ({areaName})");
                    return MessageResult.Processed;
                }


                if (areaName == MapNames.MineralPools ||
                    areaName == MapNames.Palace ||
                    areaName == MapNames.Basilica ||
                    areaName == MapNames.MaelstromOfChaos)
                {
                    _multiPhaseBoss = true;
                    GlobalLog.Info($"[KillBossTask] MultiPhaseBoss is set to true ({areaName})");
                    return MessageResult.Processed;
                }

                if (areaName == MapNames.Pen ||
                    areaName == MapNames.Pier ||
                    areaName == MapNames.Shrine ||
                    areaName == MapNames.DesertSpring ||
                    areaName == MapNames.Summit ||
                    areaName == MapNames.DarkForest ||
                    areaName == MapNames.PutridCloister ||
                    areaName == MapNames.PitOfChimera)
                {
                    _teleportingBoss = true;
                    SetMaxKillAttempts();
                    GlobalLog.Info($"[KillBossTask] TeleportingBoss is set to true ({areaName})");
                    return MessageResult.Processed;
                }
                return MessageResult.Processed;
            }
            if (id == ComplexExplorer.LocalTransitionEnteredMessage)
            {
                GlobalLog.Info("[KillBossTask] Resetting unwalkable flags.");
                foreach (var cachedBoss in CachedBosses)
                {
                    cachedBoss.Unwalkable = false;
                }
                return MessageResult.Processed;
            }
            return MessageResult.Unprocessed;
        }

        private static void SetPriorityBossName(string areaName)
        {
            if (areaName == MapNames.Racecourse)
            {
                _priorityBossName = "Bringer of Blood";
                GlobalLog.Info("[KillBossTask] Priority boss name is set to \"Bringer of Blood\".");
            }
            else if (areaName == MapNames.InfestedValley)
            {
                _priorityBossName = "Gorulis' Nest";
                GlobalLog.Info("[KillBossTask] Priority boss name is set to \"Gorulis' Nest\".");
            }
            else if (areaName == MapNames.Siege)
            {
                _priorityBossName = "Tukohama's Protection";
                GlobalLog.Info("[KillBossTask] Priority boss name is set to \"Tukohama's Protection\".");
            }
            else
            {
                _priorityBossName = null;
            }
        }

        private static void SetBossRange(string areaName)
        {
            if (areaName == MapNames.Tower)
            {
                _bossRange = 35;
            }
            else if (areaName == MapNames.Fields)
            {
                _bossRange = 30;
            }
            else if (areaName == MapNames.UndergroundRiver)
            {
                _bossRange = 7;
            }
            else
            {
                _bossRange = 10;
            }
            GlobalLog.Info($"[KillBossTask] Boss range: {_bossRange}");
        }

        private static void SetBossSelector(string areaName)
        {
            if (areaName == MapNames.Precinct)
            {
                GlobalLog.Info("[KillBossTask] This map has a group of Rogue Exiles as map bosses.");
                _isMapBoss = m => m.Rarity == Rarity.Unique && m.Metadata.Contains("MapBoss");
                return;
            }
            if (areaName == MapNames.Courthouse)
            {
                GlobalLog.Info("[KillBossTask] This map has a group of dark Rogue Exiles as map bosses.");
                _isMapBoss = m => m.Rarity == Rarity.Unique && m.Metadata.EndsWith("Kitava") && m.Metadata.Contains("/Exiles/");
                return;
            }
            if (areaName == MapNames.InfestedValley)
            {
                GlobalLog.Info("[KillBossTask] Nests have to be killed to activate boss on this map.");
                _isMapBoss = m => m.IsMapBoss || m.Name == "Gorulis' Nest";
                return;
            }
            if (areaName == MapNames.Siege)
            {
                GlobalLog.Info("[KillBossTask] Totems must be killed to remove boss immunity on this map.");
                _isMapBoss = m => m.IsMapBoss || m.Name == "Tukohama's Protection";
                return;
            }
            if (areaName == MapNames.WhakawairuaTuahu)
            {
                GlobalLog.Info("[KillBossTask] This map has Shade of a player as one of the map bosses.");
                _isMapBoss = m => m.IsMapBoss || (m.Rarity == Rarity.Unique && m.Metadata.Contains("DarkExile"));
                return;
            }

            if (areaName == MapNames.Shipyard ||
                areaName == MapNames.Lighthouse ||
                areaName == MapNames.Iceberg)
            {
                GlobalLog.Info("[KillBossTask] This map has a Warband leader as a map boss.");
                _isMapBoss = m => m.Rarity == Rarity.Unique && m.ExplicitAffixes.Any(a => a.InternalName == "MonsterWbLeader");
                return;
            }

            _isMapBoss = DefaultBossSelector;
        }

        private static bool DefaultBossSelector(Monster m)
        {
            List<string> bosses;
            bool t;
            

            if (!MapBossesDict.TryGetValue(World.CurrentArea.Name, out bosses))
            {
                return m.IsMapBoss;
            }
            else
            {
                return m.Rarity == Rarity.Unique && bosses.Contains(m.Name);
            }
            
        }

        private static readonly Dictionary<string, List<string>> MapBossesDict = new Dictionary<string, List<string>>()
        {
            [MapNames.Academy] = new List<string> { "The Arbiter of Knowledge" },
            [MapNames.AcidCaverns] = new List<string>{ "Rama, The Kinslayer", "Kalria, The Fallen", "Invari, The Bloodshaper", "Lokan, The Deceiver", "Marchak, The Betrayer", "Berrots, The Breaker", "Vessider, The Unrivaled", "Morgrants, The Deafening" }, //2 aus der liste
            [MapNames.ActonNightmare] = new List<string>{ "Rose", "Thorn" },
            [MapNames.Alleyways] = new List<string>{ "Calderus" },
            [MapNames.AncientCity] = new List<string>{ "Legius Garhall" },
            [MapNames.ArachnidNest] = new List<string>{ "Spinner of False Hope" },
            [MapNames.ArachnidTomb] = new List<string>{ "Hybrid Widow" },
            [MapNames.Arcade] = new List<string>{ "Herald of Ashes", "Herald of Thunder" },
            [MapNames.Arena] = new List<string>{ "Avatar of the Huntress", "Avatar of the Skies", "Avatar of the Forge" },
            [MapNames.AridLake] = new List<string>{ "Drought-Maddened Rhoa" },
            [MapNames.Armoury] = new List<string>{ "Warmonger" },
            [MapNames.Arsenal] = new List<string>{ "The Steel Soul" },
            [MapNames.AshenWood] = new List<string>{ "Lord of the Ashen Arrow" },
            [MapNames.Atoll] = new List<string>{ "Puruna, the Challenger" },
            [MapNames.Barrows] = new List<string>{ "Beast of the Pits" },
            [MapNames.Basilica] = new List<string>{ "Konley, the Unrepentant" },
            [MapNames.Bazaar] = new List<string>{ "Ancient Sculptor" },
            [MapNames.Beach] = new List<string>{ "Glace" },
            [MapNames.Belfry] = new List<string>{ "Lord of the Grey" },
            [MapNames.Bog] = new List<string>{ "Skullbeak" },
            [MapNames.BoneCrypt] = new List<string>{ "Xixic, High Necromancer" },
            [MapNames.BrambleValley] = new List<string>{ "Melur Thornmaul", "Elida Blisterclaw", "Orvi Acidbeak" },
            [MapNames.BurialChambers] = new List<string>{ "Witch of the Cauldron" },
            [MapNames.CaerBlaiddWolfpackDen] = new List<string>{ "Winterfang", "Storm Eye", "Solus, Pack Alpha" },
            [MapNames.Cage] = new List<string>{"Executioner Bloodwing" },
            [MapNames.Caldera] = new List<string>{ "The Infernal King" },
            [MapNames.Canyon] = new List<string>{"Gnar, Eater of Carrion", "Stonebeak, Battle Fowl" },
            [MapNames.Carcass] = new List<string>{"Amalgam of Nightmares"},
            [MapNames.CastleRuins] = new List<string>{"Leif, the Swift-Handed"},
            [MapNames.Cells] = new List<string>{"Shavronne the Sickening" },
            [MapNames.Cemetery] = new List<string>{ "Erebix, Light's Bane" },
            [MapNames.Channel] = new List<string> { "The Winged Death" },
            [MapNames.Chateau] = new List<string>{ "Hephaeus, The Hammer" },
            [MapNames.CitySquare] = new List<string>{ "Carius, the Unnatural", "Pileah, Corpse Burner", "Pileah, Burning Corpse" },
            [MapNames.ColdRiver] = new List<string>{ "Khor, Sister of Shadows", "Ara, Sister of Light" },
            [MapNames.Colonnade] = new List<string>{ "Tyrant" },
            [MapNames.Colosseum] = new List<string> { "Ambrius, Legion Slayer" },
            [MapNames.CoralRuins] = new List<string>{ "Captain Tanner Lightfoot" },
            [MapNames.Core] = new List<string>{ "Eater of Souls" },
            [MapNames.Courthouse] = new List<string> { "Bolt Brownfur, Earth Churner", "Thena Moga, the Crimson Storm", "Ion Darkshroud, the Hungering Blade" },
            [MapNames.Courtyard] = new List<string>{ "Oriath's Virtue", "Oriath's Vengeance", "Oriath's Vigil" },
            [MapNames.CowardTrial] = new List<string>{ "Infector of Dreams" },
            [MapNames.Coves] = new List<string> { "Telvar, the Inebriated", "Pirate Treasure" },
            [MapNames.CrimsonTemple] = new List<string>{ "The Sanguine Siren" },
            [MapNames.CrimsonTownship] = new List<string>{ "Kadaris, Crimson Mayor" },
            [MapNames.Crater] = new List<string> { "Megaera" },
            [MapNames.CrystalOre] = new List<string>{ "Lord of the Hollows", "Messenger of the Hollows", "Champion of the Hollows" },
            [MapNames.CursedCrypt] = new List<string>{ "Pagan Bishop of Agony" },
            [MapNames.DarkForest] = new List<string>{ "The Cursed King" },
            //[MapNames.DeathandTaxes] = new List<string>{ "Avatar of Apocalypse" },
            [MapNames.DefiledCathedral] = new List<string> { "Woad, Mockery of Man" },
            [MapNames.Desert] = new List<string>{ "Preethi, Eye-Pecker" },
            [MapNames.DesertSpring] = new List<string>{ "Terror of the Infinite Drifts" },
            [MapNames.Dig] = new List<string> { "Stalker of the Endless Dunes" },
            [MapNames.DoryaniMachinarium] = new List<string>{ "The Apex Assembly" },
            [MapNames.DrySea] = new List<string>{ "Gazuul, Droughtspawn" },
            [MapNames.Dunes] = new List<string>{ "The Blacksmith" },
            [MapNames.Dungeon] = new List<string>{ "Penitentiary Incarcerator" },
            [MapNames.Estuary] = new List<string> { "Sumter the Twisted" },
            [MapNames.Excavation] = new List<string> { "Breaker Toruul","Shrieker Eihal" },
            [MapNames.Factory] = new List<string>{ "Pesquin, the Mad Baron" },
            [MapNames.Fields] = new List<string>{ "Drek, Apex Hunter" },
            [MapNames.ForgeOfPhoenix] = new List<string>{ "Guardian of the Phoenix" },
            [MapNames.ForbiddenWoods] = new List<string> { "Skictis, Frostkeeper" , "Corruptor Eedaiak", "Takatax Brittlethorn" },
            [MapNames.ForkingRiver] = new List<string> { "Ormud, Fiend of the Flood" },
            [MapNames.Foundry] = new List<string>{ "The Shifting Ire", "Ciergan, Shadow Alchemist" },
            [MapNames.FrozenCabins] = new List<string>{ "Captain Clayborne, The Accursed" },
            [MapNames.FungalHollow] = new List<string>{ "Aulen Greychain" },
            [MapNames.Gardens] = new List<string>{ "Sallazzang" },
            [MapNames.Ghetto] = new List<string> { "Lady Stormflay" },
            [MapNames.Glacier] = new List<string>{ "Rek'tar, the Breaker" },
            [MapNames.Graveyard] = new List<string> { "Thunderskull", "Champion of Frost", "Steelpoint the Avenger" },
            [MapNames.GraveTrough] = new List<string>{ "The Restless Shade" },
            [MapNames.Grotto] = new List<string>{ "Void Anomaly" },
            [MapNames.HallowedGround] = new List<string>{ "Maker of Mires" },
            [MapNames.HauntedMansion] = new List<string> { "Barthol, the Pure" , "Barthol, the Corruptor" },
            [MapNames.Iceberg] = new List<string> { "Yorishi, Aurora-sage", "Jeinei Yuushu", "Otesha, the Giantslayer" },
            [MapNames.InfestedValley] = new List<string> { "Gorulis, Will-Thief", "Gorulis' Nest" },
            [MapNames.IvoryTemple] = new List<string>{ "Sanctum Enforcer", "Sanctum Guardian" },
            [MapNames.JungleValley] = new List<string>{ "Queen of the Great Tangle" },
            [MapNames.Laboratory] = new List<string>{ "Riftwalker" },
            [MapNames.Lair] = new List<string>{ "Lycius, Midnight's Howl" },
            [MapNames.LairOfHydra] = new List<string>{ "Guardian of the Hydra" },
            [MapNames.LavaChamber] = new List<string>{ "Fire and Fury" },
            [MapNames.LavaLake] = new List<string>{ "Kitava, The Destroyer" },
            [MapNames.Leyline] = new List<string> { "Mirage of Bones" },
            [MapNames.Lookout] = new List<string>{ "The Grey Plague" },
            [MapNames.MaelstromOfChaos] = new List<string>{ "Merveil, the Reflection", "Merveil, the Returned" },
            [MapNames.MaoKun] = new List<string>{ "Fairgraves, Never Dying" },
            [MapNames.Marshes] = new List<string>{ "Tore, Towering Ancient" },
            [MapNames.Mausoleum] = new List<string>{ "Tolman, the Exhumer" },
            [MapNames.Maze] = new List<string>{ "Shadow of the Vaal" },
            [MapNames.MazeOfMinotaur] = new List<string>{ "Guardian of the Minotaur" },
            [MapNames.Mesa] = new List<string>{ "Oak the Mighty" },
            [MapNames.MineralPools] = new List<string>{ "Shock and Horror" },
            [MapNames.MoonTemple] = new List<string>{ "Sebbert, Crescent's Point" },
            [MapNames.MudGeyser] = new List<string>{ "Tunneltrap" },
            [MapNames.Museum] = new List<string>{ "He of Many Pieces" },
            [MapNames.Necropolis] = new List<string>{ "Burtok, Conjurer of Bones" },
            [MapNames.OlmecSanctum] = new List<string>{ "Olmec, the All Stone" },
            [MapNames.Orchard] = new List<string>{ "Vision of Justice" },
            [MapNames.OvergrownRuin] = new List<string>{ "Visceris" },
            [MapNames.OvergrownShrine] = new List<string>{ "Maligaro the Mutilator" },
            [MapNames.Palace] = new List<string>{ "God's Chosen", "The Hallowed Husk" },
            [MapNames.Park] = new List<string>{ "Suncaller Asha" },
            [MapNames.Pen] = new List<string> { "Arwyn, the Houndmaster" },
            [MapNames.Peninsula] = new List<string>{ "Titan of the Grove" },
            [MapNames.Phantasmagoria] = new List<string> { "Erythrophagia" },
            [MapNames.Pier] = new List<string> { "Ancient Architect" },
            [MapNames.PillarsOfArun] = new List<string>{ "Talin, Faithbreaker" },
            [MapNames.Pit] = new List<string>{ "Olof, Son of the Headsman" },
            [MapNames.PitOfChimera] = new List<string>{ "Guardian of the Chimera" },
            [MapNames.Plateau] = new List<string> { "Puruna, the Challenger", "Poporo, the Highest Spire" },
            [MapNames.Plaza] = new List<string>{ "The Goddess" },
            [MapNames.PoorjoyAsylum] = new List<string>{ "Mistress Hyseria" },
            [MapNames.Port] = new List<string>{ "Unravelling Horror" },
            [MapNames.Precinct] = new List<string>{ "Orra Greengate", "Torr Olgosso", "Damoi Tui", "Eoin Greyfur", "Wilorin Demontamer", "Augustina Solaria", "Igna Phoenix" }, //einer davon
            [MapNames.PrimordialBlocks] = new List<string> { "High Lithomancer" },
            [MapNames.PrimordialPool] = new List<string>{ "Nightmare's Omen" },
            [MapNames.Promenade] = new List<string>{ "Blackguard Avenger", "Blackguard Tempest" },
            [MapNames.PutridCloister] = new List<string>{ "Headmistress Braeta" },
            [MapNames.Racecourse] = new List<string> { "Crusher of Gladiators", "Bringer of Blood", "Shredder of Gladiators" },
            [MapNames.Ramparts] = new List<string>{ "The Reaver" },
            [MapNames.Reef] = new List<string>{ "Nassar, Lion of the Seas" },
            [MapNames.Residence] = new List<string>{ "Excellis Aurafix" },
            [MapNames.Sepulchre] = new List<string>{ "Doedre the Defiler" },
            [MapNames.Shore] = new List<string>{ "Belcer, the Pirate Lord" },
            [MapNames.Shipyard] = new List<string> { "Musky \"Two-Eyes\" Grenn", "Susara, Siren of Pondium", "Lussi \"Rotmother\" Roth" },
            [MapNames.Shrine] = new List<string> { "Piety the Empyrean" },
            [MapNames.Silo] = new List<string> { "Renkarr, The Kiln Keeper" },
            [MapNames.SpiderForest] = new List<string>{ "Enticer of Rot" },
            [MapNames.SpiderLair] = new List<string> { "Thraxia" },
            [MapNames.Stagnation] = new List<string> { "Murgeth Bogsong" },
            [MapNames.Strand] = new List<string>{ "Master of the Blade", "Massier" },
            [MapNames.SulphurVents] = new List<string> { "The Gorgon" },
            [MapNames.Summit] = new List<string>{ "Mephod, the Earth Scorcher" },
            [MapNames.SunkenCity] = new List<string>{ "Armala, the Widow" },
            [MapNames.Temple] = new List<string>{ "Jorus, Sky's Edge" },
            [MapNames.Terrace] = new List<string>{ "Varhesh, Shimmering Aberration" },
            [MapNames.Thicket] = new List<string>{ "The Primal One" },
            [MapNames.Tower] = new List<string>{ "Liantra", "Bazur" },
            [MapNames.ToxicSewer] = new List<string>{ "Arachnoxia" },
            [MapNames.TropicalIsland] = new List<string>{ "Blood Progenitor" },
            [MapNames.TwilightTemple] = new List<string>{ "Helial, the Day Unending", "Selenia, the Endless Night" },
            [MapNames.UndergroundRiver] = new List<string>{ "It That Fell" },
            [MapNames.UndergroundSea] = new List<string>{ "Merveil, the Reflection", "Merveil, the Returned" },
            [MapNames.VaalPyramid] = new List<string>{ "The Broken Prince", "The Fallen Queen", "The Hollow Lady" },
            [MapNames.VaalTemple] = new List<string>{ "K'aj Q'ura", "K'aj Y'ara'az", "K'aj A'alai" },
            [MapNames.Vault] = new List<string> { "Guardian of the Vault" },
            [MapNames.Villa] = new List<string>{ "The High Templar" },
            [MapNames.VinktarSquare] = new List<string>{ "Avatar of Thunder" },
            [MapNames.Volcano] = new List<string>{ "Forest of Flames" },
            [MapNames.Wasteland] = new List<string>{ "The Brittle Emperor" },
            [MapNames.WastePool] = new List<string>{ "Portentia, the Foul" },
            [MapNames.Waterways] = new List<string> { "Fragment of Winter" },
            [MapNames.WhakawairuaTuahu] = new List<string>{ "Tormented Temptress" },
            [MapNames.Wharf] = new List<string>{ "Stone of the Currents" },
        };

        private class CachedBoss : CachedObject
        {
            public bool IsDead { get; set; }

            public CachedBoss(int id, WalkablePosition position, bool isDead) : base(id, position)
            {
                IsDead = isDead;
            }
        }

        #region Unused interface methods

        public async Task<LogicResult> Logic(Logic logic)
        {
            return LogicResult.Unprovided;
        }

        public void Start()
        {
        }

        public void Stop()
        {
        }

        public string Name => "KillBossTask";
        public string Description => "Task for killing map boss.";
        public string Author => "ExVault";
        public string Version => "1.0";

        #endregion
    }
}