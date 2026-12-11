using System.Collections.Generic;

using OniAccess.Speech;
using OniAccess.UI.Controls;
using Xunit;

namespace OniAccess.Tests.Speech {
	/// <summary>
	/// Offline tests for the Alt+Up/Down line reviewer. The reviewer is a pull:
	/// it is handed the focused item's live announcement each press, and it
	/// splits and walks the lines up to its ends, re-splitting when the content
	/// changes. Tests cover the splitter, the stepping logic and the
	/// navigator's two hooks.
	/// </summary>
	public sealed class LineReviewTests: System.IDisposable {
		private static (string, bool, string) Check(string name, bool ok, string detail)
			=> (name, ok, ok ? "OK" : detail);

		private string _spoken;
		private readonly List<string> _sounds = new List<string>();
		private readonly System.Action<string> _playSound = Press.PlaySound;

		// Each test hears what the reviewer says through the speech manager's
		// way out, a line per frame as in the game.
		public LineReviewTests() {
			LineReview.Reset();
			SpeechManager.SendOverride = (text, interrupt) => _spoken = text;
			Press.PlaySound = _sounds.Add;
		}

		public void Dispose() {
			SpeechManager.Flush();
			SpeechManager.SendOverride = null;
			LineReview.Reset();
			Press.PlaySound = _playSound;
		}

		private void Step(string content, object focusKey, int direction) {
			LineReview.Step(content, focusKey, direction);
			SpeechManager.Flush();
		}

		private const string ABC = "A. B. C.";
		// Two arbitrary, distinct focus keys for the stepping tests.
		private const string K1 = "item-1";
		private const string K2 = "item-2";
		private static readonly string NothingToReview =
			(string)STRINGS.ONIACCESS.HELP.NOTHING_TO_REVIEW;

		// ========================================
		// Segmentation (announcement -> lines)
		// ========================================

		[Fact]
		private (string, bool, string) SegmentSplitsOnSentence() {
			// The Vitals morale cell shape: parts joined with ". ".
			var lines = LineReview.Segment("Mira, Morale, 7. Expectations: -5. Decor: +3.");
			bool ok = lines.Count == 3
				&& lines[0] == "Mira, Morale, 7."
				&& lines[1] == "Expectations: -5."
				&& lines[2] == "Decor: +3.";
			return Check("SegmentSplitsOnSentence", ok, string.Join(" | ", lines));
		}

		[Fact]
		private (string, bool, string) SegmentSplitsOnRawNewline() {
			// A newline survives as a line boundary because the split runs before
			// TextFilter would collapse it to a space.
			var lines = LineReview.Segment("First line\nSecond line\nThird line");
			bool ok = lines.Count == 3
				&& lines[0] == "First line"
				&& lines[1] == "Second line"
				&& lines[2] == "Third line";
			return Check("SegmentSplitsOnRawNewline", ok, string.Join(" | ", lines));
		}

		[Fact]
		private (string, bool, string) SegmentSplitsOnBullets() {
			// The game's bulleted lists come without line breaks; each item is a line.
			var lines = LineReview.Segment("Atmosphere: \u2022 Oxygen \u2022 Carbon Dioxide");
			bool ok = lines.Count == 3 && lines[0] == "Atmosphere:" && lines[1] == "Oxygen" && lines[2] == "Carbon Dioxide";
			return ("SegmentSplitsOnBullets", ok, ok ? "OK" : string.Join("|", lines));
		}

		[Fact]
		private (string, bool, string) SegmentFiltersEachLine() {
			var lines = LineReview.Segment("<b>Bold</b> text. <color=#fff>Colored</color> text.");
			bool ok = lines.Count == 2
				&& lines[0] == "Bold text."
				&& lines[1] == "Colored text.";
			return Check("SegmentFiltersEachLine", ok, string.Join(" | ", lines));
		}

		[Fact]
		private (string, bool, string) SegmentDropsEmptyLines() {
			// A fragment that filters to nothing must not become a blank line.
			var lines = LineReview.Segment("Real line.\n<sprite name=unknownsprite>\n\nAnother line.");
			bool ok = lines.Count == 2
				&& lines[0] == "Real line."
				&& lines[1] == "Another line.";
			return Check("SegmentDropsEmptyLines", ok, string.Join(" | ", lines));
		}

		[Fact]
		private (string, bool, string) SegmentEmptyInputYieldsNoLines() {
			bool ok = LineReview.Segment(null).Count == 0
				&& LineReview.Segment("").Count == 0;
			return Check("SegmentEmptyInputYieldsNoLines", ok, "expected no lines");
		}

		// ========================================
		// Stepping
		// ========================================

		[Fact]
		public void AStepPastTheLastLinePlaysTheBoundarySoundAndSaysNothing() {
			Step(ABC, K1, 1); Step(ABC, K1, 1); Step(ABC, K1, 1);
			Assert.Equal("C.", _spoken);
			Assert.Empty(_sounds);
			_spoken = null;
			Step(ABC, K1, 1); Step(ABC, K1, 1);
			Assert.Null(_spoken);
			Assert.Equal(new[] { "Slider_Boundary_High", "Slider_Boundary_High" }, _sounds.ToArray());
			Step(ABC, K1, -1); // the place is kept at the last line
			Assert.Equal("B.", _spoken);
		}

