using OniAccess.GameHelpers;
using Xunit;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>The numbering of a building's ports.</summary>
	public class PortLabelsTests {
		[Fact]
		public void APortIsNumberedOnlyWhenTheBuildingHasSeveralOfItsKind() {
			Assert.Equal("gas input", PortLabels.Numbered("gas input", 1, 1));
			Assert.Equal("gas input 1", PortLabels.Numbered("gas input", 1, 2));
			Assert.Equal("gas input 2", PortLabels.Numbered("gas input", 2, 2));
		}

		[Fact]
		public void AutomationPortsThatShareADescriptionAreNumberedInTheirOwnOrder() {
			var ports = new[] { Port("Input"), Port("Reset"), Port("Input") };
			Assert.Equal("Input 1", PortLabels.LogicPortLabel(ports, 0));
			Assert.Equal("Reset", PortLabels.LogicPortLabel(ports, 1));
			Assert.Equal("Input 2", PortLabels.LogicPortLabel(ports, 2));
		}

		private static LogicPorts.Port Port(string description) =>
			LogicPorts.Port.InputPort(new HashedString(description), new CellOffset(0, 0), description, "", "");
	}
}
