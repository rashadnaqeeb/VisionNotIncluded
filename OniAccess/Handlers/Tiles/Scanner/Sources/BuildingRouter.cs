using System.Collections.Generic;
using OniAccess.Util;
using static OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy;

namespace OniAccess.Handlers.Tiles.Scanner.Sources {
	/// <summary>
	/// Where a building (not a plain tile, not a line piece) is listed. Built
	/// once from the game's build menu (<c>TUNING.BUILDINGS.PLANORDER</c>):
	///
	///   prefab id → (game category, game subcategory) → (scanner category, subcategory)
	///
	/// The overrides come first; buildings the build menu hides (Gravitas
	/// furniture, the printing pod) are absent from it and need them. A
	/// building nothing routes is the caller's to place in the catch-all group.
	/// </summary>
	public class BuildingRouter {
		private readonly Dictionary<string, (string category, string subcategory)> _prefabToScanner;

		private static readonly Dictionary<string, (string, string)> _prefabOverrides =
			new Dictionary<string, (string, string)> {
				{ "HighEnergyParticleRedirector", (Categories.Buildings, Subcategories.Rocketry) },
				{ "HEPBridgeTile", (Categories.Buildings, Subcategories.Rocketry) },
				// The ports in a rocket interior's wall (Spaced Out), placed with the interior
				{ "RocketInteriorGasInputPort", (Categories.Buildings, Subcategories.Rocketry) },
				{ "RocketInteriorGasOutputPort", (Categories.Buildings, Subcategories.Rocketry) },
				{ "RocketInteriorLiquidInputPort", (Categories.Buildings, Subcategories.Rocketry) },
				{ "RocketInteriorLiquidOutputPort", (Categories.Buildings, Subcategories.Rocketry) },
				{ "GravitasDoor", (Categories.Buildings, Subcategories.Gravitas) },
				{ "GravitasBathroomStall", (Categories.Buildings, Subcategories.Gravitas) },
				{ "GravitasCreatureManipulator", (Categories.Buildings, Subcategories.Gravitas) },
				{ "GravitasLabLight", (Categories.Buildings, Subcategories.Gravitas) },
				{ "GravitasContainer", (Categories.Buildings, Subcategories.Gravitas) },
				{ "GravitasPedestal", (Categories.Buildings, Subcategories.Gravitas) },
				{ "HijackedHeadquarters", (Categories.Buildings, Subcategories.Gravitas) },
				{ "TeleportalPad", (Categories.Buildings, Subcategories.Gravitas) },
				{ "MassiveHeatSink", (Categories.Buildings, Subcategories.Gravitas) },
				{ "WarpConduitSender", (Categories.Buildings, Subcategories.Gravitas) },
				{ "WarpConduitReceiver", (Categories.Buildings, Subcategories.Gravitas) },
				{ "MegaBrainTank", (Categories.Buildings, Subcategories.Gravitas) },
				{ "MorbRoverMaker", (Categories.Buildings, Subcategories.Gravitas) },
				{ "FossilDig", (Categories.Buildings, Subcategories.Gravitas) },
				{ "TemporalTearOpener", (Categories.Buildings, Subcategories.Gravitas) },
				{ "LonelyMinionHouse", (Categories.Buildings, Subcategories.Gravitas) },
				{ "LonelyMailBox", (Categories.Buildings, Subcategories.Gravitas) },
				{ "FacilityBackWallWindow", (Categories.Buildings, Subcategories.Gravitas) },
				{ "POIFacilityDoor", (Categories.Buildings, Subcategories.Gravitas) },
				{ "POIDoorInternal", (Categories.Buildings, Subcategories.Gravitas) },
				{ "POIDlc2ShowroomDoor", (Categories.Buildings, Subcategories.Gravitas) },
				{ "POIBunkerExteriorDoor", (Categories.Buildings, Subcategories.Gravitas) },
				{ "PropGravitasLabWall", (Categories.Buildings, Subcategories.Gravitas) },
				{ "PropGravitasLabWindow", (Categories.Buildings, Subcategories.Gravitas) },
				{ "PropGravitasLabWindowHorizontal", (Categories.Buildings, Subcategories.Gravitas) },
				{ "PropGravitasWall", (Categories.Buildings, Subcategories.Gravitas) },
				{ "PropGravitasWallPurple", (Categories.Buildings, Subcategories.Gravitas) },
				{ "PropGravitasWallPurpleWhiteDiagonal", (Categories.Buildings, Subcategories.Gravitas) },
				// Ruins-spawned rec building (Aquatic DLC); hidden from the build
				// menu so it never enters the PLANORDER-derived map
				{ "PropBeachChair", (Categories.Buildings, Subcategories.Gravitas) },
				{ "Headquarters", (Categories.Buildings, Subcategories.Infrastructure) },
				{ "ResetSkillsStation", (Categories.Buildings, Subcategories.Production) },
				{ "RoleStation", (Categories.Buildings, Subcategories.Production) },
			};

