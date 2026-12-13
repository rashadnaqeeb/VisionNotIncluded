#if DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using OniAccess.Handlers.Tiles.Scanner.Core;
using OniAccess.Handlers.Tiles.Scanner.Sources;

namespace OniAccess.Handlers.Tiles.Scanner {
	/// <summary>
	/// The tester's measurements of the scanner in the running game, called
	/// through the dev server's <c>/eval</c>. A Release build has none of it.
	///
	/// The scanner itself is not instrumented: <see cref="Profile"/> runs a
	/// navigator of its own over the same sources, each wrapped in one that
	/// times it. <c>scripts/scan-bench.sh</c> measures the navigator, the lists
	/// and the floods with no game.
	/// </summary>
	public static class ScanProfiler {
		// A source with a stopwatch: what its scans took since the last reset.
		private sealed class TimedSource: IScanSource {
			private readonly IScanSource _source;
			public double Milliseconds;
			public long Bytes;
			public int Entries;

			public TimedSource(IScanSource source) {
				_source = source;
			}

			public string Name => _source.Name;
			public bool Produces(string category) => _source.Produces(category);

			public void Scan(ScanRequest request, List<ScanEntry> into) {
				int entries = into.Count;
				long bytes = GC.GetTotalMemory(false);
				var watch = Stopwatch.StartNew();
				_source.Scan(request, into);
				Milliseconds += watch.Elapsed.TotalMilliseconds;
				Bytes += GC.GetTotalMemory(false) - bytes;
				Entries += into.Count - entries;
			}

			public void Reset() {
				Milliseconds = 0;
				Bytes = 0;
				Entries = 0;
			}

			// The navigator asks an entry's own source, which is the one wrapped.
			public string FormatName(ScanEntry entry) => _source.FormatName(entry);
			public string FormatDetail(ScanEntry entry) => _source.FormatDetail(entry);
			public bool Covers(ScanEntry entry, ScanPos position) => _source.Covers(entry, position);
		}

		// One key's cost. Bytes are unknown (null) when a collection ran in it.
		private struct Cost {
			public double Milliseconds;
			public long? Bytes;
			public string Report;
		}

		private static Cost Time(List<TimedSource> sources, System.Action key) {
			foreach (var source in sources) source.Reset();
			int collections = GC.CollectionCount(0);
			long before = GC.GetTotalMemory(false);
			var watch = Stopwatch.StartNew();
			key();
			double ms = watch.Elapsed.TotalMilliseconds;
			long bytes = GC.GetTotalMemory(false) - before;
			bool collected = GC.CollectionCount(0) != collections;
			var cost = new Cost { Milliseconds = ms, Bytes = collected ? (long?)null : bytes };
			var text = new StringBuilder(ms.ToString("0.00") + " ms, " + Size(cost.Bytes) + ":");
			double rest = ms;
			foreach (var source in sources) {
				if (source.Milliseconds == 0) continue;
				rest -= source.Milliseconds;
				text.Append(' ').Append(source.Name).Append(' ').Append(source.Milliseconds.ToString("0.00")).Append(" ms ")
					.Append(source.Bytes / 1024).Append(" KB /").Append(source.Entries).Append(',');
			}
			cost.Report = text.Append(" lists and line ").Append(rest.ToString("0.00")).Append(" ms").ToString();
			return cost;
		}

		private static string Size(long? bytes) => bytes.HasValue ? bytes.Value / 1024 + " KB" : "a collection ran";

		/// <summary>
		/// Walk every category with the category key, and in each time
		/// <paramref name="steps"/> item keys, an instance key and a subcategory
		/// key; then a search for <paramref name="query"/> and its item keys.
		/// Nothing is spoken and the cursor does not move (with auto-move off).
		/// Per key: its time, what it allocated, each source's scan, and the rest
		/// (the lists and the spoken line); for the item key, the median of the
		/// steps and the parts of the last. The walk is made twice and the second
		/// reported, when the buffers are as large as they get.
		/// </summary>
		public static string Profile(int steps, string query = "wire") {
			var nav = new ScanNav(ScannerSources.Taxonomy, new TileGeometry(), new TileScanner.Host());
			var sources = new List<TimedSource>();
			foreach (var source in ScannerSources.Create()) {
				var timed = new TimedSource(source);
				sources.Add(timed);
				nav.AddSource(timed);
			}
			Walk(nav, sources, steps, query);
			return string.Join("\n", Walk(nav, sources, steps, query));
		}

