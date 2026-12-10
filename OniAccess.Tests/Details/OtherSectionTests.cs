using System.Collections.Generic;
using OniAccess.Screens.Details;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The rules the row picker, art, Printing Pod and story building
	/// side screen sections apply themselves.</summary>
	public class OtherSectionTests {
		// The last three swatches of the Pixel Pack's pastel row, as the game
		// writes them (PixelPackSideScreen.colorSwatch, which cannot be read
		// offline: making the screen needs the Unity runtime). The shared colour
		// names cover the rest of the palette (ColorNameUtilTests).
		private static readonly Color[] LastPastels = {
			new Color(184f / 255f, 248f / 255f, 216f / 255f),
			new Color(0f, 252f / 255f, 252f / 255f),
			new Color(216f / 255f, 216f / 255f, 216f / 255f),
		};

		[Fact]
		public void TheLastThreePastelSwatchesHaveNamesOfTheirOwn() {
			var names = new HashSet<string>();
			foreach (var color in LastPastels) {
				string name = PixelPackColors.Name(color);
				Assert.False(name.StartsWith("#"), "no name for " + color);
				Assert.True(names.Add(name), "'" + name + "' names two of the last three pastel swatches");
			}
		}
	}
}
