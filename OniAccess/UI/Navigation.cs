using System;
using System.Runtime.CompilerServices;
using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.Speech;
using OniAccess.UI.Announcements;
using OniAccess.UI.Graph;
using OniAccess.Util;

// The offline tests reach the module's internals (the hooks below among them).
[assembly: InternalsVisibleTo("OniAccess.Tests")]

namespace OniAccess.UI {
	/// <summary>
	/// Holds the active navigator and is what the rest of the mod talks to: the screen manager
	/// attaches it to the focused screen, the input manager dispatches the menu keys into it, and
	/// a screen asks it to move focus.
	///
	/// It also holds the few things the navigator needs from outside itself (the clock, the frame
	/// number, the modifier keys, speech, the game's sounds) as replaceable functions, so the
	/// navigator runs in the offline tests without the game.
	/// </summary>
	public static class Navigation {
		public static Navigator Active = new GraphNavigator();

		/// <summary>Give the graph layer and the input manager their hooks. Called once per module
		/// load, from <see cref="CoreInput.Register"/>, before any screen is built.</summary>
		public static void Start() {
			// The graph layer reports what it contains (a throwing label, a duplicate id, a build
			// that threw). Each costs the player speech, a key or a stable focus: an error.
			GraphErrors.OnError = message => Log.Error("[nav] " + FocusedScreenKey() + ": " + message);
			AnnouncementRegistry.Install();
			// Two texts are compared as they are spoken, with the game's markup gone: a tooltip
			// against the line it may only repeat, and a name against what is typed.
			GraphAnnouncer.SpokenForm = TextFilter.FilterForSpeech;
			// A tooltip's lines are joined before they are spoken: the key hint that ends one
			// is settled first (kept, given the mod's key, or left out).
			GraphAnnouncer.LineForm = GameKeyHint.Resolve;
			// Line review reads the focused control through these two.
			LineReview.FocusedText = FocusedText;
			LineReview.FocusedIdentity = () => FocusedIdentity;
			InputManager.UiDispatch = DispatchJustPressed;
			InputManager.TakesTypedText = () => Active is GraphNavigator nav && nav.TypeaheadLive;
			InputManager.Searching = () => Active is GraphNavigator nav && nav.Searching;
			InputManager.Composing = () => Composing();
		}

		private static string FocusedScreenKey() => ScreenManager.Current?.Key ?? "no screen";

		/// <summary>Drop every screen's navigation state, start a fresh navigator and take the
		/// hooks back out (module Dispose).</summary>
		public static void Reset() {
			Active = new GraphNavigator();
			TypedText.Reset();
			AnnouncementRegistry.Reset();
			GraphAnnouncer.SpokenForm = null;
			GraphAnnouncer.LineForm = null;
			GraphErrors.OnError = null;
			GraphErrors.Reset();
			InputManager.UiDispatch = null;
			InputManager.TakesTypedText = null;
			InputManager.Searching = null;
			InputManager.Composing = null;
			SetIme(false);
		}

		public static void Attach(Screen screen) => Active.Attach(screen);

		/// <summary>True when something is focused (the navigator owns the menu keys). False on an
		/// unfocused screen such as the map, where the arrows belong to the cursor.</summary>
		public static bool HasFocus => Active.HasFocus;

		/// <summary>A menu key was pressed. Answers whether the navigator took it. A throw in a
		/// node's handler costs the player that key: it is reported, and the key counts as taken
		/// so nothing else acts on it.</summary>
		public static bool DispatchJustPressed(InputAction action) {
			try {
				return Active.OnInputJustPressed(action);
			} catch (Exception e) {
				GraphErrors.Report("key " + action.Key + " threw", e);
				return true;
			}
		}

		/// <summary>Feed this frame's typed characters to the type-ahead search.</summary>
		public static void TickTypeahead() => Active.TickTypeahead();

		/// <summary>The per-frame pull: establish focus once the focused screen has content,
		/// announce a focus change, and watch the focused control's live values.</summary>
		public static void EnsureFocus() {
			try {
				Active.EnsureFocus();
			} catch (Exception e) {
				GraphErrors.Report("focus update threw", e);
			}
		}

		/// <summary>Return to the unfocused state (the map has the keyboard); see <see cref="Navigator.Blur"/>.</summary>
		public static void Blur() => Active.Blur();

		/// <summary>A screen closed: its navigation state is dropped.</summary>
		public static void ScreenClosed(Screen screen) => Active.ScreenClosed(screen);

		/// <summary>Move focus to a node by id (see <see cref="Navigator.FocusNode"/>).</summary>
		public static void FocusNode(ControlId id, bool quiet = false, bool byKey = false, Screen on = null) => Active.FocusNode(id, quiet, byKey, on);

		/// <summary>Move focus into a Tab stop (see <see cref="Navigator.FocusStop"/>).</summary>
		public static void FocusStop(object stopKey, bool byKey = false, Screen on = null) => Active.FocusStop(stopKey, byKey, on);

		/// <summary>Move focus to a table row by the object it stands for (see <see cref="Navigator.FocusRow"/>).</summary>
		public static void FocusRow(object rowRef, int column = -1, bool quiet = false, bool byKey = false, Screen on = null) =>
			Active.FocusRow(rowRef, column, quiet, byKey, on);

