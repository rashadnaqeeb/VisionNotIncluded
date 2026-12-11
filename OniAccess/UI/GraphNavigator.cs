using System;
using System.Collections.Generic;
using System.Text;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI.Graph;

namespace OniAccess.UI {
	/// <summary>
	/// The navigator: runs every screen on the key-graph core (<see cref="KeyGraph"/>). The graph
	/// is built again for every key and, while idle, twice a second; focus is found again by
	/// identity; and a focus change is spoken exactly once whatever caused it (a key, a screen
	/// moving focus, a list changing, the game replacing the object under focus).
	///
	/// The keys every menu shares: Up and Down move and go round at the ends, Left and Right move
	/// across a table's columns, go into and out of a group, and change a focused value (four
	/// step sizes, by the modifiers held); Tab and Shift+Tab move between the parts of a screen;
	/// Enter presses, or goes into a group; Home and End jump; Ctrl+Up and Ctrl+Down jump between
	/// groups; letters run the type-ahead search; Escape goes back.
	///
	/// Groups are submenus: the player is on one level at a time, and Up and Down run through
	/// everything on that level, from one group into the next.
	/// </summary>
	public sealed partial class GraphNavigator: Navigator {
		// ---- the waits ----

		// The idle rebuild (see EnsureFocus) runs only this often, in seconds of real time. A
		// rebuild of a big screen makes a few hundred KB of garbage, and the collections that
		// garbage brings are stutters the player hears. A change the player did not cause is
		// heard up to this late; a key press rebuilds at once.
		private const float IdleRenderEvery = 0.5f;

		// A press usually changes the screen (a row goes, a list fills), now or a moment later
		// when the game gets to it. So after a press the screen is looked at again on the next
		// frame and once more this long after, not only at the idle pace: the player hears what
		// their own key did without a half second's wait.
		private const float LookAgainAfter = 0.15f;

		// A pressed control that goes away with the press has often opened a screen that is a
		// moment in coming: for this long, what focus falls to is not read (see AwaitingScreen).
		private const float ScreenWait = 0.1f;

		// For this long after a press, a change of the pressed line's own text is the answer to
		// the key; later it is a change the game made (see AfterPress).
		private const float PressAnswerWindow = 0.5f;

		// The control the player pressed to open what just closed may still be filling in with
		// the result of the choice. It is read this many frames after focus returns, once, so
		// the player hears the result and not what was there before.
		private const int ReturnHoldFrames = 3;

		// A screen whose build keeps throwing for this long shows what it declared before the
		// throw (see BuildRender).
		private const float SalvageAfter = 0.5f;

		// ---- the screens ----

		// One GraphState per live screen (the focus, the remembered place in each stop, the open
		// groups): a screen covered by another keeps its state and focus returns to where it was;
		// a closed screen's state is dropped (ScreenClosed), so opening it again starts fresh.
		private readonly Dictionary<Screens.Screen, GraphState> _states = new Dictionary<Screens.Screen, GraphState>();
		private GraphState _state = new GraphState();
		private KeyGraph _graph;

		// ---- rendering ----

		private float _lastIdleRender = float.MinValue;
		// Set by Attach and by the waits: the next EnsureFocus renders whatever the clock says.
		private bool _renderDue = true;
		// When the screen is looked at again after a press (see LookAgainAfter), or -1.
		private float _lookAgainAt = -1f;
		// Since when the screen's build has been throwing, or -1.
		private float _failingSince = -1f;
		private bool BuildFailing => _failingSince >= 0f;

		// ---- what was last spoken ----

		// The node's identity, and the node itself for comparing paths.
		private ControlId _lastSpokenKey;
		private GraphNode _lastSpokenNode;

		// Where the last move that was spoken came from (see ComposeMove). A landing on the cell
		// focus is already on (a search narrowing to the same result) is read as it was read
		// the first time.
		private GraphNode _cameFrom;

		// A value that changes under the focus is spoken by itself (LiveWatch).
		private readonly LiveWatch _live = new LiveWatch();

		// ---- focus requests ----

		// A FocusNode request: applied by EnsureFocus at the next render that has content, or
		// dropped when its node is not in that render.
		private ControlId _pendingFocus;

		// The node of a quiet FocusNode request: the next landing on it is not spoken.
		private ControlId _quietLanding;

		// A FocusStop request, applied like _pendingFocus. It resolves to the stop's landing node
		// at that time, so it works when the caller cannot know the node ids.
		private object _pendingStop;

		// A FocusRow request: the row's object, and the column wanted (-1 = the one focus is in).
		private object _pendingRow;
		private int _pendingRowColumn;
		private bool _pendingRowQuiet;

