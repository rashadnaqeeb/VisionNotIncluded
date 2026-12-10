using System;
using System.Collections.Generic;
using OniAccess.Map.Scanner.Core;
using OniAccess.Map.Scanner.Sources;
using OniAccess.Tests.GameHelpers;
using Xunit;

namespace OniAccess.Tests.Map.Scanner {
	/// <summary>The cells of one run, asked for after the flood: what the mass of
	/// the run the scanner landed on is added up from, in the flood's own order.</summary>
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
	}
}
