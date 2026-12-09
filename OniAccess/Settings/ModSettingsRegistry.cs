namespace OniAccess.Settings {
	/// <summary>
	/// Helper to create nested setting categories by dot-path, building any missing intermediate
	/// categories. One label per path segment, in order; a segment with no label is named by its key.
	/// Returns the leaf category. Used to lay out the per-announcement / per-element override tree.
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
