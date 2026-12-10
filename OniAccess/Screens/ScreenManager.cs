using System;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.Util;

namespace OniAccess.Screens {
	/// <summary>
	/// Works out the active screen stack each frame from the live game, and
	/// dispatches lifecycle events from the difference to last frame. Nothing is
	/// hooked and nothing is cached: there are no game events to miss.
	///
	/// Two sources feed the stack:
	/// - The game's own screen stack (<see cref="KScreenManager"/>). For every
	///   active screen in it whose class was registered with
	///   <see cref="RegisterGame{T}"/>, there is one mod screen per live instance,
	///   made when the instance is first seen. So two dialogs of one class are two
	///   screens, and a screen the game keeps and shows again keeps its mod screen.
	/// - Screens registered with <see cref="Register"/>, which answer
	///   <see cref="Screen.IsActive"/> themselves: the map, the mod's own menus,
	///   and views that are not in the game's stack.
	/// The stack is ordered bottom to top by <see cref="Screen.Layer"/>; within a
	/// layer the game's screens keep the game's order. The focused screen is the
	/// top one's deepest child.
	///
	/// A modal game screen that has no mod screen is read by the last-resort
	/// reader (<see cref="UncoveredModalScreen"/>), with a warning once per class.
	/// One with nothing to read (<see cref="UncoveredModalScreen.NothingToRead"/>)
	/// is not read: while it is up every screen under it stands aside, so the
	/// game keeps its own keys there.
	///
	/// Ticked from the module's Tick.
	/// </summary>
	public static class ScreenManager {
		private static readonly List<Screen> _registered = new List<Screen>();
		private static readonly Dictionary<Type, Func<KScreen, Screen>> _factories = new Dictionary<Type, Func<KScreen, Screen>>();
		// A game class to the factory of its nearest registered base class, or null.
		private static readonly Dictionary<Type, Func<KScreen, Screen>> _resolved = new Dictionary<Type, Func<KScreen, Screen>>();
		// Each live game screen to its mod screen. The key is a reference to the
		// live component; destroyed ones are swept out.
		private static readonly Dictionary<KScreen, Screen> _forView = new Dictionary<KScreen, Screen>();

		private static List<Screen> _stack = new List<Screen>();
		private static Screen _focused; // the deepest screen the navigator is attached to

		/// <summary>True while focus is coming back to a screen from a child it
		/// opened: the player never left the screen, so its name is not repeated.</summary>
		public static bool ReturningFromChild { get; private set; }

		/// <summary>True while focus is coming back to a screen that stayed on the
		/// stack while something over it had the focus. Its name is not said again;
		/// the control focus returns to is.</summary>
		public static bool Regained { get; private set; }

		/// <summary>True while focus is coming back to a screen after a screen over
		/// it left, and the key that closed that screen was answered in words since
		/// then, or its handler promised that it will be (<see cref="PromiseAnswer"/>).
		/// The player asked to go there and hears what the key did; the screen's
		/// name is not said.</summary>
		public static bool AnsweredWhileAway { get; private set; }

		/// <summary>Say that the key now closing a screen will be answered in words,
		/// though perhaps not at once: picking a world from a list closes the list
		/// now, and the cursor's readout on the new world comes when the game has
		/// switched. The screen that regains focus then does not say its name, which
		/// would otherwise be spoken first, in the wait. Call it from the handler
		/// that closes the screen. It holds for the focus change that follows and
		/// lapses if none does.</summary>
		public static void PromiseAnswer() => _answerPromisedUntil = _tick + GapTicks + 2;

		private static int _answerPromisedUntil;

		// The screens that have had the focus since they came onto the stack.
		private static readonly HashSet<Screen> _hadFocus = new HashSet<Screen>();

		/// <summary>A screen left the stack, or a child screen was removed: next time it is new.</summary>
		internal static void Forget(Screen screen) => _hadFocus.Remove(screen);

