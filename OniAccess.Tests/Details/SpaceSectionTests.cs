using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The rules the side screen sections of rockets in flight, the
	/// cluster map and the Command Capsule apply themselves.</summary>
	public class SpaceSectionTests {
		[Fact]
		public void ModulesSharingANameAreNumberedInOrderAndOthersKeepTheirName() {
			var names = ModuleFlightUtilitySection.NumberedNames(
				new[] { "Rover's Module", "Orbital Cargo Module", "Rover's Module", "Rover's Module" }, "{0} {1}");
			Assert.Equal(new[] { "Rover's Module 1", "Orbital Cargo Module", "Rover's Module 2", "Rover's Module 3" }, names);
		}

		[Fact]
		public void TheNumberGoesWhereTheFormatPutsIt() {
			var names = ModuleFlightUtilitySection.NumberedNames(new[] { "Trailblazer", "Trailblazer" }, "{1}. {0}");
			Assert.Equal(new[] { "1. Trailblazer", "2. Trailblazer" }, names);
		}

		[Theory]
		[InlineData(ProcessCondition.Status.Ready, "met")]
		// A warning is not a failure: the Status tab's word for it.
		[InlineData(ProcessCondition.Status.Warning, "warning")]
		[InlineData(ProcessCondition.Status.Failure, "not met")]
		public void ALaunchConditionTellsAWarningApart(ProcessCondition.Status status, string spoken) {
			Assert.Equal(spoken, CommandModuleSection.State(status));
		}

		[Theory]
		// A closed tear is the reason, whoever is aboard.
		[InlineData(false, true, "Tear Closed")]
		[InlineData(false, false, "Tear Closed")]
		[InlineData(true, false, "No duplicants. Requires at least one Dupe on board")]
		[InlineData(true, true, "Enter Tear")]
		public void TheTearStateGivesTheFirstReasonTheRocketCannotEnter(bool open, bool aboard, string spoken) {
			Assert.Equal(spoken, TemporalTearSection.State(open, aboard));
		}

		[Theory]
		[InlineData(true, 100f, "Gathering...")]
		[InlineData(false, 100f, "Not gathering")]
		// Full is said whether or not the module is still collecting.
		[InlineData(false, 0f, "Storage Full")]
		[InlineData(true, 0f, "Storage Full")]
		public void ACollectorSaysWhetherItGathersOrIsFull(bool collecting, float roomLeft, string spoken) {
			Assert.Equal(spoken, CargoModuleSection.GatheringState(collecting, roomLeft));
		}
	}
}
