using OniAccess.Screens.Details;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The recipe queue's count steps and duration line.</summary>
	public class RecipeQueueTests {
		[Theory]
		[InlineData(AdjustStep.Small, 1)]
		[InlineData(AdjustStep.Medium, 5)]
		[InlineData(AdjustStep.Large, 10)]
		[InlineData(AdjustStep.Huge, 25)]
		public void AStepClicksTheGamesButtonOncePerUnit(AdjustStep step, int clicks) {
			Assert.Equal(clicks, QueueSteps.Units(step));
		}

		[Theory]
		// Counts read before the first click and after each, as the game's
		// buttons give them: above 99 is Forever, Forever plus one is 0, below 0
		// is Forever, Forever minus one is 99.
		// Ctrl+Right from 97: through Forever to 6, though neither end is Forever.
		[InlineData(true, "97 98 99 -1 0 1 2 3 4 5 6")]
		// Shift+Left from 3: through Forever to 98.
		[InlineData(true, "3 2 1 0 -1 99 98")]
		[InlineData(true, "0 -1")]
		[InlineData(true, "-1 99")]
		[InlineData(true, "-1 0")]
		[InlineData(true, "99 -1")]
		[InlineData(false, "5 6 7 8 9 10")]
		// A refused click leaves the count where it was.
		[InlineData(false, "4 4")]
		[InlineData(false, "-1 -1")]
		public void AStepThroughForeverIsNoticedWhereverItHappens(bool passed, string counts) {
			var readings = System.Array.ConvertAll(counts.Split(' '), int.Parse);
			Assert.Equal(passed, QueueSteps.PassedForever(readings));
		}

		[Theory]
		[InlineData(40f, 40f, "40 Seconds")]
		[InlineData(30f, 40f, "30 Seconds (Optimized)")]
		[InlineData(50f, 40f, "50 Seconds (Subpar)")]
		[InlineData(26.5f, 40f, "26.5 Seconds (Optimized)")]
		public void TheDurationIsWrittenAsTheGameWritesIt(float current, float baseTime, string spoken) {
			Assert.Equal(spoken, RecipeQueueScreen.DurationText(current, baseTime, "Seconds", "(Optimized)", "(Subpar)"));
		}
	}
}
