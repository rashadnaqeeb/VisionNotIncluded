using OniAccess.Map.Extras;
using Xunit;

namespace OniAccess.Tests.Map.Extras {
	/// <summary>
	/// <c>oniaccess-bookmarks.yml</c> is the players' own data, written by
	/// every released version: its format must not change.
	/// </summary>
	public class FastTravelFileTests {
		// As released versions write it.
		private const string Released =
			"Points:\n" +
			"- Id: 3f2b6c0e9a8d4e57b1c2d3e4f5a6b7c8\n" +
			"  Name: Main base\n" +
			"  WorldId: 0\n" +
			"  Cell: 12345\n" +
			"- Id: 0123456789abcdef0123456789abcdef\n" +
			"  Name: Oil\n" +
			"  WorldId: 2\n" +
			"  Cell: 0\n";

		[Fact]
		public void TheReleasedFileReads() {
			var data = FastTravelStorage.Parse(Released);
			Assert.Equal(2, data.Points.Count);
			Assert.Equal("3f2b6c0e9a8d4e57b1c2d3e4f5a6b7c8", data.Points[0].Id);
			Assert.Equal("Main base", data.Points[0].Name);
			Assert.Equal(0, data.Points[0].WorldId);
			Assert.Equal(12345, data.Points[0].Cell);
			Assert.Equal(2, data.Points[1].WorldId);
		}

		[Fact]
		public void TheFileIsWrittenAsReleasedWithDefaults() {
			Assert.Equal(Released, FastTravelStorage.Write(FastTravelStorage.Parse(Released)).Replace("\r\n", "\n"));
		}

		[Fact]
		public void AnUnknownPropertyIsPassedOver() {
			var data = FastTravelStorage.Parse(Released.Replace("  Cell: 0\n", "  Cell: 0\n  Colour: red\n"));
			Assert.Equal(2, data.Points.Count);
		}
	}
}
