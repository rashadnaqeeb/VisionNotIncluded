using OniAccess.Map.Cursor;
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
	}
}
