using OniAccess.Screens.FrontEnd;
using Xunit;

namespace OniAccess.Tests.Screens {
	public class WorldGenProgressTests {
		[Fact]
		public void EachQuarterIsAnnouncedOnce() {
			Assert.Equal(-1, WorldGenProgress.NextStep(0.1f, 0));
			Assert.Equal(25, WorldGenProgress.NextStep(0.25f, 0));
			Assert.Equal(-1, WorldGenProgress.NextStep(0.3f, 25));
			Assert.Equal(50, WorldGenProgress.NextStep(0.51f, 25));
		}

		// A poll that misses a step says the step reached, not each one passed.
		[Fact]
		public void AJumpSaysTheStepReached() {
			Assert.Equal(75, WorldGenProgress.NextStep(0.8f, 0));
		}

		// Completion is checked before the steps: a jump straight to the end is announced as complete.
		[Fact]
		public void AJumpToTheEndIsComplete() {
			Assert.Equal(WorldGenProgress.Complete, WorldGenProgress.NextStep(1f, 0));
			Assert.Equal(WorldGenProgress.Complete, WorldGenProgress.NextStep(1f, 75));
			Assert.Equal(-1, WorldGenProgress.NextStep(1f, WorldGenProgress.Complete));
		}

		// Rounded up to 100 before the generator says it has finished is not yet complete.
		[Fact]
		public void NearlyDoneIsNotComplete() {
			Assert.Equal(-1, WorldGenProgress.NextStep(0.996f, 75));
		}

		// The game's failure: it shows its own dialog.
		[Fact]
		public void AFailureSaysNothing() {
			Assert.Equal(-1, WorldGenProgress.NextStep(-1f, 25));
		}
	}
}
