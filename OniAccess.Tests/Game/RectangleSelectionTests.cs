using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using Xunit;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>The map modes' selection: a pending corner, completed
	/// rectangles, filled and hollow, cells taken out, rectangles cleared, the
	/// cells it covers and the drag sounds it asks for.</summary>
	public class RectangleSelectionTests: IDisposable {
		private readonly TestGrid _grid = new TestGrid();

		public void Dispose() => _grid.Dispose();

		private static int Cell(int x, int y) => Grid.XYToCell(x, y);

		[Fact]
		public void TheFirstCornerIsPendingWithNoRectangle() {
			var sel = new RectangleSelection();
			Assert.Null(sel.SetCorner(Cell(5, 5)));
			Assert.Equal(Cell(5, 5), sel.PendingCorner);
			Assert.Equal(0, sel.Rectangles.Count);
			Assert.True(sel.HasSelection);
		}

		[Fact]
		public void TheSecondCornerCompletesARectangle() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(2, 3));
			var rect = sel.SetCorner(Cell(5, 7)).Value;
			Assert.Equal(Grid.InvalidCell, sel.PendingCorner);
			Assert.Equal(1, sel.Rectangles.Count);
			Assert.Equal(Cell(2, 3), rect.Cell1);
			Assert.Equal(Cell(5, 7), rect.Cell2);
		}

		[Fact]
		public void RectanglesAccumulateAndSelectTheirInsideAndCorners() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(1, 1), Cell(3, 3));
			sel.AddRectangle(Cell(6, 6), Cell(7, 7));
			Assert.Equal(2, sel.Rectangles.Count);
			Assert.True(sel.IsSelected(Cell(2, 2)));
			Assert.True(sel.IsSelected(Cell(1, 1)));
			Assert.True(sel.IsSelected(Cell(3, 3)));
			Assert.True(sel.IsSelected(Cell(7, 6)));
			Assert.False(sel.IsSelected(Cell(0, 0)));
			Assert.False(sel.IsSelected(Cell(4, 4)));
		}

		[Fact]
		public void AddingARectangleDropsAPendingCorner() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(9, 9));
			sel.AddRectangle(Cell(0, 0), Cell(1, 1));
			Assert.Equal(Grid.InvalidCell, sel.PendingCorner);
			Assert.Equal(1, sel.Rectangles.Count);
		}

		[Fact]
		public void ASingleCellIsAOneByOneRectangle() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(5, 5), Cell(5, 5));
			Assert.Equal(1, sel.Rectangles.Count);
			Assert.True(sel.IsSelected(Cell(5, 5)));
			Assert.False(sel.IsSelected(Cell(5, 6)));
		}

		[Fact]
		public void ClearAllEmptiesEverything() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(0, 0), Cell(2, 2));
			sel.SetCorner(Cell(1, 1));
			sel.Clear();
			Assert.Equal(0, sel.Rectangles.Count);
			Assert.Equal(Grid.InvalidCell, sel.PendingCorner);
			Assert.False(sel.HasSelection);
		}

		[Fact]
		public void ClearingARectangleNeedsTheCursorInIt() {
			var sel = new RectangleSelection();
			Assert.False(sel.ClearAt(Cell(5, 5)));
			sel.AddRectangle(Cell(0, 0), Cell(4, 4));
			Assert.False(sel.ClearAt(Cell(5, 5)));
			Assert.True(sel.ClearAt(Cell(2, 2)));
			Assert.Equal(0, sel.Rectangles.Count);
		}

		[Fact]
		public void ExcludingACellSplitsItsRectangleAroundIt() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(0, 0), Cell(4, 4));
			Assert.True(sel.ExcludeCell(Cell(2, 2)));
			Assert.False(sel.IsSelected(Cell(2, 2)));
			// Every other cell of the 5 by 5 stays selected.
			for (int y = 0; y <= 4; y++)
				for (int x = 0; x <= 4; x++)
					if (x != 2 || y != 2) Assert.True(sel.IsSelected(Cell(x, y)), x + "," + y);
			Assert.Equal(4, sel.Rectangles.Count);
			Assert.False(sel.ExcludeCell(Cell(8, 8)));
		}

		[Fact]
		public void ExcludingACornerCellLeavesTwoRectangles() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(0, 0), Cell(2, 2));
			Assert.True(sel.ExcludeCell(Cell(0, 0)));
			Assert.Equal(2, sel.Rectangles.Count);
			Assert.False(sel.IsSelected(Cell(0, 0)));
			Assert.True(sel.IsSelected(Cell(1, 0)));
			Assert.True(sel.IsSelected(Cell(0, 1)));
		}

		[Fact]
		public void AHollowRectangleSelectsItsEdgesOnly() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(1, 1), hollow: true);
			var rect = sel.SetCorner(Cell(4, 4), hollow: true).Value;
			Assert.True(rect.Hollow);
			Assert.True(sel.IsSelected(Cell(1, 1)));
			Assert.True(sel.IsSelected(Cell(4, 1)));
			Assert.True(sel.IsSelected(Cell(2, 4)));
			Assert.False(sel.IsSelected(Cell(2, 2)));
			Assert.False(sel.IsSelected(Cell(3, 3)));
		}

		[Fact]
		public void ClearingInAHollowMiddleDoesNothingAndOnItsEdgeClearsIt() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(0, 0), hollow: true);
			sel.SetCorner(Cell(4, 4), hollow: true);
			Assert.False(sel.ClearAt(Cell(2, 2)));
			Assert.True(sel.ClearAt(Cell(0, 2)));
			Assert.Equal(0, sel.Rectangles.Count);
		}

		[Fact]
		public void ClearingAFilledRectangleInsideAHollowOneLeavesTheFrame() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(0, 0), hollow: true);
			sel.SetCorner(Cell(6, 6), hollow: true);
			sel.SetCorner(Cell(2, 2));
			sel.SetCorner(Cell(4, 4));
			Assert.True(sel.ClearAt(Cell(3, 3)));
			Assert.Equal(1, sel.Rectangles.Count);
			Assert.True(sel.IsSelected(Cell(0, 3)));
			Assert.False(sel.IsSelected(Cell(3, 3)));
		}

		[Fact]
		public void AHollowMiddleIsWithinTheBoundsButOutsideIsNot() {
			var sel = new RectangleSelection();
			sel.SetCorner(Cell(0, 0), hollow: true);
			sel.SetCorner(Cell(4, 4), hollow: true);
			Assert.True(sel.IsWithinBounds(Cell(2, 2)));
			Assert.True(sel.IsWithinBounds(Cell(0, 0)));
			Assert.False(sel.IsWithinBounds(Cell(5, 5)));
		}
	
		[Fact]
		public void CellsAreEachSelectedCellOnceWithHollowMiddlesLeftOut() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(0, 0), Cell(2, 0));
			sel.AddRectangle(Cell(1, 0), Cell(3, 0));
			sel.AddRectangle(Cell(10, 10), Cell(12, 12), hollow: true);
			var cells = sel.Cells(cell => true);
			// 4 cells of the overlapping rows, 8 of the hollow frame.
			Assert.Equal(12, cells.Count);
			Assert.Equal(cells.Count, new HashSet<int>(cells).Count);
			Assert.DoesNotContain(Cell(11, 11), cells);
			// Row by row from the bottom, rectangle by rectangle.
			Assert.Equal(Cell(0, 0), cells[0]);
			Assert.Equal(Cell(3, 0), cells[3]);
		}

		[Fact]
		public void CellsLeaveOutWhatTheModeCannotUse() {
			var sel = new RectangleSelection();
			sel.AddRectangle(Cell(0, 0), Cell(3, 0));
			_grid.Hide(Cell(1, 0));
			var cells = sel.Cells(Grid.IsVisible);
			Assert.Equal(new List<int> { Cell(0, 0), Cell(2, 0), Cell(3, 0) }, cells);
		}

		[Fact]
		public void TheCornerKeyAsksForTheDragSoundOfWhatItCovers() {
			var sel = new RectangleSelection();
			var sounds = new List<int>();
			Assert.Null(sel.Corner(Cell(0, 0), false, sounds.Add));
			Assert.NotNull(sel.Corner(Cell(3, 2), false, sounds.Add));
			sel.Corner(Cell(0, 0), true, sounds.Add);
			sel.Corner(Cell(3, 2), true, sounds.Add);
			// One cell, then a filled 4 by 3, then one cell and the hollow 4 by 3's edge.
			Assert.Equal(new List<int> { 1, 12, 1, 10 }, sounds);
		}

		[Fact]
		public void MovingWhileACornerIsPendingSoundsOncePerCell() {
			var sel = new RectangleSelection();
			var sounds = new List<int>();
			sel.DragTo(Cell(1, 1), sounds.Add);
			Assert.Empty(sounds);
			sel.SetCorner(Cell(0, 0));
			sel.DragTo(Cell(0, 0), sounds.Add);
			sel.DragTo(Cell(2, 1), sounds.Add);
			sel.DragTo(Cell(2, 1), sounds.Add);
			// Nothing on the corner itself or a second time on one cell; 3 + 2 - 1 cells.
			Assert.Equal(new List<int> { 4 }, sounds);
		}
	}
}
