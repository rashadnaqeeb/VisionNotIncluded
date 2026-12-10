using OniAccess.Map.Cursor;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>
	/// A tool's own view is transparent: what is spoken is the overlay the game
	/// lands on afterwards, compared with the one the player was last told.
	/// </summary>
	public class MapOverlayTests {
		private static readonly HashedString None = new HashedString("None");
		private static readonly HashedString Plumbing = new HashedString("LiquidConduits");
		private static readonly HashedString ToolView = new HashedString("Priorities");

		// Each step: the mode the game switches to, and whether it is in the overlay menu.
		private static bool[] Run(HashedString start, params (HashedString mode, bool choosable)[] steps) {
			var told = start;
			var spoken = new bool[steps.Length];
			for (int i = 0; i < steps.Length; i++)
				spoken[i] = MapOverlay.Tell(ref told, steps[i].mode, steps[i].choosable);
			return spoken;
		}

		[Fact]
		public void AToolUsedWithNoOverlaySaysNothingAboutTheView() {
			Assert.Equal(new[] { false, false }, Run(None, (ToolView, false), (None, true)));
		}

		[Fact]
		public void AToolThatEndsWithNoOverlayAfterPlumbingSaysTheViewChanged() {
			Assert.Equal(new[] { false, true }, Run(Plumbing, (ToolView, false), (None, true)));
		}

		[Fact]
		public void AToolThatEndsBackOnPlumbingSaysNothing() {
			Assert.Equal(new[] { false, false }, Run(Plumbing, (ToolView, false), (Plumbing, true)));
		}

		[Fact]
		public void TurningAMenuOverlayOnAndOffIsSpokenEachTime() {
			Assert.Equal(new[] { true, true }, Run(None, (Plumbing, true), (None, true)));
		}

		// Overlay changes while the mod is switched off are not heard and not
		// taken as told; after it is back, a change is judged against the last
		// overlay the player heard.
		[Fact]
		public void ChangesWhileTheModStandsAsideAreNotTakenAsTold() {
			var told = Plumbing;
			Assert.False(MapOverlay.Tell(ref told, None, choosable: true, standsAside: true));
			Assert.Equal(Plumbing, told);
			Assert.True(MapOverlay.Tell(ref told, None, choosable: true));
			Assert.False(MapOverlay.Tell(ref told, None, choosable: true));
		}

		// The player was told Plumbing; with the mod off the overlay went off.
		// On the mod's return the picture is put right once, and the player's
		// own Plumbing key afterwards is answered.
		[Fact]
		public void TheReturnOfTheModTellsAnOverlayThatChangedMeanwhile() {
			var told = Plumbing;
			Assert.False(MapOverlay.Tell(ref told, None, choosable: true, standsAside: true));
			Assert.True(MapOverlay.Resync(ref told, None, choosable: true, linePending: false));
			Assert.False(MapOverlay.Resync(ref told, None, choosable: true, linePending: false));
			Assert.True(MapOverlay.Tell(ref told, Plumbing, choosable: true));
		}

		[Fact]
		public void TheReturnOfTheModWithNothingChangedSaysNothing() {
			var told = Plumbing;
			Assert.False(MapOverlay.Resync(ref told, Plumbing, choosable: true, linePending: false));
		}

		// While a tool's view is up, the overlay the tool ends on decides.
		[Fact]
		public void AToolViewOnTheReturnOfTheModSaysNothingYet() {
			var told = Plumbing;
			Assert.False(MapOverlay.Resync(ref told, ToolView, choosable: false, linePending: false));
			Assert.Equal(Plumbing, told);
		}
	}
}
