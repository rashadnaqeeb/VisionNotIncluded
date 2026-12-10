using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The rules the storage filter sections apply themselves.</summary>
	public class FilterSectionTests {
		[Theory]
		[InlineData(TreeFilterableSideScreenRow.State.On, "on")]
		[InlineData(TreeFilterableSideScreenRow.State.Off, "off")]
		// Some of the category's resources allowed: the game's dash in the box.
		[InlineData(TreeFilterableSideScreenRow.State.Mixed, "mixed")]
		public void AStorageCategorySaysHowManyOfItsResourcesAreAllowed(TreeFilterableSideScreenRow.State state, string spoken) {
			Assert.Equal(spoken, TreeFilterableSection.StateWord(state));
		}
	}
}
