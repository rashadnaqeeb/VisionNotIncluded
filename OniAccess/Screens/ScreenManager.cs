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
		// Everything the manager holds, registrations included. Reset replaces it
		// whole, so nothing is carried across a module reload or between tests.
		private sealed class State {
			public readonly List<Screen> Registered = new List<Screen>();
			public readonly Dictionary<Type, Func<KScreen, Screen>> Factories = new Dictionary<Type, Func<KScreen, Screen>>();
			// A game class to the factory of its nearest registered base class, or null.
			public readonly Dictionary<Type, Func<KScreen, Screen>> Resolved = new Dictionary<Type, Func<KScreen, Screen>>();
			// Each live game screen to its mod screen. The key is a reference to the
			// live component; destroyed ones are swept out.
			public readonly Dictionary<KScreen, Screen> ForView = new Dictionary<KScreen, Screen>();

			public List<Screen> Stack = new List<Screen>();
			public Screen Focused; // the deepest screen the navigator is attached to
			public bool ReturningFromChild, Regained, AnsweredWhileAway;
			// The screens that have had the focus since they came onto the stack.
			public readonly HashSet<Screen> HadFocus = new HashSet<Screen>();
			public readonly List<Screen> Restart = new List<Screen>();

			// The poll's answer and its layers, kept from frame to frame so the poll
			// makes no garbage.
			public readonly List<Screen> Desired = new List<Screen>();
			public readonly List<int> DesiredLayers = new List<int>();
			// The game screens that were active at the last poll. A game screen counts
			// from its second active frame: the game is still filling a view in on the
			// frame it opens.
			public List<Screen> Seen = new List<Screen>();
			public List<Screen> SeenBefore = new List<Screen>();
			// A game screen became active this tick and counts from the next.
			public bool Arriving;
			// An uncovered modal game screen is up (this tick, the tick before).
			public bool Floor, FloorBefore;
			// Screens that are showing but stand aside under an uncovered modal screen
			// this frame. One that leaves the stack for that reason keeps its place:
			// it comes back on the control the player left.
			public HashSet<Screen> Aside = new HashSet<Screen>();
			public HashSet<Screen> AsideBefore = new HashSet<Screen>();

			public int Tick;
			// Until this tick, focus that falls back to a screen is held (see GapTicks).
			public int GapUntil;
			// Screens that came onto the stack new during the wait: they take the focus at once.
			public readonly HashSet<Screen> Fresh = new HashSet<Screen>();
			// The screen focus was on when a wait began, for what its leaving means to the next one.
			public Screen HeldFrom;
			// A wait is under way, and how many key answers had been spoken when the
			// tick before it ended: the key that closed the screen is answered in the
			// same frame, before this manager sees the screen go.
			public bool Holding;
			public int AnswersAtHold;
			public int AnswersSeen = Speech.Tts.KeyAnswers;
			public int AnswerPromisedUntil;

			// Screens that left the stack and may only be covered, with the tick each
			// was last seen covered. One that comes back keeps its place and does not
			// say its name again. One that stays away with nothing over it was closed:
			// its navigation state is dropped, so it opens at its top next time.
			public readonly List<Screen> Parked = new List<Screen>();
			public readonly List<int> ParkedAt = new List<int>();

			public readonly HashSet<Type> UncoveredWarned = new HashSet<Type>();
			// The faults already logged (see LogOnce).
			public readonly HashSet<string> Logged = new HashSet<string>();

			public int SweepCountdown;
			public readonly List<KScreen> Dead = new List<KScreen>();
		}

		private static State _s = new State();

		// How long focus that falls back to a screen is held, in ticks. Moving
		// through one of the game's flows, a screen closes and the next one opens a
		// frame or two later, and counts a frame after that. Without the wait the
		// screen underneath would say its name and its focused line in between.
		private const int GapTicks = 3;
		// A game screen seen for the first time during the wait counts from its
		// second frame: the wait lasts at least until it does.
		private const int ArrivalTicks = 2;
		// Destroyed game screens are swept out this often.
		private const int SweepEveryTicks = 600;
		// The most distinct faults remembered (see LogOnce).
		private const int MaxLogged = 256;

		/// <summary>True while focus is coming back to a screen from a child it
		/// opened: the player never left the screen, so its name is not repeated.</summary>
		public static bool ReturningFromChild => _s.ReturningFromChild;

		/// <summary>True while focus is coming back to a screen that stayed on the
		/// stack while something over it had the focus. Its name is not said again;
		/// the control focus returns to is.</summary>
		public static bool Regained => _s.Regained;

		/// <summary>True while focus is coming back to a screen after a screen over
		/// it left, and the key that closed that screen was answered in words since
		/// then, or its handler promised that it will be (<see cref="PromiseAnswer"/>).
		/// The player asked to go there and hears what the key did; the screen's
		/// name is not said.</summary>
		public static bool AnsweredWhileAway => _s.AnsweredWhileAway;

		/// <summary>Say that the key now closing a screen will be answered in words,
		/// though perhaps not at once: picking a world from a list closes the list
		/// now, and the cursor's readout on the new world comes when the game has
		/// switched. The screen that regains focus then does not say its name, which
		/// would otherwise be spoken first, in the wait. Call it from the handler
		/// that closes the screen. It holds for the focus change that follows and
		/// lapses if none does.</summary>
		public static void PromiseAnswer() => _s.AnswerPromisedUntil = _s.Tick + GapTicks + ArrivalTicks;

		/// <summary>A screen left the stack, or a child screen was removed: next time it is new.</summary>
		internal static void Forget(Screen screen) => _s.HadFocus.Remove(screen);

		/// <summary>The focused screen: the deepest active child of the top outer screen.</summary>
		public static Screen Current => _s.Stack.Count > 0 ? _s.Stack[_s.Stack.Count - 1].DeepestActiveScreen() : null;

		/// <summary>The screen the navigator is attached to. It is <see cref="Current"/>
		/// except in the moment after a screen left, while focus waits to see whether
		/// a new screen opens: then it is null.</summary>
		public static Screen Focused => _s.Focused;

		/// <summary>The outer screens, bottom to top.</summary>
		public static IReadOnlyList<Screen> Stack => _s.Stack;

		/// <summary>Active screens in focus-priority order, into a list the caller
		/// keeps: the focused screen first, then outward and down to the base
		/// screen. The input layer walks this order every frame.</summary>
		public static void FocusedFirst(List<Screen> into) {
			into.Clear();
			for (int i = _s.Stack.Count - 1; i >= 0; i--) {
				int start = into.Count;
				for (var s = _s.Stack[i]; s != null; s = s.ActiveChild) into.Add(s); // outer to deepest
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

		/// <summary>Start a screen afresh in place, from the next tick on: its
		/// navigation state is dropped, and when focused its name is spoken and
		/// focus goes to the top. For a view that turned to a new subject (the
		/// details screen, when another thing is selected).</summary>
		public static void Restart(Screen screen) {
			if (screen != null && !_s.Restart.Contains(screen)) _s.Restart.Add(screen);
		}

		/// <summary>Add a screen that answers <see cref="Screen.IsActive"/> itself.
		/// Call from an area's RegisterScreens. A screen that is only ever pushed as
		/// a child is not registered.</summary>
		public static void Register(Screen screen) {
			foreach (var r in _s.Registered)
				if (r.Key == screen.Key) throw new ArgumentException("screen key registered twice: " + screen.Key);
			_s.Registered.Add(screen);
		}

		/// <summary>Cover a game screen class: <paramref name="make"/> is called once
		/// for each live instance of <typeparamref name="T"/> the game's screen stack
		/// holds. A subclass with no registration of its own uses its nearest base
		/// class's.</summary>
		public static void RegisterGame<T>(Func<T, Screen> make) where T : KScreen {
			if (_s.Factories.ContainsKey(typeof(T))) throw new ArgumentException("game screen registered twice: " + typeof(T).Name);
			_s.Factories[typeof(T)] = view => make((T)view);
			_s.Resolved.Clear();
		}

		/// <summary>Whether a mod screen covers this game screen class.</summary>
		public static bool Covers(Type gameScreen) => FactoryFor(gameScreen) != null;

		private static Func<KScreen, Screen> FactoryFor(Type type) {
			if (_s.Resolved.TryGetValue(type, out var known)) return known;
			Func<KScreen, Screen> found = null;
			for (var t = type; t != null && t != typeof(KScreen); t = t.BaseType)
				if (_s.Factories.TryGetValue(t, out found)) break;
			_s.Resolved[type] = found;
			return found;
		}

		private static Screen ForView(KScreen view) {
			if (_s.ForView.TryGetValue(view, out var screen)) return screen;
			var make = FactoryFor(view.GetType());
			if (make == null) {
				if (!view.IsModal() || UncoveredModalScreen.NothingToRead.Contains(view.GetType().Name)) return null;
				WarnUncovered(view);
				make = v => new UncoveredModalScreen(v);
			}
			screen = make(view);
			_s.ForView[view] = screen;
			return screen;
		}

		public static void Tick() {
			_s.Tick++;
			if (_s.Tick >= _s.GapUntil) _s.Fresh.Clear();
			var desired = Resolve();
			bool left = ApplyDiff(desired);
			// A screen left, or an uncovered game screen closed: whatever is under it
			// gets the focus only if nothing new opens in the next moment.
			if (left || (_s.FloorBefore && !_s.Floor)) _s.GapUntil = _s.Tick + GapTicks;
			if (_s.Tick < _s.GapUntil && _s.Arriving) _s.GapUntil = Math.Max(_s.GapUntil, _s.Tick + ArrivalTicks);
			SettleParked();
			ApplyRestarts();
			SyncFocus();
			var cur = _s.Focused;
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
			if (cur == null || !_s.Restart.Contains(OuterOf(cur))) Navigation.EnsureFocus();
			_s.AnswersSeen = Speech.Tts.KeyAnswers;
			if (++_s.SweepCountdown >= SweepEveryTicks) {
				_s.SweepCountdown = 0;
				Sweep();
			}
		}

		/// <summary>The game's own screen stack, bottom to top, or null while the
		/// game has none. A seam: the offline tests run without the game.</summary>
		internal static Func<List<KScreen>> GameScreens = LiveGameScreens;

		private static List<KScreen> LiveGameScreens() {
			var manager = KScreenManager.Instance;
			return manager == null ? null : manager.screenStack;
		}

		private static List<Screen> Resolve() {
			var active = _s.Desired;
			active.Clear();
			_s.DesiredLayers.Clear();
			var before = _s.SeenBefore;
			_s.SeenBefore = _s.Seen;
			_s.Seen = before;
			_s.Seen.Clear();
			var asideBefore = _s.AsideBefore;
			_s.AsideBefore = _s.Aside;
			_s.Aside = asideBefore;
			_s.Aside.Clear();
			_s.Arriving = false;
			_s.FloorBefore = _s.Floor;
			_s.Floor = false;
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
						for (int k = 0; k < active.Count; k++) _s.Aside.Add(active[k]);
						active.Clear();
						_s.DesiredLayers.Clear();
						floor = Layers.Game + (int)view.GetSortKey();
						_s.Floor = true;
						continue;
					}
					if (!SafeIsActive(s)) continue;
					_s.Seen.Add(s);
					if (!_s.SeenBefore.Contains(s)) {
						_s.Arriving = true;
						continue;
					}
					Insert(active, s);
				}
			}

			for (int i = 0; i < _s.Registered.Count; i++) {
				var s = _s.Registered[i];
				if (!SafeIsActive(s)) continue;
				if (!SafeLayer(s, out int layer)) continue;
				if (layer >= floor) Insert(active, s);
				else _s.Aside.Add(s);
			}
			return active;
		}

		// Insertion keeps the order stable: after every screen of the same layer or lower.
		private static void Insert(List<Screen> active, Screen s) {
			if (!SafeLayer(s, out int layer)) return;
			int at = active.Count;
			while (at > 0 && _s.DesiredLayers[at - 1] > layer) at--;
			active.Insert(at, s);
			_s.DesiredLayers.Insert(at, layer);
		}

		private static void WarnUncovered(KScreen view) {
			if (_s.UncoveredWarned.Add(view.GetType()))
				Log.Warn("No screen covers the game's modal " + view.GetType().Name + ": the last-resort reader reads its texts and buttons");
		}

		private static bool SameAsStack(List<Screen> desired) {
			if (desired.Count != _s.Stack.Count) return false;
			for (int i = 0; i < desired.Count; i++)
				if (!ReferenceEquals(desired[i], _s.Stack[i])) return false;
			return true;
		}

		// The polls run every frame: one that keeps throwing is logged once. It is
		// an error, because the player has lost that screen.
		private static void LogOnce(string message) {
			// Past the cap the memory starts over, so a fault is logged again rather than dropped.
			if (_s.Logged.Count >= MaxLogged) _s.Logged.Clear();
			if (_s.Logged.Add(message)) Log.Error(message);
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
				for (int i = _s.Stack.Count - 1; i >= 0; i--) {
					var s = _s.Stack[i];
					if (desired.Contains(s)) continue;
					left = true;
					Safe(() => PopTree(s), s, "pop");
				}
				for (int i = 0; i < desired.Count; i++) {
					var s = desired[i];
					if (_s.Stack.Contains(s)) continue;
					// New, unless it only stood aside or was only covered.
					if (!_s.AsideBefore.Contains(s) && !_s.Parked.Contains(s)) _s.Fresh.Add(s);
					Safe(s.OnPush, s, "OnPush");
					if (ScreenActivated != null) Safe(() => ScreenActivated(s), s, "ScreenActivated");
				}
			} finally {
				_s.Stack = desired;
			}
			return left;
		}

		private static void ApplyRestarts() {
			if (_s.Restart.Count == 0) return;
			var due = new List<Screen>(_s.Restart);
			_s.Restart.Clear();
			foreach (var s in due) {
				if (!_s.Stack.Contains(s)) continue;
				if (_s.Focused != null && ReferenceEquals(s, OuterOf(_s.Focused))) {
					var f = _s.Focused;
					Safe(f.OnUnfocus, f, "OnUnfocus");
					Navigation.Attach(null); // the next attach is a new screen
					_s.Focused = null;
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
			if (keep || _s.Aside.Contains(s)) {
				Forget(s);
				return;
			}
			// Closed, or only covered: some game screens hide themselves while a
			// dialog of their own is up (the pause menu). Decided in a moment.
			if (!_s.Parked.Contains(s)) {
				_s.Parked.Add(s);
				_s.ParkedAt.Add(_s.Tick);
			}
		}

		private static void SettleParked() {
			for (int i = _s.Parked.Count - 1; i >= 0; i--) {
				var s = _s.Parked[i];
				if (_s.Stack.Contains(s)) {
					RemoveParked(i);
				} else if (Covered(s)) {
					_s.ParkedAt[i] = _s.Tick;
				} else if (_s.Tick - _s.ParkedAt[i] >= GapTicks) {
					RemoveParked(i);
					Forget(s);
					Navigation.ScreenClosed(s);
				}
			}
		}

		// Something the game shows is over this screen's place: an uncovered modal
		// screen, or another game screen at its layer or above.
		private static bool Covered(Screen s) {
			if (_s.Floor) return true;
			if (!SafeLayer(s, out int layer)) return false;
			for (int i = 0; i < _s.Seen.Count; i++)
				if (!ReferenceEquals(_s.Seen[i], s) && SafeLayer(_s.Seen[i], out int other) && other >= layer) return true;
			return false;
		}

		private static void Unpark(Screen s) {
			int i = _s.Parked.IndexOf(s);
			if (i >= 0) RemoveParked(i);
		}

		private static void RemoveParked(int i) {
			_s.Parked.RemoveAt(i);
			_s.ParkedAt.RemoveAt(i);
		}

		// Re-attach the navigator whenever the focused screen changes, from an
		// outer push or pop or a child push or remove.
		private static void SyncFocus() {
			var cur = Current;
			if (ReferenceEquals(cur, _s.Focused)) return;
			if (cur != null && _s.Tick < _s.GapUntil && !_s.Fresh.Contains(OuterOf(cur))) {
				// Focus is falling back to a screen that was already there. Hold it:
				// if a new screen opens in the next moment, this one is never read.
				if (!_s.Holding) {
					_s.Holding = true;
					_s.AnswersAtHold = _s.AnswersSeen;
				}
				if (_s.Focused == null) return;
				_s.HeldFrom = _s.Focused;
				Safe(_s.Focused.OnUnfocus, _s.Focused, "OnUnfocus");
				_s.Focused = null;
				Navigation.Attach(null);
				return;
			}
			_s.GapUntil = _s.Tick; // focus has settled
			_s.AnsweredWhileAway = (_s.Holding && Speech.Tts.KeyAnswers != _s.AnswersAtHold) || _s.Tick <= _s.AnswerPromisedUntil;
			_s.AnswerPromisedUntil = 0;
			_s.Holding = false;
			var prev = _s.Focused ?? _s.HeldFrom;
			_s.HeldFrom = null;
			if (_s.Focused != null) Safe(_s.Focused.OnUnfocus, _s.Focused, "OnUnfocus");
			_s.ReturningFromChild = false;
			for (var s = prev; s != null && cur != null; s = s.OpenedFrom) {
				if (!ReferenceEquals(s.OpenedFrom, cur)) continue;
				_s.ReturningFromChild = true;
				break;
			}
			_s.Regained = cur != null && !_s.HadFocus.Add(cur);
			_s.Focused = cur;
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

		// Drop the screens of game screens Unity has destroyed (a scene change).
		private static void Sweep() {
			_s.Dead.Clear();
			foreach (var pair in _s.ForView)
				if (pair.Key == null && !_s.Stack.Contains(pair.Value)) _s.Dead.Add(pair.Key);
			for (int i = 0; i < _s.Dead.Count; i++) _s.ForView.Remove(_s.Dead[i]);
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
			if (_s.Focused != null) Safe(_s.Focused.OnUnfocus, _s.Focused, "OnUnfocus");
			for (int i = _s.Stack.Count - 1; i >= 0; i--) PopTree(_s.Stack[i]);
			_s = new State();
			Suspended = null;
			GameScreens = LiveGameScreens;
			ScreenActivated = null;
		}
	}
}
