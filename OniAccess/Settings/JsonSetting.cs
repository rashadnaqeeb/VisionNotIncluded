using Newtonsoft.Json.Linq;

namespace OniAccess.Settings {
	/// <summary>
	/// A setting whose value is a JSON array or object of any shape, saved as it is (not as text
	/// inside a string). For state an editor of its own writes, such as the player's custom scanner
	/// categories; usually <see cref="Setting.Hidden"/>. The value handed out is a copy, so it can
	/// only change through <see cref="Set"/>.
	/// </summary>
	public sealed class JsonSetting: Setting {
		private readonly JToken _default;
		private JToken _value;

		/// <summary>Raised after the value changed (by a Set, a reset or the load).</summary>
		public event System.Action Changed;

		public JsonSetting(string key, LocString label, JToken defaultValue)
			: base(key, label) {
			_default = defaultValue.DeepClone();
			_value = _default;
		}

		/// <summary>A copy of the value.</summary>
		public JToken Get() => _value.DeepClone();

		/// <summary>The value as a typed object (a list of plain classes whose public properties are
		/// named as in the file).</summary>
		public T Get<T>() => _value.ToObject<T>(ModSettings.Serializer);

		/// <summary>Store a JSON value, or a plain object to be turned into one.</summary>
		public void Set(object value) {
			var token = value is JToken t ? t.DeepClone() : JToken.FromObject(value, ModSettings.Serializer);
			if (JToken.DeepEquals(_value, token)) return;
			_value = token;
			ModSettings.MarkDirty();
			Changed?.Invoke();
		}

		public override void ResetToDefault() => Set(_default);

		public override object BoxedValue => _value;
		public override bool IsDefault => JToken.DeepEquals(_value, _default);

		public override void LoadValue(object value) {
			if (!(value is JToken t) || t.Type != _default.Type) throw WrongType(value, "a JSON " + _default.Type.ToString().ToLowerInvariant());
			if (JToken.DeepEquals(_value, t)) return;
			_value = t.DeepClone();
			Changed?.Invoke();
		}
	}
}
