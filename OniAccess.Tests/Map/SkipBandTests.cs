using OniAccess.Map.Cursor.Skip;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>
	/// The band edges of the skips that go by a value. A value on an edge
	/// belongs to the band above it.
	/// </summary>
	public class SkipBandTests {
		// Edges at 0, 10, 20, 30, 37, 100 and 1800 degrees Celsius
		[Theory]
		[InlineData(273.14f, 0)]
		[InlineData(273.15f, 1)]
		[InlineData(283.14f, 1)]
		[InlineData(283.15f, 2)]
		[InlineData(293.14f, 2)]
		[InlineData(293.15f, 3)]
		[InlineData(303.14f, 3)]
		[InlineData(303.15f, 4)]
		[InlineData(310.14f, 4)]
		[InlineData(310.15f, 5)]
		[InlineData(373.14f, 5)]
		[InlineData(373.15f, 6)]
		[InlineData(2073.14f, 6)]
		[InlineData(2073.15f, 7)]
		public void TemperatureBandEdges(float kelvin, int band) {
			Assert.Equal(band, TemperatureBand.OfKelvin(kelvin));
			Assert.Equal(band, TemperatureSkipStrategy.Band(kelvin));
		}

		// A cell at 0 kelvin holds nothing. It has no band of its own, and
		// the skip counts it with the coldest cells.
		[Fact]
		public void VacuumHasNoBandAndSkipsWithTheColdest() {
			Assert.Equal(TemperatureBand.Vacuum, TemperatureBand.OfKelvin(0f));
			Assert.NotEqual(TemperatureBand.Vacuum, TemperatureBand.OfKelvin(1f));
			Assert.Equal(TemperatureSkipStrategy.Band(1f), TemperatureSkipStrategy.Band(0f));
		}

		[Theory]
		[InlineData(0, 0)]
		[InlineData(1, 1)]
		[InlineData(499, 1)]
		[InlineData(500, 2)]
		[InlineData(999, 2)]
		[InlineData(1000, 3)]
		[InlineData(9999, 3)]
		[InlineData(10000, 4)]
		[InlineData(39999, 4)]
		[InlineData(40000, 5)]
		[InlineData(49999, 5)]
		[InlineData(50000, 6)]
		[InlineData(71999, 6)]
		[InlineData(72000, 7)]
		public void LightBandEdges(int lux, int band) {
			Assert.Equal(band, LightSkipStrategy.Band(lux));
		}

		[Theory]
		[InlineData(0f, 0)]
		[InlineData(0.5f, 1)]
		[InlineData(99.5f, 1)]
		[InlineData(100f, 2)]
		[InlineData(299.5f, 2)]
		[InlineData(300f, 3)]
		[InlineData(599.5f, 3)]
		[InlineData(600f, 4)]
		[InlineData(899.5f, 4)]
		[InlineData(900f, 5)]
		public void RadiationBandEdges(float rads, int band) {
			Assert.Equal(band, RadiationSkipStrategy.Band(rads));
		}

		[Theory]
		[InlineData(-30.5f, 0)]
		[InlineData(-30f, 1)]
		[InlineData(-0.5f, 1)]
		[InlineData(0f, 2)]
		[InlineData(29.5f, 2)]
		[InlineData(30f, 3)]
		[InlineData(59.5f, 3)]
		[InlineData(60f, 4)]
		[InlineData(89.5f, 4)]
		[InlineData(90f, 5)]
		[InlineData(119.5f, 5)]
		[InlineData(120f, 6)]
		public void DecorBandEdges(float decor, int band) {
			Assert.Equal(band, DecorSkipStrategy.Band(decor));
		}
	}
}
