using System.Collections.Generic;
using System.Text.RegularExpressions;
using ProcGen;

namespace OniAccess.GameHelpers {
	/// <summary>
	/// The name of a biome, from the game's <c>STRINGS.SUBWORLDS.{KEY}.NAME</c>
	/// by zone type. The game's own table of subworlds
	/// (<c>SettingsCache.subworlds</c>) is incomplete and English for some
	/// zones, so the key comes from the table here.
	///
	/// Two forms: <see cref="GetGameName"/> is the game's name unchanged
	/// ("Sandstone Biome"); <see cref="GetName"/> is the short form with the
	/// word for "biome" taken off ("Sandstone"), which is what the cursor says
	/// when it crosses into a biome and what the scanner lists under Biomes.
	/// </summary>
	public static class BiomeNameResolver {
		private static readonly Dictionary<SubWorld.ZoneType, string> StringKeys
			= new Dictionary<SubWorld.ZoneType, string> {
			{ SubWorld.ZoneType.FrozenWastes,        "FROZEN" },
			{ SubWorld.ZoneType.BoggyMarsh,          "MARSH" },
			{ SubWorld.ZoneType.Sandstone,           "SANDSTONE" },
			{ SubWorld.ZoneType.ToxicJungle,         "JUNGLE" },
			{ SubWorld.ZoneType.MagmaCore,           "MAGMA" },
			{ SubWorld.ZoneType.OilField,            "OIL" },
			{ SubWorld.ZoneType.Space,               "SPACE" },
			{ SubWorld.ZoneType.Ocean,               "OCEAN" },
			{ SubWorld.ZoneType.Rust,                "RUST" },
			{ SubWorld.ZoneType.Forest,              "FOREST" },
			{ SubWorld.ZoneType.Radioactive,         "RADIOACTIVE" },
			{ SubWorld.ZoneType.Swamp,               "SWAMP" },
			{ SubWorld.ZoneType.Wasteland,           "WASTELAND" },
			{ SubWorld.ZoneType.Metallic,            "METALLIC" },
			{ SubWorld.ZoneType.Barren,              "BARREN" },
			{ SubWorld.ZoneType.Moo,                 "MOO" },
			{ SubWorld.ZoneType.IceCaves,            "ICECAVES" },
			{ SubWorld.ZoneType.CarrotQuarry,        "CARROTQUARRY" },
			{ SubWorld.ZoneType.SugarWoods,          "SUGARWOODS" },
			{ SubWorld.ZoneType.PrehistoricGarden,   "GARDEN" },
			{ SubWorld.ZoneType.PrehistoricRaptor,   "RAPTOR" },
			{ SubWorld.ZoneType.PrehistoricWetlands, "WETLANDS" },
			{ SubWorld.ZoneType.KelpForest,          "KELPFOREST" },
			{ SubWorld.ZoneType.Reef,                "REEF" },
			{ SubWorld.ZoneType.Abyss,               "ABYSS" },
			{ SubWorld.ZoneType.Beach,               "BEACH" },
		};

		/// <summary>The short name: the game's, without the surrounding words
		/// of <c>STRINGS.ONIACCESS.SCANNER.BIOME_NAME</c> (" Biome" in English).
		/// A zone with no entry in the game's strings reads as its zone type.</summary>
		public static string GetName(SubWorld.ZoneType zoneType) {
			string name = GetGameName(zoneType);
			if (name == null) return InsertSpaces(zoneType.ToString());
			string[] parts = ((string)STRINGS.ONIACCESS.SCANNER.BIOME_NAME).Split(
				new[] { "{0}" }, System.StringSplitOptions.None);
			string prefix = parts.Length > 0 ? parts[0] : "";
			string suffix = parts.Length > 1 ? parts[1] : "";
			if (prefix.Length > 0 && name.StartsWith(prefix))
				name = name.Substring(prefix.Length);
			if (suffix.Length > 0 && name.EndsWith(suffix))
				name = name.Substring(0, name.Length - suffix.Length);
			return name;
		}

		/// <summary>The game's name for the biome, unchanged, or null where the
		/// game has none (Crystal Caverns, a rocket interior).</summary>
		public static string GetGameName(SubWorld.ZoneType zoneType) {
			if (!StringKeys.TryGetValue(zoneType, out string key)) return null;
			return Strings.TryGet("STRINGS.SUBWORLDS." + key + ".NAME", out StringEntry entry) ? entry.String : null;
		}

		/// <summary>The short name of the biome a cell is in, or null while the
		/// world's zone data does not exist yet (early in a load).</summary>
		public static string AtCell(int cell) {
			if (World.Instance == null || World.Instance.zoneRenderData == null) return null;
			return GetName(World.Instance.zoneRenderData.GetSubWorldZoneType(cell));
		}

		private static string InsertSpaces(string camelCase) {
			return Regex.Replace(camelCase, "(\\B[A-Z])", " $1");
		}
	}
}
