using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.Screens;
using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The reader for side screens added by Workshop mods, over a fake
	/// side screen's hierarchy.</summary>
	public class WorkshopSideScreenTests {
		private sealed class Fake: IWalkNode {
			public string Name { get; set; }
			public bool Active { get; set; } = true;
			public WalkKind Kind { get; set; }
			public bool HasText { get; set; }
			public IWalkNode Parent { get; set; }
			public List<IWalkNode> Kids = new List<IWalkNode>();
			public IReadOnlyList<IWalkNode> Children => Kids;
		}

		private static Fake Node(string name, WalkKind kind = WalkKind.None, params Fake[] children) {
			var node = new Fake { Name = name, Kind = kind, HasText = kind == WalkKind.Text };
			foreach (var child in children) {
				child.Parent = node;
				node.Kids.Add(child);
			}
			return node;
		}

		private static Fake Text(string name) => Node(name, WalkKind.Text);

		// What a line is, as the test names nodes: "kind node [label] [units]".
		private static string Describe(WalkLine line) =>
			line.Kind + " " + line.Node.Name
			+ (line.Label != null ? " label=" + line.Label.Name : "")
			+ (line.Units != null ? " units=" + line.Units.Name : "");

		[Fact]
		public void AFakeModScreenReadsItsControlsWithTheirNamesAndItsLooseTexts() {
			var hidden = Node("Hidden", WalkKind.Button, Text("HiddenText"));
			hidden.Active = false;
			var blank = Text("BlankText");
			blank.HasText = false;
			var content = Node("Content", WalkKind.None,
				Text("Intro"),
				// A row: its toggle is named by the text beside it, which is not read again.
				Node("Row", WalkKind.None, Text("RowLabel"), Node("RowToggle", WalkKind.Toggle), Node("Arrow", WalkKind.MultiToggle)),
				// A slider with its name inside it.
				Node("Slider", WalkKind.Slider, Text("SliderName")),
				// A number field between its name and its units.
				Node("Field", WalkKind.None, Text("FieldName"), Node("Number", WalkKind.NumberField), Text("Kg")),
				Node("Go", WalkKind.Button, Text("GoText")),
				hidden,
				blank,
				Node("Scrollbar Vertical", WalkKind.Slider),
				Node("increment", WalkKind.Button));
			var screen = Node("Screen", WalkKind.None,
				Node("TitleBar", WalkKind.None, Text("Title")),
				content,
				Text("Footer"));

			var lines = WorkshopWalk.Plan(screen, content).Select(Describe);

			Assert.Equal(string.Join("\n", new[] {
				"Text Intro",
				"Toggle RowToggle label=RowLabel",
				"Slider Slider label=SliderName",
				"NumberField Number label=FieldName units=Kg",
				"Button Go",
				"Text Footer",
			}), string.Join("\n", lines));
		}

		[Fact]
		public void ATextFollowedByAControlNamesThatControlAndIsNotAFieldsUnits() {
			var row = Node("Row", WalkKind.None,
				Text("Mass"), Node("Number", WalkKind.NumberField), Text("Speed"), Node("SpeedSlider", WalkKind.Slider));
			var lines = WorkshopWalk.Plan(Node("Screen", WalkKind.None, row), null).Select(Describe);
			Assert.Equal(string.Join("\n", new[] {
				"NumberField Number label=Mass",
				"Slider SpeedSlider label=Speed",
			}), string.Join("\n", lines));
		}

		private sealed class ModSideScreen: SideScreenContent {
			public override bool IsValidForTarget(UnityEngine.GameObject target) => false;
		}

		[Fact]
		public void OnlyAClassFromOutsideTheGameIsReadByTheWorkshopReader() {
			Assert.True(WorkshopSideScreenSection.Reads(typeof(ModSideScreen)));
			Assert.False(WorkshopSideScreenSection.Reads(typeof(TelepadSideScreen)));
		}

		[Fact]
		public void AModSideScreenGoesToTheWorkshopReader() {
			SideScreens.Reset();
			SecondaryScreens.Reset();
			ScreenManager.Reset();
			try {
				SideScreenCatalog.RegisterAll();
				Assert.Null(SideScreens.Find(typeof(ModSideScreen)));
				Assert.IsType<WorkshopSideScreenSection>(SideScreens.Unknown);
			} finally {
				SideScreens.Reset();
				SecondaryScreens.Reset();
				ScreenManager.Reset();
			}
		}
	}
}
