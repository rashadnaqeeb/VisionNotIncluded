using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Controls {
	/// <summary>The parts of the control helpers that need no live control.</summary>
	public class ControlValueTests {
		[Theory]
		[InlineData(AdjustStep.Small, 1f)]
		[InlineData(AdjustStep.Medium, 10f)]
		[InlineData(AdjustStep.Large, 100f)]
		[InlineData(AdjustStep.Huge, 1000f)]
		public void AWholeNumberSliderStepsByFixedAmounts(AdjustStep step, float size) {
			Assert.Equal(size, Set.StepSize(wholeNumbers: true, range: 50f, step));
		}

		[Theory]
		[InlineData(AdjustStep.Small, 2f)]
		[InlineData(AdjustStep.Medium, 20f)]
		[InlineData(AdjustStep.Large, 50f)]
		[InlineData(AdjustStep.Huge, 100f)]
		public void AnyOtherSliderStepsByPartsOfItsRange(AdjustStep step, float size) {
			Assert.Equal(size, Set.StepSize(wholeNumbers: false, range: 200f, step), 3);
		}

		[Theory]
		// Four states: off, selected, disabled, and both.
		[InlineData(0, 4, "off")]
		[InlineData(1, 4, "selected")]
		[InlineData(2, 4, "disabled")]
		[InlineData(3, 4, "selected, disabled")]
		// Two or three: the last is on, one between is mixed.
		[InlineData(0, 2, "off")]
		[InlineData(1, 2, "on")]
		[InlineData(1, 3, "mixed")]
		[InlineData(2, 3, "on")]
		public void AMultiToggleSaysTheStateItShows(int state, int count, string words) {
			Assert.Equal(words, Spoken.MultiToggleState(state, count));
		}

		[Theory]
		[InlineData("", true)]
		[InlineData("  \n", true)]
		// Zero-width characters, which the game uses as placeholders.
		[InlineData("\u200B\u200B", true)]
		// What TextMeshPro gives for a label it has not laid out.
		[InlineData("\0\0\0", true)]
		[InlineData("\u200Ba", false)]
		public void BlankText(string text, bool blank) {
			Assert.Equal(blank, Spoken.IsBlank(text));
		}

		[Theory]
		[InlineData("hello", "hllo", "e")]
		[InlineData("a b", "ab", "space")]
		[InlineData("hello world", "hello", " world")]
		// Typing and replacing are silent.
		[InlineData("helo", "hello", null)]
		[InlineData("cat", "cot", null)]
		public void OnlyADeletionIsSpoken(string before, string after, string said) {
			Assert.Equal(said, TextEdit.Removed(before, after));
		}

		[Theory]
		// "27" selected and 7 typed over it: a replacement, though the texts alone look like the 2 deleted.
		[InlineData("27", "7", 0, 2, null)]
		// The selection deleted: what it held.
		[InlineData("27", "", 0, 2, "27")]
		[InlineData("hello world", "hello", 11, 5, " world")]
		// No selection: the texts are compared.
		[InlineData("27", "2", 2, 2, "7")]
		[InlineData("27", "277", 2, 2, null)]
		public void TypingOverASelectionIsSilentAndDeletingItSaysIt(string before, string after, int anchor, int caret, string said) {
			Assert.Equal(said, TextEdit.Changed(before, after, anchor, caret));
		}

		[Theory]
		// One private-use character per sprite the game drew in a label (the germ icon, U+E00F).
		[InlineData("Nutrient Bar \uE00F", "Nutrient Bar ")]
		[InlineData("\uE00F\uE010Meal Lice", "Meal Lice")]
		[InlineData("Bar \uFFFC", "Bar ")]
		// The null characters of a label not yet laid out.
		[InlineData("abc\0\0", "abc")]
		[InlineData("plain", "plain")]
		public void ALabelLosesThePlaceholdersTextMeshProPutsInIt(string parsed, string spoken) {
			Assert.Equal(spoken, Spoken.WithoutPlaceholders(parsed));
		}

		[Fact]
		public void OnlyTheFieldsOwnSelectionIsGivenUp() {
			object field = new object();
			object panel = new object();
			Assert.True(Press.IsSelected(field, field));
			// Another object selected (a panel that closes when it loses the selection) is left alone.
			Assert.False(Press.IsSelected(panel, field));
			Assert.False(Press.IsSelected(null, field));
		}

		[Theory]
		[InlineData("1000 g", "1000")]
		[InlineData("1,000.5 kg", "1,000.5")]
		[InlineData("-5.5 \u00B0C", "-5.5")]
		[InlineData("42", "42")]
		[InlineData("50%", "50")]
		[InlineData("Every 2 cycles", null)]
		[InlineData("", null)]
		public void ANumberFieldsEditStartsFromTheNumberItShows(string shown, string bare) {
			Assert.Equal(bare, TextEdit.BareNumber(shown));
		}

		[Theory]
		[InlineData("abc", "Editing, abc")]
		[InlineData("", "Editing")]
		[InlineData(null, "Editing")]
		public void AnEmptyFieldSaysTheWordAlone(string text, string said) {
			Assert.Equal(said, TextEdit.WithText("Editing", text));
		}

		[Fact]
		public void TypingOverASelectionSaysNothingWhileTheCaretSettles() {
			// "27" all selected. The player types 7: the text changes at once, and the field
			// reports its caret and the end of its selection a frame or two later.
			var changes = new TextEdit.TextChanges();
			changes.Baseline("27", 2, 0);
			Assert.Null(changes.Observe("27", 2, 0, false));  // the frame after the baseline
			Assert.Null(changes.Observe("7", 2, 0, false));   // typed over: silent
			Assert.Null(changes.Observe("7", 1, 1, false));   // the caret catches up: not "blank"
			Assert.Null(changes.Observe("7", 1, 1, false));
			Assert.Null(changes.Observe("7", 1, 1, false));
			// From then on a caret key speaks again.
			Assert.Equal("7", changes.Observe("7", 0, 0, false));
			Assert.Equal("blank", changes.Observe("7", 1, 1, false));
		}

		[Fact]
		public void ADeletionIsSpokenEvenWhileTheLastOneSettles() {
			// Backspace held: one character goes every frame or two.
			var changes = new TextEdit.TextChanges();
			changes.Baseline("abc", 3, 3);
			changes.Observe("abc", 3, 3, false);
			Assert.Equal("c", changes.Observe("ab", 3, 3, false));
			Assert.Equal("b", changes.Observe("a", 2, 2, false));
			Assert.Null(changes.Observe("a", 1, 1, false));
		}

		[Fact]
		public void CaretAndSelectionKeysSpeakAsTheyDid() {
			var changes = new TextEdit.TextChanges();
			changes.Baseline("ab cd", 0, 0);
			changes.Observe("ab cd", 0, 0, false);
			Assert.Equal("b", changes.Observe("ab cd", 1, 1, false));
			Assert.Equal("cd", changes.Observe("ab cd", 2, 2, true));      // by word
			Assert.Equal(" cd", changes.Observe("ab cd", 5, 2, false));    // Shift+End: what was selected
			Assert.Equal("blank", changes.Observe("ab cd", 5, 5, false));  // the selection given up
		}

		[Theory]
		[InlineData(50f, 1, "Slider_Move")]
		[InlineData(100f, 1, "Slider_Boundary_High")]
		[InlineData(0f, -1, "Slider_Boundary_Low")]
		// Leaving an end is a move.
		[InlineData(100f, -1, "Slider_Move")]
		[InlineData(0f, 1, "Slider_Move")]
		public void ASliderMarksItsEndsWithTheBoundarySound(float value, int sign, string sound) {
			Assert.Equal(sound, Set.SliderSound(value, 0f, 100f, sign));
		}

		[Theory]
		[InlineData(0, 1, 3, 1)]
		[InlineData(2, 1, 3, 0)]
		[InlineData(0, -1, 3, 2)]
		// Nothing chosen: Right is the first, Left the last.
		[InlineData(-1, 1, 3, 0)]
		[InlineData(-1, -1, 3, 2)]
		public void APickerStepsToTheNeighbourAndGoesRound(int current, int sign, int count, int lands) {
			Assert.Equal(lands, ControlNodes.PickerStep(current, sign, count));
		}

		[Fact]
		public void ADropdownRowIsItsOptionUnderItsDropdown() {
			var pilot = new object();
			var other = new object();
			var crew = ControlId.Structural("crew");
			// The game made the dropdown and its rows anew: the same option is the same row.
			Assert.Equal(new GraphBuilderControls.DropDownRowKey(crew, pilot), new GraphBuilderControls.DropDownRowKey(ControlId.Structural("crew"), pilot));
			Assert.NotEqual(new GraphBuilderControls.DropDownRowKey(crew, pilot), new GraphBuilderControls.DropDownRowKey(crew, other));
			Assert.NotEqual(new GraphBuilderControls.DropDownRowKey(crew, pilot), new GraphBuilderControls.DropDownRowKey(ControlId.Structural("cargo"), pilot));
			// The game's empty row has no option.
			Assert.Equal(new GraphBuilderControls.DropDownRowKey(crew, null), new GraphBuilderControls.DropDownRowKey(crew, null));
		}

		[Fact]
		public void ASliderSettingIsWrittenWithItsDecimalsAndUnits() {
			Assert.Equal("5.0 s", ControlNodes.SliderText(5f, 1, " s"));
			Assert.Equal("40%", ControlNodes.SliderText(40.4f, -1, "%"));
		}

		[Theory]
		// Growing to the right from an anchor at 0.
		[InlineData(0, 2, 0, 5, "llo")]
		// Shrinking: the part given up.
		[InlineData(0, 5, 0, 4, "o")]
		// A new selection altogether (select all): the whole of it.
		[InlineData(3, 3, 0, 5, "hello")]
		public void ASelectionSaysWhatItGainedOrLost(int oldAnchor, int oldCaret, int anchor, int caret, string said) {
			Assert.Equal(said, TextEdit.SelectionChange(oldAnchor, oldCaret, anchor, caret, "hello"));
		}

		[Theory]
		[InlineData("ab cd", 0, "a", "ab")]
		[InlineData("ab cd", 2, "space", "cd")]
		[InlineData("ab cd", 5, "blank", "blank")]
		public void TheCaretSaysWhatIsToItsRight(string text, int caret, string character, string word) {
			Assert.Equal(character, TextEdit.CharAt(text, caret));
			Assert.Equal(word, TextEdit.WordAt(text, caret));
		}
	}
}
