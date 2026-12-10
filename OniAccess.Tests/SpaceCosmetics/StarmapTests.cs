using System.Collections.Generic;
using OniAccess.Screens.SpaceCosmetics;
using Xunit;

namespace OniAccess.Tests.SpaceCosmetics {
	/// <summary>The base game starmap's rules for checklist lines, launch refusals and the
	/// destination list, and the printerceptor's order.</summary>
	public class StarmapTests {
		[Fact]
		public void AChecklistLineLeadsWithItsStateAndReadsTheTooltip() {
			// The game's message is the same in every state; the tooltip is what differs.
			Assert.Equal("warning: Fuel for one way only",
				StarmapHelper.ChecklistLine(ProcessCondition.Status.Warning, "Fuel", "Fuel for one way only"));
		}

		[Fact]
		public void AChecklistLineWithNoTooltipReadsTheMessage() {
			Assert.Equal("not ready: Pilot boarded",
				StarmapHelper.ChecklistLine(ProcessCondition.Status.Failure, "Pilot boarded", ""));
		}

		private static StarmapHelper.LaunchProblem Fails(string message, string tooltip) =>
			new StarmapHelper.LaunchProblem { Message = message, Tooltip = tooltip };

		private static StarmapHelper.LaunchProblem Warns(string message, string tooltip) =>
			new StarmapHelper.LaunchProblem { Warning = true, Message = message, Tooltip = tooltip };

		[Fact]
		public void ARefusalNamesEveryFailingConditionWithItsTooltip() {
			var problems = new List<StarmapHelper.LaunchProblem> { Fails("Pilot boarded", "No pilot"), Fails("Engine", null) };
			Assert.Equal("Pilot boarded: No pilot, Engine", StarmapHelper.RefusalText(problems));
		}

		// Nothing the game lists is left out: a condition it lists twice is said twice, and
		// its warnings are said in their place.
		[Fact]
		public void ARefusalKeepsTheGamesListWithRepeatsAndWarnings() {
			var problems = new List<StarmapHelper.LaunchProblem> {
				Fails("Reachable", "Too far"), Warns("Fuel", "One way only"), Fails("Reachable", "Too far"),
			};
			Assert.Equal("Reachable: Too far, warning: One way only, Reachable: Too far", StarmapHelper.RefusalText(problems));
		}

		// Warnings do not block a launch: with nothing failing there is no refusal to explain.
		[Fact]
		public void WarningsAloneAreNoRefusalText() {
			Assert.Null(StarmapHelper.RefusalText(new List<StarmapHelper.LaunchProblem>()));
			Assert.Null(StarmapHelper.RefusalText(new List<StarmapHelper.LaunchProblem> { Warns("Fuel", "One way only") }));
		}

		[Fact]
		public void ALaunchIsHeardTheMomentTheRocketLeavesTheGround() {
			// Leaving the ground after the window had passed is still a launch, not a refusal.
			Assert.Equal(LaunchWatch.Outcome.Launched, LaunchWatch.Decide(true, 10f, 5f));
		}

		[Fact]
		public void AGroundedRocketIsRefusedOnlyOnceTheWindowHasPassed() {
			Assert.Equal(LaunchWatch.Outcome.Waiting, LaunchWatch.Decide(false, 4.9f, 5f));
			Assert.Equal(LaunchWatch.Outcome.Refused, LaunchWatch.Decide(false, 5f, 5f));
		}

		[Fact]
		public void DistancesAreListedOnceEachNearestFirst() {
			Assert.Equal(new[] { 1, 3, 4 }, StarmapHelper.Tiers(new[] { 4, 1, 3, 1, 4 }).ToArray());
		}

		[Fact]
		public void PrintablesAreOrderedByNameWhateverTheCase() {
			var names = new List<string> { "pip", "Dreckle", "Arbor Tree", "bammoth" };
			Printable.SortByName(names, n => n);
			Assert.Equal(new[] { "Arbor Tree", "bammoth", "Dreckle", "pip" }, names.ToArray());
		}
	}
}
