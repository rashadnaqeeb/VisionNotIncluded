using OniAccess.Map.Extras;
using Xunit;

namespace OniAccess.Tests.Map.Extras {
	/// <summary>What following says when the followed one takes up an errand.</summary>
	public class TrackedLinesTests {
		[Theory]
		// Out of work: the game's own Idle errand speaks for a duplicant, the mod for a bot.
		[InlineData(null, true, null)]
		[InlineData(null, false, "idle")]
		[InlineData("Idle", true, "Idle")]
		[InlineData("Dig", false, "Dig")]
		public void OnlyABotWithNoErrandIsSaidToBeIdle(string errand, bool isDuplicant, string spoken) {
			Assert.Equal(spoken, TrackedLines.ErrandBegun(errand, isDuplicant));
		}
	}
}
