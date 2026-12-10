using OniAccess.Screens.Details;
using Xunit;
using Permission = AccessControl.Permission;
using SlotState = BionicSideScreenUpgradeSlot.State;

namespace OniAccess.Tests.Details {
	/// <summary>The rules the assignment and access control sections apply
	/// themselves.</summary>
	public class AssignmentSectionTests {
		[Theory]
		[InlineData(Permission.Both, true, true)]
		[InlineData(Permission.Both, false, true)]
		[InlineData(Permission.GoLeft, true, true)]
		[InlineData(Permission.GoLeft, false, false)]
		[InlineData(Permission.GoRight, true, false)]
		[InlineData(Permission.GoRight, false, true)]
		[InlineData(Permission.Neither, true, false)]
		[InlineData(Permission.Neither, false, false)]
		public void ADoorPermissionAllowsTheDirectionsItNames(Permission permission, bool left, bool allowed) {
			Assert.Equal(allowed, AccessControlSection.Allows(permission, left));
		}

		[Theory]
		// The game's left toggle is passing leftward, or upward on a door on its side.
		[InlineData(false, true, false, "passing from right to left")]
		[InlineData(false, false, false, "passing from left to right")]
		[InlineData(true, true, false, "passing from bottom to top")]
		[InlineData(true, false, false, "passing from top to bottom")]
		[InlineData(false, true, true, "default, passing from right to left")]
		[InlineData(true, false, true, "default, passing from top to bottom")]
		public void ADoorDirectionIsNamedByTheWayThroughIt(bool rotated, bool left, bool isDefault, string words) {
			Assert.Equal(words, AccessControlSection.DirectionLabel(rotated, left, isDefault));
		}

		[Theory]
		[InlineData(true, true, true, false, SlotState.Locked)]
		[InlineData(false, true, true, false, SlotState.Installed)]
		[InlineData(false, false, true, false, SlotState.Assigned)]
		// A booster being taken out shows as an empty slot.
		[InlineData(false, false, true, true, SlotState.Empty)]
		[InlineData(false, false, false, false, SlotState.Empty)]
		public void ABoosterSlotSaysWhatTheGameShows(bool locked, bool installed, bool assigned, bool unassigning, SlotState state) {
			Assert.Equal(state, BionicSection.StateOf(locked, installed, assigned, unassigning));
		}

		[Fact]
		public void TheDoorsAutoOnlyNoteIsTakenWithoutTheMouseInstructions() {
			string note = AccessControlSection.LastParagraph(STRINGS.UI.UISIDESCREENS.ACCESS_CONTROL_SIDE_SCREEN.MINION_SELECT_TOOLTIP);
			Assert.Contains("apply only when door is set to auto", note);
			Assert.DoesNotContain("toggle", note);
		}
	}
}
