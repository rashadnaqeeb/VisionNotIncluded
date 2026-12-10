using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>The pure parts of the tile readout's sections.</summary>
	public class SectionFormatTests {
		private static string Decor(string sign, int value) =>
			string.Format(STRINGS.ONIACCESS.GLANCE.OVERLAY_DECOR, sign, value);

		[Fact]
		public void DecorHasAPlusSignOnlyAboveZero() {
			Assert.Equal(Decor("+", 12), DecorSection.Format(12f));
			Assert.Equal(Decor("", 0), DecorSection.Format(0f));
			Assert.Equal(Decor("", -7), DecorSection.Format(-7f));
		}

		[Fact]
		public void DecorDropsTheFractionBeforeChoosingTheSign() {
			Assert.Equal(Decor("", 0), DecorSection.Format(0.6f));
			Assert.Equal(Decor("", 0), DecorSection.Format(-0.6f));
			Assert.Equal(Decor("+", 30), DecorSection.Format(30.9f));
		}

		// The disinfect tool reads its target's germs itself and claims it. With
		// that source left out, a cell with nothing else on it must not read "clean".
		[Fact]
		public void CleanIsSaidOnlyWhenEverySourceWasCounted() {
			Assert.True(DiseaseSection.SaysClean(sourceLeftOut: false));
			Assert.False(DiseaseSection.SaysClean(sourceLeftOut: true));
		}

		[Fact]
		public void GermTallySumsByTypeInTheOrderMet() {
			var tally = new GermTally();
			tally.Add(3, 100);
			tally.Add(1, 40);
			tally.Add(3, 5);

			Assert.Equal(2, tally.TypeCount);
			Assert.Equal(3, tally.TypeAt(0));
			Assert.Equal(105, tally.CountAt(0));
			Assert.Equal(1, tally.TypeAt(1));
			Assert.Equal(40, tally.CountAt(1));
			Assert.Equal((1 << 3) | (1 << 1), tally.TypeMask);
		}

		// The game marks "no germs" with index 255 and may leave a count beside
		// it; a real type with no germs left is not a type present either.
		[Fact]
		public void GermTallyIgnoresNoGermsAndEmptyCounts() {
			var tally = new GermTally();
			tally.Add(byte.MaxValue, 500);
			tally.Add(2, 0);

			Assert.Equal(0, tally.TypeCount);
			Assert.Equal(0, tally.TypeMask);

			tally.Add(2, 9);
			tally.Clear();
			Assert.Equal(0, tally.TypeCount);
			Assert.Equal(0, tally.TypeMask);
		}
	}
}
