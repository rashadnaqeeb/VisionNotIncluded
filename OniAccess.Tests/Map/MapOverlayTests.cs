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
	}
}
