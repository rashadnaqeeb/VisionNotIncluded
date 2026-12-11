using System.Collections.Generic;
using System.Linq;
using OniAccess.Input;
using OniAccess.Settings;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// The mod's own keys in the settings: a group "Key bindings" holding one
	/// group per input category, each holding one line per key ("Read
	/// coordinates, Shift+K"), then "Reset all to defaults". Taken from the
	/// registrations, so a key another area registers shows up by itself. Enter
	/// on a key opens its options (<see cref="KeyOptionsScreen"/>). The game's own
	/// keys are the game's key bindings screen's, and the menu keys, which are fixed,
	/// have no line.
	/// </summary>
	internal static class KeyBindingRows {
		public static void Declare(GraphBuilder b, SettingsScreen screen) {
			var settings = KeyRebinding.All().Where(s => !s.Action.IsFixed).ToList();
			if (settings.Count == 0) return;
			var keysId = ControlId.Structural("keys");
			b.BeginGroup(keysId, GraphNodes.Group(() => STRINGS.ONIACCESS.HANDLERS.KEY_BINDINGS, searchInside: true));
			// The lines of a closed group are not made: there are a few hundred keys.
			if (!b.IsOpen(keysId)) {
				b.EndGroup();
				return;
			}
			// The keys that act everywhere come first, then the rest as registered (the sort is stable).
			var categories = settings.Select(s => s.Action.Category).Distinct()
				.OrderBy(c => c == InputCategory.Always || c == InputCategory.Global ? 0 : 1).ToList();
			var named = new HashSet<string>();
			foreach (var category in categories) {
				// Always and Global share one name ("Everywhere") and one group.
				string name = category.Name;
				if (!named.Add(name)) continue;
				var groupId = ControlId.Structural("keys:" + category.Id);
				b.BeginGroup(groupId, GraphNodes.Group(() => category.Name, searchInside: true));
				if (b.IsOpen(groupId)) {
					foreach (var setting in settings.Where(s => s.Action.Category.Name == name)) {
						b.AddItem(ControlId.Structural("key:" + setting.Action.Key),
							GraphNodes.Button(() => setting.Action.Label, () => screen.PushChild(new KeyOptionsScreen(screen, setting)))
								.WithValue(() => Keys(setting.Action)));
					}
				}
				b.EndGroup();
			}
			b.AddItem(ControlId.Structural("keys:reset"), GraphNodes.Button(() => STRINGS.ONIACCESS.KEY_BINDINGS.RESET_ALL, () => {
				KeyRebinding.ResetKeys(KeyRebinding.All());
				Press.Sound("HUD_Click");
				Tts.Speak(STRINGS.ONIACCESS.KEY_BINDINGS.BINDINGS_RESET, SpeechKind.KeyAnswer);
			}));
			b.EndGroup();
		}

		/// <summary>An action's keys as the player names them, or "Unbound".</summary>
		public static string Keys(InputAction action) {
			if (action.Bindings.Count == 0) return STRINGS.ONIACCESS.KEY_BINDINGS.UNBOUND;
			return action.BindingsDisplay;
		}
	}

	/// <summary>
	/// What can be done to one mod key: change it, add another, remove its keys
	/// (not for a key the player cannot do without), and reset it to its default when
	/// it differs. Escape goes back to its line.
	/// </summary>
	internal sealed class KeyOptionsScreen: Screen {
		private readonly SettingsScreen _host;
		private readonly BindingSetting _setting;

		public KeyOptionsScreen(SettingsScreen host, BindingSetting setting) {
			_host = host;
			_setting = setting;
		}

		public override string Key => "mod.key_options";
		public override string ScreenName => _setting.Action.Label;
		public override int Layer => Layers.Mod;
		public override bool IsActive() => true;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Back);
		}

		private void Back() {
			Press.Sound("HUD_Click_Close");
			_host.RemoveChild(this);
		}

		public override void Build(GraphBuilder b) {
			var action = _setting.Action;
			b.AddItem(ControlId.Structural("change"), GraphNodes.Button(() => STRINGS.ONIACCESS.MOD_MENU.CHANGE_KEY,
				() => _host.PushChild(new KeyCaptureScreen(_host, _setting, add: false))));
			b.AddItem(ControlId.Structural("add"), GraphNodes.Button(() => STRINGS.ONIACCESS.MOD_MENU.ADD_KEY,
				() => _host.PushChild(new KeyCaptureScreen(_host, _setting, add: true))));
			if (!action.IsEssential && action.Bindings.Count > 0)
				b.AddItem(ControlId.Structural("remove"), GraphNodes.Button(() => STRINGS.ONIACCESS.MOD_MENU.REMOVE_KEYS, () => {
					action.ClearBindings();
					Done();
				}));
			if (!_setting.IsDefault)
				b.AddItem(ControlId.Structural("reset"), GraphNodes.Button(() => STRINGS.UI.FRONTEND.INPUT_BINDINGS_SCREEN.RESET, () => {
					KeyRebinding.ResetKeys(new[] { _setting });
					Done();
				}));
		}

		// Back on the key's line, which is read again with its new keys.
		private void Done() {
			Press.Sound("HUD_Click");
			_host.RemoveChild(this);
		}
	}

	/// <summary>
	/// Waits for the combo a mod key is to have. Opened from a key's options, in
	/// their place; the key's line is read again when it closes. Every key the
	/// player presses is the capture's: the mod's keys stand down (only the on
	/// and off key stays), and none reaches the game. Escape cancels.
	///
	/// The frame it opens in is skipped, so the Enter that opened it is not
	/// taken as the new key. A key another action has where both can be live is
	/// taken from it, as the game's own key bindings screen does, and the game's
	/// line says so; a menu key, a key an essential action cannot lose, and a
	/// bare letter for a key that acts in menus, are refused with a line and the capture waits on.
	/// </summary>
	internal sealed class KeyCaptureScreen: Screen {
		/// <summary>The key that cancels: Escape. It has its own category, live only
		/// here, so the game never sees the Escape.</summary>
		public const string CancelKey = "mod.capture_cancel";

		public static readonly InputCategory Category = new InputCategory("mod_capture", () => STRINGS.ONIACCESS.HANDLERS.KEY_BINDINGS, inMenus: true);
		private static readonly InputCategory[] Categories = { Category };

		private readonly SettingsScreen _host;
		private readonly BindingSetting _setting;
		private readonly bool _add;

		private static KeyCaptureScreen _current;

		public KeyCaptureScreen(SettingsScreen host, BindingSetting setting, bool add) {
			_host = host;
			_setting = setting;
			_add = add;
		}

		/// <summary>The cancel key's handler.</summary>
		public static void Cancel() {
			var capture = _current;
			if (capture == null) return;
			Tts.Speak(STRINGS.ONIACCESS.TEXT_EDIT.CANCELLED, SpeechKind.KeyAnswer);
			capture.Close();
		}

		public override string Key => "mod.key_capture";
		public override string ScreenName => string.Format(STRINGS.ONIACCESS.KEY_BINDINGS.PRESS_KEY_FOR, _setting.Action.Label);
		public override int Layer => Layers.Mod;
		public override bool IsActive() => true;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override bool BlocksGlobalKeys => true;
		public override bool AllowsTypeahead => false;

		public override void OnPush() {
			_current = this;
			KeyCapture.Next(Pressed);
		}

		public override void OnPop() {
			if (_current != this) return;
			_current = null;
			KeyCapture.Stop();
		}

		// The capture has no lines: its name is the prompt.
		public override void OnFocus() {
			if (ScreenManager.ReturningFromChild || ScreenManager.Regained) return;
			Tts.Speak(ScreenName, SpeechKind.KeyAnswer);
		}

		private void Pressed(KeyboardBinding key) {
			var action = _setting.Action;
			if (!_setting.MayHave(key)) {
				Refuse(string.Format(STRINGS.ONIACCESS.MOD_MENU.MENU_KEY, key.DisplayName));
				return;
			}
			if (KeyRebinding.TypesSearch(action, key)) {
				Refuse(string.Format(STRINGS.ONIACCESS.MOD_MENU.KEY_TYPES_SEARCH, key.DisplayName));
				return;
			}
			foreach (var owner in KeyRebinding.Owners(action, key))
				if (KeyRebinding.IsLastKey(owner, key)) {
					Refuse(string.Format(STRINGS.ONIACCESS.MOD_MENU.LAST_KEY, key.DisplayName, owner.Label));
					return;
				}
			var taken = KeyRebinding.Apply(action, key, _add);
			foreach (var owner in taken)
				Tts.Speak(string.Format(STRINGS.UI.FRONTEND.INPUT_BINDINGS_SCREEN.DUPLICATE, key.DisplayName, owner.Label), SpeechKind.KeyAnswer);
			Press.Sound("HUD_Click");
			Close();
		}

		// The capture waits on for another key.
		private void Refuse(string why) {
			Press.Refused();
			Tts.Speak(why, SpeechKind.KeyAnswer);
			KeyCapture.Next(Pressed);
		}

		private void Close() => _host.RemoveChild(this);
	}
}
