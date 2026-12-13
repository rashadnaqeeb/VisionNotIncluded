using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OniAccess.Handlers.Tiles.Scanner;
using OniAccess.Handlers.Tiles.Scanner.Core;
using Xunit;
using C = OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy.Categories;
using S = OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy.Subcategories;

namespace OniAccess.Tests.Scanner {
	/// <summary>
	/// The order of the scanner's lists, against the plain way of building them:
	/// every entry grouped, then everything sorted with a stable sort. The
	/// builder groups in one walk, sorts instances only when they are read and
	/// uses its lists again for the next build; over many random maps it must
	/// give the same subcategories, items and instances in the same order.
	/// </summary>
	public class ScanOrderTests {
		private readonly ScanTaxonomy _taxonomy = ScannerTaxonomy.Build();
		private readonly FakeGeometry _geometry = new FakeGeometry();

		private static readonly (string Category, string Sub)[] Parts = {
			(C.Solids, S.Ores), (C.Solids, S.Stone), (C.Solids, S.Tiles), (C.Liquids, S.Waters),
			(C.Life, S.Duplicants), (C.Life, S.TameCritters), (C.Life, S.WildCritters),
			(C.Debris, S.Food), (C.Solids, "Unheard Of"), (C.Solids, "Another Unknown"), ("No Such Category", "x"),
		};

		private static readonly string[] Names = {
			"Iron Ore", "Gold Amalgam", "Granite", "Water", "Hatch", "Meal Lice", "Stone Hatch", "Tile", "Oré", "Sand",
		};

		// Few places, so that many things are as far as each other and at the same place.
		private static List<ScanEntry> RandomEntries(Random random, int count) {
			var entries = new List<ScanEntry>();
			for (int i = 0; i < count; i++) {
				var part = Parts[random.Next(Parts.Length)];
				// A key that is equal to the constant but another string object, now and then.
				string category = random.Next(5) == 0 ? new string(part.Category.ToCharArray()) : part.Category;
				var entry = new ScanEntry {
					Category = category, Subcategory = part.Sub, ItemName = new string(Names[random.Next(Names.Length)].ToCharArray()),
					Key = new ScanKey("thing", i), Rank = random.Next(4) == 0 ? random.Next(3) : 0,
					Position = new ScanPos(random.Next(-3, 4), random.Next(-3, 4)),
					SortPosition = new ScanPos(random.Next(-3, 4), random.Next(-3, 4)),
				};
				entries.Add(entry);
			}
			return entries;
		}

		// ---- the plain way ----

		private sealed class PlainItem {
			public string Id, Name;
			public int Rank;
			public List<ScanEntry> Instances = new List<ScanEntry>();
		}

		private sealed class PlainSub {
			public string Key;
			public List<PlainItem> Items = new List<PlainItem>();
			public Dictionary<PlainItem, int> Ranks;
		}

		private int Distance(ScanEntry entry, ScanPos origin) => _geometry.Distance(origin, entry.SortPosition);

		private string Finish(List<PlainSub> subs, ScanPos origin) {
			foreach (var item in subs.SelectMany(s => s.Items).Distinct())
				item.Instances = item.Instances.OrderBy(e => Distance(e, origin)).ThenBy(e => e.SortPosition.Y).ThenBy(e => e.SortPosition.X).ToList();
			var text = new StringBuilder();
			foreach (var sub in subs) {
				text.Append('[').Append(sub.Key).Append(']');
				var items = sub.Items.OrderBy(i => sub.Ranks != null ? sub.Ranks[i] : i.Rank).ThenBy(i => Distance(i.Instances[0], origin));
				foreach (var item in items) {
					text.Append(' ').Append(item.Id).Append('#').Append(item.Rank).Append(':');
					foreach (var entry in item.Instances) text.Append(entry.Key.A).Append('@').Append(Distance(entry, origin)).Append(',');
				}
				text.Append('\n');
			}
			return text.ToString();
		}

		private string PlainCategory(ScanCategoryDef def, List<ScanEntry> entries, ScanPos origin) {
			var all = new PlainSub { Key = ScanTaxonomy.All };
			var subs = new List<PlainSub> { all };
			foreach (var subDef in def.Subcategories)
				if (!subDef.Hidden) subs.Add(new PlainSub { Key = subDef.Key });
			var items = new Dictionary<string, PlainItem>();
			foreach (var entry in entries) {
				if (entry.Category != def.Key) continue;
				var sub = subs.Skip(1).FirstOrDefault(s => s.Key == entry.Subcategory);
				if (sub == null) {
					var subDef = def.FindSub(entry.Subcategory);
					if (subDef != null && subDef.Hidden) continue;
					sub = new PlainSub { Key = entry.Subcategory };
					subs.Add(sub);
				}
				string id = entry.Subcategory + "\u001f" + entry.ItemName;
				if (!items.TryGetValue(id, out var item)) {
					item = new PlainItem { Id = id, Name = entry.ItemName, Rank = entry.Rank };
					items[id] = item;
					sub.Items.Add(item);
					all.Items.Add(item);
				}
				item.Instances.Add(entry);
			}
			return Finish(subs, origin);
		}

