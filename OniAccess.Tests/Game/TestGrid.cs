using System;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>
	/// A grid with no game behind it: a width, a height and the fog. The game's
	/// cell arithmetic (<c>Grid.XYToCell</c>, <c>CellRow</c>, <c>CellColumn</c>),
	/// <c>Grid.IsValidCell</c> and <c>Grid.IsVisible</c> read nothing else.
	/// Nothing is on any object layer, and no element or mass exists. Disposing
	/// puts the game's statics back as they were.
	/// </summary>
	internal sealed class TestGrid: IDisposable {
		private readonly int _width = Grid.WidthInCells;
		private readonly int _height = Grid.HeightInCells;
		private readonly int _count = Grid.CellCount;
		private readonly byte[] _visible = Grid.Visible;
		private readonly float _fogScale = PropertyTextures.FogOfWarScale;

		/// <summary>Every cell starts revealed unless <paramref name="revealed"/> is false.</summary>
		public TestGrid(int width = 100, int height = 100, bool revealed = true) {
			Grid.WidthInCells = width;
			Grid.HeightInCells = height;
			Grid.CellCount = width * height;
			Grid.Visible = new byte[width * height];
			if (revealed)
				for (int i = 0; i < Grid.Visible.Length; i++) Grid.Visible[i] = byte.MaxValue;
			// Below 1 the fog is on, as in a normal game.
			PropertyTextures.FogOfWarScale = 0f;
		}

		public void Hide(int cell) => Grid.Visible[cell] = 0;

		public void Reveal(int cell) => Grid.Visible[cell] = byte.MaxValue;

		/// <summary>Switch the fog off altogether, as the debug reveal and a
		/// revealed sandbox map do.</summary>
		public void SwitchFogOff() => PropertyTextures.FogOfWarScale = 1f;

		public void Dispose() {
			Grid.WidthInCells = _width;
			Grid.HeightInCells = _height;
			Grid.CellCount = _count;
			Grid.Visible = _visible;
			PropertyTextures.FogOfWarScale = _fogScale;
		}
	}
}
