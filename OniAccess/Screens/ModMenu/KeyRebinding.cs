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
	/// - Taking a combo from its owner takes its Shift and Ctrl variants too
	///   (Shift+Left is Left in a larger step).
	/// - An essential action (the menu keys, the mod toggle, the settings key)
	///   keeps at least one combo, or the player could not use a menu or get back
	///   here to repair it.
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
			=> owner.IsEssential && owner.Bindings.All(b => SameCommand(owner, b, key));

		/// <summary>Whether this combo cannot be this action's because in a menu it
		/// types a search: a letter with no modifier, on a key that acts in menus.</summary>
		public static bool TypesSearch(InputAction action, InputBinding key)
			=> key is KeyboardBinding k && !k.Ctrl && !k.Shift && !k.Alt && !k.Cmd
				&& k.Key >= KeyCode.A && k.Key <= KeyCode.Z && action.Category.InMenus;

		/// <summary>Give the action this combo, in place of its combos or beside them,
		/// taking it from any other owner. Answers the actions it was taken from. A
		/// bare key brings the Shift and Ctrl variants the action has by default,
		/// where those are free.</summary>
		public static List<InputAction> Apply(InputAction action, InputBinding key, bool add) {
			var owners = Owners(action, key);
			ModSettings.Batch(() => {
				foreach (var owner in owners) Take(owner, key);
				if (!add) action.ClearBindings();
				if (!Has(action, key)) action.AddBinding(key);
				if (!(key is KeyboardBinding bare) || Modified(bare)) return;
				foreach (var variant in Variants(action)) {
					var mine = new KeyboardBinding(bare.Key, variant.Ctrl, variant.Shift, variant.Alt, variant.Cmd);
					if (!Has(action, mine) && Owners(action, mine).Count == 0) action.AddBinding(mine);
				}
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

		/// <summary>Whether a binding is one of the action's Shift and Ctrl variants
		/// of a bare key in <paramref name="all"/>. Only an action that has such
		/// variants by default does (Left and Right, whose modifiers choose the
		/// step); elsewhere Shift+Page Down is a combo like any other.</summary>
		public static bool IsVariant(InputAction action, InputBinding binding, IEnumerable<InputBinding> all)
			=> IsModifiedForm(binding, all) && Variants(action).Any(v => {
				var k = (KeyboardBinding)binding;
				return v.Ctrl == k.Ctrl && v.Shift == k.Shift && v.Alt == k.Alt && v.Cmd == k.Cmd;
			});

		/// <summary>The action's combos the player names: each bare key once, without
		/// the variants that go with it.</summary>
		public static IEnumerable<InputBinding> Main(InputAction action, IReadOnlyList<InputBinding> bindings)
			=> bindings.Where(b => !IsVariant(action, b, bindings));

		/// <summary>The binding setting that saves this action's keys.</summary>
		public static BindingSetting SettingOf(InputAction action)
			=> All().FirstOrDefault(s => s.Action == action);

		/// <summary>Every action's binding setting, in registration order.</summary>
		public static IEnumerable<BindingSetting> All() {
			var keys = ModSettings.Root.GetByKey(CoreSettings.KeysCategory) as CategorySetting;
			return keys == null ? Enumerable.Empty<BindingSetting>() : keys.Children.OfType<BindingSetting>();
		}

		// Each action's keys as registered, before the saved keys load.
		private static readonly Dictionary<InputAction, List<InputBinding>> _defaults = new Dictionary<InputAction, List<InputBinding>>();

		/// <summary>Note every action's keys as registered. After every area has
		/// registered its keys, before the saved keys load over them.</summary>
		public static void NoteDefaults() {
			_defaults.Clear();
			foreach (var action in InputManager.Actions) _defaults[action] = action.Bindings.ToList();
		}

		public static void Clear() => _defaults.Clear();

		// One default binding per modifier combination that goes with a bare default key.
		private static List<KeyboardBinding> Variants(InputAction action) {
			var defaults = (_defaults.TryGetValue(action, out var registered) ? registered : action.Bindings)
				.OfType<KeyboardBinding>().ToList();
			return defaults.Where(b => IsModifiedForm(b, defaults))
				.GroupBy(b => (b.Ctrl, b.Shift, b.Alt, b.Cmd)).Select(g => g.First()).ToList();
		}

		private static bool IsModifiedForm(InputBinding binding, IEnumerable<InputBinding> all)
			=> binding is KeyboardBinding k && Modified(k)
				&& all.Any(b => b is KeyboardBinding bare && bare.Key == k.Key && !Modified(bare));

		private static bool Modified(KeyboardBinding key) => key.Ctrl || key.Shift || key.Alt || key.Cmd;

		private static void Take(InputAction owner, InputBinding key) {
			foreach (var b in owner.Bindings.Where(b => SameCommand(owner, b, key)).ToList()) owner.RemoveBinding(b);
		}

		// The same combo, or a variant that goes with it when the bare key is taken.
		private static bool SameCommand(InputAction owner, InputBinding binding, InputBinding key)
			=> binding.Chord == key.Chord || IsVariant(owner, binding, new[] { key });

		private static bool Has(InputAction action, InputBinding key) => action.Bindings.Any(b => b.Chord == key.Chord);
	}
}
