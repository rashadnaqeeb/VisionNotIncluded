using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using OniAccess.Util;

namespace OniAccess.Settings {
	/// <summary>One option of a <see cref="ChoiceSetting"/>: a stable <see cref="Id"/> (persisted) and a
	/// display label, read when spoken. A label that is not a mod string (a voice's name) is passed as
	/// plain text.</summary>
	public sealed class Choice {
		public string Id { get; }
		private readonly LocString _label;

		public Choice(string id, LocString label) {
			Id = id;
			_label = label;
		}

		public string Label => Setting.Resolve(_label);
	}

	/// <summary>A pick-one-of-N setting (a dropdown in the menu). Persisted by the chosen option's Id.</summary>
	public sealed class ChoiceSetting: Setting {
		private readonly IReadOnlyList<Choice> _choices;
		private readonly Func<IReadOnlyList<Choice>> _choicesProvider;

		/// <summary>The options. With a provider (an option set the player adds to or removes from at
		/// run time) this re-evaluates on every read, so a freshly-built dropdown always reflects the
		/// current set; otherwise it's the fixed list passed at construction.</summary>
		public IReadOnlyList<Choice> Choices => _choicesProvider != null ? _choicesProvider() : _choices;

		public string Default { get; }
		public string ValueId { get; private set; }
		public event Action<string> Changed;

		public ChoiceSetting(string key, LocString label, IReadOnlyList<Choice> choices, string defaultId)
			: base(key, label) {
			_choices = choices;
			Default = defaultId;
			ValueId = defaultId;
		}

		/// <summary>Live-options overload: the dropdown re-reads <paramref name="choicesProvider"/> on
		/// each access (for option sets that change at run time).</summary>
		public ChoiceSetting(string key, LocString label, Func<IReadOnlyList<Choice>> choicesProvider, string defaultId)
			: base(key, label) {
			_choicesProvider = choicesProvider;
			Default = defaultId;
			ValueId = defaultId;
		}

		public Choice Current => Choices.FirstOrDefault(c => c.Id == ValueId);

		public override void ResetToDefault() => Set(Default);

		public void Set(string id) {
			if (ValueId == id || Choices.All(c => c.Id != id)) return;
			ValueId = id;
			ModSettings.MarkDirty();
			Changed?.Invoke(id);
		}

		public override object BoxedValue => ValueId;
		public override bool IsDefault => ValueId == Default;

		public override void LoadValue(object value) {
			if (!(value is JToken t) || t.Type != JTokenType.String) throw WrongType(value, "an option's id");
			var id = t.Value<string>();
			if (id == ValueId) return;
			if (Choices.All(c => c.Id != id)) {
				// An option can go away between sessions (another build's list, a list read live).
				Log.Warn("Settings: " + FullPath + " is saved as \"" + id + "\", which is not among its options now; keeping \"" + ValueId + "\"");
				return;
			}
			ValueId = id;
			Changed?.Invoke(id);
		}
	}
}
