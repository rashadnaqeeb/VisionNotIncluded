using System.Collections.Generic;
using OniAccess.CrashDialog;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>
	/// The parts of the host's crash dialog reader that need no game: the cursor
	/// over the dialog's lines, and the text cleaning.
	/// </summary>
	public class CrashDialogTests {
		private static DialogLine Line(object thing) => new DialogLine(thing, () => thing.ToString());

		private static readonly object Title = "title", Trace = "trace", MoreInfo = "more info", Quit = "quit";

		// More Info adds the stack trace above the buttons: the cursor is still on
		// the button the player pressed, not on whatever took its position.
		[Fact]
		public void TheCursorStaysOnItsLineWhenTheDialogAddsLinesAboveIt() {
			var cursor = new LineList();
			var before = new List<DialogLine> { Line(Title), Line(MoreInfo), Line(Quit) };
			cursor.First(before);
			Assert.Same(MoreInfo, cursor.Move(before, 1).Thing);
			var after = new List<DialogLine> { Line(Title), Line(Trace), Line(MoreInfo), Line(Quit) };
			Assert.Same(MoreInfo, cursor.Current(after).Thing);
			Assert.Same(Quit, cursor.Move(after, 1).Thing);
		}

		// Report Crash goes away once pressed: the cursor lands on a line that is
		// still there, not past the end.
		[Fact]
		public void TheCursorLandsOnTheNearestLineWhenItsOwnIsGone() {
			var cursor = new LineList();
			var before = new List<DialogLine> { Line(Title), Line(MoreInfo), Line(Quit) };
			cursor.Last(before);
			var after = new List<DialogLine> { Line(Title), Line(MoreInfo) };
			Assert.Same(MoreInfo, cursor.Current(after).Thing);
		}

		[Fact]
		public void MovesStopAtTheEndsAndAnEmptyDialogHasNoLine() {
			var cursor = new LineList();
			var lines = new List<DialogLine> { Line(Title), Line(Quit) };
			Assert.Same(Title, cursor.Move(lines, -1).Thing);
			Assert.Same(Quit, cursor.Move(lines, 5).Thing);
			Assert.Same(Quit, cursor.Move(lines, 1).Thing);
			Assert.Null(cursor.Current(new List<DialogLine>()));
		}

		// The game's text goes through as written; only markup and line breaks go.
		[Fact]
		public void TextKeepsTheGamesWordsAndLosesItsMarkup() {
			Assert.Equal("There was an issue. Please submit a bug report at: https://forums.kleientertainment.com/",
				CrashDialogReader.Plain("There was an issue.\n\nPlease submit a bug report at:\n<u>https://forums.kleientertainment.com/</u>"));
			Assert.Equal("", CrashDialogReader.Plain(null));
		}
	}
}