		/// <summary>The focused screen: the deepest active child of the top outer screen.</summary>
		public static Screen Current => _stack.Count > 0 ? _stack[_stack.Count - 1].DeepestActiveScreen() : null;

		/// <summary>The screen the navigator is attached to. It is <see cref="Current"/>
		/// except in the moment after a screen left, while focus waits to see whether
		/// a new screen opens: then it is null.</summary>
		public static Screen Focused => _focused;

		/// <summary>The outer screens, bottom to top.</summary>
		public static IReadOnlyList<Screen> Stack => _stack;

		/// <summary>Active screens in focus-priority order, into a list the caller
		/// keeps: the focused screen first, then outward and down to the base
		/// screen. The input layer walks this order every frame.</summary>
		public static void FocusedFirst(List<Screen> into) {
			into.Clear();
			for (int i = _stack.Count - 1; i >= 0; i--) {
				int start = into.Count;
				for (var s = _stack[i]; s != null; s = s.ActiveChild) into.Add(s); // outer to deepest
				into.Reverse(start, into.Count - start);                             // deepest to outer
			}
		}

		/// <summary>A screen has just come onto the stack (it became active). For
		/// code that waits for a screen without owning it: the update notice waits
		/// for the main menu. Subscribers are dropped with the module.</summary>
		public static event Action<Screen> ScreenActivated;

		/// <summary>While this answers true no screen is active: the mod is
		/// switched off. Set by the module at load.</summary>
		public static Func<bool> Suspended;

		private static readonly List<Screen> _restart = new List<Screen>();

		/// <summary>Start a screen afresh in place, from the next tick on: its
		/// navigation state is dropped, and when focused its name is spoken and
		/// focus goes to the top. For a view that turned to a new subject (the
		/// details screen, when another thing is selected).</summary>
		public static void Restart(Screen screen) {
			if (screen != null && !_restart.Contains(screen)) _restart.Add(screen);
		}

		/// <summary>Add a screen that answers <see cref="Screen.IsActive"/> itself.
		/// Call from an area's RegisterScreens. A screen that is only ever pushed as
		/// a child is not registered.</summary>
		public static void Register(Screen screen) {
			foreach (var r in _registered)
				if (r.Key == screen.Key) throw new ArgumentException("screen key registered twice: " + screen.Key);
			_registered.Add(screen);
		}

		/// <summary>Cover a game screen class: <paramref name="make"/> is called once
		/// for each live instance of <typeparamref name="T"/> the game's screen stack
		/// holds. A subclass with no registration of its own uses its nearest base
		/// class's.</summary>
		public static void RegisterGame<T>(Func<T, Screen> make) where T : KScreen {
			if (_factories.ContainsKey(typeof(T))) throw new ArgumentException("game screen registered twice: " + typeof(T).Name);
			_factories[typeof(T)] = view => make((T)view);
			_resolved.Clear();
		}

		/// <summary>Whether a mod screen covers this game screen class.</summary>
		public static bool Covers(Type gameScreen) => FactoryFor(gameScreen) != null;

		private static Func<KScreen, Screen> FactoryFor(Type type) {
			if (_resolved.TryGetValue(type, out var known)) return known;
			Func<KScreen, Screen> found = null;
			for (var t = type; t != null && t != typeof(KScreen); t = t.BaseType)
				if (_factories.TryGetValue(t, out found)) break;
			_resolved[type] = found;
			return found;
		}

		private static Screen ForView(KScreen view) {
			if (_forView.TryGetValue(view, out var screen)) return screen;
			var make = FactoryFor(view.GetType());
			if (make == null) {
				if (!view.IsModal() || UncoveredModalScreen.NothingToRead.Contains(view.GetType().Name)) return null;
				WarnUncovered(view);
				make = v => new UncoveredModalScreen(v);
			}
			screen = make(view);
			_forView[view] = screen;
			return screen;
		}

