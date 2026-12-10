using System;
using System.Collections.Generic;

namespace OniAccess.Map.Scanner.Core {
	/// <summary>One thing in a list, with its distance from the origin the list was sorted from.</summary>
	public sealed class SnapInstance {
		public ScanEntry Entry;
		public int Distance;
	}

	/// <summary>Things with one name in one subcategory.</summary>
	public sealed class SnapItem {
		/// <summary>The item's identity across rebuilds: its name and where it was grouped.</summary>
		public string Key;
		/// <summary>The name its things were grouped by.</summary>
		public string Name;
		/// <summary>How well the name matched a search or keyword; lower first. 0 elsewhere.</summary>
		public int Rank;
		public List<SnapInstance> Instances = new List<SnapInstance>();
	}

	public sealed class SnapSubcategory {
		public string Key;
		public Func<string> Label;
		public List<SnapItem> Items = new List<SnapItem>();
	}

	/// <summary>
	/// One category as the scanner browses it: "all" first, then the named
	/// subcategories. "All" holds the same item objects as the named
	/// subcategories, so an item is one thing wherever it is listed.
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
	/// Builds a category's lists from the entries the sources found.
	///
	/// Order: instances of an item nearest first, then by place. Items of a
	/// subcategory by rank, then by their nearest instance. Subcategories in the
	/// taxonomy's order, "all" first. The sorts are stable, so things at the same
	/// distance keep the order the sources found them in and the list does not
	/// shuffle from one key to the next.
	/// </summary>
	public static class ScanSnap {
		/// <summary>The key of the search's one category.</summary>
		public const string SearchKey = "search";

		private const char Sep = '\u001f';

