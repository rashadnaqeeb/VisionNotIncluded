using System;
using OniAccess.GameHelpers;
using Xunit;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>The offset from one cell to another as spoken.</summary>
	public class GridDistanceTests: IDisposable {
		private readonly TestGrid _grid = new TestGrid();

		public void Dispose() => _grid.Dispose();

		[Fact]
		public void VerticalIsSpokenBeforeHorizontal() {
			Assert.Equal("3 down 2 right", GridDistance.FormatDistance(Grid.XYToCell(5, 5), Grid.XYToCell(7, 2)));
			Assert.Equal("1 up 4 left", GridDistance.FormatDistance(Grid.XYToCell(5, 5), Grid.XYToCell(1, 6)));
		}

		[Fact]
		public void OneAxisAloneIsSpokenAlone() {
			Assert.Equal("3 up", GridDistance.FormatDistance(Grid.XYToCell(5, 5), Grid.XYToCell(5, 8)));
			Assert.Equal("3 left", GridDistance.FormatDistance(Grid.XYToCell(5, 5), Grid.XYToCell(2, 5)));
		}

		[Fact]
		public void TheSameCellIsEmpty() {
			Assert.Equal("", GridDistance.FormatDistance(Grid.XYToCell(5, 5), Grid.XYToCell(5, 5)));
		}
	}
}