		private string PlainSearch(string query, List<ScanEntry> entries, ScanPos origin) {
			var matcher = new ScannerSearch.NameMatcher(query);
			var all = new PlainSub { Key = ScanTaxonomy.All };
			var named = new List<PlainSub>();
			var items = new Dictionary<string, PlainItem>();
			foreach (var entry in entries) {
				int rank = matcher.Match(entry.ItemName);
				if (rank < 0) continue;
				var sub = named.FirstOrDefault(s => s.Key == entry.Category);
				if (sub == null) {
					sub = new PlainSub { Key = entry.Category };
					named.Add(sub);
				}
				string id = entry.Category + "\u001f" + entry.ItemName;
				if (!items.TryGetValue(id, out var item)) {
					item = new PlainItem { Id = id, Name = entry.ItemName, Rank = rank };
					items[id] = item;
					sub.Items.Add(item);
					all.Items.Add(item);
				}
				item.Instances.Add(entry);
			}
			if (all.Items.Count == 0) return null;
			var subs = new List<PlainSub> { all };
			subs.AddRange(named.OrderBy(s => _taxonomy.IndexOf(s.Key) >= 0 ? _taxonomy.IndexOf(s.Key) : int.MaxValue));
			return Finish(subs, origin);
		}

		private string PlainCustom(ScanCustomDef def, List<ScanEntry> entries, ScanPos origin) {
			var all = new PlainSub { Key = ScanTaxonomy.All };
			var subs = new List<PlainSub> { all };
			var pool = new Dictionary<string, PlainItem>();
			var placed = new HashSet<ScanEntry>();
			PlainItem Pooled(ScanEntry entry) {
				string id = entry.Category + "\u001f" + entry.Subcategory + "\u001f" + entry.ItemName;
				if (!pool.TryGetValue(id, out var item)) {
					item = new PlainItem { Id = id, Name = entry.ItemName };
					pool[id] = item;
					all.Items.Add(item);
				}
				if (placed.Add(entry)) item.Instances.Add(entry);
				return item;
			}
			foreach (string keyword in def.Keywords) {
				var sub = new PlainSub { Key = ScanSnap.KeywordKey(keyword), Ranks = new Dictionary<PlainItem, int>() };
				subs.Add(sub);
				var matcher = new ScannerSearch.NameMatcher(keyword);
				foreach (var entry in entries) {
					int rank = matcher.Match(entry.ItemName);
					if (rank < 0) continue;
					var item = Pooled(entry);
					if (sub.Ranks.ContainsKey(item)) continue;
					sub.Ranks[item] = rank;
					sub.Items.Add(item);
				}
			}
			int Order(string category) => _taxonomy.IndexOf(category) >= 0 ? _taxonomy.IndexOf(category) : int.MaxValue;
			int SubOrder(ScanSelector s) {
				if (s.Subcategory == ScanTaxonomy.All) return -1;
				int index = _taxonomy.Find(s.Category)?.IndexOfSub(s.Subcategory) ?? -1;
				return index >= 0 ? index : int.MaxValue;
			}
			foreach (var selector in def.Selectors.OrderBy(s => Order(s.Category)).ThenBy(SubOrder)) {
				var sub = new PlainSub { Key = ScanSnap.SelectorKey(selector.Category, selector.Subcategory) };
				subs.Add(sub);
				foreach (var entry in entries) {
					if (entry.Category != selector.Category) continue;
					if (selector.Subcategory != ScanTaxonomy.All && entry.Subcategory != selector.Subcategory) continue;
					var item = Pooled(entry);
					if (!sub.Items.Contains(item)) sub.Items.Add(item);
				}
			}
			return Finish(subs, origin);
		}

		// ---- the builder's lists, written the same way ----

		private static string Written(SnapCategory category) {
			if (category == null) return null;
			var text = new StringBuilder();
			foreach (var sub in category.Subcategories) {
				text.Append('[').Append(sub.Key).Append(']');
				foreach (var item in sub.Items) {
					text.Append(' ').Append(item.Id).Append('#').Append(item.Rank).Append(':');
					Assert.Same(item.Nearest, item.Instances[0].Entry);
					Assert.Equal(item.Count, item.Instances.Count);
					foreach (var instance in item.Instances) text.Append(instance.Entry.Key.A).Append('@').Append(instance.Distance).Append(',');
				}
				text.Append('\n');
			}
			return text.ToString();
		}

