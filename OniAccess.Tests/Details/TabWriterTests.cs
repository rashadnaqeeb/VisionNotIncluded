using System.Collections.Generic;
using System.Linq;
using OniAccess.Screens.Details;
using OniAccess.UI;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The shape a details tab gets on the graph from what it declares.</summary>
	public class TabWriterTests {
		private static ControlId Id(string key) => ControlId.Structural(key);

		private static List<string> Lines(GraphRender render) =>
			render.Order.Select(n => (n.Parent != null ? GraphAnnouncer.FirstPartText(n.Parent) + "/" : "") + GraphAnnouncer.FirstPartText(n)).ToList();

		[Fact]
		public void ASectionWithNoLinesLeavesNothing() {
			var b = new GraphBuilder(new HashSet<ControlId>());
			var w = new TabWriter(b, "Status", sectionsAreGroups: true);
			w.Section(Id("empty"), () => "EMPTY");
			w.Section(Id("also"), () => "ALSO EMPTY");
			w.EndSection();
			Assert.Equal(0, w.Count);
			Assert.Null(b.Build());
		}

		[Fact]
		public void InAMainTabASectionIsALineThePlayerGoesInto() {
			var open = new HashSet<ControlId> { Id("effects") };
			var b = new GraphBuilder(open);
			var w = new TabWriter(b, "Status", sectionsAreGroups: true);
			w.Section(Id("requirements"), () => "REQUIREMENTS");
			w.Text(Id("power"), () => "Power");
			w.Section(Id("effects"), () => "EFFECTS");
			w.Text(Id("decor"), () => "Decor");
			w.EndSection();
			var render = b.Build();
			// The closed section shows its header alone; the open one its line under it.
			Assert.Equal<IEnumerable<string>>(new[] { "REQUIREMENTS", "EFFECTS", "EFFECTS/Decor" }, Lines(render));
			Assert.True(render.Order[0].Expandable);
			Assert.False(w.Count == 0);
		}

		[Fact]
		public void ElsewhereASectionIsAHeadingAndOneThatRepeatsTheTabIsLeftOut() {
			var b = new GraphBuilder(new HashSet<ControlId>());
			var w = new TabWriter(b, "Material", sectionsAreGroups: false);
			w.Section(Id("material"), () => "MATERIAL");
			w.Text(Id("name"), () => "Sandstone");
			w.Section(Id("change"), () => "Change material");
			w.Text(Id("granite"), () => "Granite");
			w.EndSection();
			var render = b.Build();
			Assert.Equal<IEnumerable<string>>(new[] { "Sandstone", "Change material/Granite" }, Lines(render));
			Assert.False(render.Order[1].Parent.Focusable);
		}

		[Fact]
		public void ALineOutsideAnySectionStandsAtTheTop() {
			var b = new GraphBuilder(new HashSet<ControlId>());
			var w = new TabWriter(b, "Actions", sectionsAreGroups: false);
			w.Text(Id("a"), () => "Deconstruct");
			w.EndSection();
			var render = b.Build();
			Assert.Equal(1, w.Count);
			Assert.Null(render.Order[0].Parent?.Vtable.Announcements.FirstOrDefault(a => a.Kind == AnnouncementKinds.Label));
		}
	}
}
