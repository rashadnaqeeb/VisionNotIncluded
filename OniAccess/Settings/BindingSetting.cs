using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using OniAccess.Input;
using OniAccess.Util;

namespace OniAccess.Settings {
	/// <summary>
	/// Wraps an <see cref="InputAction"/> so its key bindings persist like any
	/// other setting. The bindings are saved as [{type, binding}] and loaded by
	/// clearing and adding again. It saves whenever the action's bindings change
	/// (a rebind), except while it is loading them. The default bindings
	/// registered in code stand until saved settings replace them. The label is
	/// the action's help line.
	/// </summary>
	public sealed class BindingSetting: Setting {
		private bool _loading;

		public InputAction Action { get; }

		// The default combos, taken at construction: the settings are built after
		// the keys are registered and before the saved settings load.
		private readonly List<(string type, string data)> _defaults;

		public BindingSetting(InputAction action) : base(action.Key, "") {
			Action = action;
			LabelProvider = () => action.Label;
			_defaults = Combos(action);
			action.BindingsChanged += () => {
				if (!_loading) ModSettings.MarkDirty();
			};
		}

		/// <summary>Whether the action may have this combo: not one a fixed key has
		/// (<see cref="InputManager.IsReserved"/>), unless it is one of the action's own
		/// defaults, as on a screen that gives a menu key a meaning of its own.</summary>
		public bool MayHave(InputBinding key) =>
			!InputManager.IsReserved(key) || _defaults.Contains((key.Type, key.Serialize()));

		/// <summary>Put the action's default keys back.</summary>
		public void ResetToDefault() {
			SetBindings(_defaults.Select(d => InputBinding.Deserialize(d.type, d.data)));
			ModSettings.MarkDirty();
		}

		public override bool IsDefault => Combos(Action).SequenceEqual(_defaults);

		private static List<(string type, string data)> Combos(InputAction action) =>
			action.Bindings.Select(b => (b.Type, b.Serialize())).ToList();

		public override object BoxedValue =>
			Action.Bindings.Select(b => new Dictionary<string, string> {
				{ "type", b.Type },
				{ "binding", b.Serialize() },
			}).ToList();

		/// <summary>Saved keys for a fixed action are ignored, and a saved combo the action
		/// may not have is dropped; left with none, the action keeps its defaults.</summary>
		public override void LoadValue(object value) {
			if (Action.IsFixed) {
				Log.Warn("Settings: the keys of " + Action.Key + " are fixed: its saved keys are ignored");
				return;
			}
			if (!(value is JArray array)) throw WrongType(value, "a list of key bindings");
			var parsed = new List<InputBinding>();
			foreach (var item in array) {
				var binding = item.Type == JTokenType.Object
					? InputBinding.Deserialize(item["type"]?.ToString(), item["binding"]?.ToString())
					: null;
				if (binding == null) throw WrongType(item, "a key binding of a known type");
				parsed.Add(binding);
			}
			var refused = parsed.Where(b => !MayHave(b)).ToList();
			if (refused.Count > 0) {
				Log.Warn("Settings: " + Action.Key + " cannot have a menu key: " + string.Join(", ", refused.Select(b => b.Serialize())) + " dropped");
				parsed = parsed.Except(refused).ToList();
				if (parsed.Count == 0) return;
			}
			SetBindings(parsed);
		}

		// Give the action these bindings, without a save for each.
		private void SetBindings(IEnumerable<InputBinding> bindings) {
			_loading = true;
			try {
				Action.ClearBindings();
				foreach (var binding in bindings) Action.AddBinding(binding);
			} finally {
				_loading = false;
			}
		}
	}
}
