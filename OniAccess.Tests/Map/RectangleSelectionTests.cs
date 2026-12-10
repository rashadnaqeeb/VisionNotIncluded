using System;
using OniAccess.Map.Tools;
using OniAccess.Tests.GameHelpers;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>The tools' selection: a pending corner, completed rectangles,
	/// filled and hollow, cells taken out and rectangles cleared.</summary>
	public class RectangleSelectionTests: IDisposable {
		private readonly TestGrid _grid = new TestGrid();

		public void Dispose() => _grid.Dispose();

		private static int Cell(int x, int y) => Grid.XYToCell(x, y);

		[Fact]
		public void TheFirstCornerIsPendingWithNoRectangle() {
			var sel = new RectangleSelection();
			var result = sel.SetCorner(Cell(5, 5), out _);
			Assert.Equal(RectangleSelection.SetCornerResult.FirstCornerSet, result);
			Assert.Equal(Cell(5, 5), sel.PendingFirstCorner);
			Assert.Equal(0, sel.RectangleCount);
			Assert.True(sel.HasSelection);
		}

		[Fact]
		public void TheSecondCornerCompletesARectangle() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(2, 3), out _);
			var result = sel.SetCorner(Cell(5, 7), out var rect);
			Assert.Equal(RectangleSelection.SetCornerResult.RectangleComplete, result);
			Assert.Equal(Grid.InvalidCell, sel.PendingFirstCorner);
			Assert.Equal(1, sel.RectangleCount);
			Assert.Equal(Cell(2, 3), rect.Cell1);
			Assert.Equal(Cell(5, 7), rect.Cell2);
		}

		[Fact]
		public void RectanglesAccumulateAndSelectTheirInsideAndCorners() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(1, 1), Cell(3, 3));
			sel.AddRectangle(Cell(6, 6), Cell(7, 7));
			Assert.Equal(2, sel.RectangleCount);
			Assert.True(sel.IsCellSelected(Cell(2, 2)));
			Assert.True(sel.IsCellSelected(Cell(1, 1)));
			Assert.True(sel.IsCellSelected(Cell(3, 3)));
			Assert.True(sel.IsCellSelected(Cell(7, 6)));
			Assert.False(sel.IsCellSelected(Cell(0, 0)));
			Assert.False(sel.IsCellSelected(Cell(4, 4)));
		}

		[Fact]
		public void AddingARectangleDropsAPendingCorner() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(9, 9), out _);
			sel.AddRectangle(Cell(0, 0), Cell(1, 1));
			Assert.Equal(Grid.InvalidCell, sel.PendingFirstCorner);
			Assert.Equal(1, sel.RectangleCount);
		}

		[Fact]
		public void ASingleCellIsAOneByOneRectangle() {
			var sel = new RectangleSelection();
			sel.AutoSelectSingle(Cell(5, 5));
			Assert.Equal(1, sel.RectangleCount);
			Assert.True(sel.IsCellSelected(Cell(5, 5)));
			Assert.False(sel.IsCellSelected(Cell(5, 6)));
		}

		[Fact]
		public void ClearAllEmptiesEverything() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(0, 0), Cell(2, 2));
			sel.SetCorner(Cell(1, 1), out _);
			sel.ClearAll();
			Assert.Equal(0, sel.RectangleCount);
			Assert.Equal(Grid.InvalidCell, sel.PendingFirstCorner);
			Assert.False(sel.HasSelection);
		}

		[Fact]
		public void ClearingARectangleNeedsTheCursorInIt() {
			var sel = new RectangleSelection();
			Assert.False(sel.ClearRectAtCursor(Cell(5, 5)));
			sel.AddRectangle(Cell(0, 0), Cell(4, 4));
			Assert.False(sel.ClearRectAtCursor(Cell(5, 5)));
			Assert.True(sel.ClearRectAtCursor(Cell(2, 2)));
			Assert.Equal(0, sel.RectangleCount);
		}

		[Fact]
		public void ExcludingACellSplitsItsRectangleAroundIt() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(0, 0), Cell(4, 4));
			Assert.True(sel.ExcludeCell(Cell(2, 2)));
			Assert.False(sel.IsCellSelected(Cell(2, 2)));
			// Every other cell of the 5 by 5 stays selected.
			for (int y = 0; y <= 4; y++)
				for (int x = 0; x <= 4; x++)
					if (x != 2 || y != 2) Assert.True(sel.IsCellSelected(Cell(x, y)), x + "," + y);
			Assert.Equal(4, sel.RectangleCount);
			Assert.False(sel.ExcludeCell(Cell(8, 8)));
		}

		[Fact]
		public void ExcludingACornerCellLeavesTwoRectangles() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(0, 0), Cell(2, 2));
			Assert.True(sel.ExcludeCell(Cell(0, 0)));
			Assert.Equal(2, sel.RectangleCount);
			Assert.False(sel.IsCellSelected(Cell(0, 0)));
			Assert.True(sel.IsCellSelected(Cell(1, 0)));
			Assert.True(sel.IsCellSelected(Cell(0, 1)));
		}

		[Fact]
		public void AHollowRectangleSelectsItsEdgesOnly() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(1, 1), out _, hollow: true);
			sel.SetCorner(Cell(4, 4), out var rect, hollow: true);
			Assert.True(rect.Hollow);
			Assert.True(sel.IsCellSelected(Cell(1, 1)));
			Assert.True(sel.IsCellSelected(Cell(4, 1)));
			Assert.True(sel.IsCellSelected(Cell(2, 4)));
			Assert.False(sel.IsCellSelected(Cell(2, 2)));
			Assert.False(sel.IsCellSelected(Cell(3, 3)));
		}

		[Fact]
		public void ClearingInAHollowMiddleDoesNothingAndOnItsEdgeClearsIt() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(0, 0), out _, hollow: true);
			sel.SetCorner(Cell(4, 4), out _, hollow: true);
			Assert.False(sel.ClearRectAtCursor(Cell(2, 2)));
			Assert.True(sel.ClearRectAtCursor(Cell(0, 2)));
			Assert.Equal(0, sel.RectangleCount);
		}

		[Fact]
		public void ClearingAFilledRectangleInsideAHollowOneLeavesTheFrame() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(0, 0), out _, hollow: true);
			sel.SetCorner(Cell(6, 6), out _, hollow: true);
			sel.SetCorner(Cell(2, 2), out _);
			sel.SetCorner(Cell(4, 4), out _);
			Assert.True(sel.ClearRectAtCursor(Cell(3, 3)));
			Assert.Equal(1, sel.RectangleCount);
			Assert.True(sel.IsCellSelected(Cell(0, 3)));
			Assert.False(sel.IsCellSelected(Cell(3, 3)));
		}

		[Fact]
		public void AHollowMiddleIsWithinTheBoundsButOutsideIsNot() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(0, 0), out _, hollow: true);
			sel.SetCorner(Cell(4, 4), out _, hollow: true);
			Assert.True(sel.IsCellWithinBounds(Cell(2, 2)));
			Assert.True(sel.IsCellWithinBounds(Cell(0, 0)));
			Assert.False(sel.IsCellWithinBounds(Cell(5, 5)));
		}
	}
}
