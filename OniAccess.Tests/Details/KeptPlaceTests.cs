using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>A place kept for one subject through the others a game action shows.</summary>
	public class KeptPlaceTests {
		private static readonly object Module = new object(), Craft = new object(), Other = new object();

		[Fact]
		public void TheDestinationPickFromAModuleComesBackToTheModule() {
			// Select Destination with the map closed: the game shows the module's
			// craft while the pick goes on, then nothing (no visit), then the module.
			bool picking = true;
			var kept = new KeptPlace(Module, "tab", "line", () => picking);
			Assert.Equal(KeptPlace.Visit.Keep, kept.On(Craft));
			picking = false;
			Assert.Equal(KeptPlace.Visit.Restore, kept.On(Module));
		}

		[Fact]
		public void AnotherThingShownOnceTheActionIsOverDropsThePlace() {
			bool picking = true;
			var kept = new KeptPlace(Module, "tab", "line", () => picking);
			Assert.Equal(KeptPlace.Visit.Keep, kept.On(Craft));
			picking = false;
			Assert.Equal(KeptPlace.Visit.Drop, kept.On(Other));
		}

		[Fact]
		public void TheSameThingRestoresEvenWhileTheActionHolds() {
			var kept = new KeptPlace(Module, "tab", "line", () => true);
			Assert.Equal(KeptPlace.Visit.Restore, kept.On(Module));
		}
	}
}
