using System;

namespace OniAccess.Settings {
	/// <summary>A settings-menu BUTTON: no value, nothing persisted. Activating it runs
	/// <see cref="Run"/>. With <see cref="Value"/> the button also says where things stand (a voice
	/// picker's button says the picked voice).</summary>
	public sealed class ActionSetting: Setting {
		public System.Action Run { get; set; }

		/// <summary>Text spoken after the label, read live. Null means none.</summary>
		public Func<string> Value { get; set; }

		public ActionSetting(string key, LocString label, System.Action run = null)
			: base(key, label) {
			Run = run;
		}

		public override bool IncludeInPath => false; // never a saved key
		public override object BoxedValue => null;   // not serialized
		public override bool IsDefault => true;      // holds no value
		public override void LoadValue(object value) { }
	}
}
