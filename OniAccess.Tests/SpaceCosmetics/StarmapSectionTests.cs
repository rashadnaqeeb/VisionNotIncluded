using OniAccess.Screens.SpaceCosmetics;
using Xunit;

namespace OniAccess.Tests.SpaceCosmetics {
	public class StarmapSectionTests {
		// Identities are compared by key: two objects of one kind, and one object the
		// game lists twice, each get a line with a key of its own.
		[Fact]
		public void EveryLineHasItsOwnKey() {
			var section = new StarmapHelper.Section("modules", () => "Modules");
			var module = new object();
			var other = new object();
			section.Add("module", () => "A", module);
			section.Add("module", () => "A", module);
			section.Add("module", () => "B", other);
			section.Add("state", () => "C");
			section.Add("state", () => "C");
			var keys = new System.Collections.Generic.HashSet<string>();
			foreach (var line in section.Lines) Assert.True(keys.Add(line.Key), "repeated key " + line.Key);
			Assert.Equal(5, section.Lines.Count);
			Assert.Equal("state", section.Lines[3].Key);
		}

		// The same lists built again give the same keys, so focus stays on its line.
		[Fact]
		public void KeysAreTheSameOnEveryBuild() {
			var module = new object();
			var condition = new object();
			System.Func<StarmapHelper.Section> build = () => {
				var section = new StarmapHelper.Section("checklist", () => "Checklist");
				section.Add("check", () => "A", condition);
				section.Add("check", () => "A", condition);
				section.Add("check", () => "B", module);
				return section;
			};
			var first = build();
			var second = build();
			for (int i = 0; i < first.Lines.Count; i++) Assert.Equal(first.Lines[i].Key, second.Lines[i].Key);
		}
	}
}
