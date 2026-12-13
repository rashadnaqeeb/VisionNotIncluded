using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.Handlers.Tiles.Scanner.Core;
using OniAccess.Handlers.Tiles.Scanner.Sources;
using OniAccess.Tests.GameHelpers;
using Xunit;
using C = OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy.Categories;
using S = OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy.Subcategories;

namespace OniAccess.Tests.Scanner {
	/// <summary>
	/// The scanner uses its entries, lists and buffers again from key to key.
	/// None of them may carry anything over: whatever changed in the world
	/// between two keys shows on the second. Each test changes the world
	/// between two keys, with everything reused in play.
	/// </summary>
	public class ScanStalenessTests: IDisposable {
		private readonly TestGrid _grid = new TestGrid(10, 10);
		private readonly byte[] _worldIdx = Grid.WorldIdx;

		public ScanStalenessTests() {
			Grid.WorldIdx = new byte[Grid.CellCount];
		}

		public void Dispose() {
			_grid.Dispose();
			Grid.WorldIdx = _worldIdx;
		}

		/// <summary>A source that takes its entries from a pool, as the tile map's do.</summary>
		private sealed class PooledSource: IScanSource {
			public sealed class Thing {
				public string Sub = S.Ores, Name;
				public int X, Y, Count = 1, Id;
			}

			public readonly List<Thing> Things = new List<Thing>();
			private readonly ScanEntryPool _pool = new ScanEntryPool();
			private int _nextId;

			public Thing Add(string name, int x, int y) {
				var thing = new Thing { Name = name, X = x, Y = y, Id = ++_nextId };
				Things.Add(thing);
				return thing;
			}

			public string Name => "pooled";
			public bool Produces(string category) => category == C.Solids;

			public void Scan(ScanRequest request, List<ScanEntry> into) {
				_pool.Reset();
				foreach (var thing in Things) {
					if (!request.Wants(C.Solids, thing.Sub)) continue;
					var entry = _pool.Take();
					entry.Source = this;
					entry.Category = C.Solids;
					entry.Subcategory = thing.Sub;
					entry.ItemName = thing.Name;
					entry.Key = new ScanKey("thing", thing.Id);
					entry.Count = thing.Count;
					into.Add(entry.At(new ScanPos(thing.X, thing.Y)));
				}
			}

			public string FormatName(ScanEntry entry) => AnnouncementFormatter.WithCount(entry.Count, entry.ItemName);
			public string FormatDetail(ScanEntry entry) => null;
			public bool Covers(ScanEntry entry, ScanPos position) => false;
		}

		private readonly PooledSource _source = new PooledSource();
		private readonly FakeHost _host = new FakeHost();

		private static string Line(ScanAnswer answer) => string.Join(" | ", answer.Lines);

		[Fact]
		public void AThingDestroyedBetweenKeysIsGoneFromCountsAndLists() {
			var iron = _source.Add("Iron", 1, 0);
			_source.Add("Iron", 2, 0);
			_source.Add("Iron", 3, 0);
			_source.Add("Gold", 5, 0);
			var nav = ScanFixture.Nav(_host, _source);
			Assert.Equal("Solids | Iron, 1 0, 1 of 3", Line(nav.CycleCategory(1)));
			_source.Things.Remove(iron);
			// The instance it was on is no more: the next in its place, of two.
			Assert.Equal("Iron, 2 0, 1 of 2", Line(nav.CycleInstance(1)));
			_source.Things.RemoveAll(t => t.Name == "Iron");
			Assert.Equal("Gold, 5 0, 1 of 1", Line(nav.CycleItem(1)));
			Assert.Single(nav.View.Subcategories[0].Items);
			_source.Things.Clear();
			Assert.True(nav.CycleItem(1).Refused);
		}

		[Fact]
		public void AThingMovedRenamedOrGrownBetweenKeysIsSpokenAsItIsNow() {
			var iron = _source.Add("Iron", 4, 0);
			var gold = _source.Add("Gold", 6, 0);
			var nav = ScanFixture.Nav(_host, _source);
			Assert.Equal("Solids | Iron, 4 0, 1 of 1", Line(nav.CycleCategory(1)));
			// Moved: End says where it is now.
			iron.X = 9;
			Assert.Equal("9 0, Iron", Line(nav.Orient()));
			// Grown, and now farther than the gold: it comes after it.
			iron.Count = 12;
			Assert.Equal("Gold, 6 0, 1 of 1", Line(nav.CycleItem(-1)));
			Assert.Equal("12 Iron, 9 0, 1 of 1", Line(nav.CycleItem(1)));
			// Renamed: the item it was is gone, and the new one is listed.
			iron.Name = "Rust";
			gold.Sub = S.Stone;
			Assert.True(nav.Teleport().Refused);
			Assert.Equal(new List<string> { "Gold", "Rust" }, nav.View.Subcategories[0].Items.Select(i => i.Name).ToList());
			Assert.Equal(new List<string> { "Rust" }, nav.View.Subcategories[nav.View.IndexOfSub(S.Ores)].Items.Select(i => i.Name).ToList());
		}

