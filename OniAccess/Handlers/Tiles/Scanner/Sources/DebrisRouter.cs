using System.Collections.Generic;
using static OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy;

namespace OniAccess.Handlers.Tiles.Scanner.Sources {
	/// <summary>
	/// What a loose thing is, from its tags: not debris at all (a duplicant, a
	/// critter, a robot, a part of a geyser), or the subcategory of Debris it
	/// goes under. Bottles first, then food, then the kinds of item; everything
	/// else is a material.
	///
	/// A packed map has hundreds of thousands of loose things and a key reads
	/// each of them, so a thing's own tags are walked once, each looked up in
	/// one table, rather than the thing being asked for each of two dozen tags.
	/// Even that walk is most of the cost of reading a loose thing, so a scan
	/// does it once for each set of tags it meets (<see cref="Memo"/>).
	/// </summary>
	public static class DebrisRouter {
		private const int NotDebris = 1, Bottle = 2, Food = 4, Item = 8;
		/// <summary>Marked for sweeping.</summary>
		public const int Garbage = 16;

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
			{ GameTags.Garbage, Garbage },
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

		/// <summary>What a thing's tags make it, as bits. A thing has a tag when it
		/// is its prefab's tag or among its own.</summary>
		public static int Kinds(KPrefabID prefabId) {
			int kinds = KindOf(prefabId.PrefabTag);
			foreach (var tag in prefabId.tags) kinds |= KindOf(tag);
			return kinds;
		}

		/// <summary>The subcategory of Debris a loose thing goes under, or null for
		/// what is not debris. A plant in a planter is not debris either; the
		/// source knows those.</summary>
		public static string Route(KPrefabID prefabId) => Route(Kinds(prefabId));

		public static string Route(int kinds) {
			if ((kinds & NotDebris) != 0) return null;
			if ((kinds & Bottle) != 0) return Subcategories.Bottles;
			if ((kinds & Food) != 0) return Subcategories.Food;
			if ((kinds & Item) != 0) return Subcategories.Items;
			return Subcategories.Materials;
		}

		/// <summary>
		/// What the tags of the things met on one scan make them, worked out once
		/// for each prefab and set of tags: things of one prefab with the same tags
		/// are the same kind. The set is known by the hash the game keeps of it and
		/// brings up to date whenever a tag is added or removed (the same hash by
		/// which the game takes two things to carry the same tags when it matches
		/// them to errands): every tag's own hash, combined by exclusive or, but
		/// for the Preserved tag, which is in no row of the table here. A wrong
		/// answer would need two things of one prefab on one scan whose different
		/// sets of tags combine to the same 32 bits. Emptied at the start of every
		/// scan, so nothing is carried from one key to the next.
		/// </summary>
		public sealed class Memo {
			private const int Size = 1024;
			private readonly Tag[] _prefab = new Tag[Size];
			private readonly int[] _tagsHash = new int[Size];
			private readonly int[] _kinds = new int[Size];

			public void Clear() => System.Array.Clear(_prefab, 0, Size);

			public int Kinds(KPrefabID prefabId) {
				int tagsHash = prefabId.GetTagsHash();
				int slot = (prefabId.PrefabTag.GetHash() ^ tagsHash) & (Size - 1);
				if (_prefab[slot] != prefabId.PrefabTag || _tagsHash[slot] != tagsHash) {
					_prefab[slot] = prefabId.PrefabTag;
					_tagsHash[slot] = tagsHash;
					_kinds[slot] = DebrisRouter.Kinds(prefabId);
				}
				return _kinds[slot];
			}
		}
	}
}
