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
		// The last overlay the player was told about: a menu overlay, or none.
		private static HashedString _told;
		private static int _queueFrames;
		// An overlay change to speak from the next frame on, or null, and the frame it came in.
		private static string _due;
		private static int _dueFrame;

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
			SpeakDue();
			PutRight();
			if (_queueFrames > 0) _queueFrames--;
			var screen = OverlayScreen.Instance;
			if (ReferenceEquals(screen, _screen)) return;
			Unsubscribe();
			if (screen == null) return;
			_screen = screen;
			var now = screen.GetMode();
			_told = IsChoosable(now) ? now : OverlayModes.None.ID;
			screen.OnOverlayChanged += OnOverlayChanged;
		}

		private static void OnOverlayChanged(HashedString mode) {
			TileReadout.ForgetRoom();
			// A timelapse screenshot turns the overlay off and on again by itself.
			if (Game.Instance.timelapser != null && Game.Instance.timelapser.CapturingTimelapseScreenshot) return;
			if (!Tell(ref _told, mode, IsChoosable(mode), ModToggle.StandsAside)) return;
			// Said on the next frame, after everything the key's frame said: the
			// game's switch to the select tool changes the overlay before the
			// tool's mode notices the tool has ended and says "canceled", and the
			// mode then asks for this line to queue behind its own.
			_due = Name(mode);
			_dueFrame = UnityEngine.Time.frameCount;
		}

		private static void SpeakDue() {
			if (_due == null) return;
			// The mod stood aside since: the line is not heard after it is back.
			if (ModToggle.StandsAside) {
				_due = null;
				return;
			}
			if (UnityEngine.Time.frameCount == _dueFrame) return;
			string name = _due;
			_due = null;
			if (_queueFrames > 0) {
				_queueFrames = 0;
				EventDispatcher.Raise(Changed, name);
			} else {
				EventDispatcher.RaiseAsAnswer(Changed, name);
			}
		}

		// The overlay changed while nothing was said (the mod stood aside): say
		// the one it is in now, queued, so the player's picture is true again.
		private static void PutRight() {
			var screen = _screen;
			if (screen == null) return;
			// A timelapse screenshot turns the overlay off for a moment by itself.
			if (Game.Instance.timelapser != null && Game.Instance.timelapser.CapturingTimelapseScreenshot) return;
			var now = screen.GetMode();
			if (now == _told || !Resync(ref _told, now, IsChoosable(now), _due != null)) return;
			EventDispatcher.Raise(Changed, Name(now));
		}

		/// <summary>
		/// Whether the overlay the game is in now has to be told because it is
		/// not the one the player last heard and no line about it is on its
		/// way: it changed while the mod stood aside, when nothing is said. A
		/// tool's own view is transparent here too: the overlay it lands on
		/// afterwards decides.
		/// </summary>
		internal static bool Resync(ref HashedString told, HashedString now, bool choosable, bool linePending) {
			if (linePending || !choosable || now == told) return false;
			told = now;
			return true;
		}

		/// <summary>
		/// Whether a change of the game's overlay to <paramref name="mode"/> is
		/// spoken, given the overlay the player was last told about.
		///
		/// The owner's ruling: a tool's own view (the Harvest and Priorities
		/// modes, Heat Flow, any mode that is not in the game's overlay menu) is
		/// transparent. Going into it says nothing and changes nothing the player
		/// was told. When the game lands on a menu overlay or on none again, that
		/// is spoken only if it differs from what the player was last told: a
		/// tool started from Plumbing that ends with no overlay says "default
		/// view"; one that ends back on Plumbing says nothing. The same rule
		/// keeps quiet the game's reset to none before a management screen opens
		/// when no overlay was on.
		/// </summary>
		/// While the mod stands aside nothing is said and nothing is taken as
		/// told: the next change after it is back is judged against what the
		/// player last heard.
		internal static bool Tell(ref HashedString told, HashedString mode, bool choosable, bool standsAside = false) {
			if (standsAside || !choosable || mode == told) return false;
			told = mode;
			return true;
		}

		/// <summary>Whether the player can choose this mode: no overlay, or one of
		/// the game's overlay menu (<c>OverlayMenu.overlayToggleInfos</c>).</summary>
		private static bool IsChoosable(HashedString mode) {
			if (mode == OverlayModes.None.ID) return true;
			foreach (var info in OverlayMenu.Instance.overlayToggleInfos)
				if (((OverlayMenu.OverlayToggleInfo)info).simView == mode) return true;
			return false;
		}

		private static void Unsubscribe() {
			// Unity's null: a destroyed screen took its listeners with it.
			if (_screen != null) _screen.OnOverlayChanged -= OnOverlayChanged;
			_screen = null;
		}

		internal static void Reset() {
			Unsubscribe();
			_queueFrames = 0;
			_due = null;
			Changed = null;
		}
	}
}
