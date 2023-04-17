using System.Collections.Generic;
using System.IO;
using System.Linq;
using DreamPoeBot.Loki;
using Newtonsoft.Json;
using AllForOne.SimpleEXtensions;

namespace AllForOne.TryOutNew
{
    public class MapSettings
    {
        private static readonly string SettingsPath = Path.Combine(Configuration.Instance.Path, "MapBot", "MapSettings.json");

        private static MapSettings _instance;
        public static MapSettings Instance => _instance ?? (_instance = new MapSettings());

        private MapSettings()
        {
            InitList();
            Load();
            InitDict();
            Configuration.OnSaveAll += (sender, args) => { Save(); };

            MapList = MapList.OrderByDescending(m => m.Priority).ToList();
        }

        public List<MapData> MapList { get; } = new List<MapData>();
        public Dictionary<string, MapData> MapDict { get; } = new Dictionary<string, MapData>();

        private void InitList()
        {
            //MapList.Add(new MapData(MapNames.Mesa, 11, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Vault, 15, MapType.Bossroom) { Unsupported = true });
            //MapList.Add(new MapData(MapNames.Palace, 1, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.UndergroundSea, 10, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Waterways, 3, MapType.Regular));
            MapList.Add(new MapData(MapNames.Plateau, 5, MapType.Bossroom));

            MapList.Add(new MapData(MapNames.ArachnidTomb, 8, MapType.Bossroom)); //
            MapList.Add(new MapData(MapNames.Excavation,2, MapType.Multilevel)); //?

            MapList.Add(new MapData(MapNames.ForbiddenWoods, 7, MapType.Bossroom)); //CHECK MAPTYPE!!!
            MapList.Add(new MapData(MapNames.Courthouse, 12, MapType.Bossroom)); //CHECK MAPTYPE!!!
            MapList.Add(new MapData(MapNames.Geode, 11, MapType.Bossroom)); 
            MapList.Add(new MapData(MapNames.CrystalOre, 8, MapType.Regular)); //CHECK MAPTYPE!!!
            MapList.Add(new MapData(MapNames.PrimordialBlocks, 3, MapType.Bossroom));
           //MapList.Add(new MapData(MapNames.Academy, 8, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.SpiderLair, 2, MapType.Multilevel));
            MapList.Add(new MapData(MapNames.Coves, 16, MapType.Regular)); // CHECK MAPTYPE
            MapList.Add(new MapData(MapNames.Chateau,7, MapType.Regular)); //CHECK MAPTYPE
            //MapList.Add(new MapData(MapNames.Cage, 2, MapType.Bossroom));//CHECK MAPTYPE
            MapList.Add(new MapData(MapNames.Crater,13, MapType.Regular)); //CHECK MAPTYPE
            MapList.Add(new MapData(MapNames.Pier,9, MapType.Regular)); //CHECK MAPTYPE
            MapList.Add(new MapData(MapNames.Stagnation, 2, MapType.Regular)); //CHECK MAPTYPE!!!
            MapList.Add(new MapData(MapNames.Racecourse, 15, MapType.Regular)); //CHECK MAPTYPE!!!
            MapList.Add(new MapData(MapNames.Leyline, 13, MapType.Regular)); //CHECK MAPTYPE!!!
            MapList.Add(new MapData(MapNames.CastleRuins, 6, MapType.Regular)); //CHECK MAPTYPE!!!
            //MapList.Add(new MapData(MapNames.Pen, 13, MapType.Regular)); //CHECK MAPTYPE!!!!
            MapList.Add(new MapData(MapNames.SulphurVents, 7, MapType.Regular)); //CHECK MAPTYPE!!!!
            MapList.Add(new MapData(MapNames.Siege, 9, MapType.Bossroom)); //CHECK MAPTYPE!!!!
            MapList.Add(new MapData(MapNames.Core, 15, MapType.Bossroom)); //CHECK MAPTYPE!!!!

            MapList.Add(new MapData(MapNames.Silo, 2, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Residence,5, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.ForkingRiver, 2, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Bog, 5, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.ColdRiver, 9, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.ArachnidNest, 10, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Basilica, 2, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Shrine, 3, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.FloodedMine, 8, MapType.Regular));
            MapList.Add(new MapData(MapNames.Museum, 12, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.WastePool, 6, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Reef, 3, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Beach, 11, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Colosseum, 15, MapType.Multilevel));
            //MapList.Add(new MapData(MapNames.Estuary, 8, MapType.Bossroom)); 
            MapList.Add(new MapData(MapNames.MineralPools, 5, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Ramparts, 9, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Necropolis, 12, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.MoonTemple, 4, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.ToxicSewer, 6, MapType.Regular));
            //MapList.Add(new MapData(MapNames.LavaChamber, 6, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Ghetto, 16, MapType.Regular));
            MapList.Add(new MapData(MapNames.VaalTemple, 16, MapType.Multilevel));
            MapList.Add(new MapData(MapNames.Cemetery, 4, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Thicket, 13, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Lighthouse, 4, MapType.Regular));
            //MapList.Add(new MapData(MapNames.Mausoleum, 1, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Conservatory, 12, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Temple, 14, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.OvergrownShrine, 3, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Tower, 4, MapType.Multilevel));
            //MapList.Add(new MapData(MapNames.Bazaar, 9, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Arena, 11, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.MudGeyser, 5, MapType.Bossroom)); //
            MapList.Add(new MapData(MapNames.Courtyard, 5, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Shore, 6, MapType.Regular));
            MapList.Add(new MapData(MapNames.Promenade, 6, MapType.Regular));
            MapList.Add(new MapData(MapNames.DrySea, 2, MapType.Regular));
            MapList.Add(new MapData(MapNames.TropicalIsland, 15, MapType.Multilevel));
            MapList.Add(new MapData(MapNames.OvergrownRuin, 9, MapType.Multilevel));
            MapList.Add(new MapData(MapNames.Cells, 10, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.AridLake, 12, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.CrimsonTownship, 11, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.CitySquare, 5, MapType.Regular));
            //MapList.Add(new MapData(MapNames.Channel, 13, MapType.Regular));
            //MapList.Add(new MapData(MapNames.BrambleValley, 2, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.JungleValley, 12, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Colonnade, 1, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Atoll, 5, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.DarkForest, 9, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Arcade, 5, MapType.Regular));
            MapList.Add(new MapData(MapNames.Canyon, 7, MapType.Regular));
            MapList.Add(new MapData(MapNames.InfestedValley, 3, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Laboratory, 4, MapType.Bossroom) { UnsupportedBossroom = true });
            MapList.Add(new MapData(MapNames.Malformation, 11, MapType.Multilevel));
            //MapList.Add(new MapData(MapNames.Sepulchre, 3, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.BoneCrypt, 1, MapType.Regular));
            MapList.Add(new MapData(MapNames.Belfry, 2, MapType.Bossroom)); //{ UnsupportedBossroom = true });
            MapList.Add(new MapData(MapNames.Arsenal, 16, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Terrace, 14, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Shipyard, 8, MapType.Regular));
            //MapList.Add(new MapData(MapNames.Desert, 9, MapType.Regular));
            MapList.Add(new MapData(MapNames.DefiledCathedral, 13, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Phantasmagoria, 6, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Grotto, 2, MapType.Regular));
            MapList.Add(new MapData(MapNames.Volcano, 16, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Marshes, 5, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.AncientCity, 15, MapType.Regular));
            MapList.Add(new MapData(MapNames.Precinct, 2, MapType.Regular));
            MapList.Add(new MapData(MapNames.Fields, 3, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Armoury, 8, MapType.Regular));
            MapList.Add(new MapData(MapNames.Dunes, 2, MapType.Regular));
            //MapList.Add(new MapData(MapNames.GraveTrough, 10, MapType.Regular));
            MapList.Add(new MapData(MapNames.Orchard, 4, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Glacier, 10, MapType.Multilevel));
            //MapList.Add(new MapData(MapNames.AcidCaverns, 5, MapType.Regular));
            //MapList.Add(new MapData(MapNames.Iceberg, 6, MapType.Regular));
            //MapList.Add(new MapData(MapNames.Villa, 11, MapType.Multilevel));
            MapList.Add(new MapData(MapNames.DesertSpring, 12, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Caldera, 7, MapType.Multilevel));
            MapList.Add(new MapData(MapNames.Lair, 3, MapType.Multilevel));
            MapList.Add(new MapData(MapNames.SpiderForest, 2, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Graveyard, 16, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Wasteland, 9, MapType.Regular));
            MapList.Add(new MapData(MapNames.Dig, 16, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Foundry, 10, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Peninsula, 6, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.UndergroundRiver, 15, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.VaalPyramid, 4, MapType.Multilevel));
            MapList.Add(new MapData(MapNames.FrozenCabins, 11, MapType.Multilevel)); //CHECK MAPTYPE!!!
            MapList.Add(new MapData(MapNames.Plaza, 10, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Gardens, 10, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Lookout, 10, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.Carcass, 14, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Factory, 10, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.PrimordialPool, 3, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Strand, 3, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Maze, 14, MapType.Regular));
            MapList.Add(new MapData(MapNames.FungalHollow, 11, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.HauntedMansion, 6, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.BurialChambers, 7, MapType.Multilevel));
            //MapList.Add(new MapData(MapNames.Summit, 7, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.RelicChambers, 7, MapType.Bossroom)); //CHECK MAPTYPE!!!
            MapList.Add(new MapData(MapNames.CoralRuins, 7, MapType.Regular));
            MapList.Add(new MapData(MapNames.CursedCrypt, 7, MapType.Regular));
            //MapList.Add(new MapData(MapNames.IvoryTemple, 5, MapType.Complex));
            MapList.Add(new MapData(MapNames.Barrows, 14, MapType.Complex));
            //MapList.Add(new MapData(MapNames.AshenWood, 15, MapType.Regular));
            //MapList.Add(new MapData(MapNames.Park, 3, MapType.Regular));
            MapList.Add(new MapData(MapNames.Wharf, 12, MapType.Regular));
            MapList.Add(new MapData(MapNames.Alleyways, 1, MapType.Regular));
            MapList.Add(new MapData(MapNames.Scriptorium, 1, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Port, 4, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.SunkenCity, 14, MapType.Bossroom));
            //MapList.Add(new MapData(MapNames.LavaLake, 1, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Dungeon, 14, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.CrimsonTemple, 8, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.Pit, 6, MapType.Multilevel));

            MapList.Add(new MapData(MapNames.ShaperRealm, 17, MapType.Bossroom)); //MAPTYPE NOT SUPPORTED NEED REWORK, SPECIAL CASE

            MapList.Add(new MapData(MapNames.ForgeOfPhoenix, 16, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.LairOfHydra, 16, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.MazeOfMinotaur, 16, MapType.Bossroom));
            MapList.Add(new MapData(MapNames.PitOfChimera, 16, MapType.Bossroom));

            //MapList.Add(new MapData(MapNames.WhakawairuaTuahu, 14, MapType.Multilevel) { Ignored = true });
            //MapList.Add(new MapData(MapNames.DoryaniMachinarium, 14, MapType.Multilevel) { Ignored = true });
            //MapList.Add(new MapData(MapNames.MaelstromOfChaos, 6, MapType.Bossroom) { Ignored = true });
            //MapList.Add(new MapData(MapNames.HallowedGround, 4, MapType.Regular) { Ignored = true });
            //MapList.Add(new MapData(MapNames.OlmecSanctum, 7, MapType.Complex) {Ignored = true});
            //MapList.Add(new MapData(MapNames.VaultsOfAtziri, 12, MapType.Regular) { Ignored = true });
            //MapList.Add(new MapData(MapNames.MaoKun, 9, MapType.Regular) {Ignored = true});
            //MapList.Add(new MapData(MapNames.PoorjoyAsylum, 9, MapType.Regular) {Ignored = true});
            //MapList.Add(new MapData(MapNames.PutridCloister, 9, MapType.Multilevel) {Ignored = true});
            //MapList.Add(new MapData(MapNames.CaerBlaiddWolfpackDen, 10, MapType.Bossroom) {Ignored = true});
            //MapList.Add(new MapData(MapNames.Beachhead, 15, MapType.Bossroom) {Ignored = true});
        }

