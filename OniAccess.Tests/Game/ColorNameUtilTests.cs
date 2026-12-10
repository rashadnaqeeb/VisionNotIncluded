using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>The names of the Pixel Pack's colours. The palette here is the
	/// game's, written out again: a colour the name table misses is a pixel the
	/// player cannot tell from its neighbours.</summary>
	public class ColorNameUtilTests {
		private static readonly Color[] PaletteColors = {
			new Color(0.4862745f, 0.4862745f, 0.4862745f),
			new Color(0f, 0f, 84f / 85f),
			new Color(0f, 0f, 0.7372549f),
			new Color(4f / 15f, 8f / 51f, 0.7372549f),
			new Color(0.5803922f, 0f, 44f / 85f),
			new Color(56f / 85f, 0f, 0.1254902f),
			new Color(56f / 85f, 0.0627451f, 0f),
			new Color(8f / 15f, 4f / 51f, 0f),
			new Color(16f / 51f, 16f / 85f, 0f),
			new Color(0f, 0.47058824f, 0f),
			new Color(0f, 0.40784314f, 0f),
			new Color(0f, 0.34509805f, 0f),
			new Color(0f, 0.2509804f, 0.34509805f),
			new Color(0f, 0f, 0f),
			new Color(0.7372549f, 0.7372549f, 0.7372549f),
			new Color(0f, 0.47058824f, 0.972549f),
			new Color(0f, 0.34509805f, 0.972549f),
			new Color(0.40784314f, 4f / 15f, 84f / 85f),
			new Color(72f / 85f, 0f, 0.8f),
			new Color(76f / 85f, 0f, 0.34509805f),
			new Color(0.972549f, 0.21960784f, 0f),
			new Color(76f / 85f, 0.36078432f, 0.0627451f),
			new Color(0.6745098f, 0.4862745f, 0f),
			new Color(0f, 0.72156864f, 0f),
			new Color(0f, 56f / 85f, 0f),
			new Color(0f, 56f / 85f, 4f / 15f),
			new Color(0f, 8f / 15f, 8f / 15f),
			new Color(0f, 0f, 0f),
			new Color(0.972549f, 0.972549f, 0.972549f),
			new Color(0.23529412f, 0.7372549f, 84f / 85f),
			new Color(0.40784314f, 8f / 15f, 84f / 85f),
			new Color(0.59607846f, 0.47058824f, 0.972549f),
			new Color(0.972549f, 0.47058824f, 0.972549f),
			new Color(0.972549f, 0.34509805f, 0.59607846f),
			new Color(0.972549f, 0.47058824f, 0.34509805f),
			new Color(84f / 85f, 32f / 51f, 4f / 15f),
			new Color(0.972549f, 0.72156864f, 0f),
			new Color(0.72156864f, 0.972549f, 8f / 85f),
			new Color(0.34509805f, 72f / 85f, 28f / 85f),
			new Color(0.34509805f, 0.972549f, 0.59607846f),
			new Color(0f, 0.9098039f, 72f / 85f),
			new Color(0.47058824f, 0.47058824f, 0.47058824f),
			new Color(84f / 85f, 84f / 85f, 84f / 85f),
			new Color(0.6431373f, 76f / 85f, 84f / 85f),
			new Color(0.72156864f, 0.72156864f, 0.972549f),
			new Color(72f / 85f, 0.72156864f, 0.972549f),
			new Color(0.972549f, 0.72156864f, 0.972549f),
			new Color(0.972549f, 0.72156864f, 64f / 85f),
			new Color(0.9411765f, 0.8156863f, 0.6901961f),
			new Color(84f / 85f, 0.8784314f, 56f / 85f),
			new Color(0.972549f, 72f / 85f, 0.47058824f),
			new Color(72f / 85f, 0.972549f, 0.47058824f),
			new Color(0.72156864f, 0.972549f, 0.72156864f),
			new Color(184f / 255f, 248f / 255f, 216f / 255f),
			new Color(0f, 252f / 255f, 252f / 255f),
			new Color(216f / 255f, 216f / 255f, 216f / 255f),
		};

		[Fact]
		public void EveryPaletteColourHasAName() {
			for (int i = 0; i < PaletteColors.Length; i++)
				Assert.False(string.IsNullOrEmpty(ColorNameUtil.GetColorName(PaletteColors[i])), "palette colour " + i + " has no name");
		}

		[Fact]
		public void NoTwoColoursShareAName() {
			var seen = new Dictionary<string, int>();
			for (int i = 0; i < PaletteColors.Length; i++) {
				string name = ColorNameUtil.GetColorName(PaletteColors[i]);
				if (name == null) continue;
				if (seen.TryGetValue(name, out int first)) {
					// The palette has black twice (entries 13 and 27).
					Assert.True(PaletteColors[i] == PaletteColors[first], "'" + name + "' names palette colours " + first + " and " + i);
					continue;
				}
				seen[name] = i;
			}
		}

		[Fact]
		public void AColourOutsideThePaletteHasNoName() {
			Assert.Null(ColorNameUtil.GetColorName(new Color(0.123f, 0.456f, 0.789f)));
		}

		// A swatch a game update adds is still told apart: by its code.
		[Fact]
		public void AColourWithoutANameIsSpokenAsItsCode() {
			Assert.Equal("#FF0000", ColorNameUtil.Name(new Color(1f, 0f, 0f)));
			Assert.Equal(ColorNameUtil.GetColorName(PaletteColors[0]), ColorNameUtil.Name(PaletteColors[0]));
		}
	}
}
