using System;
using OniAccess.Map.Extras;
using OniAccess.Tests.GameHelpers;
using Xunit;

namespace OniAccess.Tests.Map.Extras {
	/// <summary>Where every skip stops for the ruler: stepping onto one of its
	/// two lines, from a cell that was not on that line.</summary>
	public class RulerTests: IDisposable {
		private readonly TestGrid _grid = new TestGrid();
		private readonly int _ruler = Grid.XYToCell(10, 10);

		public void Dispose() => _grid.Dispose();

		[Fact]
		public void SteppingOntoALineFromOffItEntersIt() {
			Assert.True(Ruler.EntersLine(_ruler, Grid.XYToCell(3, 7), Grid.XYToCell(3, 10)));
			Assert.True(Ruler.EntersLine(_ruler, Grid.XYToCell(7, 3), Grid.XYToCell(10, 3)));
			Assert.False(Ruler.EntersLine(_ruler, Grid.XYToCell(3, 7), Grid.XYToCell(3, 8)));
		}

		[Fact]
		public void AlongOneLineTheCrossingEntersTheOther() {
			Assert.True(Ruler.EntersLine(_ruler, Grid.XYToCell(4, 10), _ruler));
			Assert.True(Ruler.EntersLine(_ruler, Grid.XYToCell(10, 4), _ruler));
		}

		[Fact]
		public void MovingAlongALineOrOffTheCrossingEntersNothing() {
			Assert.False(Ruler.EntersLine(_ruler, Grid.XYToCell(4, 10), Grid.XYToCell(5, 10)));
			Assert.False(Ruler.EntersLine(_ruler, Grid.XYToCell(10, 4), Grid.XYToCell(10, 5)));
			Assert.False(Ruler.EntersLine(_ruler, _ruler, Grid.XYToCell(11, 10)));
		}
	}
}