		// Whole-category mappings: any building in these game categories routes here.
		// Keys are lowercase — HashCache returns lowercase category strings at runtime.
		private static readonly Dictionary<string, (string, string)> _wholeCategoryMap =
			new Dictionary<string, (string, string)> {
				{ "oxygen", (Categories.Buildings, Subcategories.Oxygen) },
				{ "refining", (Categories.Buildings, Subcategories.Refining) },
				{ "medical", (Categories.Buildings, Subcategories.Wellness) },
				{ "rocketry", (Categories.Buildings, Subcategories.Rocketry) },
				{ "hep", (Categories.Buildings, Subcategories.Rocketry) },
			};

		// Subcategory-level mappings: (game category, game subcategory) → scanner destination.
		// Category keys are lowercase — HashCache returns lowercase at runtime.
		private static readonly Dictionary<(string, string), (string, string)> _subcategoryMap =
			new Dictionary<(string, string), (string, string)> {
				// Buildings > Generators
				{ ("power", "generators"), (Categories.Buildings, Subcategories.Generators) },
				{ ("power", "electrobankbuildings"), (Categories.Buildings, Subcategories.Generators) },
				{ ("equipment", "industrialstation"), (Categories.Buildings, Subcategories.Generators) },

				// Buildings > Farming
				{ ("farm", "farming"), (Categories.Buildings, Subcategories.Farming) },
				{ ("farm", "ranching"), (Categories.Buildings, Subcategories.Farming) },
				{ ("farm", "ranchingaquatic"), (Categories.Buildings, Subcategories.Farming) },
				{ ("equipment", "workstations"), (Categories.Buildings, Subcategories.Farming) },

				// Buildings > Production
				{ ("food", "cooking"), (Categories.Buildings, Subcategories.Production) },
				{ ("equipment", "research"), (Categories.Buildings, Subcategories.Production) },
				{ ("equipment", "manufacturing"), (Categories.Buildings, Subcategories.Production) },
				{ ("equipment", "archaeology"), (Categories.Buildings, Subcategories.Production) },
				{ ("equipment", "meteordefense"), (Categories.Buildings, Subcategories.Production) },
				// Support buildings that speed up a nearby station (ForgeTools sits under refining)
				{ ("food", "support"), (Categories.Buildings, Subcategories.Production) },
				{ ("equipment", "support"), (Categories.Buildings, Subcategories.Production) },
				// Marine Drill (geyser tamer, next to GeoTuner which routes via equipment > research)
				{ ("utilities", "conveyancestructures"), (Categories.Buildings, Subcategories.Production) },

				// Buildings > Storage
				{ ("base", "storage"), (Categories.Buildings, Subcategories.Storage) },
				{ ("food", "storage"), (Categories.Buildings, Subcategories.Storage) },

				// Buildings > Temperature
				{ ("utilities", "temperature"), (Categories.Buildings, Subcategories.Temperature) },

				// Buildings > Refining
				{ ("utilities", "oil"), (Categories.Buildings, Subcategories.Refining) },

				// Buildings > Wellness
				{ ("plumbing", "washroom"), (Categories.Buildings, Subcategories.Wellness) },
				{ ("furniture", "beds"), (Categories.Buildings, Subcategories.Wellness) },

				// Buildings > Morale
				{ ("furniture", "lights"), (Categories.Buildings, Subcategories.Morale) },
				{ ("furniture", "dining"), (Categories.Buildings, Subcategories.Morale) },
				{ ("furniture", "recreation"), (Categories.Buildings, Subcategories.Morale) },
				{ ("furniture", "decor"), (Categories.Buildings, Subcategories.Morale) },

				// Buildings > Infrastructure
				{ ("base", "doors"), (Categories.Buildings, Subcategories.Infrastructure) },
				{ ("base", "printingpods"), (Categories.Buildings, Subcategories.Infrastructure) },
				{ ("base", "operations"), (Categories.Buildings, Subcategories.Infrastructure) },
				{ ("base", "tiles"), (Categories.Buildings, Subcategories.Infrastructure) },
				{ ("base", "ladders"), (Categories.Buildings, Subcategories.Infrastructure) },
				{ ("utilities", "sanitation"), (Categories.Buildings, Subcategories.Infrastructure) },
				{ ("utilities", "materials"), (Categories.Buildings, Subcategories.Infrastructure) },
				{ ("equipment", "equipment"), (Categories.Buildings, Subcategories.Infrastructure) },
				{ ("equipment", "operations"), (Categories.Buildings, Subcategories.Infrastructure) },

				// Buildings > Rocketry (subcategory-level additions)
				{ ("equipment", "telescopes"), (Categories.Buildings, Subcategories.Rocketry) },
				{ ("plumbing", "buildmenuports"), (Categories.Buildings, Subcategories.Rocketry) },
				{ ("hvac", "buildmenuports"), (Categories.Buildings, Subcategories.Rocketry) },
				{ ("conveyance", "buildmenuports"), (Categories.Buildings, Subcategories.Rocketry) },

				// Networks > Transport
				{ ("base", "transport"), (Categories.Networks, Subcategories.Transport) },

				// Networks > Power
				{ ("power", "batteries"), (Categories.Networks, Subcategories.Power) },
				{ ("power", "powercontrol"), (Categories.Networks, Subcategories.Power) },
				{ ("power", "switches"), (Categories.Networks, Subcategories.Power) },
				{ ("power", "wires"), (Categories.Networks, Subcategories.Power) },

				// Networks > Liquid
				{ ("plumbing", "pumps"), (Categories.Networks, Subcategories.Liquid) },
				{ ("plumbing", "pipes"), (Categories.Networks, Subcategories.Liquid) },
				{ ("plumbing", "valves"), (Categories.Networks, Subcategories.Liquid) },
				{ ("plumbing", "sensors"), (Categories.Networks, Subcategories.Liquid) },

				// Networks > Gas
				{ ("hvac", "pumps"), (Categories.Networks, Subcategories.Gas) },
				{ ("hvac", "pipes"), (Categories.Networks, Subcategories.Gas) },
				{ ("hvac", "valves"), (Categories.Networks, Subcategories.Gas) },
				{ ("hvac", "sensors"), (Categories.Networks, Subcategories.Gas) },

				// Networks > Conveyor
				{ ("conveyance", "conveyancestructures"), (Categories.Networks, Subcategories.Conveyor) },
				{ ("conveyance", "automated"), (Categories.Networks, Subcategories.Conveyor) },
				{ ("conveyance", "pumps"), (Categories.Networks, Subcategories.Conveyor) },
				{ ("conveyance", "sensors"), (Categories.Networks, Subcategories.Conveyor) },
				{ ("conveyance", "valves"), (Categories.Networks, Subcategories.Conveyor) },

				// Automation > Sensors
				{ ("automation", "sensors"), (Categories.Automation, Subcategories.Sensors) },

				// Automation > Gates
				{ ("automation", "logicgates"), (Categories.Automation, Subcategories.Gates) },

				// Automation > Controls
				{ ("automation", "switches"), (Categories.Automation, Subcategories.Controls) },
				{ ("automation", "logicmanager"), (Categories.Automation, Subcategories.Controls) },
				{ ("automation", "logicaudio"), (Categories.Automation, Subcategories.Controls) },
				{ ("automation", "transmissions"), (Categories.Automation, Subcategories.Controls) },

				// Automation > Wires
				{ ("automation", "wires"), (Categories.Automation, Subcategories.Wires) },
			};

