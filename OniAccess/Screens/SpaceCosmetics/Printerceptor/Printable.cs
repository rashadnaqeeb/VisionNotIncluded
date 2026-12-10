using System;
using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>What the printerceptor's entries are and cost, read from the game.</summary>
	internal static class Printable {
		/// <summary>One of the game's entries: its tag and its toggle on the screen, whether it is
		/// a plant's seed, and the name it is listed by.</summary>
		internal sealed class Entry {
			public readonly Tag Tag;
			public readonly MultiToggle Toggle;
			public readonly bool IsPlant;
			public readonly string Name;

			public Entry(Tag tag, MultiToggle toggle) {
				Tag = tag;
				Toggle = toggle;
				var prefab = Assets.GetPrefab(tag);
				IsPlant = prefab.HasTag(GameTags.Seed) || prefab.HasTag(GameTags.CropSeed);
				Name = NameOf(prefab);
			}
		}

		// A seed is listed by the plant it grows and an egg by the creature that hatches from it,
		// so the list reads as what the player gets. The game's own entries are those whose
		// prefabs have what this reads (PrinterceptorScreen.SelectEntity reads the same).
		private static string NameOf(GameObject prefab) {
			var seed = prefab.GetComponent<PlantableSeed>();
			if (seed != null) return Assets.GetPrefab(seed.PlantID).GetProperName();
			var incubation = prefab.GetDef<IncubationMonitor.Def>();
			if (incubation != null) return Assets.GetPrefab(incubation.spawnedCreature).GetProperName();
			return prefab.GetProperName();
		}

		/// <summary>Alphabetical by name, ignoring case, as the culture orders words.</summary>
		internal static void SortByName<T>(List<T> items, Func<T, string> name) =>
			items.Sort((x, y) => string.Compare(name(x), name(y), StringComparison.CurrentCultureIgnoreCase));

		internal static void SortByName(List<Entry> entries) => SortByName(entries, e => e.Name);

		/// <summary>The data banks the next print of the selected entry costs: the cost rises with
		/// each print of it, as the game counts them.</summary>
		internal static string Cost(PrinterceptorScreen view) =>
			HijackedHeadquartersConfig.GetDataBankCost(view.selectedEntityTag, view.GetPrintCount(view.selectedEntityTag)).ToString();

		/// <summary>The data banks the headquarters holds, written as the game writes them.</summary>
		internal static string Wallet(PrinterceptorScreen view) =>
			view.target.GetComponent<Storage>().GetAmountAvailable(DatabankHelper.ID).ToString();
	}
}