		// The screen a pending request is for, when that is not the one attached now.
		private Screens.Screen _pendingOn;

		// Whether the pending focus request answers a key the player just pressed: its landing
		// is then spoken as such.
		private bool _pendingByKey;

		// ---- focus coming back to a screen ----

		// Per live screen, the control last read on it before focus went to another screen; and,
		// for the screen just attached, that control (null when the screen is new).
		private readonly Dictionary<Screens.Screen, ControlId> _spokenOn = new Dictionary<Screens.Screen, ControlId>();
		private ControlId _returnKey;

		// The control last pressed on the focused screen; per live screen, the one pressed before
		// focus went elsewhere; and for the screen just attached, that control. A button the
		// player pressed to open something over the screen, which the game greyed out meanwhile,
		// is read on return without "unavailable": that is the press's own doing.
		private ControlId _pressedHere;
		private readonly Dictionary<Screens.Screen, ControlId> _pressedOn = new Dictionary<Screens.Screen, ControlId>();
		private ControlId _returnPressed;

		// The frame the pressed control is read on after focus returned to it (see
		// ReturnHoldFrames), or -1.
		private int _returnHoldUntil = -1;

		// ---- a press that opens a screen ----

		// The control last pressed, and when. One that goes away with the press has often opened
		// a screen that is a moment in coming: what focus falls to is not read until that screen
		// has had time to show (ScreenWait), or the player would hear it in front of the screen
		// they asked for. When the screen does come, the line focus fell to is not read at all:
		// it would say the player is on a line of a screen that does not have the keyboard, which
		// is false. It is read when that screen has the keyboard again (the landing on a screen
		// coming back).
		private ControlId _acted;
		private float _actedAt;

		// ---- a line that landing selects ----

		// The line whose control was pressed because focus is on it, until the game has it
		// selected or focus moves on: a control that does not take is pressed once, not every
		// frame.
		private ControlId _chosenFor;
		private bool _choiceFailed; // reported for that line

		public GraphNavigator() {
			_search.OnNoMatch = text => Speak(string.Format(STRINGS.ONIACCESS.SEARCH.NO_MATCH, text), SpeechKind.KeyAnswer);
		}

		public override bool HasFocus => _graph?.CurrentNode != null;

		public override void Attach(Screens.Screen screen) {
			bool same = ReferenceEquals(screen, Screen);
			// Leaving a screen that stays alive: remember what was last read on it, so that coming
			// back to the same control reads that control alone and not its whole path again.
			if (!same && Screen != null && _lastSpokenKey != null && _states.ContainsKey(Screen)) {
				_spokenOn[Screen] = _lastSpokenKey;
				if (_pressedHere != null) _pressedOn[Screen] = _pressedHere;
				else _pressedOn.Remove(Screen);
			}
			Screen = screen;
			ClearSearch(announce: false);
			if (!same) {
				if (screen != null) {
					if (!_states.TryGetValue(screen, out _state)) {
						_state = new GraphState();
						_states[screen] = _state;
					}
				} else {
					_state = new GraphState();
				}
				_lastSpokenKey = null;
				_lastSpokenNode = null;
				_returnKey = null;
				_returnPressed = null;
				_returnHoldUntil = -1;
				_pressedHere = null;
				_pressedLine = null;
				_acted = null;
				_chosenFor = null;
				if (screen != null) {
					_spokenOn.TryGetValue(screen, out _returnKey);
					_pressedOn.TryGetValue(screen, out _returnPressed);
				}
				// A request made for this screen before it had the focus (by a screen above it
				// as it closed, or by the screen's own OnFocus) is kept; any other is dropped.
				// With no screen attached (the screen manager holding focus for a moment as a
				// screen closes), a request for a named screen waits for it.
				if (screen == null ? _pendingOn == null : !ReferenceEquals(_pendingOn, screen)) ClearPending();
				else if (screen != null) _pendingOn = null;
				_live.Rebaseline();
				// Composition only where letters are typed into the search: over the map, a
				// native-mode input method would take the map's and the game's letter keys.
				Navigation.SetIme(screen != null && screen.AllowsTypeahead && !screen.CapturesRawInput);
			}
			_graph = screen != null ? new KeyGraph(() => BuildRender(screen), _state) {
				RenderAll = () => BuildRender(screen, openAll: true),
				WithinGrandparent = screen.Crossing == CrossingScope.WithinGrandparent,
			} : null;
			// A screen whose focus is remembered (focus coming back to it from a screen that was
			// over it) must have its focused node at once: the next key acts on it, and HasFocus
			// is asked before the next idle render is due. So render now, and have the next
			// EnsureFocus render too.
			_renderDue = true;
			if (_graph != null && _state.CurKey != null) _graph.Rerender();
		}

