namespace OniAccess.Settings {
	/// <summary>
	/// A setting category by its dot-path, made where it is missing, for a category two areas add
	/// their settings to. One label per path segment, in order; a segment with no label is named
	/// by its key.
	/// </summary>
	public static class ModSettingsRegistry {
		public static CategorySetting EnsureCategory(string path, params LocString[] labels) {
			var pathParts = path.Split('.');

			CategorySetting current = ModSettings.Root;
			for (int i = 0; i < pathParts.Length; i++) {
				var key = pathParts[i];
				if (current.GetByKey(key) is CategorySetting existing) {
					current = existing;
					continue;
				}
				var created = new CategorySetting(key, i < labels.Length ? labels[i] : (LocString)key);
				current.Add(created);
				current = created;
			}
			return current;
		}
	}
}
