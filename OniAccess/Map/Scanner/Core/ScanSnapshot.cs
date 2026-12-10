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

	/// <summary>
	/// Builds a category's lists from the entries the sources found, with a
	/// builder of its own each time. The navigator keeps one builder instead.
	/// </summary>
	public static class ScanSnap {
		/// <summary>The key of the search's one category.</summary>
		public const string SearchKey = "search";

		internal const char Sep = '\u001f';

		/// <summary><see cref="SnapBuilder.Category"/></summary>
		public static SnapCategory Category(ScanTaxonomy taxonomy, ScanCategoryDef def, List<ScanEntry> entries,
				ScanPos origin, IScanGeometry geometry) =>
			new SnapBuilder().Category(taxonomy, def, entries, origin, geometry);

		/// <summary><see cref="SnapBuilder.Custom"/></summary>
		public static SnapCategory Custom(ScanTaxonomy taxonomy, ScanCustomDef def, List<ScanEntry> entries,
				ScanPos origin, IScanGeometry geometry) =>
			new SnapBuilder().Custom(taxonomy, def, entries, origin, geometry);

		/// <summary><see cref="SnapBuilder.Search"/></summary>
		public static SnapCategory Search(ScanTaxonomy taxonomy, string query, List<ScanEntry> entries,
				ScanPos origin, IScanGeometry geometry) =>
			new SnapBuilder().Search(taxonomy, query, entries, origin, geometry);

		public static string KeywordKey(string keyword) => "keyword" + Sep + keyword;
		public static string SelectorKey(string category, string subcategory) => category + Sep + subcategory;
	}

	/// <summary>
	/// Builds a category's lists from the entries the sources found.
	///
	/// Order: instances of an item nearest first, then by place. Items of a
	/// subcategory by rank, then by their nearest instance. Subcategories in the
	/// taxonomy's order, "all" first. Things that are equal in these keep the
	/// order the sources found them in, so the list does not shuffle from one
	/// key to the next.
	///
	/// A key is answered from one walk over the entries: each joins its item,
	/// which counts it and keeps the nearest. Nothing is sorted but the items of
	/// each subcategory, which are few. An item's instances are put in order
	/// only when they are read, so stepping items never sorts instances, and
	/// stepping instances sorts those of one item.
	///
	/// The builder's lists, items and buffers are kept and used again by the
	/// next build: a key allocates next to nothing however much is on the map.
	/// What a build returns is therefore good only until the next one. Nothing
	/// of the game is remembered: every build starts from the entries it is given.
	/// </summary>
	public sealed class SnapBuilder {
		/// <summary>A (category, subcategory) pair entries come under.</summary>
		internal sealed class Part {
			public string Category, Subcategory;
			/// <summary>What items of this part are told apart by, beside their name.</summary>
			public int Group;
			/// <summary>Where its items are listed.</summary>
			public SnapSubcategory Sub;
			public bool Skip;
			/// <summary>Something of it is in the lists.</summary>
			public bool Used;
		}

		// A part by the two string objects of its keys. The keys are constants,
		// so nearly every entry finds its part by reference; a key that is equal
		// but another object gets a reference of its own the first time.
		private struct PartRef {
			public string Category, Subcategory;
			public Part Part;
		}

		private const int MaxPartRefs = 256;

		// An instance while its item is sorted: by distance, then row, then
		// column. An item while its subcategory is: by rank (in Distance), then
		// by its nearest instance (in Y).
		private struct Sortable {
			public int Distance, Y, X;
			public int Index;
		}

		private struct SortableOrder: IComparer<Sortable> {
			public int Compare(Sortable a, Sortable b) {
				if (a.Distance != b.Distance) return a.Distance < b.Distance ? -1 : 1;
				if (a.Y != b.Y) return a.Y < b.Y ? -1 : 1;
				return a.X < b.X ? -1 : a.X > b.X ? 1 : 0;
			}
		}

		private SnapCategory _category;
		private SnapSubcategory _all;
		private List<ScanEntry> _entries;
		private ScanPos _origin;
		private IScanGeometry _geometry;

		private readonly List<SnapSubcategory> _subPool = new List<SnapSubcategory>();
		private int _subsUsed;
		// The items of this build, in the order their first entry was found.
		private readonly List<SnapItem> _items = new List<SnapItem>();
		private int _itemsUsed;
		private readonly List<Part> _parts = new List<Part>();
		private int _partsUsed;
		private readonly List<PartRef> _partRefs = new List<PartRef>();
		private PartRef _lastPart;

		private readonly Dictionary<string, int> _nameIds = new Dictionary<string, int>();
		private const int RecentNames = 1024;
		private readonly string[] _recentName = new string[RecentNames];
		private readonly int[] _recentId = new int[RecentNames];
		// By name id: the first item of that name, and for a search or keyword
		// how well the name matches (NoRank until asked).
		private SnapItem[] _nameHead = new SnapItem[64];
		private int[] _nameRank = new int[64];
		private const int NoRank = int.MinValue;

		// By entry index: its distance, and the next entry of its item.
		private int[] _distance = new int[0];
		private int[] _next = new int[0];

		// The instances of the one item last asked for, in order.
		private SnapItem _sortedItem;
		private Sortable[] _sorted = new Sortable[0];
		private Sortable[] _scratch = new Sortable[0];
		private readonly List<SnapItem> _itemScratch = new List<SnapItem>();

		private readonly Dictionary<string, Func<string>> _categoryLabels = new Dictionary<string, Func<string>>();
		private readonly List<ScanSelector> _selectors = new List<ScanSelector>();

		// ---- the three kinds of list ----

		/// <summary>A category of the taxonomy. Entries of other categories are left
		/// out, and so are those of a hidden subcategory. An entry under a
		/// subcategory the taxonomy does not have gets a subcategory of its own at
		/// the end, spoken as its key.</summary>
		public SnapCategory Category(ScanTaxonomy taxonomy, ScanCategoryDef def, List<ScanEntry> entries,
				ScanPos origin, IScanGeometry geometry) {
			Begin(def.Key, def.Label, entries, origin, geometry);
			_all = NewSub(ScanTaxonomy.All, taxonomy.AllLabel);
			_category.Subcategories.Add(_all);
			foreach (var subDef in def.Subcategories)
				if (!subDef.Hidden) _category.Subcategories.Add(NewSub(subDef.Key, subDef.Label));

			for (int i = 0; i < entries.Count; i++) {
				var entry = entries[i];
				var part = PartOf(entry, out bool isNew);
				if (isNew) PlaceInCategory(part, def);
				if (part.Skip) continue;
				int name = NameId(entry.ItemName);
				var item = FindItem(name, part.Group);
				if (item == null) {
					item = NewItem(name, part, null, entry.Subcategory, entry.ItemName, entry.Rank);
					part.Sub.Items.Add(item);
					_all.Items.Add(item);
					part.Used = true;
				}
				Add(item, i, entry);
			}
			SortItems();
			return _category;
		}

		// Where a part's entries go in a category of the taxonomy.
		private void PlaceInCategory(Part part, ScanCategoryDef def) {
			if (part.Category != def.Key) {
				part.Skip = true;
				return;
			}
			// A named subcategory, by its key; "all" is not one of them.
			for (int i = 1; i < _category.Subcategories.Count; i++) {
				if (_category.Subcategories[i].Key != part.Subcategory) continue;
				part.Sub = _category.Subcategories[i];
				return;
			}
			var subDef = def.FindSub(part.Subcategory);
			if (subDef != null && subDef.Hidden) {
				part.Skip = true;
				return;
			}
			string key = part.Subcategory;
			part.Sub = NewSub(key, () => key);
			_category.Subcategories.Add(part.Sub);
		}

		/// <summary>
		/// One of the player's own categories: "all", then one subcategory per
		/// keyword in the order added, then one per selector in the taxonomy's
		/// order. A keyword holds every entry whose name matches it; an "all"
		/// selector every entry of its category, duplicants included; a named
		/// selector its own subcategory. Within the category one thing is one item
		/// wherever it is listed (an item is its category, subcategory and name),
		/// so "all" lists it once, and the same name under two subcategories (a
		/// wild and a tame critter) stays two items.
		/// </summary>
		public SnapCategory Custom(ScanTaxonomy taxonomy, ScanCustomDef def, List<ScanEntry> entries,
				ScanPos origin, IScanGeometry geometry) {
			Begin(def.Key, () => def.Name, entries, origin, geometry);
			_all = NewSub(ScanTaxonomy.All, taxonomy.AllLabel);
			_category.Subcategories.Add(_all);

			// Every entry joins its item. Which items are listed is decided after,
			// item by item, in the order their first entries were found.
			for (int i = 0; i < entries.Count; i++) {
				var entry = entries[i];
				var part = PartOf(entry, out _);
				int name = NameId(entry.ItemName);
				var item = FindItem(name, part.Group)
					?? NewItem(name, part, entry.Category, entry.Subcategory, entry.ItemName, 0);
				Add(item, i, entry);
			}

			foreach (string keyword in def.Keywords) {
				string word = keyword;
				var sub = NewSub(ScanSnap.KeywordKey(word), () => word);
				_category.Subcategories.Add(sub);
				var matcher = new ScannerSearch.NameMatcher(word);
				for (int i = 0; i < _nameIds.Count; i++) _nameRank[i] = NoRank;
				for (int i = 0; i < _itemsUsed; i++) {
					var item = _items[i];
					int rank = RankOf(item.NameId, item.Name, matcher);
					if (rank < 0) continue;
					Include(item);
					sub.Items.Add(item);
					sub.Ranks.Add(rank);
				}
			}

			foreach (var selector in OrderedSelectors(taxonomy, def.Selectors)) {
				string catKey = selector.Category, subKey = selector.Subcategory;
				bool whole = subKey == ScanTaxonomy.All;
				var sub = NewSub(ScanSnap.SelectorKey(catKey, subKey),
					whole ? (Func<string>)(() => taxonomy.CategoryLabel(catKey)) : () => taxonomy.SubcategoryLabel(catKey, subKey));
				_category.Subcategories.Add(sub);
				for (int i = 0; i < _itemsUsed; i++) {
					var item = _items[i];
					if (item.IdCategory != catKey) continue;
					if (!whole && item.IdSubcategory != subKey) continue;
					Include(item);
					sub.Items.Add(item);
				}
			}
			SortItems();
			return _category;
		}

		// Into "all", the first time a keyword or selector takes the item.
		private void Include(SnapItem item) {
			if (item.Included) return;
			item.Included = true;
			item.Part.Used = true;
			_all.Items.Add(item);
		}

		/// <summary>
		/// The search: every entry whose name matches the query, under one category
		/// whose subcategories are the categories the matches came from, in the
		/// taxonomy's order. Within one of them, things of the same name are one
		/// item (a wild and a tame critter of one species). Items by how well they
		/// matched, then by distance. Null when nothing matches.
		/// </summary>
		public SnapCategory Search(ScanTaxonomy taxonomy, string query, List<ScanEntry> entries,
				ScanPos origin, IScanGeometry geometry) {
			var matcher = new ScannerSearch.NameMatcher(query);
			Begin(ScanSnap.SearchKey, () => query, entries, origin, geometry);
			_all = NewSub(ScanTaxonomy.All, taxonomy.AllLabel);
			_category.Subcategories.Add(_all);
			for (int i = 0; i < entries.Count; i++) {
				var entry = entries[i];
				int name = NameId(entry.ItemName);
				if (RankOf(name, entry.ItemName, matcher) < 0) continue;
				var part = PartOf(entry, out bool isNew);
				if (isNew) PlaceInSearch(part, taxonomy);
				var item = FindItem(name, part.Group);
				if (item == null) {
					item = NewItem(name, part, entry.Category, null, entry.ItemName, _nameRank[name]);
					part.Sub.Items.Add(item);
					_all.Items.Add(item);
				}
				part.Used = true;
				Add(item, i, entry);
			}
			if (_all.Items.Count == 0) return null;
			// The categories in the taxonomy's order; those it does not have stay
			// last, in the order they were found. They are few: an insertion sort.
			var subs = _category.Subcategories;
			for (int i = 2; i < subs.Count; i++) {
				var sub = subs[i];
				int order = OrderOf(taxonomy, sub.Key);
				int j = i;
				for (; j > 1 && OrderOf(taxonomy, subs[j - 1].Key) > order; j--) subs[j] = subs[j - 1];
				subs[j] = sub;
			}
			SortItems();
			return _category;
		}

		// A search's subcategory is a category: every part of one category shares it.
		private void PlaceInSearch(Part part, ScanTaxonomy taxonomy) {
			for (int i = 0; i < _partsUsed; i++) {
				var other = _parts[i];
				if (ReferenceEquals(other, part) || other.Category != part.Category) continue;
				part.Group = other.Group;
				part.Sub = other.Sub;
				return;
			}
			string catKey = part.Category;
			if (!_categoryLabels.TryGetValue(catKey, out var label)) {
				label = () => taxonomy.CategoryLabel(catKey);
				_categoryLabels[catKey] = label;
			}
			part.Sub = NewSub(catKey, label);
			_category.Subcategories.Add(part.Sub);
		}

		/// <summary>A category with nothing in it.</summary>
		public SnapCategory Empty(string key, Func<string> allLabel, ScanPos origin) {
			Begin(key, () => key, null, origin, null);
			_category.Subcategories.Add(NewSub(ScanTaxonomy.All, allLabel));
			return _category;
		}

		/// <summary>The parts of the taxonomy the things in the last lists came from.</summary>
		public void CopyParts(List<KeyValuePair<string, string>> into) {
			for (int i = 0; i < _partsUsed; i++)
				if (_parts[i].Used) into.Add(new KeyValuePair<string, string>(_parts[i].Category, _parts[i].Subcategory));
		}

		// ---- one build ----

		private void Begin(string key, Func<string> label, List<ScanEntry> entries, ScanPos origin, IScanGeometry geometry) {
			if (_category == null) _category = new SnapCategory();
			_category.Key = key;
			_category.Label = label;
			_category.Origin = origin;
			_category.Subcategories.Clear();
			_entries = entries;
			_origin = origin;
			_geometry = geometry;
			_subsUsed = 0;
			_itemsUsed = 0;
			_partsUsed = 0;
			_partRefs.Clear();
			_lastPart = default;
			_nameIds.Clear();
			Array.Clear(_recentName, 0, RecentNames);
			_sortedItem = null;
			int count = entries != null ? entries.Count : 0;
			if (_distance.Length < count) {
				_distance = new int[count];
				_next = new int[count];
			}
		}

		private SnapSubcategory NewSub(string key, Func<string> label) {
			if (_subsUsed == _subPool.Count) _subPool.Add(new SnapSubcategory());
			var sub = _subPool[_subsUsed++];
			sub.Key = key;
			sub.Label = label;
			sub.Items.Clear();
			sub.Ranks.Clear();
			return sub;
		}

		private SnapItem NewItem(int name, Part part, string idCategory, string idSubcategory, string itemName, int rank) {
			if (_itemsUsed == _items.Count) _items.Add(new SnapItem { Builder = this });
			var item = _items[_itemsUsed++];
			item.Name = itemName;
			item.Rank = rank;
			item.Count = 0;
			item.Nearest = null;
			item.NearestDistance = 0;
			item.IdCategory = idCategory;
			item.IdSubcategory = idSubcategory;
			item.Group = part.Group;
			item.Part = part;
			item.NameId = name;
			item.Head = item.Tail = -1;
			item.Included = false;
			item.NextSameName = _nameHead[name];
			_nameHead[name] = item;
			return item;
		}

		private SnapItem FindItem(int name, int group) {
			var item = _nameHead[name];
			while (item != null && item.Group != group) item = item.NextSameName;
			return item;
		}

		// The part an entry comes under; new when this build has not met it yet.
		private Part PartOf(ScanEntry entry, out bool isNew) {
			string category = entry.Category, subcategory = entry.Subcategory;
			isNew = false;
			if (_lastPart.Part != null && ReferenceEquals(category, _lastPart.Category) && ReferenceEquals(subcategory, _lastPart.Subcategory))
				return _lastPart.Part;
			Part part = null;
			for (int i = 0; i < _partRefs.Count; i++) {
				var known = _partRefs[i];
				if (!ReferenceEquals(category, known.Category) || !ReferenceEquals(subcategory, known.Subcategory)) continue;
				part = known.Part;
				break;
			}
			if (part == null) {
				for (int i = 0; i < _partsUsed && part == null; i++)
					if (_parts[i].Category == category && _parts[i].Subcategory == subcategory) part = _parts[i];
				if (part == null) {
					if (_partsUsed == _parts.Count) _parts.Add(new Part());
					part = _parts[_partsUsed++];
					part.Category = category;
					part.Subcategory = subcategory;
					// Its own group, until the list being built says otherwise.
					part.Group = _partsUsed;
					part.Sub = null;
					part.Skip = false;
					part.Used = false;
					isNew = true;
				}
				// Keys made afresh for every entry would fill the list: those are found by value each time.
				if (_partRefs.Count < MaxPartRefs)
					_partRefs.Add(new PartRef { Category = category, Subcategory = subcategory, Part = part });
			}
			_lastPart = new PartRef { Category = category, Subcategory = subcategory, Part = part };
			return part;
		}

		// A name's number in this build. Most entries find it in the small table
		// in front, at a place worked out from the name's length and three of its
		// characters, by the string being the same object or having the same
		// text; the rest, and every name the first time, go through the dictionary.
		private int NameId(string name) {
			// A thing with no name is grouped with the others that have none.
			if (name == null) name = "";
			int length = name.Length;
			int slot = length == 0 ? 0
				: (length ^ (name[0] << 2) ^ (name[length >> 1] << 5) ^ (name[length - 1] << 8)) & (RecentNames - 1);
			string recent = _recentName[slot];
			if (ReferenceEquals(recent, name) || (recent != null && recent.Length == length && string.Equals(recent, name)))
				return _recentId[slot];
			int id = IdOfName(name);
			_recentName[slot] = name;
			_recentId[slot] = id;
			return id;
		}

		private int IdOfName(string name) {
			if (_nameIds.TryGetValue(name, out int id)) return id;
			id = _nameIds.Count;
			_nameIds[name] = id;
			if (id == _nameHead.Length) {
				Array.Resize(ref _nameHead, id * 2);
				Array.Resize(ref _nameRank, id * 2);
			}
			_nameHead[id] = null;
			_nameRank[id] = NoRank;
			return id;
		}

		// How well a name matches, worked out once for each name.
		private int RankOf(int name, string text, ScannerSearch.NameMatcher matcher) {
			int rank = _nameRank[name];
			if (rank != NoRank) return rank;
			rank = matcher.Match(text);
			_nameRank[name] = rank;
			return rank;
		}

		// An entry joins its item: counted, measured, and kept if it is the nearest.
		private void Add(SnapItem item, int index, ScanEntry entry) {
			int distance = _geometry.Distance(_origin, entry.SortPosition);
			_distance[index] = distance;
			_next[index] = -1;
			if (item.Tail < 0) {
				item.Head = index;
				item.Nearest = entry;
				item.NearestDistance = distance;
			} else {
				_next[item.Tail] = index;
				// Nearer, or as near and at an earlier place. Otherwise the first found stays.
				if (distance < item.NearestDistance
						|| (distance == item.NearestDistance && ScanPos.Compare(entry.SortPosition, item.Nearest.SortPosition) < 0)) {
					item.Nearest = entry;
					item.NearestDistance = distance;
				}
			}
			item.Tail = index;
			item.Count++;
		}

		// ---- order ----

		// The items of each subcategory: by rank, then by their nearest instance.
		private void SortItems() {
			ScanProbe.Mark("group", _all.Items.Count);
			var subs = _category.Subcategories;
			for (int s = 0; s < subs.Count; s++) {
				var sub = subs[s];
				var items = sub.Items;
				int count = items.Count;
				if (count < 2) continue;
				Reserve(count);
				bool ranked = sub.Ranks.Count > 0;
				for (int i = 0; i < count; i++)
					_sorted[i] = new Sortable { Distance = ranked ? sub.Ranks[i] : items[i].Rank, Y = items[i].NearestDistance, Index = i };
				var order = StableSort(_sorted, _scratch, count, default(SortableOrder));
				// The items are read at their old places while they are put in their new ones.
				_itemScratch.Clear();
				_itemScratch.AddRange(items);
				for (int i = 0; i < count; i++) items[i] = _itemScratch[order[i].Index];
			}
			_itemScratch.Clear();
			_sortedItem = null;
			ScanProbe.Mark("sort");
		}

		internal SnapInstance InstanceAt(SnapItem item, int index) {
			if (!ReferenceEquals(_sortedItem, item)) SortInstances(item);
			var sorted = _sorted[index];
			return new SnapInstance { Entry = _entries[sorted.Index], Distance = sorted.Distance };
		}

		// One item's instances into order: nearest first, then by place, then as found.
		private void SortInstances(SnapItem item) {
			Reserve(item.Count);
			int count = 0;
			for (int index = item.Head; index >= 0; index = _next[index]) {
				var place = _entries[index].SortPosition;
				_sorted[count++] = new Sortable { Distance = _distance[index], Y = place.Y, X = place.X, Index = index };
			}
			var order = StableSort(_sorted, _scratch, count, default(SortableOrder));
			if (!ReferenceEquals(order, _sorted)) {
				_scratch = _sorted;
				_sorted = order;
			}
			_sortedItem = item;
			ScanProbe.Mark("sort instances", count);
		}

		private void Reserve(int count) {
			if (_sorted.Length >= count) return;
			_sorted = new Sortable[count];
			_scratch = new Sortable[count];
		}

		/// <summary>
		/// A merge sort, which keeps equal things in the order they came in. It
		/// goes back and forth between the two arrays and returns the one the
		/// result ended up in.
		/// </summary>
		internal static T[] StableSort<T, TOrder>(T[] items, T[] scratch, int count, TOrder order) where TOrder : struct, IComparer<T> {
			// Short runs by insertion, then merged pair by pair.
			const int Run = 8;
			for (int start = 0; start < count; start += Run) {
				int end = Math.Min(start + Run, count);
				for (int i = start + 1; i < end; i++) {
					var item = items[i];
					int j = i;
					for (; j > start && order.Compare(items[j - 1], item) > 0; j--) items[j] = items[j - 1];
					items[j] = item;
				}
			}
			for (int width = Run; width < count; width *= 2) {
				for (int start = 0; start < count; start += 2 * width) {
					int middle = Math.Min(start + width, count), end = Math.Min(start + 2 * width, count);
					int left = start, right = middle, to = start;
					while (left < middle && right < end)
						scratch[to++] = order.Compare(items[right], items[left]) < 0 ? items[right++] : items[left++];
					while (left < middle) scratch[to++] = items[left++];
					while (right < end) scratch[to++] = items[right++];
				}
				var other = items;
				items = scratch;
				scratch = other;
			}
			return items;
		}

		private static int OrderOf(ScanTaxonomy taxonomy, string category) {
			int index = taxonomy.IndexOf(category);
			return index >= 0 ? index : int.MaxValue;
		}

		// The selectors in the taxonomy's order: by category, "all" before the
		// named subcategories, unknown keys last and as they were added.
		private List<ScanSelector> OrderedSelectors(ScanTaxonomy taxonomy, List<ScanSelector> selectors) {
			_selectors.Clear();
			foreach (var selector in selectors) {
				int j = _selectors.Count;
				_selectors.Add(selector);
				for (; j > 0 && CompareSelectors(taxonomy, _selectors[j - 1], selector) > 0; j--) _selectors[j] = _selectors[j - 1];
				_selectors[j] = selector;
			}
			return _selectors;
		}

		private static int CompareSelectors(ScanTaxonomy taxonomy, ScanSelector a, ScanSelector b) {
			int c = OrderOf(taxonomy, a.Category).CompareTo(OrderOf(taxonomy, b.Category));
			return c != 0 ? c : SubOrder(taxonomy, a).CompareTo(SubOrder(taxonomy, b));
		}

		// "all" first, then the taxonomy's order, unknown keys last.
		private static int SubOrder(ScanTaxonomy taxonomy, ScanSelector selector) {
			if (selector.Subcategory == ScanTaxonomy.All) return -1;
			var def = taxonomy.Find(selector.Category);
			int index = def != null ? def.IndexOfSub(selector.Subcategory) : -1;
			return index >= 0 ? index : int.MaxValue;
		}
	}
}