		public override void ScreenClosed(Screens.Screen screen) {
			if (screen == null) return;
			if (ReferenceEquals(_pendingOn, screen)) ClearPending();
			_states.Remove(screen);
			_spokenOn.Remove(screen);
			_pressedOn.Remove(screen);
		}

		private void Acted(ControlId id) {
			_acted = id;
			_actedAt = Navigation.Now();
		}

		private bool AwaitingScreen => _acted != null && _acted.Equals(_lastSpokenKey)
			&& Navigation.Now() - _actedAt < ScreenWait && !_graph.Current.Nodes.ContainsKey(_acted);

		public override void FocusNode(ControlId id, bool quiet = false, bool byKey = false, Screens.Screen on = null) {
			if (id == null) return;
			ClearPending();
			_pendingFocus = id;
			_quietLanding = quiet ? id : null;
			_pendingByKey = byKey;
			_pendingOn = on;
		}

		public override void FocusStop(object stopKey, bool byKey = false, Screens.Screen on = null) {
			ClearPending();
			_pendingStop = stopKey;
			_pendingByKey = byKey;
			_pendingOn = on;
		}

		public override void FocusRow(object rowRef, int column = -1, bool quiet = false, bool byKey = false, Screens.Screen on = null) {
			if (rowRef == null) return;
			ClearPending();
			_pendingRow = rowRef;
			_pendingRowColumn = column;
			_pendingRowQuiet = quiet;
			_pendingByKey = byKey;
			_pendingOn = on;
		}

		// Whether a pending request is for the screen attached now.
		private bool PendingHere => _pendingOn == null || ReferenceEquals(_pendingOn, Screen);

		private void ClearPending() {
			_pendingFocus = null;
			_pendingStop = null;
			_pendingRow = null;
			_quietLanding = null;
			_pendingByKey = false;
			_pendingOn = null;
		}

		// The cell of a table row to land on: the row whose object this is, in the column asked
		// for, or the column focus is in, or the row's first cell where it has no such column.
		private GraphNode RowCell(object rowRef, int column) {
			if (column < 0) column = _graph.CurrentNode?.Vtable.Column ?? 0;
			GraphNode first = null;
			foreach (var node in _graph.Current.Order) {
				object row = GraphSheet.RowObject(node);
				if (row == null || !GraphSheet.SameRowObject(row, rowRef)) continue;
				if (node.Vtable.Column == column) return node;
				if (first == null || node.Vtable.Column == 0) first = node;
			}
			return first;
		}

		private void Pressed() {
			_renderDue = true;
			_lookAgainAt = Navigation.Now() + LookAgainAfter;
		}

		/// <summary>The game object behind the focused node, or null when it has none (a line the
		/// screen composed, a mod menu).</summary>
		public object FocusedReference => _graph?.CurrentNode?.Id.Reference;

		/// <summary>What on screen the focused node stands for: its target where it names one,
		/// else the object behind its identity.</summary>
		public object FocusedTarget => _graph?.CurrentNode?.Vtable.Target ?? FocusedReference;

		/// <summary>The current render and the focused node's id.</summary>
		public GraphRender CurrentRender => _graph?.Current;
		public ControlId FocusedNodeId => _graph?.CurrentNode?.Id;

		/// <summary>The Tab stop focus is in, or null.</summary>
		public object FocusedStop => _graph?.CurrentNode?.StopKey;

		/// <summary>The focused screen's graph built fresh, without touching focus or any other
		/// navigation state: the dev server's graph dump. Null with no screen.</summary>
		public GraphRender PeekRender() => Screen != null ? BuildRender(Screen) : null;

		/// <summary>The focused node's id as the navigator remembers it (null when nothing is focused).</summary>
		public ControlId CursorId => _state?.CurKey;

		// A screen declares its content fresh from the live game on every render. A build that
		// throws gives nothing for a moment (a view caught half filled in). One that keeps
		// throwing would leave the whole screen silent and its keys dead, so after SalvageAfter
		// the screen shows what it declared before the throw. While builds fail they run at the
		// idle pace, not every frame.
		private GraphRender BuildRender(Screens.Screen screen, bool openAll = false) {
			var b = new GraphBuilder(_state.OpenGroups) { OpenAll = openAll };
			try {
				screen.Build(b);
				var render = b.Build();
				_failingSince = -1f;
				return render;
			} catch (Exception e) {
				GraphErrors.Report("the screen's build threw", e);
				float now = Navigation.Now();
				if (_failingSince < 0f) _failingSince = now;
				if (now - _failingSince < SalvageAfter) return null;
				try {
					return b.Salvage();
				} catch (Exception again) {
					GraphErrors.Report("what the screen declared before its build threw could not be shown", again);
					return null;
				}
			}
		}

