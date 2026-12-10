using OniAccess.Speech;
using Xunit;

namespace OniAccess.Tests.Speech {
	/// <summary>
	/// Offline tests for the filter every spoken line passes through. The
	/// sprite words and the plant mutation label are the mod's and the game's
	/// own strings, read as they are in English.
	/// </summary>
	static class TextFilterTests {
		private static (string, bool, string) Assert(string name, bool ok, string detail)
			=> (name, ok, ok ? "OK" : detail);

		[Fact]
		private static (string, bool, string) TextFilterStripsBold() {
			string result = TextFilter.FilterForSpeech("<b>Warning</b>");
			bool ok = result == "Warning";
			return Assert("TextFilterStripsBold", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsColor() {
			string result = TextFilter.FilterForSpeech("<color=#FF0000>Hot</color>");
			bool ok = result == "Hot";
			return Assert("TextFilterStripsColor", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsNested() {
			string result = TextFilter.FilterForSpeech("<b><color=red>Alert</color></b>");
			bool ok = result == "Alert";
			return Assert("TextFilterStripsNested", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterConvertsSpriteToText() {
			string result = TextFilter.FilterForSpeech("<sprite name=warning>Pipe broken");
			bool ok = result == "warning: Pipe broken";
			return Assert("TextFilterConvertsSpriteToText", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsUnregisteredSprite() {
			string result = TextFilter.FilterForSpeech("<sprite name=decorative_icon>text");
			bool ok = result == "text";
			return Assert("TextFilterStripsUnregisteredSprite", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsTmpBracketSprites() {
			string result = TextFilter.FilterForSpeech("[icon_name] some text");
			bool ok = result == "some text";
			return Assert("TextFilterStripsTmpBracketSprites", ok, $"got \"{result}\"");
		}

		// The game's "Tutorial: Basic Controls" as its label gives it (key names
		// in brackets, the colour already gone): every key must be heard.
		[Fact]
		private static (string, bool, string) TextFilterKeepsKeyNamesInASentence() {
			string result = TextFilter.FilterForSpeech(
				"\u2022 I can use [A] and [D] to pan my view left and right, and [W] and [S] to pan up and down."
				+ "\n\n\u2022 [MOUSE SCROLL UP] lets me zoom in, and [MOUSE SCROLL DOWN] zooms out."
				+ "\n\n\u2022 [H] returns my view to the Printing Pod."
				+ "\n\n\u2022 I can speed or slow my perception of time using the top left corner buttons, or by pressing [NUM +] or [NUM -]. Pressing [SPACE] will pause the flow of time entirely."
				+ "\n\n\u2022 I'll keep records of everything I discover in my personal DATABASE [U] to refer back to if I forget anything important.");
			string want = "I can use A and D to pan my view left and right, and W and S to pan up and down."
				+ " MOUSE SCROLL UP lets me zoom in, and MOUSE SCROLL DOWN zooms out."
				+ " H returns my view to the Printing Pod."
				+ " I can speed or slow my perception of time using the top left corner buttons, or by pressing NUM + or NUM -. Pressing SPACE will pause the flow of time entirely."
				+ " I'll keep records of everything I discover in my personal DATABASE U to refer back to if I forget anything important.";
			return Assert("TextFilterKeepsKeyNamesInASentence", result == want, $"got \"{result}\"");
		}

		[Theory]
		// The same text with the game's markup still on it
		[InlineData("Pressing <b><color=#F44A4A>[SPACE]</b></color> will pause, <b><color=#F44A4A>[CTRL + Z]</b></color> undoes", "Pressing SPACE will pause, CTRL + Z undoes")]
		// A key hint after a label or a tooltip's first line is still dropped
		[InlineData("<b>Dig</b> <b><color=#F44A4A>[G]</b></color>\n\nDig out tiles", "Dig. Dig out tiles")]
		[InlineData("Cancel [ESCAPE]", "Cancel")]
		// The game's Dig tutorial: a key before a comma is part of the sentence
		[InlineData("I can access the Dig Tool with <b><color=#F44A4A>[G]</b></color>, which allows me to select", "I can access the Dig Tool with G, which allows me to select")]
		// A key that is the whole line is not a hint on anything
		[InlineData("[TAB]", "TAB")]
		// Bracketed words that are not a key are the game's text
		[InlineData("[LOG BEGINS]\n\nSubject [REDACTED] was moved.\n\n[LOG ENDS]", "[LOG BEGINS]. Subject [REDACTED] was moved. [LOG ENDS]")]
		[InlineData("The file was [REDACTED]", "The file was [REDACTED]")]
		// A sprite token and a number in brackets, as before
		[InlineData("[icon_name] some text [ui_arrow_2]", "some text")]
		[InlineData("Growing [45%] [LIFE CYCLE: 3]", "Growing 45% [LIFE CYCLE: 3]")]
		private static (string, bool, string) TextFilterTellsKeyNamesFromOtherBrackets(string text, string want) {
			string result = TextFilter.FilterForSpeech(text);
			return Assert("TextFilterTellsKeyNamesFromOtherBrackets", result == want, $"\"{text}\" gave \"{result}\"");
		}

		// A tooltip's lines joined with commas before they are spoken: the hint that ended
		// the first line must go before the join, markup and all, and a key in a sentence stays.
		[Theory]
		[InlineData("Halt the use of this building <b><color=#F44A4A>[ENTER]</b></color>", "Halt the use of this building<b><color=#F44A4A></b></color>")]
		[InlineData("<b>Dig</b> [G]", "<b>Dig</b>")]
		[InlineData("I can access the Dig Tool with <b><color=#F44A4A>[G]</b></color>, which allows me to dig", "I can access the Dig Tool with <b><color=#F44A4A>[G]</b></color>, which allows me to dig")]
		[InlineData("<b><color=#F44A4A>[TAB]</b></color>", "<b><color=#F44A4A>[TAB]</b></color>")]
		[InlineData("The file was [REDACTED]", "The file was [REDACTED]")]
		[InlineData("Disabled buildings consume no energy or resources", "Disabled buildings consume no energy or resources")]
		private static (string, bool, string) TextFilterDropsTheKeyHintOfOneLine(string line, string want) {
			TextFilter.SplitKeyHint(line, out string result, out _);
			return Assert("TextFilterDropsTheKeyHintOfOneLine", result == want, $"\"{line}\" gave \"{result}\"");
		}

		// A line-start "- " is a bullet: gone, the line break a pause. Any other hyphen or minus stays.
		[Theory]
		[InlineData("- Basic Black Shoes\n- Basic Black Pants", "Basic Black Shoes. Basic Black Pants")]
		[InlineData("Outfit:\n  - Basic Black Shoes", "Outfit: Basic Black Shoes")]
		[InlineData("-5 \u00B0C\n-12 kg", "-5 \u00B0. -12 kg")]
		[InlineData("Range 10 - 20, change -3%", "Range 10 - 20, change -3%")]
		[InlineData("Air-conditioned - cold", "Air-conditioned - cold")]
		private static (string, bool, string) TextFilterTreatsALineStartDashAsABullet(string text, string want) {
			string result = TextFilter.FilterForSpeech(text);
			return Assert("TextFilterTreatsALineStartDashAsABullet", result == want, $"\"{text}\" gave \"{result}\"");
		}

		// A character nothing reads between two spaces must not keep them apart.
		[Theory]
		[InlineData("Total change per cycle: \u200B +5%", "Total change per cycle: +5%")]
		[InlineData("Total change per cycle: \uE00F +5%", "Total change per cycle: +5%")]
		[InlineData("Total change per cycle:  ", "Total change per cycle:")]
		[InlineData("soft\u00ADhyphen", "softhyphen")]
		private static (string, bool, string) TextFilterDropsCharactersNothingReads(string text, string want) {
			string result = TextFilter.FilterForSpeech(text);
			return Assert("TextFilterDropsCharactersNothingReads", result == want, $"\"{text}\" gave \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterHandlesLinkTags() {
			string result = TextFilter.FilterForSpeech("<link=\"LINK_ID\">Click here</link>");
			bool ok = result == "Click here";
			return Assert("TextFilterHandlesLinkTags", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterNormalizesWhitespace() {
			string result = TextFilter.FilterForSpeech("word1   word2\n\nword3");
			bool ok = result == "word1 word2 word3";
			return Assert("TextFilterNormalizesWhitespace", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterHandlesEmptyAndNull() {
			string nullResult = TextFilter.FilterForSpeech(null);
			string emptyResult = TextFilter.FilterForSpeech("");

			bool ok = nullResult == "" && emptyResult == "";
			return Assert("TextFilterHandlesEmptyAndNull", ok,
				$"null->\"{nullResult}\", empty->\"{emptyResult}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterPreservesPlainText() {
			string input = "Copper Ore, 200 kg, 25\u00B0C";
			string result = TextFilter.FilterForSpeech(input);
			bool ok = result == "Copper Ore, 200 kg, 25\u00B0";
			return Assert("TextFilterPreservesPlainText", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsHotkey() {
			string result = TextFilter.FilterForSpeech("Build a Ladder {Hotkey}");
			bool ok = result == "Build a Ladder";
			return Assert("TextFilterStripsHotkey", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsSizeStyle() {
			string result = TextFilter.FilterForSpeech("<size=10><style=\"KKeyword\">text</style></size>");
			bool ok = result == "text";
			return Assert("TextFilterStripsSizeStyle", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterUnclosedTag() {
			string result = TextFilter.FilterForSpeech("<b>Bold text");
			bool ok = result == "Bold text";
			return Assert("TextFilterUnclosedTag", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterMismatchedTags() {
			string result = TextFilter.FilterForSpeech("<b>text</color>");
			bool ok = result == "text";
			return Assert("TextFilterMismatchedTags", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterSpriteNameCaseInsensitive() {
			string result = TextFilter.FilterForSpeech("<sprite name=WARNING>text");
			bool ok = result == "warning: text";
			return Assert("TextFilterSpriteNameCaseInsensitive", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterReplacesMasculineOrdinalDegree() {
			string result = TextFilter.FilterForSpeech("21.9 \u00BAC");
			bool ok = result == "21.9 \u00B0";
			return Assert("TextFilterReplacesMasculineOrdinalDegree", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsTempUnitCelsius() {
			string result = TextFilter.FilterForSpeech("21.9 \u00B0C");
			bool ok = result == "21.9 \u00B0";
			return Assert("TextFilterStripsTempUnitCelsius", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsTempUnitFahrenheit() {
			string result = TextFilter.FilterForSpeech("71.4 \u00B0F");
			bool ok = result == "71.4 \u00B0";
			return Assert("TextFilterStripsTempUnitFahrenheit", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterPreservesKelvin() {
			string result = TextFilter.FilterForSpeech("294.3 K");
			bool ok = result == "294.3 K";
			return Assert("TextFilterPreservesKelvin", ok, $"got \"{result}\"");
		}

		// A label that holds several facts, one per line, is spoken with a pause
		// between them, and a sentence wrapped by hand reads on.
		[Theory]
		[InlineData("Atmosphere: Oxygen\nPolluted Oxygen\nCarbon Dioxide", "Atmosphere: Oxygen. Polluted Oxygen. Carbon Dioxide")]
		[InlineData("Uptime:\nThis Cycle: 0%\nLast Cycle: 0%", "Uptime: This Cycle: 0%. Last Cycle: 0%")]
		[InlineData("<b>Category</b>: Industrial machinery\n<b>Submergible</b>", "Category: Industrial machinery. Submergible")]
		[InlineData("Total downtime in\nthe colony", "Total downtime in the colony")]
		[InlineData("Done.\nNext", "Done. Next")]
		[InlineData("\u2022 dig here\n\u2022 mop there", "dig here. mop there")]
		[InlineData("Line\r\n\r\nOther\n", "Line. Other")]
		// A key hint in brackets at the end of a line does not take the break with it.
		[InlineData("Halt the use of this building <b><color=#F44A4A>[ENTER]</b></color>\n\nDisabled buildings consume no energy", "Halt the use of this building. Disabled buildings consume no energy")]
		public static void LineBreaksAndBulletsArePauses(string text, string spoken) {
			Xunit.Assert.Equal(spoken, TextFilter.FilterForSpeech(text));
		}

		// A status name with what it lacks on the next line, and a heading with its
		// list: the heading's colon is the pause, as it always was.
		[Theory]
		[InlineData("No Liquid Intake\nWater", "No Liquid Intake. Water")]
		[InlineData("No Liquid Intake\n\u2022 Water", "No Liquid Intake. Water")]
		[InlineData("\n<b>Category</b>:\n    \u2022 Toilet\n    \u2022 Plumbing", "Category: Toilet. Plumbing")]
		public static void AHeadingAndTheLinesUnderIt(string text, string spoken) {
			Xunit.Assert.Equal(spoken, TextFilter.FilterForSpeech(text));
		}

		// The unit letter goes from a temperature, not from a unit the degree divides.
		[Theory]
		[InlineData("1.000 (DTU/g)/\u00B0C", "1.000 (DTU/g)/\u00B0C")]
		[InlineData("0.600 (DTU/(m*s))/\u00B0F", "0.600 (DTU/(m*s))/\u00B0F")]
		[InlineData("required to heat 1 g by 1 \u00B0C", "required to heat 1 g by 1 \u00B0")]
		[InlineData("25 \u00BAC, 1.000 (DTU/g)/\u00BAC", "25 \u00B0, 1.000 (DTU/g)/\u00B0C")]
		public static void ACompoundUnitKeepsItsTemperatureUnit(string text, string spoken) {
			Xunit.Assert.Equal(spoken, TextFilter.FilterForSpeech(text));
		}

		// What a removed key hint, tag or trailing space leaves in front of a comma.
		[Theory]
		[InlineData("Halt the use of this building <b></b>, Disabled", "Halt the use of this building, Disabled")]
		[InlineData("Wild Growth , 12%", "Wild Growth, 12%")]
		[InlineData("Halt the use of this building <b><color=#F44A4A></b></color>. Disabled", "Halt the use of this building. Disabled")]
		[InlineData("Gap . End .", "Gap. End.")]
		[InlineData("Version 1 .5 and .NET", "Version 1 .5 and .NET")]
		public static void NoGapIsLeftInFrontOfAComma(string text, string spoken) {
			Xunit.Assert.Equal(spoken, TextFilter.FilterForSpeech(text));
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsBullet() {
			string result = TextFilter.FilterForSpeech("\u2022 One or more Duplicants are missing a bed");
			bool ok = result == "One or more Duplicants are missing a bed";
			return Assert("TextFilterStripsBullet", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterPreservesNumericBrackets() {
			string result = TextFilter.FilterForSpeech("Growing [45%]");
			bool ok = result == "Growing 45%";
			return Assert("TextFilterPreservesNumericBrackets", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsControlChars() {
			string result = TextFilter.FilterForSpeech("Hello\x00World");
			bool ok = result == "HelloWorld";
			return Assert("TextFilterStripsControlChars", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterCombinedMarkup() {
			string result = TextFilter.FilterForSpeech(
				"<sprite name=warning><b><color=red>Overheat [45%]</color></b> {Hotkey}Ctrl+X");
			bool ok = result == "warning: Overheat 45%";
			return Assert("TextFilterCombinedMarkup", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterStripsOriginalMutation() {
			string result = TextFilter.FilterForSpeech("Mealwood (Original)");
			bool ok = result == "Mealwood";
			return Assert("TextFilterStripsOriginalMutation", ok, $"got \"{result}\"");
		}

		[Fact]
		private static (string, bool, string) TextFilterPreservesMutatedPlant() {
			string result = TextFilter.FilterForSpeech("Mealwood (Squashed, Exuberant)");
			bool ok = result == "Mealwood (Squashed, Exuberant)";
			return Assert("TextFilterPreservesMutatedPlant", ok, $"got \"{result}\"");
		}
	}
}
