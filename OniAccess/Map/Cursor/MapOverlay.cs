using OniAccess.Events;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Cursor {
	/// <summary>
	/// Says the overlay's name when the overlay changes: the game's own name for
	/// an overlay with a readout profile, "default view" for none and for every
	/// overlay without one.
	///
	/// The change is an event with its own switch in the settings. It is raised
	/// as the answer to a key, because an overlay changes when the player
	/// presses an overlay hotkey or picks a tool, so it interrupts; except
	/// right after a tool's mode closed, when it queues so the mode's closing
	/// line is heard (<see cref="QueueNext"/>).
	/// </summary>
	public static class MapOverlay {
		public static readonly EventGroup Group = new EventGroup("map", () => STRINGS.ONIACCESS.EVENTS.GROUP_MAP, 2);

		/// <summary>The overlay changed.</summary>
		public static EventDef Changed { get; private set; }

		// The overlay screen listened to: a reference to the live screen, kept
		// only to notice that a load has made another one.
		private static OverlayScreen _screen;
		private static HashedString _last;
		private static int _queueFrames;

		/// <summary>The active overlay's spoken name.</summary>
		public static string Name(HashedString overlay) => OverlayProfiles.For(overlay).Name;

		/// <summary>
		/// For a mode that is closing and has just said so: an overlay change in
		/// this frame or the next two is queued behind that line in place of
		/// cutting it off. Leaving a tool often puts the overlay back.
		/// </summary>
		public static void QueueNext() => _queueFrames = 3;

		internal static void RegisterEvent() {
			Changed = EventRegistry.Register(new EventDef("overlay_changed", Group, () => STRINGS.ONIACCESS.EVENTS.OVERLAY_CHANGED));
		}

		/// <summary>Every frame of a loaded game: listen to the live overlay screen.</summary>
		internal static void Tick() {
			if (_queueFrames > 0) _queueFrames--;
			var screen = OverlayScreen.Instance;
			if (ReferenceEquals(screen, _screen)) return;
			Unsubscribe();
			if (screen == null) return;
			_screen = screen;
			_last = screen.GetMode();
			screen.OnOverlayChanged += OnOverlayChanged;
		}

		private static void OnOverlayChanged(HashedString mode) {
			TileReadout.ForgetRoom();
			// A timelapse screenshot turns the overlay off and on again by itself.
			if (Game.Instance.timelapser != null && Game.Instance.timelapser.CapturingTimelapseScreenshot) return;
			// The game sets the overlay to None before it opens a management
			// screen, whatever it was: a change to the same mode is no change.
			if (mode == _last) return;
			var before = OverlayProfiles.For(_last);
			_last = mode;
			// The harvest and priority tools switch to a view of their own, which
			// reads as the default view does: between two overlays of one profile
			// nothing has changed for the player.
			if (ReferenceEquals(OverlayProfiles.For(mode), before)) return;
			string name = Name(mode);
			if (_queueFrames > 0) {
				_queueFrames = 0;
				EventDispatcher.Raise(Changed, name);
			} else {
				EventDispatcher.RaiseAsAnswer(Changed, name);
			}
		}

		private static void Unsubscribe() {
			// Unity's null: a destroyed screen took its listeners with it.
			if (_screen != null) _screen.OnOverlayChanged -= OnOverlayChanged;
			_screen = null;
		}

		internal static void Reset() {
			Unsubscribe();
			_queueFrames = 0;
			Changed = null;
		}
	}
}
