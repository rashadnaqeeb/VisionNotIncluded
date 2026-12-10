using OniAccess.Screens.FrontEnd;
using Xunit;

namespace OniAccess.Tests.Screens.FrontEnd {
	/// <summary>
	/// The video screen speaks a clip's descriptions with a cursor that only
	/// moves forward through the list as the clip's time passes, so a line
	/// listed before an earlier one would hold back every line after it.
	/// </summary>
	public class VideoDescriptionsTests {
		[Fact]
		public void EachClipsLinesAreInOrderOfTime() {
			foreach (string clip in VideoDescriptions.Clips) {
				var lines = VideoDescriptions.For(clip);
				Assert.True(lines.Count > 0, clip + " has no lines");
				Assert.True(lines[0].time >= 0, clip + " starts before the clip");
				for (int i = 1; i < lines.Count; i++)
					Assert.True(lines[i].time > lines[i - 1].time, clip + ": line " + i + " is not after the line before it");
			}
		}
	}
}
