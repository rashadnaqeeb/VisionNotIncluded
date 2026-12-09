using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using OniAccess.Input;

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
		private readonly InputAction _action;
		private bool _loading;

		public InputAction Action => _action;

		// The default combos, taken at construction: the settings are built after
		// the keys are registered and before the saved settings load.
		private readonly List<(string type, string data)> _defaults;

		public BindingSetting(InputAction action) : base(action.Key, "") {
			_action = action;
			LabelProvider = () => action.Label;
			_defaults = action.Bindings.Select(b => (b.Type, b.Serialize())).ToList();
			_action.BindingsChanged += () => {
				if (!_loading) ModSettings.MarkDirty();
			};
		}

		/// <summary>Whether the player has changed this action's keys.</summary>
		public bool Changed {
			get {
				if (_action.Bindings.Count != _defaults.Count) return true;
				for (int i = 0; i < _defaults.Count; i++)
					if (_action.Bindings[i].Type != _defaults[i].type || _action.Bindings[i].Serialize() != _defaults[i].data) return true;
				return false;
			}
		}

		public override void ResetToDefault() {
			_loading = true; // one save at the end, not one per binding
			try {
				_action.ClearBindings();
				foreach (var (type, data) in _defaults) _action.AddBinding(InputBinding.Deserialize(type, data));
			} finally {
				_loading = false;
			}
			ModSettings.MarkDirty();
		}

		public override bool IsDefault => !Changed;

		public override object BoxedValue =>
			_action.Bindings.Select(b => new Dictionary<string, string> {
				{ "type", b.Type },
				{ "binding", b.Serialize() },
			}).ToList();

		public override void LoadValue(object value) {
			if (!(value is JArray array)) throw WrongType(value, "a list of key bindings");
			var parsed = new List<InputBinding>();
			foreach (var item in array) {
				var binding = item.Type == JTokenType.Object
					? InputBinding.Deserialize(item["type"]?.ToString(), item["binding"]?.ToString())
					: null;
				if (binding == null) throw WrongType(item, "a key binding of a known type");
				parsed.Add(binding);
			}
			_loading = true;
			try {
				_action.ClearBindings();
				foreach (var binding in parsed) _action.AddBinding(binding);
			} finally {
				_loading = false;
			}
		}
	}
}
