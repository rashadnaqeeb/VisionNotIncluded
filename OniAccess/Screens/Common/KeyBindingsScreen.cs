using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Common {
	/// <summary>
	/// The game's own key bindings screen (<c>InputBindingsScreen</c>): the
	/// bindings of one category at a time, each a line "action, key" whose
	/// Enter starts the game's rebinding, then the reset and back buttons. Tab
	/// and Shift+Tab press the game's next and previous category buttons. (The
	/// mod's own keys are rebound in the mod's menu, not here.)
	///
	/// Rebinding is the game's: Enter clicks the row's button, the game waits
	/// for a key and binds whatever comes next. Two things follow from that.
	/// The click is sent one frame after Enter, because the game looks for the
	/// key in the frame of the click and would find Enter still going down and
	/// bind it. And while the game waits, the mod's keys stand down
	/// (<see cref="CapturesRawInput"/>), so the next key reaches the game and
	/// nothing else.
	///
	/// The game shows a category's rows in pooled objects it uses again for the
	/// next category, so a row's identity is its action, not its object.
	/// </summary>
	public sealed class KeyBindingsScreen: GameScreen<InputBindingsScreen> {
		/// <summary>This screen's own keys: Tab and Shift+Tab switch the category here.</summary>
		public static readonly InputCategory Keys = new InputCategory("key_bindings", () => STRINGS.ONIACCESS.HANDLERS.KEY_BINDINGS, inMenus: true);

		private static readonly InputCategory[] Categories = { Keys, InputCategory.UI };

		private const string Stop = "bindings";

		public KeyBindingsScreen(InputBindingsScreen view) : base(view) { }

		public static void RegisterInput() {
			InputManager.Register("bindings.next_category", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, Keys, () => Switch(next: true))
				.AddBinding(KeyCode.Tab);
			InputManager.Register("bindings.prev_category", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, Keys, () => Switch(next: false))
				.AddBinding(KeyCode.Tab, shift: true);
		}

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.KEY_BINDINGS;

		public override IReadOnlyList<InputCategory> InputCategories => Categories;

		// While the game waits for the key to bind, every key is the game's.
		public override bool CapturesRawInput => View.waitingForKeyPress;

		// One row of the game's list: the pooled object, and the binding it shows.
		private struct Row {
			public Transform Object;
			public BindingEntry Binding;
			// Which of the action's entries this is: the game's table can hold an action twice.
			public int Nth;
			public ControlId Id => ControlId.Structural("binding:" + Binding.mAction + ":" + Nth);
			public LocText ActionText => Object.GetChild(0).GetComponentInChildren<LocText>();
			public LocText KeyText => Object.GetChild(1).GetComponentInChildren<LocText>();
			public KButton Button => Object.GetComponentInChildren<KButton>();
		}

		// The rows the game shows, each with its binding. The game keeps no link
		// from a row to its binding, so this walks the bindings as
		// InputBindingsScreen.BuildDisplay does: the same filter, the same order,
		// the n-th match in the n-th child of the list.
		private static IEnumerable<Row> Rows(InputBindingsScreen view) {
			string category = view.screens[view.activeScreen];
			var list = view.parent.transform;
			int n = 0;
			var seen = new Dictionary<Action, int>();
			foreach (var binding in GameInputMapping.KeyBindings) {
				if (binding.mGroup != category || !binding.mRebindable || !DlcManager.IsCorrectDlcSubscribed(binding.dlcIds, null)) continue;
				if (n >= list.childCount) yield break; // the list is being rebuilt
				seen.TryGetValue(binding.mAction, out int nth);
				seen[binding.mAction] = nth + 1;
				yield return new Row { Object = list.GetChild(n++), Binding = binding, Nth = nth };
			}
		}

		protected override void Build(GraphBuilder b, InputBindingsScreen view) {
			b.BeginStop(Stop);
			// The category is a heading: said on the way in, and again when Tab changes it.
			b.PushContext(Spoken.Text(view.screenTitle), null);
			foreach (var each in Rows(view)) {
				var row = each;
				if (!row.Object.gameObject.activeInHierarchy) continue;
				b.AddItem(row.Id, GraphNodes.Button(
						() => Spoken.Text(row.ActionText),
						() => ClickNextFrame(row.Button),
						() => Press.Enabled(row.Button))
					// Not live: what the key label shows while the game waits and after
					// it has bound a key is announced below, as the answer to the key.
					.WithValue(() => KeyOf(view, row), live: false));
			}
			b.PopContext();
			var reset = b.Button(view.resetButton, () => STRINGS.ONIACCESS.KEY_BINDINGS.RESET_ALL);
			reset.StateText = () => STRINGS.ONIACCESS.KEY_BINDINGS.BINDINGS_RESET;
			// After the reset the player starts again on the first binding, as in 1.8.2: focus
			// moves there in silence, and the answer is the reset's own line.
			var press = reset.OnActivate;
			reset.OnActivate = () => {
				press?.Invoke();
				foreach (var row in Rows(view)) {
					Navigation.FocusNode(row.Id, quiet: true);
					break;
				}
			};
			b.Button(view.backButton);
		}

		// The key as the game shows it. An action with no key says so in the mod's
		// word, whatever the game's label shows for it.
		private static string KeyOf(InputBindingsScreen view, Row row) {
			if (view.waitingForKeyPress && view.activeButton == row.Button) return Spoken.Text(row.KeyText);
			return row.Binding.mKeyCode == KKeyCode.None ? (string)STRINGS.ONIACCESS.KEY_BINDINGS.UNBOUND : Spoken.Text(row.KeyText);
		}

		// The rebind button to click, and the frame Enter was pressed in.
		private KButton _toClick;
		private int _pressedFrame;
		// Whether the game was waiting for a key last frame, kept to tell when it starts and
		// stops, and the action it was waiting for: the game forgets it as it binds.
		private bool _wasWaiting;
		private Action _rebinding;

		private void ClickNextFrame(KButton button) {
			_toClick = button;
			_pressedFrame = Time.frameCount;
		}

		public override void OnPush() {
			base.OnPush();
			_toClick = null;
			_wasWaiting = false;
		}

		public override void OnUpdate() {
			base.OnUpdate();
			if (_toClick != null && Time.frameCount > _pressedFrame) {
				var button = _toClick;
				_toClick = null;
				Press.Click(button);
			}
			bool waiting = View.waitingForKeyPress;
			if (waiting == _wasWaiting) return;
			_wasWaiting = waiting;
			if (waiting) _rebinding = View.actionToRebind;
			foreach (var row in Rows(View)) {
				if (row.Binding.mAction != _rebinding) continue;
				// Started: what the game is waiting for. Done: the row with its new key.
				string action = Spoken.Text(row.ActionText);
				Tts.Speak(waiting ? string.Format(STRINGS.ONIACCESS.KEY_BINDINGS.PRESS_KEY_FOR, action)
					: action + ", " + KeyOf(View, row), SpeechKind.KeyAnswer);
				return;
			}
		}

		// Tab and Shift+Tab: the game's own category buttons. The game goes round
		// at the ends; the click sound says so, as a list's wrap does.
		private static void Switch(bool next) {
			var screen = ScreenManager.Current as KeyBindingsScreen;
			if (screen == null) return;
			var view = screen.View;
			int before = view.activeScreen;
			Press.Click(next ? view.nextScreenButton : view.prevScreenButton);
			if (next ? view.activeScreen < before : view.activeScreen > before) Press.Sound("HUD_Click");
			// The new category's first row, read with the category's name before it.
			foreach (var row in Rows(view)) {
				Navigation.FocusNode(row.Id, byKey: true);
				break;
			}
		}
	}
}