        private void InitDict()
        {
            foreach (var data in MapList)
            {
                MapDict.Add(data.Name, data);
            }
        }

        private void Load()
        {
            if (!File.Exists(SettingsPath))
                return;

            var json = File.ReadAllText(SettingsPath);
            if (string.IsNullOrWhiteSpace(json))
            {
                GlobalLog.Error("[MapBot] Fail to load \"MapSettings.json\". File is empty.");
                return;
            }
            var parts = JsonConvert.DeserializeObject<Dictionary<string, EditablePart>>(json);
            if (parts == null)
            {
                GlobalLog.Error("[MapBot] Fail to load \"MapSettings.json\". Json deserealizer returned null.");
                return;
            }
            foreach (var data in MapList)
            {
                if (parts.TryGetValue(data.Name, out var part))
                {
                    data.Priority = part.Priority;
                    data.Ignored = part.Ignore;
                    data.IgnoredBossroom = part.IgnoreBossroom;
                    data.Sextant = part.Sextant;
                    data.ZanaMod = part.ZanaMod;
                    data.MobRemaining = part.MobRemaining;
                    data.StrictMobRemaining = part.StrictMobRemaining;
                    data.ExplorationPercent = part.ExplorationPercent;
                    data.StrictExplorationPercent = part.StrictExplorationPercent;
                    data.TrackMob = part.TrackMob;
                    data.FastTransition = part.FastTransition;
                }
            }
        }

        private void Save()
        {
            var parts = new Dictionary<string, EditablePart>(MapList.Count);

            foreach (var map in MapList)
            {
                var part = new EditablePart
                {
                    Priority = map.Priority,
                    Ignore = map.Ignored,
                    IgnoreBossroom = map.IgnoredBossroom,
                    Sextant = map.Sextant,
                    ZanaMod = map.ZanaMod,
                    MobRemaining = map.MobRemaining,
                    StrictMobRemaining = map.StrictMobRemaining,
                    ExplorationPercent = map.ExplorationPercent,
                    StrictExplorationPercent = map.StrictExplorationPercent,
                    TrackMob = map.TrackMob,
                    FastTransition = map.FastTransition
                };
                parts.Add(map.Name, part);
            }
            var json = JsonConvert.SerializeObject(parts, Formatting.Indented);
            File.WriteAllText(SettingsPath, json);
        }

        private class EditablePart
        {
            public int Priority;
            public bool Ignore;
            public bool IgnoreBossroom;
            public bool Sextant;
            public int ZanaMod;
            public int MobRemaining;
            public bool StrictMobRemaining;
            public int ExplorationPercent;
            public bool StrictExplorationPercent;
            public bool? TrackMob;
            public bool? FastTransition;
        }
    }
}