		public static void Tick() {
			_tick++;
			if (_tick >= _gapUntil) _fresh.Clear();
			var desired = Resolve();
			bool left = ApplyDiff(desired);
			// A screen left, or an uncovered game screen closed: whatever is under it
			// gets the focus only if nothing new opens in the next moment.
			if (left || (_floorBefore && !_floor)) _gapUntil = _tick + GapTicks;
			if (_tick < _gapUntil && _arriving) _gapUntil = Math.Max(_gapUntil, _tick + 2);
			SettleParked();
			ApplyRestarts();
			SyncFocus();
			var cur = _focused;
			// May push or remove child screens. The guard is written out: handing
			// cur.OnUpdate to Safe would make a delegate every frame.
			if (cur != null) {
				try {
					cur.OnUpdate();
				} catch (Exception e) {
					LogOnce("Screen.OnUpdate threw for '" + cur.Key + "': " + e);
				}
			}
			SyncFocus();
			// Once the focused screen has content, make sure something is focused,
			// announce focus changes and watch live values. Not for a screen that
			// starts afresh next tick (its subject changed in OnUpdate): its lines
			// stand for the thing it showed, which the game has let go.
			if (cur == null || !_restart.Contains(OuterOf(cur))) Navigation.EnsureFocus();
			_answersSeen = Speech.Tts.KeyAnswers;
			if (++_sweepCountdown >= 600) {
				_sweepCountdown = 0;
				Sweep();
			}
		}

		// The poll's answer and its layers, kept from frame to frame so the poll
		// makes no garbage.
		private static readonly List<Screen> _desired = new List<Screen>();
		private static readonly List<int> _layers = new List<int>();
		// The game screens that were active at the last poll. A game screen counts
		// from its second active frame: the game is still filling a view in on the
		// frame it opens.
		private static List<Screen> _seen = new List<Screen>();
		private static List<Screen> _seenBefore = new List<Screen>();

		// How long focus that falls back to a screen is held, in ticks. Moving
		// through one of the game's flows, a screen closes and the next one opens a
		// frame or two later, and counts a frame after that. Without the wait the
		// screen underneath would say its name and its focused line in between.
		private const int GapTicks = 3;
		private static int _tick;
		private static int _gapUntil;
		// Screens that came onto the stack new during the wait: they take the focus at once.
		private static readonly HashSet<Screen> _fresh = new HashSet<Screen>();
		// A game screen became active this tick and counts from the next.
		private static bool _arriving;
		// An uncovered modal game screen is up (this tick, the tick before).
		private static bool _floor, _floorBefore;

		/// <summary>The game's own screen stack, bottom to top, or null while the
		/// game has none. A seam: the offline tests run without the game.</summary>
		internal static Func<List<KScreen>> GameScreens = LiveGameScreens;

		private static List<KScreen> LiveGameScreens() {
			var manager = KScreenManager.Instance;
			return manager == null ? null : manager.screenStack;
		}

		private static List<Screen> Resolve() {
			var active = _desired;
			active.Clear();
			_layers.Clear();
			var before = _seenBefore;
			_seenBefore = _seen;
			_seen = before;
			_seen.Clear();
			var asideBefore = _asideBefore;
			_asideBefore = _aside;
			_aside = asideBefore;
			_aside.Clear();
			_arriving = false;
			_floorBefore = _floor;
			_floor = false;
			if (SafeSuspended()) return active;

			// The game's own stack, bottom to top. It is sorted by sort key, so
			// everything walked before an uncovered modal screen is under it.
			int floor = int.MinValue;
			var views = GameScreens();
			if (views != null) {
				for (int i = 0; i < views.Count; i++) {
					var view = views[i];
					if (view == null || !view.IsScreenActive()) continue;
					Screen s;
					try {
						s = ForView(view);
					} catch (Exception e) {
						LogOnce("The screen for " + view.GetType().Name + " could not be made: " + e);
						continue;
					}
					if (s == null) {
						if (!view.IsModal()) continue;
						for (int k = 0; k < active.Count; k++) _aside.Add(active[k]);
						active.Clear();
						_layers.Clear();
						floor = Layers.Game + (int)view.GetSortKey();
						_floor = true;
						continue;
					}
					if (!SafeIsActive(s)) continue;
					_seen.Add(s);
					if (!_seenBefore.Contains(s)) {
						_arriving = true;
						continue;
					}
					Insert(active, s);
				}
			}

			for (int i = 0; i < _registered.Count; i++) {
				var s = _registered[i];
				if (!SafeIsActive(s)) continue;
				if (!SafeLayer(s, out int layer)) continue;
				if (layer >= floor) Insert(active, s);
				else _aside.Add(s);
			}
			return active;
		}

