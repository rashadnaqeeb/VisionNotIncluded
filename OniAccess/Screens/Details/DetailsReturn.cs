using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The details screen going away for a tool and coming back.
	///
	/// When another tool takes over from the tool the details screen was shown
	/// under (copy settings and move to from the user menu, the cluster map's
	/// destination pick from a side screen), the game deselects and hides the
	/// details screen. The screen
	/// keeps the player's place by itself. If the game then selects the same
	/// thing again, the screen continues where it was: its name is not spoken
	/// again, and the control focus returns to is read.
	///
	/// A tool mode that has already told the player what happened calls
	/// <see cref="Quietly"/> as its tool ends, and then nothing at all is read
	/// on the return. No other thread sets any state of the details screen.
	/// </summary>
	public static class DetailsReturn {
		private static bool _quiet;

		/// <summary>If the game brings the details screen back for the thing it
		/// was showing when the tool took over, it says nothing as it returns.
		/// Without a return there is nothing to undo: the request is dropped with
		/// the kept place.</summary>
		public static void Quietly() => _quiet = true;

		/// <summary>
		/// Keep the details screen's place (its tab and the focused line) for the
		/// thing it shows now, through whatever else the game shows meanwhile,
		/// until that same thing is shown again: then the screen continues there,
		/// without its name, reading the focused line (or nothing, after
		/// <see cref="Quietly"/>). For a game action that shows other things on
		/// the way and selects this one again at the end (the destination pick
		/// from a rocket module's side screen: module, its craft, nothing, the
		/// module).
		///
		/// <paramref name="whileTrue"/> says while the action is going on, from
		/// the game's own state (the cluster map in destination mode). Another
		/// thing shown while it holds keeps the place; another thing shown once
		/// it no longer holds is the player's own doing, and drops the place.
		/// Call it while the details screen shows the thing, before the game
		/// moves on. Nothing happens when the screen is not showing.
		/// </summary>
		public static void KeepPlace(System.Func<bool> whileTrue) =>
			EntityDetailsScreen.Instance?.KeepPlace(whileTrue);

		/// <summary>
		/// For a game action started from the details screen that deselects the
		/// thing and shows something else over the map (the cluster map's
		/// destination pick, the printerceptor): select the thing again once that
		/// has opened and closed, and keep the details screen's place for it
		/// meanwhile (<see cref="KeepPlace"/>, held while
		/// <paramref name="stillOpen"/>). Call it while the thing is selected,
		/// before the game moves on. <see cref="CancelReselect"/> gives up, for an
		/// action that ends without wanting the thing back.
		/// </summary>
		public static void ReselectWhen(System.Func<bool> stillOpen) {
			var selected = SelectTool.Instance.selected;
			if (selected == null) return;
			_reselect = selected;
			_closed = new OpenThenClosed(stillOpen);
			KeepPlace(stillOpen);
		}

		/// <summary>Do not select the thing again after all.</summary>
		public static void CancelReselect() {
			_reselect = null;
			_closed = null;
		}

		// The thing to select again, a reference to the live object kept only to
		// give the selection back, and when.
		private static KSelectable _reselect;
		private static OpenThenClosed _closed;

		private static void TickReselect() {
			if (_reselect == null || !_closed.JustClosed()) return;
			var selectable = _reselect;
			CancelReselect();
			// Unity's null: the thing may have gone meanwhile.
			if (selectable == null || !selectable.IsSelectable) return;
			SelectTool.Instance.Select(selectable, skipSound: true);
		}

		internal static bool TakeQuiet() {
			bool quiet = _quiet;
			_quiet = false;
			return quiet;
		}

		/// <summary>The game's active tool, or null outside a colony.</summary>
		internal static InterfaceTool ActiveTool() {
			var player = PlayerController.Instance;
			return player == null ? null : player.ActiveTool;
		}

		// How many frames the game may take to select again once the select tool
		// is back: MoveToLocationTool selects on the next frame
		// (SelectTool.SelectNextFrame), and the screen counts from its second
		// active frame.
		private const int ReturnFrames = 4;
		private static int _framesSinceTool;

		/// <summary>Every frame: once the tool has ended and the game has not
		/// brought the screen back, the kept place is dropped, so selecting the
		/// same thing later opens the screen as new.</summary>
		internal static void Tick() {
			TickReselect();
			var screen = EntityDetailsScreen.Instance;
			if (screen == null || !screen.PlaceKept) {
				_framesSinceTool = 0;
				return;
			}
			if (screen.ToolTookOver()) {
				_framesSinceTool = 0;
				return;
			}
			if (++_framesSinceTool <= ReturnFrames) return;
			_framesSinceTool = 0;
			_quiet = false;
			screen.ForgetPlace();
		}

		internal static void Reset() {
			_quiet = false;
			CancelReselect();
			_framesSinceTool = 0;
		}
	}
}
