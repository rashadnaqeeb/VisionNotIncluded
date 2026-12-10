using System.Collections.Generic;

namespace OniAccess.Map.Scanner.Sources {
	/// <summary>
	/// What a loose thing is, from its tags: not debris at all (a duplicant, a
	/// critter, a robot, a part of a geyser), or the subcategory of Debris it
	/// goes under. Bottles first, then food, then the kinds of item; everything
	/// else is a material.
	///
	/// A packed map has hundreds of thousands of loose things and a key reads
	/// each of them, so a thing's own tags are walked once, each looked up in
	/// one table, rather than the thing being asked for each of two dozen tags.
	/// </summary>
	public static class DebrisRouter {
		private const int NotDebris = 1, Bottle = 2, Food = 4, Item = 8;

		private static readonly Dictionary<Tag, int> _kinds = new Dictionary<Tag, int> {
			{ GameTags.BaseMinion, NotDebris },
			{ GameTags.Creature, NotDebris },
			{ GameTags.Robot, NotDebris },
			{ GameTags.GeyserFeature, NotDebris },
			{ GameTags.Liquid, Bottle },
			{ GameTags.Breathable, Bottle },
			{ GameTags.Unbreathable, Bottle },
			{ GameTags.Edible, Food },
			{ GameTags.Seed, Item },
			{ GameTags.Egg, Item },
			{ GameTags.Medicine, Item },
			{ GameTags.MedicalSupplies, Item },
			{ GameTags.Clothes, Item },
			{ GameTags.IndustrialProduct, Item },
			{ GameTags.IndustrialIngredient, Item },
			{ GameTags.TechComponents, Item },
			{ GameTags.Compostable, Item },
			{ GameTags.ChargedPortableBattery, Item },
			{ GameTags.BionicUpgrade, Item },
			{ GameTags.Dehydrated, Item },
			{ GameTags.StoryTraitResource, Item },
			{ GameTags.HighEnergyParticle, Item },
			{ GameTags.Artifact, Item },
		};

		// One bit per tag hash, by its low byte: a tag whose bit is clear is in no
		// row of the table, which settles most tags without a lookup.
		private static readonly ulong[] _maybe = BuildMaybe();

		private static ulong[] BuildMaybe() {
			var bits = new ulong[4];
			foreach (var tag in _kinds.Keys) {
				int hash = tag.GetHash();
				bits[(hash >> 6) & 3] |= 1UL << (hash & 63);
			}
			return bits;
		}

		private static int KindOf(Tag tag) {
			int hash = tag.GetHash();
			if ((_maybe[(hash >> 6) & 3] & (1UL << (hash & 63))) == 0) return 0;
			return _kinds.TryGetValue(tag, out int kind) ? kind : 0;
		}

		/// <summary>The subcategory of Debris a loose thing goes under, or null for
		/// what is not debris. A plant in a planter is not debris either; the
		/// source knows those.</summary>
		public static string Route(KPrefabID prefabId) {
			// A thing has a tag when it is its prefab's tag or among its own.
			int kinds = KindOf(prefabId.PrefabTag);
			foreach (var tag in prefabId.tags) kinds |= KindOf(tag);
			if ((kinds & NotDebris) != 0) return null;
			if ((kinds & Bottle) != 0) return ScannerTaxonomy.Subcategories.Bottles;
			if ((kinds & Food) != 0) return ScannerTaxonomy.Subcategories.Food;
			if ((kinds & Item) != 0) return ScannerTaxonomy.Subcategories.Items;
			return ScannerTaxonomy.Subcategories.Materials;
		}
	}
}
