using System.Collections.Generic;
using static OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy;

namespace OniAccess.Handlers.Tiles.Scanner.Sources {
	/// <summary>
	/// The subcategory of an element: by its material category for a solid, by
	/// which element it is for a liquid, and by whether it is safe to breathe
	/// for a gas.
	/// </summary>
	public static class ElementRouter {
		private static readonly Dictionary<Tag, string> _solidSubcategories =
			new Dictionary<Tag, string> {
				{ GameTags.Metal, Subcategories.Ores },
				{ GameTags.RefinedMetal, Subcategories.Ores },
				{ GameTags.Alloy, Subcategories.Ores },
				{ GameTags.BuildableRaw, Subcategories.Stone },
				{ GameTags.ConsumableOre, Subcategories.Consumables },
				{ GameTags.Filter, Subcategories.Consumables },
				{ GameTags.CookingIngredient, Subcategories.Consumables },
				{ GameTags.Sublimating, Subcategories.Consumables },
				{ GameTags.Other, Subcategories.Consumables },
				{ GameTags.Organics, Subcategories.Organics },
				{ GameTags.Farmable, Subcategories.Organics },
				{ GameTags.Agriculture, Subcategories.Organics },
				{ GameTags.Liquifiable, Subcategories.Ice },
				{ GameTags.BuildableProcessed, Subcategories.Refined },
				{ GameTags.ManufacturedMaterial, Subcategories.Refined },
				{ GameTags.RareMaterials, Subcategories.Refined },
			};

		private static readonly HashSet<SimHashes> _waters = new HashSet<SimHashes> {
			SimHashes.Water, SimHashes.DirtyWater, SimHashes.SaltWater, SimHashes.Brine,
		};

		private static readonly HashSet<SimHashes> _fuels = new HashSet<SimHashes> {
			SimHashes.CrudeOil, SimHashes.Petroleum, SimHashes.Naphtha, SimHashes.Ethanol,
		};

		private static readonly HashSet<SimHashes> _molten = new HashSet<SimHashes> {
			SimHashes.Magma, SimHashes.MoltenIron, SimHashes.MoltenCopper,
			SimHashes.MoltenGold, SimHashes.MoltenAluminum, SimHashes.MoltenTungsten,
			SimHashes.MoltenNiobium, SimHashes.MoltenCobalt, SimHashes.MoltenGlass,
			SimHashes.MoltenLead, SimHashes.MoltenSteel, SimHashes.MoltenCarbon,
			SimHashes.MoltenSalt, SimHashes.MoltenUranium, SimHashes.MoltenSyngas,
			SimHashes.MoltenSucrose, SimHashes.MoltenNickel, SimHashes.MoltenIridium,
			SimHashes.MoltenZinc,
		};

		public static string GetSolidSubcategory(Element element) {
			if (_solidSubcategories.TryGetValue(element.materialCategory, out string sub))
				return sub;
			return Subcategories.Consumables;
		}

		public static string GetLiquidSubcategory(Element element) {
			if (_waters.Contains(element.id))
				return Subcategories.Waters;
			if (_fuels.Contains(element.id))
				return Subcategories.Fuels;
			if (_molten.Contains(element.id))
				return Subcategories.Molten;
			return Subcategories.Misc;
		}

		/// <summary>
		/// Uses GasLiquidExposureMonitor.customExposureRates to classify gases.
		/// Rates >= 1.0 are irritants (Unsafe). Unlisted gases default to 1.0
		/// matching the game's default exposure rate.
		/// </summary>
		public static string GetGasSubcategory(Element element) {
			if (element.HasTag(GameTags.Breathable))
				return Subcategories.Safe;
			float rate = GetGasExposureRate(element.id);
			return rate >= 1.0f
				? Subcategories.Unsafe
				: Subcategories.Safe;
		}

		// The game fills its table of exposure rates the first time it needs it
		// (InitializeCustomRates does nothing once it is filled), so the scanner
		// asks it to before reading. element.toxicity is always 0: this table is
		// what the game uses.
		private static float GetGasExposureRate(SimHashes id) {
			GasLiquidExposureMonitor.InitializeCustomRates();
			return GasLiquidExposureMonitor.customExposureRates.TryGetValue(id, out float rate) ? rate : 1.0f;
		}
	}
}