		/// <summary>
		/// Read the focused line again, in full, as the answer to a key: for a key that leaves
		/// focus where it is and changes what the line is about (a filter, the day a report
		/// shows). <paramref name="prefix"/> is said first (the new filter's name). False when
		/// nothing is focused; the caller then speaks the prefix itself.
		/// </summary>
		public static bool ReadFocused(string prefix = null) {
			try {
				return Active is GraphNavigator nav && nav.ReadFocused(prefix);
			} catch (Exception e) {
				GraphErrors.Report("reading the focused line threw", e);
				return true;
			}
		}

		/// <summary>
		/// Run what one of a screen's own keys does on the focused control. A screen that gives a
		/// key a meaning on its lines registers the key once (its binding, its help line, and a
		/// handler that calls this with the key's id) and declares on each node what the key does
		/// there: <c>.On("resources.pin", () =&gt; Press.Click(row.pin))</c>. The line the node gives
		/// for the key is spoken at once, as the answer to the key.
		///
		/// False when nothing is focused or the focused control has nothing for this key; the
		/// caller then says that the key does nothing here, or does what the key means for the
		/// screen as a whole.
		/// </summary>
		public static bool RunKey(string actionKey) {
			try {
				return Active is GraphNavigator nav && nav.RunKey(actionKey);
			} catch (Exception e) {
				GraphErrors.Report("key " + actionKey + " threw", e);
				return true;
			}
		}

		/// <summary>The game object behind the focused control, or null when nothing is focused or
		/// the focused line has none.</summary>
		public static object FocusedReference => (Active as GraphNavigator)?.FocusedReference;

		/// <summary>What on screen the focused line stands for (the control a node was made over,
		/// else the object behind its identity), or null.</summary>
		public static object FocusedTarget => (Active as GraphNavigator)?.FocusedTarget;

		/// <summary>The Tab stop focus is in, or null when nothing is focused.</summary>
		public static object FocusedStop => (Active as GraphNavigator)?.FocusedStop;

		/// <summary>Whether Escape is the game's right now: the focused screen leaves it to the
		/// game (<see cref="Screen.BackGoesToGame"/>) and the navigator has nothing of its own to
		/// close first (a search under way, the focused part of a screen that starts unfocused).</summary>
		public static bool BackGoesToGame => Active is GraphNavigator nav && nav.BackGoesToGame;

		/// <summary>What the focused control says, read live, for line review: its own text and
		/// state as one sentence, then its tooltip and its position each as a sentence of their
		/// own. Null when nothing is focused.</summary>
		public static string FocusedText() => (Active as GraphNavigator)?.FocusedText();

		/// <summary>Something that changes only when focus moves to another control (compare with
		/// Equals), or null when nothing is focused. It stays the same while the focused control's
		/// text changes.</summary>
		public static object FocusedIdentity => (Active as GraphNavigator)?.FocusedNodeId;

		// ---- what the navigator needs from outside, replaceable in the offline tests ----

		/// <summary>Real time in seconds, unaffected by pause and game speed.</summary>
		internal static Func<float> Now = () => UnityEngine.Time.unscaledTime;

		internal static Func<int> Frame = () => UnityEngine.Time.frameCount;

		/// <summary>Speaks one line. The navigator names the kind and nothing else.</summary>
		internal static Action<string, SpeechKind> Say = Tts.Speak;

		/// <summary>A typed character is about to be acted on, as a key of its own: the speech
		/// layer then lets its answer replace an earlier key's in the same frame.</summary>
		internal static System.Action KeyPressed = SpeechManager.KeyPressed;

		/// <summary>The step size the keys held with Left or Right ask for: none, Shift, Ctrl and
		/// Ctrl+Shift, smallest to largest. It is read off the binding that is down, so it follows
		/// the Mac's keys and a rebound key.</summary>
		internal static Func<InputAction, AdjustStep> StepOf = action => {
			for (int i = 0; i < action.Bindings.Count; i++)
				if (action.Bindings[i] is KeyboardBinding key && key.Held()) return StepFor(key);
			return AdjustStep.Small;
		};

		internal static AdjustStep StepFor(KeyboardBinding key) =>
			(AdjustStep)((key.Ctrl || key.Alt || key.Cmd ? 2 : 0) + (key.Shift ? 1 : 0));

		/// <summary>Whether a key that makes a combo is held (Control, Alt or Option, Command):
		/// what is typed then is a command, not search text.</summary>
		internal static Func<bool> ChordHeld = () => KeyboardBinding.CtrlHeld || KeyboardBinding.AltHeld || KeyboardBinding.CmdHeld;

		/// <summary>Whether an input method is composing text: every key is then its own.</summary>
		internal static Func<bool> Composing = () => UnityEngine.Input.compositionString.Length > 0;

		/// <summary>Switch input method composition on for a focused menu, so Chinese, Japanese
		/// and Korean players can compose into the search, and back to automatic without one.</summary>
		internal static Action<bool> SetIme = on =>
			UnityEngine.Input.imeCompositionMode = on ? UnityEngine.IMECompositionMode.On : UnityEngine.IMECompositionMode.Auto;

		/// <summary>The game's own sound for a step through a menu, and its click for a step that
		/// went round from one end to the other.</summary>
		internal static Action<bool> MoveSound = wrapped => {
			try {
				KFMOD.PlayUISound(GlobalAssets.GetSound(wrapped ? "HUD_Click" : "HUD_Mouseover"));
			} catch (Exception e) {
				// The move itself is spoken; only the sound is lost.
				Log.Warn("The menu sound could not be played: " + e.Message);
			}
		};
	}
}