		// Screens that are showing but stand aside under an uncovered modal screen
		// this frame. One that leaves the stack for that reason keeps its place:
		// it comes back on the control the player left.
		private static HashSet<Screen> _aside = new HashSet<Screen>();
		private static HashSet<Screen> _asideBefore = new HashSet<Screen>();

		// Insertion keeps the order stable: after every screen of the same layer or lower.
		private static void Insert(List<Screen> active, Screen s) {
			if (!SafeLayer(s, out int layer)) return;
			int at = active.Count;
			while (at > 0 && _layers[at - 1] > layer) at--;
			active.Insert(at, s);
			_layers.Insert(at, layer);
		}

		private static readonly HashSet<Type> _uncoveredWarned = new HashSet<Type>();

		private static void WarnUncovered(KScreen view) {
			if (_uncoveredWarned.Add(view.GetType()))
				Log.Warn("No screen covers the game's modal " + view.GetType().Name + ": the last-resort reader reads its texts and buttons");
		}

		private static bool SameAsStack(List<Screen> desired) {
			if (desired.Count != _stack.Count) return false;
			for (int i = 0; i < desired.Count; i++)
				if (!ReferenceEquals(desired[i], _stack[i])) return false;
			return true;
		}

		// The polls run every frame: one that keeps throwing is logged once. It is
		// an error, because the player has lost that screen.
		private static readonly HashSet<string> _logged = new HashSet<string>();

		private static void LogOnce(string message) {
			if (_logged.Count < 256 && _logged.Add(message)) Log.Error(message);
		}

		private static bool SafeSuspended() {
			try {
				return Suspended != null && Suspended();
			} catch (Exception e) {
				LogOnce("ScreenManager.Suspended threw: " + e);
				return false;
			}
		}

		private static bool SafeIsActive(Screen s) {
			try {
				return s.IsActive();
			} catch (Exception e) {
				LogOnce("Screen.IsActive threw for '" + s.Key + "': " + e);
				return false;
			}
		}

		private static bool SafeLayer(Screen s, out int layer) {
			try {
				layer = s.Layer;
				return true;
			} catch (Exception e) {
				LogOnce("Screen.Layer threw for '" + s.Key + "': " + e);
				layer = 0;
				return false;
			}
		}

		// Pop outer screens that went inactive (each with its whole child chain,
		// top to bottom) and push newly active ones (bottom to top). The new stack
		// is committed even when a hook throws, so the same screens never pop or
		// push again next frame.
		// Answers whether a screen left the stack.
		private static bool ApplyDiff(List<Screen> desired) {
			if (SameAsStack(desired)) return false;
			desired = new List<Screen>(desired); // the poll's list is reused next frame
			bool left = false;
			try {
				for (int i = _stack.Count - 1; i >= 0; i--) {
					var s = _stack[i];
					if (desired.Contains(s)) continue;
					left = true;
					Safe(() => PopTree(s), s, "pop");
				}
				for (int i = 0; i < desired.Count; i++) {
					var s = desired[i];
					if (_stack.Contains(s)) continue;
					// New, unless it only stood aside or was only covered.
					if (!_asideBefore.Contains(s) && !_parked.Contains(s)) _fresh.Add(s);
					Safe(s.OnPush, s, "OnPush");
					if (ScreenActivated != null) Safe(() => ScreenActivated(s), s, "ScreenActivated");
				}
			} finally {
				_stack = desired;
			}
			return left;
		}

