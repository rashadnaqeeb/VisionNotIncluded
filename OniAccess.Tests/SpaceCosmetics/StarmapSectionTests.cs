using OniAccess.Screens.SpaceCosmetics;
using Xunit;

namespace OniAccess.Tests.SpaceCosmetics {
	public class StarmapSectionTests {
		// The game's lists can hold one module twice; every line keeps its own identity.
		[Fact]
		public void ARepeatedObjectGetsItsOwnKey() {
			var section = new StarmapHelper.Section("modules", () => "Modules");
			var module = new object();
			var other = new object();
			section.Add("module", () => "A", module);
			section.Add("module", () => "A", module);
			section.Add("module", () => "B", other);
			section.Add("module:x", () => "C", module);
			section.Add("module", () => "A", module);
			Assert.Equal("module", section.Lines[0].Key);
			Assert.Equal("module#1", section.Lines[1].Key);
			Assert.Equal("module", section.Lines[2].Key);
			Assert.Equal("module:x", section.Lines[3].Key);
			Assert.Equal("module#2", section.Lines[4].Key);
		}
	}
}
