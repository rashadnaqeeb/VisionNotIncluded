using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.Handlers.Tiles.Scanner.Core;
using OniAccess.Handlers.Tiles.Scanner.Sources;
using OniAccess.Tests.GameHelpers;
using Xunit;

namespace OniAccess.Tests.Scanner {
	/// <summary>The runs of cells the scanner finds where the game keeps no list:
	/// elements, natural backwall, biomes.</summary>
	public class GridFloodTests: IDisposable {
		private TestGrid _grid = new TestGrid(10, 10);
		private readonly byte[] _worldIdx = Grid.WorldIdx;
		private readonly GridFlood _flood = new GridFlood();
		private readonly Dictionary<int, int> _keys = new Dictionary<int, int>();

		public GridFloodTests() {
			Grid.WorldIdx = new byte[Grid.CellCount];
		}

		public void Dispose() {
			_grid.Dispose();
			Grid.WorldIdx = _worldIdx;
		}

		private static int Cell(int x, int y) => Grid.XYToCell(x, y);

		private List<FloodCluster> Run(int width, int height, ScanRequest request = null) {
			var runs = new List<FloodCluster>();
			_flood.Run(request ?? ScanRequest.Everything(), 0, 0, 0, width, height,
				cell => _keys.TryGetValue(cell, out int key) ? key : 0, null, runs.Add);
			return runs;
		}

		private void Set(int key, params (int x, int y)[] cells) {
			foreach (var (x, y) in cells) _keys[Cell(x, y)] = key;
		}

		[Fact]
		public void NeighboursWithOneKeyAreOneRunAndOtherKeysAndDiagonalsAreNot() {
			Set(1, (0, 0), (1, 0), (1, 1));
			Set(2, (2, 0));
			Set(1, (2, 2)); // touches (1,1) only at a corner
			var runs = Run(10, 10);
			Assert.Equal(new List<int> { 3, 1, 1 }, runs.Select(r => r.Count).ToList());
			Assert.Equal(new List<int> { 1, 2, 1 }, runs.Select(r => r.Key).ToList());
			// A run starts at its lowest cell.
			Assert.Equal(Cell(0, 0), runs[0].Start);
			Assert.Equal(_flood.ClusterAt(Cell(0, 0)), _flood.ClusterAt(Cell(1, 1)));
			Assert.NotEqual(_flood.ClusterAt(Cell(1, 1)), _flood.ClusterAt(Cell(2, 2)));
			Assert.Equal(0, _flood.ClusterAt(Cell(5, 5)));
		}

		[Fact]
		public void AnUnseenCellBreaksARun() {
			Set(1, (0, 0), (1, 0), (2, 0));
			_grid.Hide(Cell(1, 0));
			var runs = Run(10, 10);
			Assert.Equal(2, runs.Count);
			Assert.Equal(0, _flood.ClusterAt(Cell(1, 0)));
		}

		[Fact]
		public void ACellOfAnotherWorldIsNotRead() {
			Set(1, (0, 0), (1, 0));
			Grid.WorldIdx[Cell(1, 0)] = 1;
			Assert.Equal(1, Run(10, 10).Single().Count);
		}

		[Fact]
		public void ARunDoesNotLeaveTheRectangle() {
			Set(1, (3, 0), (4, 0), (5, 0));
			// The world is the left half: the run stops at its edge.
			Assert.Equal(2, Run(5, 10).Single().Count);
		}

		[Fact]
		public void ARunPointsAtItsCellsNearestTheReferenceAndTheOrigin() {
			Set(1, (0, 0), (1, 0), (2, 0), (3, 0));
			var request = ScanRequest.Everything();
			request.Reference = new ScanPos(3, 4);
			request.Origin = new ScanPos(0, 4);
			var run = Run(10, 10, request).Single();
			var entry = new ScanEntry();
			run.Nearest.Apply(entry);
			Assert.Equal(new ScanPos(3, 0), entry.Position);
			Assert.Equal(new ScanPos(0, 0), entry.SortPosition);
		}

		[Fact]
		public void TheBuffersFollowTheGridsSize() {
			Set(1, (0, 0), (1, 0));
			Assert.Equal(2, Run(10, 10).Single().Count);
			_grid.Dispose();
			_grid = new TestGrid(20, 5);
			Grid.WorldIdx = new byte[Grid.CellCount];
			_keys.Clear();
			Set(1, (18, 4), (19, 4), (19, 3));
			var run = Run(20, 5).Single();
			Assert.Equal(3, run.Count);
			Assert.Equal(Cell(19, 3), run.Start);
			Assert.Equal(run.Id, _flood.ClusterAt(Cell(18, 4)));
		}
	}
}
