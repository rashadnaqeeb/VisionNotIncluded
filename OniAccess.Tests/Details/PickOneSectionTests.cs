using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The rules the pick-one-of-a-few side screen sections apply
	/// themselves.</summary>
	public class PickOneSectionTests {
		[Theory]
		// In force and asked for: the game's steady picture.
		[InlineData(true, true, "selected")]
		// Asked for and waiting for a duplicant: the throbbing picture.
		[InlineData(false, true, "queued")]
		// In force while another is asked for: the game shows it as off.
		[InlineData(true, false, null)]
		[InlineData(false, false, null)]
		public void AnOptionThatWaitsForADuplicantSaysWhatTheGameShows(bool inForce, bool asked, string spoken) {
			Assert.Equal(spoken, NToggleSection.State(inForce, asked));
		}

		[Theory]
		// The game's button order: N, NW, W, SW, S, SE, E, NE.
		[InlineData(0, EightDirection.Up)]
		[InlineData(1, EightDirection.UpLeft)]
		[InlineData(2, EightDirection.Left)]
		[InlineData(3, EightDirection.DownLeft)]
		[InlineData(4, EightDirection.Down)]
		[InlineData(5, EightDirection.DownRight)]
		[InlineData(6, EightDirection.Right)]
		[InlineData(7, EightDirection.UpRight)]
		public void ARadboltDirectionButtonStandsForTheGamesDirectionAtItsPlace(int index, EightDirection direction) {
			Assert.Equal(direction, HighEnergyParticleDirectionSection.ButtonDirection(index));
		}
	}
}