		public BuildingRouter() {
			_prefabToScanner = new Dictionary<string, (string, string)>();
			BuildMap();
		}

		/// <summary>(category, subcategory) for a building's prefab id, or nulls when
		/// the tables do not know it.</summary>
		public (string category, string subcategory) Route(string prefabId) {
			if (_prefabToScanner.TryGetValue(prefabId, out var dest))
				return dest;
			return (null, null);
		}

		private void BuildMap() {
			foreach (var planInfo in TUNING.BUILDINGS.PLANORDER) {
				string gameCategoryStr = HashCache.Get().Get(planInfo.category);

				foreach (var kvp in planInfo.buildingAndSubcategoryData) {
					string buildingPrefabId = kvp.Key;
					string gameSubcategory = kvp.Value;

					if (_prefabOverrides.TryGetValue(buildingPrefabId, out var overrideDest)) {
						_prefabToScanner[buildingPrefabId] = overrideDest;
						continue;
					}

					if (_prefabToScanner.ContainsKey(buildingPrefabId))
						continue;

					if (_wholeCategoryMap.TryGetValue(gameCategoryStr, out var wholeDest)) {
						_prefabToScanner[buildingPrefabId] = wholeDest;
						continue;
					}

					if (_subcategoryMap.TryGetValue((gameCategoryStr, gameSubcategory), out var subDest)) {
						_prefabToScanner[buildingPrefabId] = subDest;
						continue;
					}

					Log.Warn($"BuildingRouter: unmapped building '{buildingPrefabId}' " +
						$"in game category '{gameCategoryStr}' > '{gameSubcategory}': listed under Buildings > Other");
				}
			}

			foreach (var kvp in _prefabOverrides) {
				if (!_prefabToScanner.ContainsKey(kvp.Key))
					_prefabToScanner[kvp.Key] = kvp.Value;
			}
		}
	}
}
