using UnityEngine;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// Keeps the game's mouse position on the control a menu has focused, so a
	/// sighted observer sees the game's hover state follow the blind player's
	/// focus. A control inside a scrolling list is scrolled into view first.
	///
	/// The game reads the mouse through <c>KInputManager.GetMousePos</c>, which
	/// answers a fixed point while <c>isMousePosLocked</c> is set: that lock is
	/// what is held here, on the focused control's middle, for as long as a
	/// menu has a focused control with a game object behind it. When there is
	/// none any more the lock is let go, and the map's cursor, which holds the
	/// same lock on its cell every frame, takes it back in the same frame.
	///
	/// The game's hover sounds stay silent while the lock is held
	/// (<c>HoverSoundPatches</c>): the navigator plays the one sound of a move.
	/// </summary>
	public static class FocusPointer {
		// The control last pointed at, kept to tell when focus moves to another one.
		private static Component _shown;
		// Whether the lock held now is this class's.
		private static bool _locked;

		/// <summary>Whether the lock is held for a menu's focused control now. The map's cursor
		/// holds the same lock on its cell and must leave it alone while this is true.</summary>
		public static bool Holding => _locked;

		/// <summary>Every frame, from the common area's tick, after the screens.</summary>
		public static void Tick() {
			var control = Focused();
			if (control == null) {
				_shown = null;
				Release();
				return;
			}
			if (!ReferenceEquals(control, _shown)) {
				_shown = control;
				Press.ScrollIntoView(control);
			}
			// Every frame: the control moves when its list is rebuilt or scrolls.
			KInputManager.isMousePosLocked = true;
			KInputManager.lockedMousePos = Press.ScreenPoint(control);
			_locked = true;
		}

		/// <summary>Let the lock go (module unload).</summary>
		public static void Reset() {
			_shown = null;
			Release();
		}

		private static void Release() {
			if (!_locked) return;
			_locked = false;
			KInputManager.isMousePosLocked = false;
		}

		// The focused line's control, when a shown game object stands behind it.
		private static Component Focused() {
			object reference = Navigation.FocusedReference;
			Transform transform = reference is GameObject go ? (go != null ? go.transform : null)
				: reference is Component component && component != null ? component.transform : null;
			return transform != null && transform.gameObject.activeInHierarchy ? transform : null;
		}
	}
}