		public override void Blur() {
			_state.CurKey = null;
			_state.Forget();
			_lastSpokenKey = null;
			_lastSpokenNode = null;
			ClearPending();
			ClearSearch(announce: false);
			_live.Rebaseline();
		}

		// The node a stop is entered at. A window keeps the player's place in each of its stops
		// while it is open. The lists around the map are not a window the player has open: each
		// is entered at its top, with its groups closed.
		private GraphNode Enter(object stopKey) {
			if (Screen != null && Screen.StartUnfocused) {
				_state.OpenGroups.Clear();
				if (!_graph.Rerender()) return null;
				_state.StopMemory.Clear();
			}
			return KeyGraph.StopLanding(_graph.Current, _state, stopKey);
		}

		/// <summary>The per-frame pull: rebuild, find focus again, establish the first focus when
		/// content appears, apply pending focus requests, and speak any focus change once.</summary>
		public override void EnsureFocus() {
			if (Screen == null || _graph == null) return;

			// A request for a screen that is not attached yet waits for it.
			bool asked = PendingHere && (_pendingFocus != null || _pendingStop != null || _pendingRow != null);
			bool byKey = asked && _pendingByKey;
			if (asked) _pendingByKey = false;

			if (!RenderDue(asked)) {
				// The focused node's live parts are still watched against the kept render (their
				// functions read the live game), so a value that changes is spoken at once; only
				// structure is late.
				var kept = _graph.CurrentNode;
				ChooseLanded(kept);
				AnswerPress();
				if (kept != null) WatchLive(kept);
				return;
			}

			if (_state.CurKey == null && !asked ? !SeatFirstFocus() : !RenderAndApplyRequests(asked)) return;

			var node = _graph.CurrentNode;
			if (node == null) return;
			if (!asked && AwaitingScreen) {
				_renderDue = true; // look again next frame, not at the idle pace
				return;
			}

			// On the map, a Tab stop that emptied under the focus gives the keyboard back to the
			// map. Focus never drifts into another stop by itself.
			if (Screen.StartUnfocused && !asked && _lastSpokenNode != null && !_lastSpokenKey.Equals(node.Id)
				&& !Equals(_lastSpokenNode.StopKey, node.StopKey) && !HasStop(_lastSpokenNode.StopKey)) {
				Blur();
				Screen.OnStopGone();
				return;
			}

			if ((_lastSpokenKey == null || !_lastSpokenKey.Equals(node.Id)) && !SpeakLanding(node, byKey)) return;

			ChooseLanded(node);
			AnswerPress();
			WatchLive(node);
		}

		// Whether this frame rebuilds the screen. The idle rebuild is throttled: every key
		// rebuilds on its own before acting, so the pull only has to catch content appearing,
		// focus drifting and lists changing, none of which needs every frame.
		private bool RenderDue(bool asked) {
			float now = Navigation.Now();
			bool lookAgain = _lookAgainAt >= 0f && now >= _lookAgainAt;
			if (lookAgain) _lookAgainAt = -1f;
			// The game destroyed the focused control (a panel it rebuilds): what it says can only
			// be read from the next render, which declares what stands there now.
			bool mustRender = _renderDue || lookAgain || (!BuildFailing && (_state.CurKey == null || asked))
				|| Gone(_graph.CurrentNode);
			_renderDue = false;
			if (!mustRender && now - _lastIdleRender < IdleRenderEvery) return false;
			_lastIdleRender = now;
			return true;
		}

		// The first focus on a screen that has none and was asked for none. False when there is
		// nothing to focus.
		private bool SeatFirstFocus() {
			// An unfocused screen (the map has the keyboard) stays so until Tab seats a cursor.
			if (Screen.StartUnfocused) return false;
			if (!_graph.Rerender()) return false; // no content yet
			// A declared first landing: seat it before the landing is spoken.
			var stop = Screen.InitialFocusStop;
			if (stop != null) {
				var land = KeyGraph.StopLanding(_graph.Current, _state, stop);
				if (land != null) _graph.Focus(land.Id);
			}
			return true;
		}

