using System.Collections.Generic;
using System.Linq;
using OniAccess.Input;
using OniAccess.Settings;
using OniAccess.Speech;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// The rules for giving a mod key a new combo.
	///
	/// - Two actions that can be live together cannot share a combo
	///   (<see cref="KeyClashes.Clash"/>): the clash is scoped by context, so the
	///   cluster map and the tile map may use the same keys. The new owner takes
	///   it and the old owner loses it.
	/// - The menu keys are fixed (<see cref="InputAction.IsFixed"/>): they cannot be
	///   changed, and no other action can be given their combos
	///   (<see cref="BindingSetting.MayHave"/>).
	/// - An essential action (the mod toggle, the settings key) keeps at least one
	///   combo, or the player could not get back here to repair it.
	/// - A bare letter cannot be given to a key that acts in menus: there every
	///   letter is the type-ahead search's.
	/// </summary>
	internal static class KeyRebinding {
		/// <summary>The other actions that have this combo and would clash with it on
		/// <paramref name="action"/>.</summary>
		public static List<InputAction> Owners(InputAction action, InputBinding key)
			=> InputManager.Actions.Where(a => a != action
				&& KeyClashes.Clash(a.Category, action.Category)
				&& Has(a, key)).ToList();

		/// <summary>Whether taking <paramref name="key"/> would leave an essential action with none.</summary>
		public static bool IsLastKey(InputAction owner, InputBinding key)
			=> owner.IsEssential && owner.Bindings.All(b => b.Chord == key.Chord);

		/// <summary>Whether this combo cannot be this action's because in a menu it
		/// types a search: a letter with no modifier, on a key that acts in menus.</summary>
		public static bool TypesSearch(InputAction action, InputBinding key)
			=> key is KeyboardBinding k && !k.Ctrl && !k.Shift && !k.Alt && !k.Cmd
				&& k.Key >= KeyCode.A && k.Key <= KeyCode.Z && action.Category.InMenus;

		/// <summary>Give the action this combo, in place of its combos or beside them,
		/// taking it from any other owner. Answers the actions it was taken from.</summary>
		public static List<InputAction> Apply(InputAction action, InputBinding key, bool add) {
			var owners = Owners(action, key);
			ModSettings.Batch(() => {
				foreach (var owner in owners) Take(owner, key);
				if (!add) action.ClearBindings();
				if (!Has(action, key)) action.AddBinding(key);
			});
			return owners;
		}

		/// <summary>Put these actions back to their default keys, and take those keys
		/// from any action the player had given them to meanwhile. An essential
		/// action that loses its last key that way goes back to its defaults too.</summary>
		public static void ResetKeys(IEnumerable<BindingSetting> settings) {
			ModSettings.Batch(() => {
				var queue = new Queue<BindingSetting>(settings);
				foreach (var setting in queue) setting.ResetToDefault();
				var done = new HashSet<BindingSetting>();
				while (queue.Count > 0) {
					var setting = queue.Dequeue();
					if (!done.Add(setting)) continue;
					foreach (var key in setting.Action.Bindings.ToList())
						foreach (var owner in Owners(setting.Action, key)) {
							var theirs = SettingOf(owner);
							if (theirs == null || theirs.IsDefault) continue;
							Take(owner, key);
							if (!owner.IsEssential || owner.Bindings.Count > 0) continue;
							theirs.ResetToDefault();
							queue.Enqueue(theirs);
						}
				}
			});
		}

		/// <summary>After the saved keys have loaded: a default combo of one action
		/// that the player has given to another gives way
		/// (<see cref="KeyClashes.GiveWay"/>). Rebinding never leaves such a pair, so
		/// it only comes with a new version's new default. Each combo that changes
		/// hands is said once, queued ("Shift+K kept for Pin, removed from Read
		/// coordinates"): the player's keys changed without a key of theirs.
		/// Answers the lines.</summary>
		public static List<string> GiveWay() {
			var all = InputManager.Actions.Select(a => new KeyClashes.ActionKeys {
				Action = a.Key, Category = a.Category, Essential = a.IsEssential,
				Changed = SettingOf(a)?.IsDefault == false,
				Chords = a.Bindings.Select(b => b.Chord).ToList(),
			}).ToList();
			var lines = new List<string>();
			var losses = KeyClashes.GiveWay(all);
			if (losses.Count == 0) return lines;
			ModSettings.Batch(() => {
				foreach (var (key, chord) in losses) {
					var action = InputManager.Find(key);
					var binding = action.Bindings.FirstOrDefault(b => b.Chord == chord);
					if (binding == null) continue;
					action.RemoveBinding(binding);
					var keepers = Owners(action, binding);
					Log.Info("Keys: " + key + " gives up " + binding.Serialize() + " to " + string.Join(", ", keepers.Select(k => k.Key)));
					lines.Add(string.Format(STRINGS.ONIACCESS.MOD_MENU.KEY_GIVEN_WAY, binding.DisplayName,
						string.Join(", ", keepers.Select(k => k.Label)), action.Label));
				}
			});
			foreach (var line in lines) Tts.Speak(line, SpeechKind.Event);
			return lines;
		}

		/// <summary>The binding setting that saves this action's keys.</summary>
		public static BindingSetting SettingOf(InputAction action)
			=> All().FirstOrDefault(s => s.Action == action);

		/// <summary>Every action's binding setting, in registration order.</summary>
		public static IEnumerable<BindingSetting> All() {
			var keys = ModSettings.Root.GetByKey(CoreSettings.KeysCategory) as CategorySetting;
			return keys == null ? Enumerable.Empty<BindingSetting>() : keys.Children.OfType<BindingSetting>();
		}

		private static void Take(InputAction owner, InputBinding key) {
			foreach (var b in owner.Bindings.Where(b => b.Chord == key.Chord).ToList()) owner.RemoveBinding(b);
		}

		private static bool Has(InputAction action, InputBinding key) => action.Bindings.Any(b => b.Chord == key.Chord);
	}
}