		private static void ApplyRestarts() {
			if (_restart.Count == 0) return;
			var due = new List<Screen>(_restart);
			_restart.Clear();
			foreach (var s in due) {
				if (!_stack.Contains(s)) continue;
				if (_focused != null && ReferenceEquals(s, OuterOf(_focused))) {
					var f = _focused;
					Safe(f.OnUnfocus, f, "OnUnfocus");
					Navigation.Attach(null); // the next attach is a new screen
					_focused = null;
				}
				Safe(() => PopTree(s), s, "pop");
				Unpark(s);
				Forget(s);
				Navigation.ScreenClosed(s); // even a screen that keeps its state
				Safe(s.OnPush, s, "OnPush");
			}
		}

		private static Screen OuterOf(Screen s) {
			while (s.ParentScreen != null) s = s.ParentScreen;
			return s;
		}

		// An outer screen leaving the stack disposes its child chain, then pops itself.
		private static void PopTree(Screen s) {
			if (s.ActiveChild != null) s.RemoveChild(s.ActiveChild);
			Safe(s.OnPop, s, "OnPop");
			bool keep = false;
			Safe(() => keep = s.KeepStateOnPop, s, "KeepStateOnPop");
			if (keep || _aside.Contains(s)) {
				Forget(s);
				return;
			}
			// Closed, or only covered: some game screens hide themselves while a
			// dialog of their own is up (the pause menu). Decided in a moment.
			if (!_parked.Contains(s)) {
				_parked.Add(s);
				_parkedAt.Add(_tick);
			}
		}

		// Screens that left the stack and may only be covered, with the tick each
		// was last seen covered. One that comes back keeps its place and does not
		// say its name again. One that stays away with nothing over it was closed:
		// its navigation state is dropped, so it opens at its top next time.
		private static readonly List<Screen> _parked = new List<Screen>();
		private static readonly List<int> _parkedAt = new List<int>();

		private static void SettleParked() {
			for (int i = _parked.Count - 1; i >= 0; i--) {
				var s = _parked[i];
				if (_stack.Contains(s)) {
					RemoveParked(i);
				} else if (Covered(s)) {
					_parkedAt[i] = _tick;
				} else if (_tick - _parkedAt[i] >= GapTicks) {
					RemoveParked(i);
					Forget(s);
					Navigation.ScreenClosed(s);
				}
			}
		}

		// Something the game shows is over this screen's place: an uncovered modal
		// screen, or another game screen at its layer or above.
		private static bool Covered(Screen s) {
			if (_floor) return true;
			if (!SafeLayer(s, out int layer)) return false;
			for (int i = 0; i < _seen.Count; i++)
				if (!ReferenceEquals(_seen[i], s) && SafeLayer(_seen[i], out int other) && other >= layer) return true;
			return false;
		}

		private static void Unpark(Screen s) {
			int i = _parked.IndexOf(s);
			if (i >= 0) RemoveParked(i);
		}

		private static void RemoveParked(int i) {
			_parked.RemoveAt(i);
			_parkedAt.RemoveAt(i);
		}

