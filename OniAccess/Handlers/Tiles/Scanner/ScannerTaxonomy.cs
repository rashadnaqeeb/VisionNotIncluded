using OniAccess.Handlers.Tiles.Scanner.Core;

namespace OniAccess.Handlers.Tiles.Scanner {
	/// <summary>
	/// The tile map scanner's categories and subcategories, as data, in spoken
	/// order. The keys are saved in the player's own categories (each selector's
	/// category and subcategory key, or "all"): never rename one. Subcategory
	/// keys are scoped by category ("Power" is under Networks and Warnings).
	/// </summary>
	public static class ScannerTaxonomy {
		public static class Categories {
			public const string Solids = "Solids";
			public const string Liquids = "Liquids";
			public const string Gases = "Gases";
			public const string Buildings = "Buildings";
			public const string Networks = "Networks";
			public const string Automation = "Automation";
			public const string Debris = "Debris";
			public const string Zones = "Zones";
			public const string Geysers = "Geysers";
			public const string Life = "Life";
			public const string Warnings = "Warnings";
		}

		public static class Subcategories {
			public const string All = ScanTaxonomy.All;

			// Solids
			public const string Ores = "Ores";
			public const string Stone = "Stone";
			public const string Consumables = "Consumables";
			public const string Organics = "Organics";
			public const string Ice = "Ice";
			public const string Refined = "Refined";
			public const string Tiles = "Tiles";

			// Liquids
			public const string Waters = "Waters";
			public const string Fuels = "Fuels";
			public const string Molten = "Molten";
			public const string Misc = "Misc";

			// Gases
			public const string Safe = "Safe";
			public const string Unsafe = "Unsafe";

			// Buildings
			public const string Oxygen = "Oxygen";
			public const string Generators = "Generators";
			public const string Farming = "Farming";
			public const string Production = "Production";
			public const string Storage = "Storage";
			public const string Refining = "Refining";
			public const string Temperature = "Temperature";
			public const string Wellness = "Wellness";
			public const string Morale = "Morale";
			public const string Infrastructure = "Infrastructure";
			public const string Rocketry = "Rocketry";
			public const string Gravitas = "Gravitas";
			/// <summary>Buildings the routing tables do not know (a Workshop mod's, one
			/// the game added): listed here, never dropped.</summary>
			public const string Other = "Other";

			// Networks
			public const string Power = "Power";
			public const string Liquid = "Liquid";
			public const string Gas = "Gas";
			public const string Conveyor = "Conveyor";
			public const string Transport = "Transport";

			// Automation
			public const string Sensors = "Sensors";
			public const string Gates = "Gates";
			public const string Controls = "Controls";
			public const string Wires = "Wires";

			// Debris
			public const string Materials = "Materials";
			public const string Food = "Food";
			public const string Items = "Items";
			public const string Bottles = "Bottles";

			// Zones
			public const string Orders = "Orders";
			public const string Rooms = "Rooms";
			public const string Biomes = "Biomes";

			// Geysers
			public const string Geothermal = "Geothermal";

			// Life
			public const string Duplicants = "Duplicants";
			public const string Robots = "Robots";
			public const string TameCritters = "Tame Critters";
			public const string WildCritters = "Wild Critters";
			public const string WildPlants = "Wild Plants";
			public const string FarmPlants = "Farm Plants";

			// Warnings
			public const string Damage = "Damage";
			public const string Plumbing = "Plumbing";
			public const string Placement = "Placement";
			public const string Living = "Living";
			public const string Unconfigured = "Unconfigured";
		}

		/// <summary>The named subcategories of a category in spoken order, without
		/// "all". Empty for a category the taxonomy does not have.</summary>
		public static string[] NamedSubcategories(string category) {
			var def = ScannerSources.Taxonomy.Find(category);
			if (def == null) return new string[0];
			var keys = new string[def.Subcategories.Count];
			for (int i = 0; i < keys.Length; i++) keys[i] = def.Subcategories[i].Key;
			return keys;
		}

