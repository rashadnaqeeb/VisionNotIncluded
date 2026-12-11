using System.Linq;
using OniAccess.Map.Cursor;
using OniAccess.Tests.GameHelpers;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>When the cursor goes with the game's camera.</summary>
	public class TileCursorTests {
		[Fact]
		public void TheCursorGoesWithAPanOrAFollow() {
			Assert.True(TileCursor.FollowsCamera(pinned: false, panning: true, following: false));
			Assert.True(TileCursor.FollowsCamera(pinned: false, panning: false, following: true));
			Assert.False(TileCursor.FollowsCamera(pinned: false, panning: false, following: false));
		}

		// A jump to a cell of another world lands there; a small world (a rocket
		// interior) clamps the camera short of it, and the cursor must not follow.
		[Fact]
		public void ACellAJumpAcrossWorldsAskedForIsKeptWhileTheCameraPans() {
			Assert.False(TileCursor.FollowsCamera(pinned: true, panning: true, following: false));
			Assert.False(TileCursor.FollowsCamera(pinned: true, panning: false, following: true));
		}

		// At the grid's side edges the big cursor's square does not go round to the other side.
		[Fact]
		public void TheAreaAtASideEdgeStaysOnItsSide() {
			using (new TestGrid(width: 10, height: 10)) {
				Assert.Equal(new[] { 40, 41, 50, 51, 60, 61 }, AreaReadout.Square(50, 1).ToArray());
				Assert.Equal(new[] { 48, 49, 58, 59, 68, 69 }, AreaReadout.Square(59, 1).ToArray());
				Assert.Equal(9, AreaReadout.Square(55, 1).Count());
			}
		}
	}
}