		// Re-attach the navigator whenever the focused screen changes, from an
		// outer push or pop or a child push or remove.
		private static void SyncFocus() {
			var cur = Current;
			if (ReferenceEquals(cur, _focused)) return;
			if (cur != null && _tick < _gapUntil && !_fresh.Contains(OuterOf(cur))) {
				// Focus is falling back to a screen that was already there. Hold it:
				// if a new screen opens in the next moment, this one is never read.
				if (!_holding) {
					_holding = true;
					_answersAtHold = _answersSeen;
				}
				if (_focused == null) return;
				_heldFrom = _focused;
				Safe(_focused.OnUnfocus, _focused, "OnUnfocus");
				_focused = null;
				Navigation.Attach(null);
				return;
			}
			_gapUntil = _tick; // focus has settled
			AnsweredWhileAway = (_holding && Speech.Tts.KeyAnswers != _answersAtHold) || _tick <= _answerPromisedUntil;
			_answerPromisedUntil = 0;
			_holding = false;
			var prev = _focused ?? _heldFrom;
			_heldFrom = null;
			if (_focused != null) Safe(_focused.OnUnfocus, _focused, "OnUnfocus");
			ReturningFromChild = false;
			for (var s = prev; s != null && cur != null; s = s.OpenedFrom) {
				if (!ReferenceEquals(s.OpenedFrom, cur)) continue;
				ReturningFromChild = true;
				break;
			}
			Regained = cur != null && !_hadFocus.Add(cur);
			_focused = cur;
			if (cur != null) Safe(cur.OnFocus, cur, "OnFocus"); // speaks the screen's name
			Navigation.Attach(cur);
			// Closing a window the player opened from the map lands back on the map,
			// not on the control that opened it.
			if (cur != null && prev != null) {
				bool unfocused = false, window = false;
				Safe(() => unfocused = cur.StartUnfocused, cur, "StartUnfocused");
				Safe(() => window = prev.IsPlayerWindow, prev, "IsPlayerWindow");
				if (unfocused && window) Navigation.Blur();
			}
		}

		// The screen focus was on when a wait began, for what its leaving means to the next one.
		private static Screen _heldFrom;
		// A wait is under way, and how many key answers had been spoken when the
		// tick before it ended: the key that closed the screen is answered in the
		// same frame, before this manager sees the screen go.
		private static bool _holding;
		private static int _answersAtHold;
		private static int _answersSeen;

		private static int _sweepCountdown;
		private static readonly List<KScreen> _dead = new List<KScreen>();

		// Drop the screens of game screens Unity has destroyed (a scene change).
		private static void Sweep() {
			_dead.Clear();
			foreach (var pair in _forView)
				if (pair.Key == null && !_stack.Contains(pair.Value)) _dead.Add(pair.Key);
			for (int i = 0; i < _dead.Count; i++) _forView.Remove(_dead[i]);
		}

		/// <summary>Run one screen hook. A throw is logged, once per distinct fault,
		/// and does not escape the tick: one bad screen must not take the others
		/// down. It is an error, because the player has lost what the hook did.</summary>
		internal static void Safe(System.Action hook, Screen s, string name) {
			try {
				hook();
			} catch (Exception e) {
				LogOnce("Screen." + name + " threw for '" + (s?.Key ?? "?") + "': " + e);
			}
		}

		/// <summary>Pop every screen, unfocus, and forget every registration. Called
		/// from the module's Dispose, so the next Load registers into an empty manager.</summary>
		public static void Reset() {
			if (_focused != null) Safe(_focused.OnUnfocus, _focused, "OnUnfocus");
			for (int i = _stack.Count - 1; i >= 0; i--) PopTree(_stack[i]);
			_stack = new List<Screen>();
			_desired.Clear();
			_layers.Clear();
			_seen.Clear();
			_seenBefore.Clear();
			_registered.Clear();
			_factories.Clear();
			_resolved.Clear();
			_forView.Clear();
			_focused = null;
			ReturningFromChild = false;
			Regained = false;
			_restart.Clear();
			_hadFocus.Clear();
			_logged.Clear();
			_uncoveredWarned.Clear();
			_aside.Clear();
			_asideBefore.Clear();
			_parked.Clear();
			_parkedAt.Clear();
			_fresh.Clear();
			_heldFrom = null;
			_holding = false;
			_answerPromisedUntil = 0;
			AnsweredWhileAway = false;
			_answersSeen = Speech.Tts.KeyAnswers;
			_tick = 0;
			_gapUntil = 0;
			_arriving = false;
			_floor = false;
			_floorBefore = false;
			Suspended = null;
			GameScreens = LiveGameScreens;
			ScreenActivated = null;
		}
	}
}