		/// <summary>The taxonomy with its spoken names. Each name is read from its
		/// LocString when spoken, so a translation loaded later is heard.</summary>
		public static ScanTaxonomy Build() {
			var t = new ScanTaxonomy(() => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.ALL);
			t.Add(new ScanCategoryDef(Categories.Solids, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.SOLIDS))
				.Sub(Subcategories.Ores, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.ORES)
				.Sub(Subcategories.Stone, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.STONE)
				.Sub(Subcategories.Consumables, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.CONSUMABLES)
				.Sub(Subcategories.Organics, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.ORGANICS)
				.Sub(Subcategories.Ice, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.ICE)
				.Sub(Subcategories.Refined, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.REFINED)
				.Sub(Subcategories.Tiles, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.TILES);
			t.Add(new ScanCategoryDef(Categories.Liquids, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.LIQUIDS))
				.Sub(Subcategories.Waters, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.WATERS)
				.Sub(Subcategories.Fuels, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.FUELS)
				.Sub(Subcategories.Molten, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.MOLTEN)
				.Sub(Subcategories.Misc, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.MISC);
			t.Add(new ScanCategoryDef(Categories.Gases, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.GASES))
				.Sub(Subcategories.Safe, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.SAFE)
				.Sub(Subcategories.Unsafe, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.UNSAFE);
			t.Add(new ScanCategoryDef(Categories.Buildings, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.BUILDINGS))
				.Sub(Subcategories.Oxygen, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.OXYGEN)
				.Sub(Subcategories.Generators, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.GENERATORS)
				.Sub(Subcategories.Farming, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.FARMING)
				.Sub(Subcategories.Production, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.PRODUCTION)
				.Sub(Subcategories.Storage, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.STORAGE)
				.Sub(Subcategories.Refining, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.REFINING)
				.Sub(Subcategories.Temperature, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.TEMPERATURE)
				.Sub(Subcategories.Wellness, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.WELLNESS)
				.Sub(Subcategories.Morale, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.MORALE)
				.Sub(Subcategories.Infrastructure, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.INFRASTRUCTURE)
				.Sub(Subcategories.Rocketry, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.ROCKETRY)
				.Sub(Subcategories.Gravitas, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.GRAVITAS)
				.Sub(Subcategories.Other, () => STRINGS.MISC.TAGS.OTHER);
			t.Add(new ScanCategoryDef(Categories.Networks, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.NETWORKS))
				.Sub(Subcategories.Power, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.POWER)
				.Sub(Subcategories.Liquid, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.LIQUID)
				.Sub(Subcategories.Gas, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.GAS)
				.Sub(Subcategories.Conveyor, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.CONVEYOR)
				.Sub(Subcategories.Transport, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.TRANSPORT);
			t.Add(new ScanCategoryDef(Categories.Automation, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.AUTOMATION))
				.Sub(Subcategories.Sensors, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.SENSORS)
				.Sub(Subcategories.Gates, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.GATES)
				.Sub(Subcategories.Controls, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.CONTROLS)
				.Sub(Subcategories.Wires, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.WIRES);
			t.Add(new ScanCategoryDef(Categories.Debris, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.DEBRIS))
				.Sub(Subcategories.Materials, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.MATERIALS)
				.Sub(Subcategories.Food, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.FOOD)
				.Sub(Subcategories.Items, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.ITEMS)
				.Sub(Subcategories.Bottles, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.BOTTLES);
			t.Add(new ScanCategoryDef(Categories.Zones, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.ZONES))
				.Sub(Subcategories.Orders, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.ORDERS)
				.Sub(Subcategories.Rooms, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.ROOMS)
				.Sub(Subcategories.Biomes, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.BIOMES);
			t.Add(new ScanCategoryDef(Categories.Geysers, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.GEYSERS))
				.Sub(Subcategories.Gas, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.GAS)
				.Sub(Subcategories.Liquid, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.LIQUID)
				.Sub(Subcategories.Molten, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.MOLTEN)
				.Sub(Subcategories.Geothermal, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.GEOTHERMAL);
			t.Add(new ScanCategoryDef(Categories.Life, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.LIFE))
				// Duplicants move constantly and would crowd every pass through Life:
				// found by the search and the player's own categories only.
				.Sub(Subcategories.Duplicants, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.DUPLICANTS, hidden: true)
				.Sub(Subcategories.Robots, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.ROBOTS)
				.Sub(Subcategories.TameCritters, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.TAME_CRITTERS)
				.Sub(Subcategories.WildCritters, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.WILD_CRITTERS)
				.Sub(Subcategories.WildPlants, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.WILD_PLANTS)
				.Sub(Subcategories.FarmPlants, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.FARM_PLANTS);
			t.Add(new ScanCategoryDef(Categories.Warnings, () => STRINGS.ONIACCESS.SCANNER.CATEGORIES.WARNINGS))
				.Sub(Subcategories.Damage, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.DAMAGE)
				.Sub(Subcategories.Power, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.POWER)
				.Sub(Subcategories.Plumbing, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.PLUMBING)
				.Sub(Subcategories.Placement, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.PLACEMENT)
				// Spoken "Life"; the key stays "Living".
				.Sub(Subcategories.Living, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.LIVING)
				.Sub(Subcategories.Unconfigured, () => STRINGS.ONIACCESS.SCANNER.SUBCATEGORIES.UNCONFIGURED);
			return t;
		}
	}
}
