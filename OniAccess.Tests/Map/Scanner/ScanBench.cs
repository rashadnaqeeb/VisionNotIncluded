using System;
using System.Collections.Generic;
using System.Diagnostics;
using OniAccess.Map.Scanner.Core;
using OniAccess.Map.Scanner.Sources;
using OniAccess.Tests.GameHelpers;
using Xunit;
using C = OniAccess.Map.Scanner.ScannerTaxonomy.Categories;
using S = OniAccess.Map.Scanner.ScannerTaxonomy.Subcategories;

namespace OniAccess.Tests.Map.Scanner {
	/// <summary>
	/// The scanner's cost per key with no game behind it, at the sizes of a
	/// packed late-game map: how the navigator and the snapshot grow with the
	/// number of things, and the flood with the number of cells and of runs.
	///
	/// As a test it runs small and checks that a key answers and that a step
	/// through a list allocates next to nothing. With
	/// SCAN_BENCH=1 in the environment it runs the full sizes and prints a
	/// table: <c>SCAN_BENCH=1 mono OniAccess.Tests.exe ScanBench</c>.
	/// </summary>
	public class ScanBench {
		private static bool Full => Environment.GetEnvironmentVariable("SCAN_BENCH") == "1";

		/// <summary>Things with no game behind them, made the way the tile map's
		/// sources make theirs: scattered over a map, of <c>kinds</c> names in four
		/// subcategories. With <c>ownNames</c> every thing carries its own copy of
		/// its name, as game objects do; without, all of a kind share one string,
		/// as an element's runs do.</summary>
		private sealed class BenchSource: IScanSource {
			private readonly int[] _kind, _x, _y;
			private readonly string[] _names;
			private readonly string[] _ownNames;
			private readonly ScanEntryPool _pool = new ScanEntryPool();
			private static readonly string[] Subs = { S.Materials, S.Food, S.Items, S.Bottles };

			public BenchSource(int count, int kinds, int width, int height, bool ownNames) {
				var random = new Random(12345);
				_names = new string[kinds];
				for (int k = 0; k < kinds; k++) _names[k] = (char)('A' + k % 26) + "" + (char)('a' + k / 26) + " thing of the map " + k;
				_kind = new int[count];
				_x = new int[count];
				_y = new int[count];
				if (ownNames) _ownNames = new string[count];
				for (int i = 0; i < count; i++) {
					_kind[i] = random.Next(kinds);
					_x[i] = random.Next(width);
					_y[i] = random.Next(height);
					if (ownNames) _ownNames[i] = new string(_names[_kind[i]].ToCharArray());
				}
			}

			public string Name => "bench";
			public bool Produces(string category) => category == C.Debris;

			public void Scan(ScanRequest request, List<ScanEntry> into) {
				_pool.Reset();
				for (int i = 0; i < _kind.Length; i++) {
					string sub = Subs[_kind[i] & 3];
					if (!request.Wants(C.Debris, sub)) continue;
					var entry = _pool.Take();
					entry.Source = this;
					entry.Category = C.Debris;
					entry.Subcategory = sub;
					entry.ItemName = _ownNames != null ? _ownNames[i] : _names[_kind[i]];
					entry.Key = new ScanKey("go", i);
					into.Add(entry.At(new ScanPos(_x[i], _y[i])));
				}
			}

			public string FormatName(ScanEntry entry) => entry.ItemName;
			public string FormatDetail(ScanEntry entry) => null;
			public bool Covers(ScanEntry entry, ScanPos position) => false;
		}

		private static (double Ms, long Bytes) Time(int repeats, System.Action step) {
			var times = new List<double>();
			var bytes = new List<long>();
			for (int i = 0; i < repeats; i++) {
				long before = GC.GetAllocatedBytesForCurrentThread();
				long start = Stopwatch.GetTimestamp();
				step();
				long end = Stopwatch.GetTimestamp();
				bytes.Add(GC.GetAllocatedBytesForCurrentThread() - before);
				times.Add((end - start) * 1000.0 / Stopwatch.Frequency);
			}
			times.Sort();
			bytes.Sort();
			return (times[times.Count / 2], bytes[bytes.Count / 2]);
		}

