using System;
using Newtonsoft.Json.Linq;

namespace OniAccess.Settings {
	/// <summary>An integer setting with a range + step (a slider in the menu).</summary>
	public sealed class IntSetting: Setting {
		public int Default { get; }
		public int Min { get; }
		public int Max { get; }
		public int Step { get; }
		public int Value { get; private set; }

		/// <summary>The value is a whole percent (a volume of 0 to 200): the menu says
		/// it as a percent and steps it 1, 10, 25 and 50.</summary>
		public bool Percent { get; set; }
		public event Action<int> Changed;

		public IntSetting(string key, LocString label, int defaultValue, int min, int max, int step = 1)
			: base(key, label) {
			Min = min;
			Max = max;
			Step = Math.Max(1, step);
			Default = Clamp(defaultValue, min, max);
			Value = Default;
		}

		// Math.Clamp does not exist on .NET Framework.
		internal static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;

		public int Get() => Value;

		public override void ResetToDefault() => Set(Default);

		public void Set(int value) {
			value = Clamp(value, Min, Max);
			if (Value == value) return;
			Value = value;
			ModSettings.MarkDirty();
			Changed?.Invoke(value);
		}

		public override object BoxedValue => Value;
		public override bool IsDefault => Value == Default;

		public override void LoadValue(object value) {
			if (!(value is JToken t) || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float))
				throw WrongType(value, "a number");
			var v = Clamp(t.Value<int>(), Min, Max);
			if (v != Value) { Value = v; Changed?.Invoke(v); }
		}
	}
}
