using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Building;
using OniAccess.Tests.GameHelpers;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>Where a building being placed sits around the cursor, how its
	/// extent and ports are said, the straight line a utility is laid along,
	/// and the rectangles of one-cell buildings.</summary>
	public class BuildingPlacementTests: IDisposable {
		private readonly TestGrid _grid = new TestGrid();

		public void Dispose() => _grid.Dispose();

		// A 3 wide, 2 tall building whose origin is its bottom middle cell, as
		// the game lays out most buildings of that size.
		private static readonly CellOffset[] ThreeByTwo = {
			new CellOffset(-1, 0), new CellOffset(0, 0), new CellOffset(1, 0),
			new CellOffset(-1, 1), new CellOffset(0, 1), new CellOffset(1, 1),
		};

		[Fact]
		public void TheBottomLeftFollowsTheRotation() {
			Assert.Equal(new CellOffset(-1, 0), Footprint.BottomLeft(ThreeByTwo, Orientation.Neutral));
			// Turned a quarter, the footprint is 2 wide and 3 tall, hanging below the origin.
			Assert.Equal(new CellOffset(0, -1), Footprint.BottomLeft(ThreeByTwo, Orientation.R90));
			Assert.Equal(new CellOffset(-1, -1), Footprint.BottomLeft(ThreeByTwo, Orientation.R180));
		}

		[Fact]
		public void AnOrdinaryBuildingExtendsRightAndUpFromItsBottomLeft() {
			Assert.Equal("extends 2 right, 1 up", Footprint.ExtentText(ThreeByTwo, Orientation.Neutral, null));
			Assert.Equal("extends 1 right, 2 up", Footprint.ExtentText(ThreeByTwo, Orientation.R90, null));
		}

		[Fact]
		public void AFlowBuildingExtendsEveryWayFromItsInputEnd() {
			// A two-cell bridge from its left cell, then turned to face down.
			var bridge = new[] { new CellOffset(0, 0), new CellOffset(1, 0) };
			Assert.Equal("extends 1 right", Footprint.ExtentText(bridge, Orientation.Neutral, new CellOffset(0, 0)));
			var inputEnd = Rotatable.GetRotatedCellOffset(new CellOffset(0, 0), Orientation.R90);
			Assert.Equal("extends 1 down", Footprint.ExtentText(bridge, Orientation.R90, inputEnd));
			// From the middle of the footprint every side is named, right, left, up, down.
			Assert.Equal("extends 1 right, 1 left, 1 up", Footprint.ExtentText(ThreeByTwo, Orientation.Neutral, new CellOffset(0, 0)));
		}

		[Fact]
		public void OneCellHasNoExtent() {
			Assert.Null(Footprint.ExtentText(new[] { new CellOffset(0, 0) }, Orientation.R90, null));
		}

		[Fact]
		public void APortIsSaidFromTheCursorsCell() {
			var anchor = new CellOffset(-1, 0);
			Assert.Equal("here", Footprint.OffsetText(new CellOffset(-1, 0), anchor));
			Assert.Equal("2 right 1 up", Footprint.OffsetText(new CellOffset(1, 1), anchor));
			Assert.Equal("1 left 2 down", Footprint.OffsetText(new CellOffset(-2, -2), anchor));
		}

		[Fact]
		public void ALineRunsFromItsStartInTheOrderItIsLaid() {
			int start = Grid.XYToCell(10, 5);
			Assert.Equal(new List<int> { Grid.XYToCell(10, 5), Grid.XYToCell(9, 5), Grid.XYToCell(8, 5) },
				Footprint.LinePath(start, Grid.XYToCell(8, 5)));
			Assert.Equal(new List<int> { Grid.XYToCell(10, 5), Grid.XYToCell(10, 6) },
				Footprint.LinePath(start, Grid.XYToCell(10, 6)));
			Assert.Equal(new List<int> { start }, Footprint.LinePath(start, start));
		}

		[Fact]
		public void ADiagonalIsNotALine() {
			Assert.Null(Footprint.LinePath(Grid.XYToCell(10, 5), Grid.XYToCell(11, 6)));
		}

		[Fact]
		public void TwoCornersMakeARectangle() {
			var rects = new RectangleSelection();
			Assert.Null(rects.SetCorner(Grid.XYToCell(1, 1), hollow: false));
			Assert.Equal(Grid.XYToCell(1, 1), rects.PendingCorner);
			Assert.True(rects.HasSelection);
			var rect = rects.SetCorner(Grid.XYToCell(3, 2), hollow: false);
			Assert.NotNull(rect);
			Assert.Equal(Grid.InvalidCell, rects.PendingCorner);
			Assert.Equal(6, rects.Cells(cell => true).Count);
		}

		[Fact]
		public void ClearingInTheMiddleOfAHollowRectangleLeavesItsFrame() {
			var rects = new RectangleSelection();
			rects.SetCorner(Grid.XYToCell(0, 0), hollow: true);
			rects.SetCorner(Grid.XYToCell(4, 4), hollow: true);
			int middle = Grid.XYToCell(2, 2);
			Assert.False(rects.IsSelected(middle));
			Assert.True(rects.IsWithinBounds(middle));
			Assert.False(rects.ClearAt(middle));
			Assert.Equal(16, rects.Cells(cell => true).Count);
			Assert.True(rects.ClearAt(Grid.XYToCell(0, 2)));
			Assert.False(rects.HasSelection);
		}

		[Fact]
		public void OverlappingRectanglesBuildEachCellOnce() {
			var rects = new RectangleSelection();
			rects.SetCorner(Grid.XYToCell(0, 0), hollow: false);
			rects.SetCorner(Grid.XYToCell(2, 0), hollow: false);
			rects.SetCorner(Grid.XYToCell(1, 0), hollow: false);
			rects.SetCorner(Grid.XYToCell(3, 0), hollow: false);
			Assert.Equal(4, rects.Cells(cell => true).Count);
			// The later rectangle is cleared first where they overlap.
			Assert.True(rects.ClearAt(Grid.XYToCell(2, 0)));
			Assert.Equal(3, rects.Cells(cell => true).Count);
		}
	}
}
