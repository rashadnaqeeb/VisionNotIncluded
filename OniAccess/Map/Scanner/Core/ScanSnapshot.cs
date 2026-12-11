using System;
using System.Collections;
using System.Collections.Generic;

namespace OniAccess.Map.Scanner.Core {
	/// <summary>One thing in a list, with its distance from the origin the list was sorted from.</summary>
	public struct SnapInstance {
		public ScanEntry Entry;
		public int Distance;
	}

	/// <summary>What an item is across rebuilds: its name and where it was
	/// grouped (in a category, its subcategory; in a search, its category; in a
	/// category of the player's, both).</summary>
	public readonly struct SnapItemId: IEquatable<SnapItemId> {
		public readonly string Category;
		public readonly string Subcategory;
		public readonly string Name;

		public SnapItemId(string category, string subcategory, string name) {
			Category = category;
			Subcategory = subcategory;
			Name = name;
		}

		public bool Equals(SnapItemId other) => Name == other.Name && Subcategory == other.Subcategory && Category == other.Category;
		public override bool Equals(object obj) => obj is SnapItemId other && Equals(other);
		public override int GetHashCode() => Name?.GetHashCode() ?? 0;

		public override string ToString() =>
			(Category != null ? Category + ScanSnap.Sep : "") + (Subcategory != null ? Subcategory + ScanSnap.Sep : "") + Name;
	}

	/// <summary>
	/// Things with one name in one subcategory. It knows how many there are and
	/// which is nearest as soon as the list is built; the order of the rest is
	/// worked out only when it is asked for (<see cref="Instances"/>), which is
	/// when the player steps through this item's instances.
	/// </summary>
	public sealed class SnapItem {
		/// <summary>The name its things were grouped by.</summary>
		public string Name;
		/// <summary>How well the name matched a search; the item's own order
		/// elsewhere. Lower first.</summary>
		public int Rank;
		/// <summary>How many things it has.</summary>
		public int Count;
		/// <summary>The first of its instances: the nearest to the origin.</summary>
		public ScanEntry Nearest;
		public int NearestDistance;

		internal SnapBuilder Builder;
		internal string IdCategory, IdSubcategory;
		internal int Group, NameId;
		internal SnapItem NextSameName;
		// Its entries in the order the sources found them, chained by index.
		internal int Head, Tail;
		internal bool Included;
		internal SnapBuilder.Part Part;

		/// <summary>The item's identity across rebuilds.</summary>
		public SnapItemId Id => new SnapItemId(IdCategory, IdSubcategory, Name);

		/// <summary>Its things, nearest first, then by place. The first read after a
		/// rebuild sorts them; <see cref="Count"/> and <see cref="Nearest"/> do not.</summary>
		public SnapInstances Instances => new SnapInstances(this);

		/// <summary>The entry at a place in <see cref="Instances"/>. The first needs no sorting.</summary>
		public ScanEntry EntryAt(int index) => index == 0 ? Nearest : Instances[index].Entry;
	}

	/// <summary>An item's things in order: a view of the list the builder holds,
	/// good until the next key rebuilds it.</summary>
	public readonly struct SnapInstances: IReadOnlyList<SnapInstance> {
		private readonly SnapItem _item;

		internal SnapInstances(SnapItem item) {
			_item = item;
		}

		public int Count => _item.Count;

		public SnapInstance this[int index] {
			get {
				if (index < 0 || index >= _item.Count) throw new ArgumentOutOfRangeException(nameof(index));
				return _item.Builder.InstanceAt(_item, index);
			}
		}

		public IEnumerator<SnapInstance> GetEnumerator() {
			for (int i = 0; i < _item.Count; i++) yield return this[i];
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	public sealed class SnapSubcategory {
		public string Key;
		public Func<string> Label;
		public List<SnapItem> Items = new List<SnapItem>();
		// For a keyword of a category of the player's: how well each item
		// matched it, beside Items until they are sorted.
		internal readonly List<int> Ranks = new List<int>();
	}

	/// <summary>
	/// One category as the scanner browses it: "all" first, then the named
	/// subcategories. "All" holds the same item objects as the named
	/// subcategories, so an item is one thing wherever it is listed.
	///
	/// It is its builder's and is good until that builder's next build: the
	/// navigator builds the lists again on every key and uses these objects again.
	/// </summary>
	public sealed class SnapCategory {
		public string Key;
		public Func<string> Label;
		/// <summary>The place the lists are sorted from.</summary>
		public ScanPos Origin;
		public List<SnapSubcategory> Subcategories = new List<SnapSubcategory>();

		/// <summary>"All" holds every item of the category, so it alone says whether there is anything.</summary>
		public bool HasItems => Subcategories.Count > 0 && Subcategories[0].Items.Count > 0;

		public int IndexOfSub(string key) {
			for (int i = 0; i < Subcategories.Count; i++)
				if (Subcategories[i].Key == key) return i;
			return -1;
		}
	}

	/// <summary>The keys of the lists the taxonomy does not name.</summary>
	public static class ScanSnap {
		/// <summary>The key of the search's one category.</summary>
		public const string SearchKey = "search";

		internal const char Sep = '\u001f';

		/// <summary><see cref="SnapBuilder.Category"/>, with a builder of its own: for the cluster map's tests.</summary>
		public static SnapCategory Category(ScanTaxonomy taxonomy, ScanCategoryDef def, List<ScanEntry> entries,
				ScanPos origin, IScanGeometry geometry) =>
			new SnapBuilder().Category(taxonomy, def, entries, origin, geometry);

		public static string KeywordKey(string keyword) => "keyword" + Sep + keyword;
		public static string SelectorKey(string category, string subcategory) => category + Sep + subcategory;
	}
}
