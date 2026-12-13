using System;
using System.Collections.Generic;
using OniAccess.Handlers.Tiles.Scanner.Core;
using OniAccess.Handlers.Tiles.Scanner.Sources;
using OniAccess.Tests.GameHelpers;
using Xunit;

namespace OniAccess.Tests.Scanner {
	/// <summary>The cells of one run, asked for after the flood: what the mass of
	/// the run the scanner landed on is added up from, in the flood's own order.
	/// And the runs among a set of cells (tiles, orders).</summary>
	public class GridFloodCellsTests: IDisposable {
		private readonly TestGrid _grid = new TestGrid(10, 10);
		private readonly byte[] _worldIdx = Grid.WorldIdx;

		public GridFloodCellsTests() {
			Grid.WorldIdx = new byte[Grid.CellCount];
		}

		public void Dispose() {
			_grid.Dispose();
			Grid.WorldIdx = _worldIdx;
		}

		[Fact]
		public void ARunsCellsAreGivenAgainInTheOrderTheFloodMetThem() {
			var random = new Random(5);
			var keys = new int[Grid.CellCount];
			for (int cell = 0; cell < keys.Length; cell++)
				keys[cell] = random.Next(4) == 0 ? 0 : 1 + random.Next(2);
			var flood = new GridFlood();
			var met = new Dictionary<int, List<int>>();
			var runs = new List<FloodCluster>();
			flood.Run(ScanRequest.Everything(), 0, 0, 0, 10, 10, cell => keys[cell],
				(cell, id) => {
					if (!met.ContainsKey(id)) met[id] = new List<int>();
					met[id].Add(cell);
				}, runs.Add);
			Assert.True(runs.Count > 3);
			foreach (var run in runs) {
				var cells = new List<int>();
				flood.CellsOf(run.Id, run.Start, cells);
				Assert.Equal(met[run.Id], cells);
				// Asking leaves the runs as they were.
				foreach (int cell in cells) Assert.Equal(run.Id, flood.ClusterAt(cell));
			}
		}

		private static int Cell(int x, int y) => Grid.XYToCell(x, y);

		private static List<(int Start, int Count, int Key)> Runs(CellSetFlood flood, Dictionary<int, int> keys) {
			var runs = new List<(int, int, int)>();
			flood.Run(ScanRequest.Everything(), keys, (run, cells) => {
				Assert.Equal(run.Count, cells.Count);
				runs.Add((run.Start, run.Count, run.Key));
			});
			return runs;
		}

		[Fact]
		public void ASetOfCellsFallsIntoRunsOfOneKeyThatTouchBySides() {
			var keys = new Dictionary<int, int> {
				// The end of one row and the start of the next are not neighbours.
				{ Cell(9, 0), 1 }, { Cell(0, 1), 1 },
				{ Cell(3, 3), 1 }, { Cell(4, 3), 1 }, { Cell(4, 4), 1 },
				{ Cell(5, 4), 2 },
				{ Cell(5, 5), 1 }, // a corner away from (4,4)
			};
			var flood = new CellSetFlood();
			Assert.Equal(new List<(int, int, int)> {
				(Cell(9, 0), 1, 1), (Cell(0, 1), 1, 1), (Cell(3, 3), 3, 1), (Cell(5, 4), 1, 2), (Cell(5, 5), 1, 1),
			}, Runs(flood, keys));
			Assert.Equal(flood.ClusterAt(Cell(3, 3)), flood.ClusterAt(Cell(4, 4)));
			Assert.NotEqual(flood.ClusterAt(Cell(4, 4)), flood.ClusterAt(Cell(5, 4)));
			Assert.Equal(0, flood.ClusterAt(Cell(7, 7)));
		}

		[Fact]
		public void OneFloodLeavesNothingBehindForTheNext() {
			var first = new CellSetFlood();
			var second = new CellSetFlood();
			Runs(first, new Dictionary<int, int> { { Cell(2, 2), 1 }, { Cell(3, 2), 1 } });
			// A cell beside the first flood's, with the same key: its own run of one.
			Assert.Equal(new List<(int, int, int)> { (Cell(4, 2), 1, 1) }, Runs(second, new Dictionary<int, int> { { Cell(4, 2), 1 } }));
			// Each keeps what it found.
			Assert.Equal(1, first.ClusterAt(Cell(3, 2)));
			Assert.Equal(0, first.ClusterAt(Cell(4, 2)));
			// A flood whose taker throws leaves nothing behind either.
			Assert.Throws<InvalidOperationException>(() =>
				first.Run(ScanRequest.Everything(), new Dictionary<int, int> { { Cell(5, 2), 1 }, { Cell(7, 2), 1 } },
					(run, cells) => throw new InvalidOperationException()));
			Assert.Equal(new List<(int, int, int)> { (Cell(6, 2), 1, 1) }, Runs(second, new Dictionary<int, int> { { Cell(6, 2), 1 } }));
		}
	}
}