		/// <summary>A category of the taxonomy. Entries of other categories are left
		/// out, and so are those of a hidden subcategory. An entry under a
		/// subcategory the taxonomy does not have gets a subcategory of its own at
		/// the end, spoken as its key.</summary>
		public static SnapCategory Category(ScanTaxonomy taxonomy, ScanCategoryDef def, List<ScanEntry> entries,
				ScanPos origin, IScanGeometry geometry) {
			var category = new SnapCategory { Key = def.Key, Label = def.Label, Origin = origin };
			var all = NewSub(ScanTaxonomy.All, taxonomy.AllLabel);
			category.Subcategories.Add(all);
			var subs = new Dictionary<string, SnapSubcategory>();
			foreach (var subDef in def.Subcategories) {
				if (subDef.Hidden) continue;
				var sub = NewSub(subDef.Key, subDef.Label);
				subs[subDef.Key] = sub;
				category.Subcategories.Add(sub);
			}
			var items = new Dictionary<(string, string), SnapItem>();
			foreach (var entry in entries) {
				if (entry.Category != def.Key) continue;
				if (!subs.TryGetValue(entry.Subcategory, out var sub)) {
					var subDef = def.FindSub(entry.Subcategory);
					if (subDef != null && subDef.Hidden) continue;
					string key = entry.Subcategory;
					sub = NewSub(key, () => key);
					subs[key] = sub;
					category.Subcategories.Add(sub);
				}
				// The joined key is made once per item, not per entry.
				if (!items.TryGetValue((entry.Subcategory, entry.ItemName), out var item)) {
					item = new SnapItem { Key = entry.Subcategory + Sep + entry.ItemName, Name = entry.ItemName, Rank = entry.Rank };
					items[(entry.Subcategory, entry.ItemName)] = item;
					sub.Items.Add(item);
					all.Items.Add(item);
				}
				item.Instances.Add(Instance(entry, origin, geometry));
			}
			Sort(category, null);
			return category;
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
		public static SnapCategory Custom(ScanTaxonomy taxonomy, ScanCustomDef def, List<ScanEntry> entries,
				ScanPos origin, IScanGeometry geometry) {
			var category = new SnapCategory { Key = def.Key, Label = () => def.Name, Origin = origin };
			var all = NewSub(ScanTaxonomy.All, taxonomy.AllLabel);
			category.Subcategories.Add(all);
			var pool = new Dictionary<(string, string, string), SnapItem>();
			var placed = new HashSet<ScanEntry>();
			var ranks = new Dictionary<SnapSubcategory, Dictionary<SnapItem, int>>();

			foreach (string keyword in def.Keywords) {
				string word = keyword;
				var sub = NewSub(KeywordKey(word), () => word);
				category.Subcategories.Add(sub);
				var matcher = new ScannerSearch.NameMatcher(word);
				var rankOf = new Dictionary<SnapItem, int>();
				ranks[sub] = rankOf;
				var plain = new Dictionary<string, int>();
				foreach (var entry in entries) {
					if (!plain.TryGetValue(entry.ItemName, out int rank)) {
						rank = matcher.Match(entry.ItemName);
						plain[entry.ItemName] = rank;
					}
					if (rank < 0) continue;
					var item = Pooled(pool, placed, entry, all);
					if (!rankOf.ContainsKey(item)) {
						rankOf[item] = rank;
						sub.Items.Add(item);
					}
				}
			}

			foreach (var selector in OrderedSelectors(taxonomy, def.Selectors)) {
				string catKey = selector.Category, subKey = selector.Subcategory;
				bool whole = subKey == ScanTaxonomy.All;
				var sub = NewSub(SelectorKey(catKey, subKey),
					whole ? (Func<string>)(() => taxonomy.CategoryLabel(catKey)) : () => taxonomy.SubcategoryLabel(catKey, subKey));
				category.Subcategories.Add(sub);
				var listed = new HashSet<SnapItem>();
				foreach (var entry in entries) {
					if (entry.Category != catKey) continue;
					if (!whole && entry.Subcategory != subKey) continue;
					var item = Pooled(pool, placed, entry, all);
					if (listed.Add(item)) sub.Items.Add(item);
				}
			}

			// Each entry was placed in its pooled item once, by the first part that matched it.
			foreach (var item in all.Items)
				for (int i = 0; i < item.Instances.Count; i++)
					item.Instances[i].Distance = geometry.Distance(origin, item.Instances[i].Entry.SortPosition);
			Sort(category, ranks);
			return category;
		}

		/// <summary>
		/// The search: every entry whose name matches the query, under one category
		/// whose subcategories are the categories the matches came from, in the
		/// taxonomy's order. Within one of them, things of the same name are one
		/// item (a wild and a tame critter of one species). Items by how well they
		/// matched, then by distance. Null when nothing matches.
		/// </summary>
		public static SnapCategory Search(ScanTaxonomy taxonomy, string query, List<ScanEntry> entries,
				ScanPos origin, IScanGeometry geometry) {
			var matcher = new ScannerSearch.NameMatcher(query);
			var category = new SnapCategory { Key = SearchKey, Label = () => query, Origin = origin };
			var all = NewSub(ScanTaxonomy.All, taxonomy.AllLabel);
			var subs = new Dictionary<string, SnapSubcategory>();
			var items = new Dictionary<(string, string), SnapItem>();
			var rankOfName = new Dictionary<string, int>();
			foreach (var entry in entries) {
				if (!rankOfName.TryGetValue(entry.ItemName, out int rank)) {
					rank = matcher.Match(entry.ItemName);
					rankOfName[entry.ItemName] = rank;
				}
				if (rank < 0) continue;
				if (!subs.TryGetValue(entry.Category, out var sub)) {
					string catKey = entry.Category;
					sub = NewSub(catKey, () => taxonomy.CategoryLabel(catKey));
					subs[catKey] = sub;
				}
				if (!items.TryGetValue((entry.Category, entry.ItemName), out var item)) {
					item = new SnapItem { Key = entry.Category + Sep + entry.ItemName, Name = entry.ItemName, Rank = rank };
					items[(entry.Category, entry.ItemName)] = item;
					sub.Items.Add(item);
					all.Items.Add(item);
				}
				item.Instances.Add(Instance(entry, origin, geometry));
			}
			if (all.Items.Count == 0) return null;
			category.Subcategories.Add(all);
			var named = new List<SnapSubcategory>(subs.Values);
			StableSort(named, (a, b) => OrderOf(taxonomy, a.Key).CompareTo(OrderOf(taxonomy, b.Key)));
			category.Subcategories.AddRange(named);
			Sort(category, null);
			return category;
		}

		public static string KeywordKey(string keyword) => "keyword" + Sep + keyword;
		public static string SelectorKey(string category, string subcategory) => category + Sep + subcategory;

		private static int OrderOf(ScanTaxonomy taxonomy, string category) {
			int index = taxonomy.IndexOf(category);
			return index >= 0 ? index : int.MaxValue;
		}

		private static SnapSubcategory NewSub(string key, Func<string> label) => new SnapSubcategory { Key = key, Label = label };

		private static SnapInstance Instance(ScanEntry entry, ScanPos origin, IScanGeometry geometry) =>
			new SnapInstance { Entry = entry, Distance = geometry.Distance(origin, entry.SortPosition) };

		// A custom category's item for an entry, made the first time and put into
		// "all" then. The entry joins its item once, whichever part found it first.
		private static SnapItem Pooled(Dictionary<(string, string, string), SnapItem> pool, HashSet<ScanEntry> placed, ScanEntry entry, SnapSubcategory all) {
			var key = (entry.Category, entry.Subcategory, entry.ItemName);
			if (!pool.TryGetValue(key, out var item)) {
				item = new SnapItem { Key = entry.Category + Sep + entry.Subcategory + Sep + entry.ItemName, Name = entry.ItemName };
				pool[key] = item;
				all.Items.Add(item);
			}
			if (placed.Add(entry)) item.Instances.Add(new SnapInstance { Entry = entry });
			return item;
		}

		private static List<ScanSelector> OrderedSelectors(ScanTaxonomy taxonomy, List<ScanSelector> selectors) {
			var copy = new List<ScanSelector>(selectors);
			StableSort(copy, (a, b) => {
				int c = OrderOf(taxonomy, a.Category).CompareTo(OrderOf(taxonomy, b.Category));
				if (c != 0) return c;
				return SubOrder(taxonomy, a).CompareTo(SubOrder(taxonomy, b));
			});
			return copy;
		}

		// "all" first, then the taxonomy's order, unknown keys last.
		private static int SubOrder(ScanTaxonomy taxonomy, ScanSelector selector) {
			if (selector.Subcategory == ScanTaxonomy.All) return -1;
			var def = taxonomy.Find(selector.Category);
			int index = def != null ? def.IndexOfSub(selector.Subcategory) : -1;
			return index >= 0 ? index : int.MaxValue;
		}

		/// <summary>The order of instances: nearest first, then by place.</summary>
		public static int CompareInstances(SnapInstance a, SnapInstance b) {
			if (a.Distance != b.Distance) return a.Distance.CompareTo(b.Distance);
			return ScanPos.Compare(a.Entry.SortPosition, b.Entry.SortPosition);
		}

		private static void Sort(SnapCategory category, Dictionary<SnapSubcategory, Dictionary<SnapItem, int>> ranks) {
			ScanProbe.Mark("group", category.Subcategories.Count > 0 ? category.Subcategories[0].Items.Count : 0);
			var sorted = new HashSet<SnapItem>();
			foreach (var sub in category.Subcategories) {
				foreach (var item in sub.Items)
					if (sorted.Add(item)) StableSort(item.Instances, CompareInstances);
				Dictionary<SnapItem, int> rankOf = null;
				if (ranks != null) ranks.TryGetValue(sub, out rankOf);
				StableSort(sub.Items, (a, b) => {
					int ra = rankOf != null ? rankOf[a] : a.Rank;
					int rb = rankOf != null ? rankOf[b] : b.Rank;
					if (ra != rb) return ra.CompareTo(rb);
					return a.Instances[0].Distance.CompareTo(b.Instances[0].Distance);
				});
			}
			ScanProbe.Mark("sort");
		}

		/// <summary>List.Sort is not stable; this is, so equal things keep their order.</summary>
		internal static void StableSort<T>(List<T> list, Comparison<T> compare) {
			if (list.Count < 2) return;
			var indexed = new List<KeyValuePair<int, T>>(list.Count);
			for (int i = 0; i < list.Count; i++) indexed.Add(new KeyValuePair<int, T>(i, list[i]));
			indexed.Sort((a, b) => {
				int result = compare(a.Value, b.Value);
				return result != 0 ? result : a.Key.CompareTo(b.Key);
			});
			for (int i = 0; i < list.Count; i++) list[i] = indexed[i].Value;
		}
	}
}
