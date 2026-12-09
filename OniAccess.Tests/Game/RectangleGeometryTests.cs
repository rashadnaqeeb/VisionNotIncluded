using System;
using OniAccess.GameHelpers;
using Xunit;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>Rectangles given by two corner cells: their counts, their
	/// spoken size, their summary and which cells a rectangle selects.</summary>
	public class RectangleGeometryTests: IDisposable {
		private readonly TestGrid _grid = new TestGrid();

		public void Dispose() => _grid.Dispose();

		[Fact]
		public void AreaIsWidthTimesHeight() {
			// 4 wide, 4 tall.
			Assert.Equal(16, RectangleGeometry.ComputeArea(Grid.XYToCell(2, 3), Grid.XYToCell(5, 6)));
		}

		[Fact]
		public void TileCountBetweenIsWidthPlusHeightLessTheSharedCorner() {
			Assert.Equal(7, RectangleGeometry.TileCountBetween(Grid.XYToCell(2, 3), Grid.XYToCell(5, 6)));
		}

		[Fact]
		public void DimensionsReadTheSameFromEitherCorner() {
			// Dragging up and left reads the same as dragging down and right.
			Assert.Equal("4x7", RectangleGeometry.FormatDimensions(Grid.XYToCell(2, 3), Grid.XYToCell(5, 9)));
			Assert.Equal("4x7", RectangleGeometry.FormatDimensions(Grid.XYToCell(5, 9), Grid.XYToCell(2, 3)));
			Assert.Equal("1x1", RectangleGeometry.FormatDimensions(Grid.XYToCell(4, 4), Grid.XYToCell(4, 4)));
		}

		[Fact]
		public void PerimeterCountsEachCornerOnce() {
			// 12 wide, 4 tall: 2*12 + 2*4 - 4.
			Assert.Equal(28, RectangleGeometry.ComputePerimeter(Grid.XYToCell(0, 0), Grid.XYToCell(11, 3)));
		}

		[Fact]
		public void EveryCellOfAThinRectangleIsOnItsPerimeter() {
			// 1 wide, 5 tall.
			Assert.Equal(5, RectangleGeometry.ComputePerimeter(Grid.XYToCell(3, 2), Grid.XYToCell(3, 6)));
			Assert.Equal(5, RectangleGeometry.ComputePerimeter(Grid.XYToCell(2, 3), Grid.XYToCell(6, 3)));
		}

		[Fact]
		public void AHollowRectangleSelectsItsEdgesAndContainsItsMiddle() {
			// The corners in the order a drag up and left gives them.
			var hollow = new RectangleGeometry.RectCorners { Cell1 = Grid.XYToCell(4, 4), Cell2 = Grid.XYToCell(1, 1), Hollow = true };
			var filled = new RectangleGeometry.RectCorners { Cell1 = Grid.XYToCell(4, 4), Cell2 = Grid.XYToCell(1, 1) };

			Assert.True(hollow.IsSelected(Grid.XYToCell(1, 1)));
			Assert.True(hollow.IsSelected(Grid.XYToCell(4, 2)));
			Assert.True(hollow.IsSelected(Grid.XYToCell(2, 4)));
			Assert.False(hollow.IsSelected(Grid.XYToCell(2, 2)));
			Assert.False(hollow.IsSelected(Grid.XYToCell(5, 2)));
			Assert.True(hollow.Contains(Grid.XYToCell(2, 2)));
			Assert.False(hollow.Contains(Grid.XYToCell(5, 5)));

			Assert.True(filled.IsSelected(Grid.XYToCell(2, 2)));
			Assert.False(filled.IsSelected(Grid.XYToCell(0, 2)));
		}

		[Fact]
		public void TheSummaryCountsUnexploredCellsAsInvalid() {
			int corner1 = Grid.XYToCell(2, 2), corner2 = Grid.XYToCell(4, 3);
			Assert.Equal("3x2, 6 valid", RectangleGeometry.BuildRectSummary(corner1, corner2, null));

			_grid.Hide(Grid.XYToCell(3, 3));
			Assert.Equal("3x2, 5 valid, 1 invalid", RectangleGeometry.BuildRectSummary(corner1, corner2, null));
			// A tool that works in the fog counts the cell.
			Assert.Equal("3x2, 6 valid", RectangleGeometry.BuildRectSummary(corner1, corner2, null, allowUnexplored: true));
		}

		[Fact]
		public void TheSummaryCountsTargetsAndCellsWithoutOne() {
			// One cell holds two targets, one holds none.
			int two = Grid.XYToCell(2, 2), none = Grid.XYToCell(3, 2);
			string summary = RectangleGeometry.BuildRectSummary(Grid.XYToCell(2, 2), Grid.XYToCell(4, 2),
				cell => cell == two ? 2 : cell == none ? 0 : 1);
			Assert.Equal("3x1, 3 valid, 1 invalid", summary);
		}

		[Fact]
		public void TheHollowSummaryCountsOnlyTheEdges() {
			// 4 by 4: twelve edge cells, the four in the middle are not looked at.
			int corner1 = Grid.XYToCell(1, 1), corner2 = Grid.XYToCell(4, 4);
			_grid.Hide(Grid.XYToCell(2, 2));
			Assert.Equal("hollow 4x4, 12 valid", RectangleGeometry.BuildRectSummary(corner1, corner2, null, hollow: true));

			_grid.Hide(Grid.XYToCell(1, 3));
			Assert.Equal("hollow 4x4, 11 valid, 1 invalid", RectangleGeometry.BuildRectSummary(corner1, corner2, null, hollow: true));
		}

		[Fact]
		public void TargetsSpanningCellsAreCountedOverTheUsableCellsAtOnce() {
			int hidden = Grid.XYToCell(3, 2);
			_grid.Hide(hidden);
			int asked = 0;
			bool sawHidden = false;
			string summary = RectangleGeometry.BuildRectSummary(Grid.XYToCell(2, 2), Grid.XYToCell(4, 2), null,
				countInCells: cells => {
					asked = cells.Count;
					sawHidden = cells.Contains(hidden);
					return 1; // one building across the cells
				});
			Assert.Equal("3x1, 1 valid, 1 invalid", summary);
			Assert.Equal(2, asked);
			Assert.False(sawHidden);
		}
	}
}