		private static string Cell((double Ms, long Bytes) t) => t.Ms.ToString("0.00").PadLeft(8) + " ms " + (t.Bytes / 1024).ToString().PadLeft(7) + " KB";

		[Fact]
		public void TheNavigatorAtTheSizeOfAPackedMap() {
			var sizes = Full ? new[] { 1000, 20000, 100000, 400000 } : new[] { 2000 };
			foreach (bool ownNames in new[] { false, true }) {
				foreach (int count in sizes) {
					var host = new FakeHost { Cursor = new ScanPos(128, 192) };
					var nav = ScanFixture.Nav(host, new BenchSource(count, 60, 256, 384, ownNames));
					int repeats = Full ? 9 : 1;
					Assert.False(nav.CycleCategory(1).Refused);
					for (int i = 0; i < 3; i++) nav.CycleItem(1);
					var category = Time(repeats, () => { nav.Reset(); nav.CycleCategory(1); });
					var item = Time(repeats, () => nav.CycleItem(1));
					// The lists and entries are used again from key to key: what a key
					// allocates is its answer, whatever the number of things.
					if (!Full) Assert.True(Time(5, () => nav.CycleItem(1)).Bytes < 8 * 1024, "an item key allocated " + item.Bytes + " bytes");
					var instance = Time(repeats, () => nav.CycleInstance(1));
					var subcategory = Time(repeats, () => nav.CycleSubcategory(1));
					var itemInSub = Time(repeats, () => nav.CycleItem(1));
					var orient = Time(repeats, () => nav.Orient());
					var search = Time(repeats, () => nav.Search("map 1"));
					var searchItem = Time(repeats, () => nav.CycleItem(1));
					if (!Full) continue;
					nav.CycleItem(1);
					string stages = ScanProbe.Report();
					Console.WriteLine((ownNames ? "own names " : "shared    ") + count.ToString().PadLeft(7)
						+ " category" + Cell(category) + " | item" + Cell(item) + " | instance" + Cell(instance)
						+ " | sub" + Cell(subcategory) + " | item in sub" + Cell(itemInSub) + " | orient" + Cell(orient)
						+ " | search" + Cell(search) + " | search item" + Cell(searchItem));
					Console.WriteLine("    an item key by stage: " + stages);
				}
			}
		}

		[Fact]
		public void TheFloodAtTheSizeOfAPackedMap() {
			// (width, height, kinds, how many cells in a hundred take a random kind
			// rather than their neighbourhood's): from wide uniform runs to noise.
			var cases = Full
				? new[] { (256, 384, 12, 5), (256, 384, 30, 100), (512, 512, 30, 100), (512, 512, 30, 0) }
				: new[] { (64, 64, 12, 20) };
			foreach (var (width, height, kinds, noise) in cases) {
				using (var grid = new TestGrid(width, height)) {
					var worldIdx = Grid.WorldIdx;
					Grid.WorldIdx = new byte[Grid.CellCount];
					try {
						var random = new Random(777);
						var keys = new int[width * height];
						for (int y = 0; y < height; y++)
							for (int x = 0; x < width; x++)
								keys[y * width + x] = random.Next(100) < noise ? 1 + random.Next(kinds) : 1 + (x / 40 + y / 30) % kinds;
						var flood = new GridFlood();
						var request = ScanRequest.Everything();
						request.Origin = request.Reference = new ScanPos(width / 2, height / 2);
						int runs = 0;
						var timing = Time(Full ? 15 : 1, () => {
							runs = 0;
							flood.Run(request, 0, 0, 0, width, height, cell => keys[cell], null, run => runs++);
						});
						Assert.True(runs > 0);
						if (Full)
							Console.WriteLine("flood " + width + "x" + height + " noise " + noise.ToString().PadLeft(3) + "%: "
								+ runs.ToString().PadLeft(7) + " runs" + Cell(timing));
					} finally {
						Grid.WorldIdx = worldIdx;
					}
				}
			}
		}
	}
}
