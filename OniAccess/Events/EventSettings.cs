using System;
using OniAccess.Settings;

namespace OniAccess.Events {
	/// <summary>The events' switches in the settings tree (see <see cref="EventRegistry"/>).</summary>
	internal sealed class EventSettings: IEventSettings {
		public void EnsureCategory(string path, Func<string> label, int sortPriority) {
			int dot = path.LastIndexOf('.');
			var parent = dot < 0 ? ModSettings.Root : ModSettings.GetCategory(path.Substring(0, dot));
			string key = path.Substring(dot + 1);
			if (parent.GetByKey(key) != null) return;
			parent.Add(new CategorySetting(key, "") { LabelProvider = label, SortPriority = sortPriority });
		}

		public Func<bool> AddBool(string categoryPath, string key, Func<string> label, bool defaultValue) {
			var setting = new BoolSetting(key, "", defaultValue) { LabelProvider = label };
			ModSettings.GetCategory(categoryPath).Add(setting);
			return () => setting.Value;
		}

		/// <summary>A further setting of one event, beside its switch.</summary>
		public static T AddOption<T>(EventDef def, T setting) where T : Setting {
			ModSettings.GetCategory(EventRegistry.Path(def)).Add(setting);
			return setting;
		}
	}
}