		// Rebuild, and move focus where the pending requests ask, if they are for this screen.
		// False when nothing is focused after it.
		private bool RenderAndApplyRequests(bool asked) {
			// A request made while nothing is focused (a map key that enters a part of the
			// HUD): the rebuild seats the start node as a side effect, so a request whose
			// target is not there must put an unfocused screen back as it was.
			bool wasUnfocused = _state.CurKey == null;
			bool landed = !wasUnfocused;
			if (!_graph.Rerender()) return false; // nothing focusable this frame
			if (!asked) return true;
			if (_pendingFocus != null) {
				if (_graph.Current.Nodes.ContainsKey(_pendingFocus))
					landed |= _graph.Focus(_pendingFocus);
				_pendingFocus = null;
			}
			if (_pendingRow != null) {
				var cell = RowCell(_pendingRow, _pendingRowColumn);
				if (cell != null) {
					if (_pendingRowQuiet) _quietLanding = cell.Id;
					landed |= _graph.Focus(cell.Id);
				}
				_pendingRow = null;
			}
			if (_pendingStop != null) {
				var land = Enter(_pendingStop);
				if (land != null) landed |= _graph.Focus(land.Id);
				_pendingStop = null;
			}
			if (!landed && Screen.StartUnfocused) {
				Blur();
				return false;
			}
			return true;
		}

		// Speak the landing on a node other than the one last spoken. False while the landing is
		// held back (see ReturnHoldFrames).
		private bool SpeakLanding(GraphNode node, bool byKey) {
			// Focus back on the control it left (a screen over this one closed): that control
			// alone. Its list and its group were read on the way in.
			bool returned = _lastSpokenNode == null && _returnKey != null && _returnKey.Equals(node.Id);
			bool pressedIt = returned && _returnPressed != null && _returnPressed.Equals(node.Id);
			if (pressedIt) {
				int frame = Navigation.Frame();
				if (_returnHoldUntil < 0) _returnHoldUntil = frame + ReturnHoldFrames;
				if (frame < _returnHoldUntil) {
					_renderDue = true;
					return false;
				}
			}
			_returnHoldUntil = -1;
			// A quiet landing asked for on another screen is that screen's.
			bool quiet = PendingHere && _quietLanding != null && _quietLanding.Equals(node.Id);
			if (PendingHere) _quietLanding = null;
			if (!quiet) {
				// Nothing here answers a key directly: the landing on a screen the game
				// opened or gave focus back to, and focus moving because the list changed.
				bool entry = _lastSpokenNode == null;
				Speak(returned ? GraphAnnouncer.LeafText(node) : ComposeMove(_lastSpokenNode, node, entry),
					byKey ? SpeechKind.KeyAnswer : entry ? SpeechKind.ScreenChange : SpeechKind.LiveChange);
			}
			if (pressedIt) _live.Rebaseline(); // what changed while held has just been read
			_returnKey = null;
			_lastSpokenKey = node.Id;
			_lastSpokenNode = node;
			return true;
		}

		// Focus on a line that landing selects (NodeVtable.Choose). It runs after the landing has
		// been spoken and before the live watch takes its baseline, so the line is read as it was
		// found, and "selected" is not said after it.
		private void ChooseLanded(GraphNode node) {
			if (node?.Vtable.Choose == null || node.Vtable.Chosen()) {
				_chosenFor = null;
				return;
			}
			if (node.Id.Equals(_chosenFor)) {
				if (_choiceFailed) return;
				_choiceFailed = true;
				// The rest of the screen shows another thing than the line the player is on.
				GraphErrors.Report("landing on " + node.Id + " did not select it");
				return;
			}
			// Set first, so one that throws is not run again every frame.
			_chosenFor = node.Id;
			_choiceFailed = false;
			if (node.Vtable.Choose()) _renderDue = true; // what the screen declares for it has changed
			else _chosenFor = null; // no control to press yet: again next frame
		}

		private bool HasStop(object stopKey) {
			foreach (var n in _graph.Current.Order)
				if (Equals(n.StopKey, stopKey)) return true;
			return false;
		}

		private void WatchLive(GraphNode node) {
			var changed = _live.Poll(node, Navigation.Now());
			if (changed == null) return;
			foreach (var text in changed) Speak(text, SpeechKind.LiveChange);
		}

		// ---- keys ----