		[Fact]
		public void AThingMadeBetweenKeysIsCountedAndCanBeTheNearest() {
			_source.Add("Iron", 5, 0);
			var nav = ScanFixture.Nav(_host, _source);
			Assert.Equal("Solids | Iron, 5 0, 1 of 1", Line(nav.CycleCategory(1)));
			_source.Add("Iron", 2, 0);
			_source.Add("Coal", 1, 0);
			// A category key sorts afresh: the new coal is nearest, the new iron first of two.
			Assert.Equal("Solids | Coal, 1 0, 1 of 1", Line(nav.CycleCategory(1)));
			Assert.Equal("Iron, 2 0, 1 of 2", Line(nav.CycleItem(1)));
			Assert.Equal("Iron, 5 0, 2 of 2", Line(nav.CycleInstance(1)));
		}

		[Fact]
		public void ASearchAndACategoryOfThePlayersSeeTheWorldAsItIsOnEachKey() {
			_source.Add("Iron Ore", 3, 0);
			var copper = _source.Add("Copper Ore", 4, 0);
			_host.Custom.Add(new ScanCustomDef { Key = "custom:x", Name = "Mine", Keywords = { "ore" } });
			var nav = ScanFixture.Nav(_host, _source);
			Assert.Equal("ore | Iron Ore, 3 0, 1 of 1", Line(nav.Search("ore")));
			_source.Add("Iron Ore", 1, 0);
			_source.Things.Remove(copper);
			Assert.Equal("Iron Ore, 1 0, 1 of 2", Line(nav.CycleItem(1)));
			Assert.Single(nav.View.Subcategories[0].Items);

			Assert.Equal("Mine | Iron Ore, 1 0, 1 of 2", Line(nav.CycleCategory(1)));
			_source.Things.RemoveAll(t => t.X == 1);
			_source.Add("Gold Ore", 2, 0);
			// The keyword's list is built in full when entered; its steps stay current for what it came from.
			Assert.Equal("Iron Ore, 3 0, 1 of 1", Line(nav.CycleInstance(1)));
			Assert.Equal("Gold Ore, 2 0, 1 of 1", Line(nav.CycleItem(-1)));
		}

		[Fact]
		public void AnEntryASmallerScanDidNotTakeHoldsNothingOfTheLargerScanBefore() {
			var pool = new ScanEntryPool();
			var destroyed = new object();
			var first = pool.Take();
			var second = pool.Take();
			first.Data = second.Data = destroyed;
			second.ItemName = "Iron";
			pool.Trim();
			Assert.Same(destroyed, second.Data);

			pool.Reset();
			Assert.Same(first, pool.Take());
			pool.Trim();
			// Not taken this time: blank, though still the pool's.
			Assert.Null(second.Data);
			Assert.Null(second.ItemName);
			Assert.Same(second, pool.Take());
		}

		[Fact]
		public void ACellChangedBetweenFloodsChangesTheRuns() {
			var keys = new int[Grid.CellCount];
			for (int x = 0; x < 6; x++) keys[Grid.XYToCell(x, 0)] = 1;
			var flood = new GridFlood();
			var runs = new List<FloodCluster>();
			void Run() {
				runs.Clear();
				flood.Run(ScanRequest.Everything(), 0, 0, 0, 10, 10, cell => keys[cell], null, runs.Add);
			}
			Run();
			Assert.Equal(6, runs.Single().Count);

			// Dug out of the middle: two runs, and the dug cell in neither.
			keys[Grid.XYToCell(2, 0)] = 0;
			Run();
			Assert.Equal(new List<int> { 2, 3 }, runs.Select(r => r.Count).ToList());
			Assert.Equal(0, flood.ClusterAt(Grid.XYToCell(2, 0)));
			Assert.NotEqual(flood.ClusterAt(Grid.XYToCell(1, 0)), flood.ClusterAt(Grid.XYToCell(3, 0)));
			var cells = new List<int>();
			flood.CellsOf(runs[1].Id, runs[1].Start, cells);
			Assert.Equal(3, cells.Count);

			// Another element there: three runs. Then everything gone: none, and no cell in a run.
			keys[Grid.XYToCell(2, 0)] = 2;
			Run();
			Assert.Equal(new List<int> { 1, 2, 1 }, runs.Select(r => r.Key).ToList());
			Array.Clear(keys, 0, keys.Length);
			Run();
			Assert.Empty(runs);
			Assert.Equal(0, flood.ClusterAt(Grid.XYToCell(0, 0)));
		}

		[Fact]
		public void AnOrderCancelledOrPlacedBetweenFloodsChangesTheRuns() {
			var flood = new CellSetFlood();
			var keys = new Dictionary<int, int>();
			for (int x = 0; x < 5; x++) keys[Grid.XYToCell(x, 3)] = 1;
			var runs = new List<int>();
			void Run() {
				runs.Clear();
				flood.Run(ScanRequest.Everything(), keys, (run, cells) => runs.Add(run.Count));
			}
			Run();
			Assert.Equal(new List<int> { 5 }, runs);

			keys.Remove(Grid.XYToCell(1, 3));
			Run();
			Assert.Equal(new List<int> { 1, 3 }, runs);
			Assert.Equal(0, flood.ClusterAt(Grid.XYToCell(1, 3)));

			keys[Grid.XYToCell(1, 3)] = 1;
			keys[Grid.XYToCell(1, 4)] = 1;
			Run();
			Assert.Equal(new List<int> { 6 }, runs);

			keys.Clear();
			Run();
			Assert.Empty(runs);
			Assert.Equal(0, flood.ClusterAt(Grid.XYToCell(0, 3)));
		}
	}
}
