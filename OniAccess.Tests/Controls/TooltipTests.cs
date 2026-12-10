using OniAccess.Speech;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Controls {
	/// <summary>A tooltip is cleaned into sentences, and spoken only as far as it adds to the
	/// line it belongs to.</summary>
	public class TooltipTests: System.IDisposable {
		public TooltipTests() {
			GraphAnnouncer.SpokenForm = TextFilter.FilterForSpeech;
		}

		public void Dispose() => GraphAnnouncer.SpokenForm = null;

		[Theory]
		[InlineData("Alpha\nBeta", "Alpha. Beta")]
		[InlineData("Alpha\n\n\nBeta", "Alpha. Beta")]
		[InlineData("\u2022 text", "text")]
		[InlineData("x \u2022 y", "x. y")]
		[InlineData("  text", "text")]
		// A full stop before a new line must not become two.
		[InlineData("Alpha.\nBeta", "Alpha. Beta")]
		// After a colon a space is pause enough, whatever the indent before the bullet.
		[InlineData("Label:\n    \u2022 Value", "Label: Value")]
		// A sentence the game wrapped by hand reads on.
		[InlineData("Total downtime in\nthe colony", "Total downtime in the colony")]
		[InlineData("Nutrient Bar \uFFFC", "Nutrient Bar")]
		[InlineData("Nutrient Bar \uE00F", "Nutrient Bar")]
		[InlineData("Nutrient Bar \uE00F, 21.9 \u00B0C", "Nutrient Bar, 21.9 \u00B0C")]
		[InlineData("", "")]
		[InlineData(null, null)]
		public void CleanTooltip(string raw, string cleaned) {
			Assert.Equal(cleaned, Spoken.CleanTooltip(raw));
		}

		[Fact]
		public void AColonBeforeANewLineLosesItsFullStopInSpeech() {
			// A room's entry: "<b>Effects:</b>" then a new line.
			string cleaned = Spoken.CleanTooltip("<b>Effects:</b>\nMorale: +2");
			Assert.Equal("Effects: Morale: +2", TextFilter.FilterForSpeech(cleaned));
		}

		[Theory]
		[InlineData("x", null, null)]
		[InlineData("", "tip", "tip")]
		[InlineData(null, "tip", "tip")]
		// A sentence that is one of the line's comma-separated parts is not said again.
		[InlineData("a, b", "a", null)]
		[InlineData("a, b", "c", "c")]
		// Part of a word is not a repeat.
		[InlineData("ab, c", "a", "a")]
		[InlineData("hello", "hello", null)]
		[InlineData("a, b", "a. b", null)]
		// The line as a whole, commas and all.
		[InlineData("Hello, world", "Hello, world.", null)]
		[InlineData("Gas vent", "gas vent", null)]
		[InlineData("a", "a. b. c.", "b. c")]
		public void OnlyWhatATooltipAddsIsKept(string own, string tooltip, string novel) {
			Assert.Equal(novel, GraphAnnouncer.NovelTooltip(own, tooltip));
		}

		// The user menu's tooltip: its first line ends in the key hint, settled before the lines
		// are joined (here the mod has the key and no stand-in, so it goes). A key before a comma
		// inside a sentence is part of it and stays.
		[Fact]
		public void AKeyHintEndingATooltipLineIsDroppedBeforeTheJoin() {
			GraphAnnouncer.LineForm = OniAccess.Input.GameKeyHint.Resolve;
			OniAccess.Input.GameKeyHint.Parse = name => (KKeyCode.Return, Modifier.None);
			OniAccess.Input.GameKeyHint.GameReceives = (key, modifier) => false;
			OniAccess.Input.GameKeyHint.ActionsOn = (key, modifier) => new global::Action[0];
			try {
				string menu = GraphAnnouncer.NovelTooltip("Disable Building",
					"Halt the use of this building <b><color=#F44A4A>[ENTER]</b></color>\n\nDisabled buildings consume no energy or resources");
				Assert.Equal("Halt the use of this building. Disabled buildings consume no energy or resources", TextFilter.FilterForSpeech(menu));
				string dig = GraphAnnouncer.NovelTooltip("Dig",
					"I can access the Dig Tool with <b><color=#F44A4A>[G]</b></color>, which allows me to select the area");
				Assert.Equal("I can access the Dig Tool with G, which allows me to select the area", TextFilter.FilterForSpeech(dig));
			} finally {
				GraphAnnouncer.LineForm = null;
				OniAccess.Tests.Input.GameKeyHintTests.RestoreSeams();
			}
		}

		[Fact]
		public void ATooltipThatStartsWithTheItemsNameSaysOnlyTheRest() {
			// A storage row: the tooltip still has the game's markup, and its first sentence is
			// the item's name.
			string novel = GraphAnnouncer.NovelTooltip("Nutrient Bar, 21.9 °C, 12.6 kg",
				"Nutrient Bar. <sprite=\"oni_sprite_assets\" name=\"germs\"> 2,125 germs [<link=\"FP\">Food Poisoning</link>].");
			Assert.Equal("2,125 germs [Food Poisoning]", TextFilter.FilterForSpeech(novel));
		}

		[Fact]
		public void ASentenceIsNotDroppedForMatchingTheRoleWord() {
			var node = new GraphNode {
				Id = ControlId.Structural("n"),
				Vtable = new NodeVtable {
					Announcements = new[] {
						new NodeAnnouncement(() => "Save", kind: AnnouncementKinds.Label),
						new NodeAnnouncement(() => "button", kind: AnnouncementKinds.Role),
						new NodeAnnouncement(() => "button. Saves the colony.", kind: AnnouncementKinds.Tooltip),
					},
				},
			};
			Assert.Equal("Save, button, button. Saves the colony", GraphAnnouncer.LeafText(node));
		}

		[Theory]
		// A line break in one and a space in the other are the same text.
		[InlineData("Wild\nGrowth", "Wild Growth")]
		[InlineData("Wild Growth", "Wild\nGrowth")]
		[InlineData("Count, Wild\nGrowth", "Wild Growth")]
		public void ALineBreakDoesNotMakeARepeatedTooltipNew(string own, string tooltip) {
			Assert.Null(GraphAnnouncer.NovelTooltip(own, Spoken.CleanTooltip(tooltip)));
		}

		[Fact]
		public void ATooltipThatBeginsWithTheLabelOnALineOfItsOwnKeepsOnlyTheRest() {
			// As the game wrote it, line breaks and all: the button's name in bold, then what it does.
			Assert.Equal("Returns all priorities to their defaults",
				GraphAnnouncer.NovelTooltip("Reset Priorities", "<b>Reset Priorities</b>\n\nReturns all priorities to their defaults."));
		}

		[Fact]
		public void ASentenceEndStaysASentenceEnd() {
			// A critter's tooltip: two paragraphs, the second after a line of its own, and a
			// sentence ending in a full stop. Neither end becomes a comma.
			string novel = GraphAnnouncer.NovelTooltip("Hatch",
				Spoken.CleanTooltip("Hatch\n\nHatches dig when there is no food nearby.\n\nThey eat rock. They lay eggs."));
			Assert.Equal("Hatches dig when there is no food nearby. They eat rock. They lay eggs", TextFilter.FilterForSpeech(novel));
			Assert.Equal("Hatches dig when there is no food nearby. They eat rock. They lay eggs",
				TextFilter.FilterForSpeech(GraphAnnouncer.NovelTooltip("Hatch", "Hatch\n\nHatches dig when there is no food nearby.\n\nThey eat rock. They lay eggs.")));
		}

		[Fact]
		public void ALineTheGameWrappedByHandReadsOn() {
			// A line break before a lower-case letter is inside a sentence, as the speech filter has it.
			Assert.Equal("Stores food until it is\nneeded",
				GraphAnnouncer.NovelTooltip("Fridge", "Stores food until it is\nneeded."));
			Assert.Equal("Stores food until it is needed",
				TextFilter.FilterForSpeech(GraphAnnouncer.NovelTooltip("Fridge", "Stores food until it is\nneeded.")));
		}
	}
}