		public override bool OnInputJustPressed(InputAction action) {
			// While an input method composes, every key is its own.
			if (Navigation.Composing()) return true;
			// A remembered focus with no render behind it (a build that failed at attach): try
			// again now, so the key acts on the focused node.
			if (_graph != null && _graph.Current == null && _state.CurKey != null) _graph.Rerender();

			// The line landed on since the last focus update (by a typed letter, or by another key
			// of this frame) is selected before this key acts on it or leaves it.
			ChooseLanded(_graph?.CurrentNode);

			if (_search.IsSearchActive) {
				if (SearchStale) ClearSearch(announce: false);
				else {
					int results = _search.ResultCount;
					switch (action.Key) {
						case "ui.up" when results > 0: _search.NavigateResults(-1); return true;
						case "ui.down" when results > 0: _search.NavigateResults(1); return true;
						case "ui.home" when results > 0: _search.JumpToFirstResult(); return true;
						case "ui.end" when results > 0: _search.JumpToLastResult(); return true;
						case "ui.back": ClearSearch(announce: true); return true;
						case "ui.activate": break; // pressing the hit leaves the search standing
						default: ClearSearch(announce: false); break;
					}
				}
			}

			switch (action.Key) {
				case "ui.up": return Arrow(NavDirection.Up, action);
				case "ui.down": return Arrow(NavDirection.Down, action);
				case "ui.left": return Arrow(NavDirection.Left, action);
				case "ui.right": return Arrow(NavDirection.Right, action);
				case "ui.next": return Tab(1);
				case "ui.prev": return Tab(-1);
				case "ui.home": return JumpEdge(first: true);
				case "ui.end": return JumpEdge(first: false);
				case "ui.groupPrev": return JumpGroup(-1);
				case "ui.groupNext": return JumpGroup(1);
				case "ui.activate": return Activate();
				case "ui.back": return Back();
				default: return false;
			}
		}

		// Enter presses. On a group with no activation of its own it goes in.
		private bool Activate() {
			if (_graph?.CurrentNode == null) return false;
			if (VtableActivate()) return true;
			if (!_graph.CurrentNode.IsGroup) return true;
			ClearSearch(announce: false); // going into a group ends a search
			Side(_graph.EnterSubmenu()); // a group with nothing in it: the key is taken and nothing is said
			return true;
		}

		// Escape: on a screen that starts unfocused, back to the map; else the screen's own Back
		// action. From inside a group too: Escape closes the screen from any depth, and Left is
		// the key that leaves a group.
		private bool Back() {
			if (Screen == null) return false;
			if (Screen.StartUnfocused && HasFocus) {
				Blur();
				Speak(Screen.ScreenName, SpeechKind.KeyAnswer);
				return true;
			}
			return Screen.InvokeAction(ActionIds.Back);
		}

		/// <summary>Whether Escape is left to the game now (see <see cref="Navigation.BackGoesToGame"/>).</summary>
		public bool BackGoesToGame => Screen != null && Screen.BackGoesToGame
			&& !_search.IsSearchActive && !(Screen.StartUnfocused && HasFocus);

		private static GraphDir ToDir(NavDirection dir) {
			switch (dir) {
				case NavDirection.Up: return GraphDir.Up;
				case NavDirection.Down: return GraphDir.Down;
				case NavDirection.Left: return GraphDir.Left;
				default: return GraphDir.Right;
			}
		}

		private bool Arrow(NavDirection dir, InputAction action) {
			var focusNode = _graph?.CurrentNode;
			if (focusNode == null) return false;
			bool sideways = dir == NavDirection.Left || dir == NavDirection.Right;

			// A focused node that adjusts (a slider, a number) takes Left and Right before any
			// navigation, with the step size the held modifiers ask for.
			if (sideways && KeyGraph.ArrowsAdjust(focusNode)) {
				VtableAdjust(dir == NavDirection.Right ? 1 : -1, Navigation.StepOf(action));
				return true;
			}

			if (!sideways && _graph.HasSubmenus()) {
				var step = _graph.StepOnLevel(dir == NavDirection.Down ? 1 : -1);
				if (step.Moved) AnnounceMove(step, sound: true);
				return true;
			}

			// Movement along the edges first (list lines, table cells), going round at an end.
			var move = _graph.Move(ToDir(dir));
			if (!move.Moved) move = _graph.Wrap(ToDir(dir));
			if (move.Moved) {
				AnnounceMove(move, sound: true);
				return true;
			}

			// No edge that way. Left and Right go into and out of a group.
			if (sideways && Side(dir == NavDirection.Right ? _graph.EnterSubmenu() : _graph.LeaveSubmenu())) return true;

			// Nothing moved: the key is taken inside a group, and falls through from a plain list
			// so an unfocused screen's arrows reach the map.
			return KeyGraph.InGroup(focusNode);
		}

		// Say what a step into or out of a group did, with no sound. False when it did not apply.
		private bool Side(KeyGraph.SubmenuResult tr) {
			switch (tr.Kind) {
				case KeyGraph.SubmenuMove.EmptyGroup:
					return true; // a group with nothing in it: taken in silence
				case KeyGraph.SubmenuMove.Descended:
				case KeyGraph.SubmenuMove.Ascended:
					AnnounceMove(tr.Move, sound: false);
					return true;
				case KeyGraph.SubmenuMove.Leaf:
					return true; // inside a group, with nothing that way: taken in silence
				default:
					return false;
			}
		}