		private static List<string> Walk(ScanNav nav, List<TimedSource> sources, int steps, string query) {
			var lines = new List<string>();
			void Key(string name, System.Action key) {
				string report = Time(sources, key).Report;
				lines.Add(nav.CategoryKey + " " + name + ": " + report);
			}
			nav.Reset();
			var seen = new HashSet<string>();
			for (int c = 0; c < 40; c++) {
				ScanAnswer landed = null;
				string report = Time(sources, () => landed = nav.CycleCategory(1)).Report;
				if (landed.Refused || !seen.Add(nav.CategoryKey)) break;
				lines.Add(nav.CategoryKey + " category: " + report);
				lines.Add(nav.CategoryKey + " item: " + Steps(nav, sources, steps));
				Key("instance", () => nav.CycleInstance(1));
				Key("subcategory", () => nav.CycleSubcategory(1));
				Key("item in subcategory", () => nav.CycleItem(1));
			}
			ScanAnswer found = null;
			lines.Add("search '" + query + "': " + Time(sources, () => found = nav.Search(query)).Report);
			if (!found.Refused) lines.Add("search item: " + Steps(nav, sources, steps));
			return lines;
		}

		private static string Steps(ScanNav nav, List<TimedSource> sources, int steps) {
			var times = new List<double>();
			var bytes = new List<long>();
			string last = "";
			for (int i = 0; i < steps; i++) {
				var cost = Time(sources, () => nav.CycleItem(1));
				times.Add(cost.Milliseconds);
				if (cost.Bytes.HasValue) bytes.Add(cost.Bytes.Value);
				last = cost.Report;
			}
			times.Sort();
			bytes.Sort();
			return "median " + times[times.Count / 2].ToString("0.00") + " ms, worst " + times[times.Count - 1].ToString("0.00")
				+ " ms, median " + Size(bytes.Count > 0 ? bytes[bytes.Count / 2] : (long?)null) + "; last: " + last;
		}

		/// <summary>
		/// A fixed walk of keys through every category and a search, and what each
		/// would say and where it lands, one line per key. Run on two builds over
		/// the same paused game, the two texts must be equal. Nothing is spoken;
		/// with auto-move on the cursor moves as the keys would move it.
		/// </summary>
		public static string Transcript(string query = "wire") {
			var nav = TileScanner.Nav;
			var lines = new List<string>();
			void Key(string name, Func<ScanAnswer> key) {
				var answer = key();
				lines.Add(name + ": " + (answer.Refused ? "[refused] " : "") + (answer.Wrapped ? "[wrap] " : "")
					+ (answer.Here ? "[here] " : "") + string.Join(" | ", answer.Lines)
					+ (answer.Entry != null ? " @" + answer.Entry.Position : ""));
			}
			nav.Reset();
			Key("item before any category", () => nav.CycleItem(1));
			nav.Reset();
			var seen = new HashSet<string>();
			for (int c = 0; c < 40; c++) {
				Key("category+", () => nav.CycleCategory(1));
				if (nav.CategoryKey == null || !seen.Add(nav.CategoryKey)) break;
				Key("item+", () => nav.CycleItem(1));
				Key("item+", () => nav.CycleItem(1));
				Key("instance+", () => nav.CycleInstance(1));
				Key("instance+", () => nav.CycleInstance(1));
				Key("instance-", () => nav.CycleInstance(-1));
				Key("orient", () => nav.Orient());
				Key("teleport", () => nav.Teleport());
				Key("subcategory+", () => nav.CycleSubcategory(1));
				Key("item+", () => nav.CycleItem(1));
				Key("item-", () => nav.CycleItem(-1));
				Key("item-", () => nav.CycleItem(-1));
				Key("instance-", () => nav.CycleInstance(-1));
				Key("subcategory-", () => nav.CycleSubcategory(-1));
				Key("subcategory-", () => nav.CycleSubcategory(-1));
				Key("item-", () => nav.CycleItem(-1));
			}
			Key("search " + query, () => nav.Search(query));
			Key("item+", () => nav.CycleItem(1));
			Key("item+", () => nav.CycleItem(1));
			Key("instance+", () => nav.CycleInstance(1));
			Key("subcategory+", () => nav.CycleSubcategory(1));
			Key("item-", () => nav.CycleItem(-1));
			Key("orient", () => nav.Orient());
			Key("search with no match", () => nav.Search("qqqzzzqqq"));
			Key("item+ still in the search", () => nav.CycleItem(1));
			Key("category- leaves the search", () => nav.CycleCategory(-1));
			Key("category-", () => nav.CycleCategory(-1));
			Key("item-", () => nav.CycleItem(-1));
			Key("instance-", () => nav.CycleInstance(-1));
			Key("teleport", () => nav.Teleport());
			nav.Reset();
			return string.Join("\n", lines);
		}
	}
}
#endif