		[Fact]
		public void EveryKindOfListIsInTheOrderOfThePlainWayOverRandomMaps() {
			var random = new Random(20261210);
			// One builder for every build, as the navigator has: what a build left
			// behind must not show in the next.
			var builder = new SnapBuilder();
			string[] queries = { "ore", "hatch", "a", "meal", "nothing at all" };
			for (int round = 0; round < 300; round++) {
				var entries = RandomEntries(random, random.Next(0, 120));
				var origin = new ScanPos(random.Next(-3, 4), random.Next(-3, 4));

				foreach (string key in new[] { C.Solids, C.Life, C.Debris }) {
					var def = _taxonomy.Find(key);
					Assert.Equal(PlainCategory(def, entries, origin), Written(builder.Category(_taxonomy, def, entries, origin, _geometry)));
				}

				string query = queries[random.Next(queries.Length)];
				Assert.Equal(PlainSearch(query, entries, origin), Written(builder.Search(_taxonomy, query, entries, origin, _geometry)));

				var custom = new ScanCustomDef { Key = "custom:x", Name = "Mine" };
				for (int k = random.Next(3); k > 0; k--) custom.Keywords.Add(queries[random.Next(queries.Length)]);
				for (int s = random.Next(4); s > 0; s--) {
					var part = Parts[random.Next(Parts.Length)];
					custom.Selectors.Add(new ScanSelector { Category = part.Category, Subcategory = random.Next(2) == 0 ? ScanTaxonomy.All : part.Sub });
				}
				Assert.Equal(PlainCustom(custom, entries, origin), Written(builder.Custom(_taxonomy, custom, entries, origin, _geometry)));
			}
		}

		[Fact]
		public void TheNearestIsKnownWithoutReadingTheInstancesAndIsTheFirstOfThem() {
			var entries = new List<ScanEntry>();
			// As far as each other: the earlier row wins, then the earlier column, then the first found.
			foreach (var (x, y) in new[] { (2, 1), (1, 2), (3, 0), (3, 0), (0, 3) })
				entries.Add(new ScanEntry { Category = C.Solids, Subcategory = S.Ores, ItemName = "Iron", Key = new ScanKey("k", entries.Count) }.At(new ScanPos(x, y)));
			var view = new SnapBuilder().Category(_taxonomy, _taxonomy.Find(C.Solids), entries, default, _geometry);
			var item = view.Subcategories[0].Items[0];
			Assert.Same(entries[2], item.Nearest);
			Assert.Equal(new List<long> { 2, 3, 0, 1, 4 }, item.Instances.Select(i => i.Entry.Key.A).ToList());
		}

		[Fact]
		public void AnEntryTakenAgainForTheNextScanIsBlank() {
			var pool = new ScanEntryPool();
			var first = pool.Take();
			first.Source = new FakeSource();
			first.Category = C.Solids;
			first.Subcategory = S.Ores;
			first.ItemName = "Iron";
			first.Key = new ScanKey("k", 1, 2, "d");
			first.At(new ScanPos(3, 4));
			first.Rank = 5;
			first.Count = 12;
			first.Data = this;
			first.Tag = 7;
			Assert.NotSame(first, pool.Take());

			pool.Reset();
			var again = pool.Take();
			Assert.Same(first, again);
			Assert.Null(again.Source);
			Assert.Null(again.Category);
			Assert.Null(again.Subcategory);
			Assert.Null(again.ItemName);
			Assert.Equal(default(ScanKey), again.Key);
			Assert.Equal(default(ScanPos), again.Position);
			Assert.Equal(default(ScanPos), again.SortPosition);
			Assert.Equal(0, again.Rank);
			Assert.Equal(1, again.Count);
			Assert.Null(again.Data);
			Assert.Equal(0, again.Tag);
		}

		[Fact]
		public void AStableSortKeepsEqualThingsAsTheyCameAtEveryLength() {
			var random = new Random(7);
			for (int count = 0; count < 200; count++) {
				var items = new KeyValuePair<int, int>[count];
				for (int i = 0; i < count; i++) items[i] = new KeyValuePair<int, int>(random.Next(count / 3 + 1), i);
				var expected = items.OrderBy(p => p.Key).ToArray();
				var sorted = SnapBuilder.StableSort(items, new KeyValuePair<int, int>[count], count, default(ByKey));
				Assert.Equal(expected.ToList(), sorted.Take(count).ToList());
			}
		}

		private struct ByKey: IComparer<KeyValuePair<int, int>> {
			public int Compare(KeyValuePair<int, int> a, KeyValuePair<int, int> b) => a.Key.CompareTo(b.Key);
		}
	}
}