		// Ctrl+Up and Ctrl+Down: to the first line of the previous or next group. On the top
		// level of a stop with groups they are Up and Down. In a table or under headings they
		// jump between its regions. A flat list leaves them alone.
		private bool JumpGroup(int dir) {
			var node = _graph?.CurrentNode;
			if (node == null) return false;
			if (_graph.HasSubmenus()) {
				var step = KeyGraph.SubmenuOf(node) != null ? _graph.StepSubmenu(dir) : _graph.StepOnLevel(dir);
				if (step.Moved) AnnounceMove(step, sound: true);
				return true;
			}
			if (node.RegionKey == null) return false;
			var result = _graph.MoveRegion(dir);
			if (result.Moved) AnnounceMove(result, sound: true);
			return true;
		}

		private bool Tab(int step) {
			// Before the rebuild: it seats a missing cursor at the start node, and an unfocused
			// screen's Tab must enter at the first stop, not step on from there.
			bool wasUnfocused = _state.CurKey == null;
			if (_graph == null || !_graph.Rerender()) return false; // nothing to enter

			var stops = new List<object>();
			foreach (var n in _graph.Current.Order)
				if (n.StopKey != null && !stops.Contains(n.StopKey)) stops.Add(n.StopKey);
			if (stops.Count == 0) return false;

			var curNode = wasUnfocused ? null : _graph.CurrentNode;
			int idx = curNode != null ? stops.IndexOf(curNode.StopKey) : -1;
			if (idx < 0) {
				int first = step >= 0 ? 0 : stops.Count - 1;
				return LandOnStop(stops[first], wrapped: false, first, stops.Count);
			}

			int ni = idx + step;
			bool wrapped = ni < 0 || ni >= stops.Count;
			if (wrapped) {
				if (Screen != null && Screen.StartUnfocused) {
					Blur(); // the keyboard goes back to the map
					Speak(Screen.ScreenName, SpeechKind.KeyAnswer);
					return true;
				}
				// Nowhere else to go: the only stop stays where it is, in silence.
				if (stops.Count == 1) return true;
				ni = ((ni % stops.Count) + stops.Count) % stops.Count;
			}
			return LandOnStop(stops[ni], wrapped, ni, stops.Count);
		}

		private bool LandOnStop(object stopKey, bool wrapped, int index, int count) {
			// The remembered place, else the selected member, else the first node.
			var land = Enter(stopKey);
			if (land == null || !_graph.Focus(land.Id)) return true;
			var node = _graph.CurrentNode;
			PlayMove(node, wrapped);
			Speak(ComposeMove(_lastSpokenNode, node, entry: false), SpeechKind.KeyAnswer);
			// With the verbose interface on, where the part stands among the screen's parts.
			if (count > 1 && Verbosity.IsOn)
				Speak(string.Format(STRINGS.ONIACCESS.VERBOSE.TAB_OF, index + 1, count), SpeechKind.KeyAnswer);
			Spoke(node);
			return true;
		}

		// Home and End: the first or last line of the group or list focus is in. The line is
		// read and the step sound played even when focus was there already.
		private bool JumpEdge(bool first) {
			var focusNode = _graph?.CurrentNode;
			if (focusNode == null) return false;

			var move = _graph.HasSubmenus() ? _graph.MoveToSubmenuEdge(first)
				: _graph.MoveToEdge(first ? GraphDir.Up : GraphDir.Down);

			if (move.Moved) {
				AnnounceMove(move, sound: true);
				return true;
			}
			var node = _graph.CurrentNode;
			if (node == null) return true;
			PlayMove(node, wrapped: false);
			Speak(GraphAnnouncer.LeafText(node), SpeechKind.KeyAnswer);
			Spoke(node);
			return true;
		}

		private void AnnounceMove(MoveResult result, bool sound) {
			var node = result.To;
			if (node == null) return;
			if (sound) PlayMove(node, result.Wrapped);
			Speak(ComposeMove(result.From, node, entry: false, transitionLabel: result.TransitionLabel), SpeechKind.KeyAnswer);
			Spoke(node);
		}

		private void Spoke(GraphNode node) {
			_lastSpokenKey = node.Id;
			_lastSpokenNode = node;
		}

		// The game's step sound, or its click for a step that went round. A node may bring a
		// step sound of its own.
		private static void PlayMove(GraphNode node, bool wrapped) {
			var own = wrapped ? null : node.Vtable.HoverSound;
			if (own != null) own();
			else Navigation.MoveSound(wrapped);
		}

