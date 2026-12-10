using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.Speech;

namespace OniAccess.UI {
	/// <summary>
	/// The navigation contract <see cref="Navigation"/> drives: bind to a screen, take the menu
	/// keys, keep focus established, and announce focus changes. The implementation is
	/// <see cref="GraphNavigator"/>, where announcements are pulled: focus is compared every frame
	/// and a change is spoken exactly once whatever caused it, so screens never decide at a call
	/// site whether to announce.
	/// </summary>
	public abstract class Navigator {
		protected Screen Screen { get; set; }

		/// <summary>True when something is focused (the navigator owns the menu keys); false on an
		/// unfocused screen, where the map has the keyboard.</summary>
		public abstract bool HasFocus { get; }

		/// <summary>Bind to a screen. Attaching the same screen again keeps focus and what was
		/// last spoken; a new screen resets both.</summary>
		public abstract void Attach(Screen screen);

		/// <summary>Drop focus back to the screen's unfocused state, the same place Tab past the
		/// end lands. On a <see cref="Screen.StartUnfocused"/> screen the keyboard returns to the
		/// map and stays there; on other screens focus is established again next frame.</summary>
		public abstract void Blur();

		/// <summary>The per-frame pull, called after the focused screen updates: establish focus
		/// when the screen has content, and announce any focus change exactly once.</summary>
		public abstract void EnsureFocus();

		public abstract bool OnInputJustPressed(InputAction action);

		/// <summary>Per-frame hook for typed characters (type-ahead search).</summary>
		public virtual void TickTypeahead() { }

		/// <summary>A screen closed: drop its navigation state, so reopening starts fresh. A
		/// screen that is only covered keeps its state.</summary>
		public virtual void ScreenClosed(Screen screen) { }

		/// <summary>Move focus to a node by id. <see cref="EnsureFocus"/> applies the request at
		/// the next render that has content, so a node an action has just added can be focused;
		/// when the node is not in that render the request is dropped. With
		/// <paramref name="quiet"/> the landing is not spoken, for a node the player has just
		/// heard. With <paramref name="byKey"/> the move is the answer to a key the player just
		/// pressed (a screen's own key that jumps somewhere), and its landing is spoken as one.
		///
		/// A request is for the focused screen. One made for a screen that is about to get the
		/// focus (by a screen over it as it closes, or by a screen's own <c>OnFocus</c>, which
		/// runs before the navigator turns to it) names that screen in <paramref name="on"/>,
		/// and is applied once the screen has the focus.</summary>
		public virtual void FocusNode(Graph.ControlId id, bool quiet = false, bool byKey = false, Screen on = null) { }

		/// <summary>Move focus into a Tab stop: onto its remembered node, else its selected one,
		/// else its first.</summary>
		public virtual void FocusStop(object stopKey, bool byKey = false, Screen on = null) { }

		/// <summary>Move focus to the row of a table that stands for <paramref name="rowRef"/>,
		/// in <paramref name="column"/> (0 is the row's own name; -1 keeps the column focus is
		/// in). A row with no cell in that column is entered at its first cell.</summary>
		public virtual void FocusRow(object rowRef, int column = -1, bool quiet = false, bool byKey = false, Screen on = null) { }

		/// <summary>The one place the navigator speaks from. The caller names the kind of line;
		/// how it is spoken is the speech layer's business.</summary>
		protected static void Speak(string text, SpeechKind kind) {
			if (!string.IsNullOrEmpty(text)) Navigation.Say(text, kind);
		}
	}
}
