using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The details screen going away for a tool and coming back.
	///
	/// When a tool takes over from the select tool (copy settings and move to
	/// from the user menu, the cluster map's destination pick from a side
	/// screen), the game deselects and hides the details screen. The screen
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

		internal static bool TakeQuiet() {
			bool quiet = _quiet;
			_quiet = false;
			return quiet;
		}

		/// <summary>Whether a tool other than the select tool is active: what the
		/// game does when a tool is started from the details screen.</summary>
		internal static bool ToolTookOver() {
			var player = PlayerController.Instance;
			return player != null && !ReferenceEquals(player.ActiveTool, SelectTool.Instance);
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
			var screen = EntityDetailsScreen.Instance;
			if (screen == null || !screen.PlaceKept) {
				_framesSinceTool = 0;
				return;
			}
			if (ToolTookOver()) {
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
			_framesSinceTool = 0;
		}
	}
}