		/// <summary>Read the focused line again, in full, as the answer to a key (see
		/// <see cref="Navigation.ReadFocused"/>). False when nothing is focused.</summary>
		public bool ReadFocused(string prefix) {
			if (_graph == null || !_graph.Rerender()) return false;
			var node = _graph.CurrentNode;
			if (node == null) return false;
			string line = GraphAnnouncer.LeafText(node);
			if (!string.IsNullOrEmpty(prefix)) {
				var sb = new StringBuilder(prefix);
				line = string.IsNullOrEmpty(line) ? prefix : sb.Append(GraphAnnouncer.Joint(sb)).Append(line).ToString();
			}
			Speak(line, SpeechKind.KeyAnswer);
			Spoke(node);
			_cameFrom = null;
			_live.Rebaseline();
			return true;
		}

		// GraphAnnouncer composes the line from the two nodes' paths. A table cell says only the
		// row or the column the move changed, so it is told where the move came from.
		private string ComposeMove(GraphNode from, GraphNode to, bool entry, string transitionLabel = null) {
			if (entry) from = null;
			if (from == null || to == null || !from.Id.Equals(to.Id)) _cameFrom = from;
			GraphSheet.From = _cameFrom;
			try {
				return GraphAnnouncer.Compose(from, to, transitionLabel);
			} finally {
				GraphSheet.From = null;
			}
		}

		// ---- line review ----

		/// <summary>What the focused control says, for line review (see <see cref="Navigation.FocusedText"/>).</summary>
		public string FocusedText() {
			if (_graph != null && Gone(_graph.CurrentNode) && !_graph.Rerender()) return null;
			var node = _graph?.CurrentNode;
			if (node == null) return null;
			var body = new StringBuilder();
			var tail = new StringBuilder();
			var own = new StringBuilder(); // the control's own text, which a tooltip may only repeat
			bool ownPosition = false;
			foreach (var part in GraphAnnouncer.EffectiveAnnouncements(node)) {
				string text = GraphAnnouncer.PartText(part);
				if (string.IsNullOrEmpty(text)) continue;
				if (part.Kind == AnnouncementKinds.Tooltip) {
					// Each sentence the tooltip adds becomes a line of its own.
					text = GraphAnnouncer.NovelTooltip(own.ToString(), text);
					if (string.IsNullOrEmpty(text)) continue;
				} else if (GraphAnnouncer.IsOwnText(part.Kind)) {
					if (own.Length > 0) own.Append(", ");
					own.Append(text);
				}
				if (part.Kind == AnnouncementKinds.Position) ownPosition = true;
				bool ownLine = part.Kind == AnnouncementKinds.Tooltip || part.Kind == AnnouncementKinds.Position
					|| part.Kind == AnnouncementKinds.Hint;
				var into = ownLine ? tail : body;
				if (into.Length > 0) into.Append(ownLine ? ". " : GraphAnnouncer.Joint(into));
				into.Append(text);
			}
			if (!ownPosition && node.PositionCount > 1 && !node.Vtable.SpeaksOwnPosition
				&& GraphAnnouncer.PositionText != null && Announcements.AnnouncementRegistry.PartEnabled(AnnouncementKinds.Position)) {
				if (tail.Length > 0) tail.Append(". ");
				tail.Append(GraphAnnouncer.PositionText(node.PositionIndex, node.PositionCount));
			}
			if (tail.Length == 0) return body.Length > 0 ? body.ToString() : null;
			return body.Length > 0 ? body + ". " + tail : tail.ToString();
		}

		// ---- controls the game destroys ----

		/// <summary>Whether the game has destroyed what a node reads since the render that declared
		/// it: the control it stands over (its target, which every control node sets) or the
		/// object of its identity. Between renders a control the game rebuilds (a panel made again
		/// around a save) is a destroyed Unity object, and its parts would throw when read.</summary>
		internal static bool Gone(GraphNode node) => node != null
			&& (node.Vtable.Target != null && Destroyed(node.Vtable.Target) || node.Id.Reference != null && Destroyed(node.Id.Reference));

		/// <summary>Whether an object is a Unity object the game has destroyed. Replaced in the
		/// offline tests, where Unity's check would call into native code.</summary>
		internal static Func<object, bool> Destroyed = o => o is UnityEngine.Object unity && unity == null;

	}

	/// <summary>How far Up, Down, the group jump and a search on the current level may range in a
	/// screen with groups (<see cref="Screens.Screen.Crossing"/>).</summary>
	public enum CrossingScope {
		/// <summary>Over every line of the level, in every group.</summary>
		WholeLevel,

		/// <summary>On the third level and deeper, only over the lines that share the focused
		/// line's grandparent group: the contents of one section stay inside it.</summary>
		WithinGrandparent,
	}
}