		[Fact]
		private (string, bool, string) FreshUpEntersFirstLine() {
			Step(ABC, K1, -1); // fresh state: enter at first line, not silence
			bool ok = _spoken == "A.";
			return Check("FreshUpEntersFirstLine", ok, $"spoken=\"{_spoken}\"");
		}

		[Fact]
		public void AStepBeforeTheFirstLinePlaysTheBoundarySoundAndSaysNothing() {
			Step(ABC, K1, 1); Step(ABC, K1, 1); Step(ABC, K1, -1);
			Assert.Equal("A.", _spoken);
			Assert.Empty(_sounds);
			_spoken = null;
			Step(ABC, K1, -1);
			Assert.Null(_spoken);
			Assert.Equal(new[] { "Slider_Boundary_Low" }, _sounds.ToArray());
			Step(ABC, K1, 1);
			Assert.Equal("B.", _spoken);
		}

		// The lines past the new end are gone: the last one left has not been heard.
		[Fact]
		public void BackFromBeyondAShortenedTextReadsItsLastLine() {
			Step(ABC, K1, 1); Step(ABC, K1, 1); Step(ABC, K1, 1);
			Step("A. D.", K1, -1);
			Assert.Equal("D.", _spoken);
			Assert.Empty(_sounds);
		}

		[Fact]
		private (string, bool, string) SameFocusContinues() {
			Step(ABC, K1, 1); string a = _spoken;
			Step(ABC, K1, 1); string b = _spoken; // same focus: advances, not rewinds
			bool ok = a == "A." && b == "B.";
			return Check("SameFocusContinues", ok, $"{a},{b}");
		}

		[Fact]
		private (string, bool, string) NewFocusRewinds() {
			Step(ABC, K1, 1); Step(ABC, K1, 1); // at B of first item
			Step("X. Y.", K2, 1); // a different item rewinds to its first line
			bool ok = _spoken == "X.";
			return Check("NewFocusRewinds", ok, $"spoken=\"{_spoken}\"");
		}

		[Fact]
		private (string, bool, string) LiveValueDoesNotRewind() {
			// Same focus, but its announced value ticks between presses. The cursor must
			// keep advancing instead of resetting to line 0 -- the bug the focus key fixes.
			Step("A. B. C.", K1, 1); string a = _spoken;
			Step("A. B. D.", K1, 1); string b = _spoken; // C changed to D
			Step("A. B. E.", K1, 1); string c = _spoken; // D changed to E
			bool ok = a == "A." && b == "B." && c == "E.";
			return Check("LiveValueDoesNotRewind", ok, $"{a},{b},{c}");
		}

		[Fact]
		private (string, bool, string) IdenticalContentNewFocusRewinds() {
			// Two distinct items whose announcements happen to be byte-identical. Moving
			// between them must still rewind, since the focus key changed.
			Step("A. B.", K1, 1); Step("A. B.", K1, 1); // at B
			Step("A. B.", K2, 1); // different item, same text -> rewind to A
			bool ok = _spoken == "A.";
			return Check("IdenticalContentNewFocusRewinds", ok, $"spoken=\"{_spoken}\"");
		}

		[Fact]
		private (string, bool, string) EmptyContentSaysNothing() {
			Step(null, K1, 1); string n1 = _spoken;
			_spoken = null;
			Step("", K1, -1); string n2 = _spoken;
			bool ok = n1 == NothingToReview && n2 == NothingToReview;
			return Check("EmptyContentSaysNothing", ok, $"\"{n1}\",\"{n2}\"");
		}

		[Fact]
		private (string, bool, string) AllMarkupContentSaysNothing() {
			// Non-empty input that filters away to nothing yields no lines, so the
			// reviewer reports nothing rather than speaking an empty string.
			Step("<sprite name=unknownsprite>", K1, 1);
			bool ok = _spoken == NothingToReview;
			return Check("AllMarkupContentSaysNothing", ok, $"spoken=\"{_spoken}\"");
		}


		[Fact]
		private void TheKeysReadTheNavigatorsFocusLiveAtEachPress() {
			string text = "A. B.";
			object focus = K1;
			LineReview.FocusedText = () => text;
			LineReview.FocusedIdentity = () => focus;
			LineReview.Next();
			SpeechManager.Flush();
			Assert.Equal("A.", _spoken);
			text = "A. Changed."; // the same item, a value that ticked
			LineReview.Next();
			SpeechManager.Flush();
			Assert.Equal("Changed.", _spoken);
			focus = K2; // focus moved: back to the first line
			LineReview.Previous();
			SpeechManager.Flush();
			Assert.Equal("A.", _spoken);
		}

		[Fact]
		private void WithNoNavigatorWiredThereIsNothingToReview() {
			LineReview.Next();
			SpeechManager.Flush();
			Assert.Equal(NothingToReview, _spoken);
		}
	}
}
