using System.Collections.Generic;

namespace OniAccess.Map.Scanner {
	/// <summary>
	/// A user-defined scanner category: a named bundle of taxonomy
	/// category/subcategory filters that sorts ahead of the built-in
	/// categories in the scan cycle. Persisted with the mod's settings (the key
	/// <c>scanner.custom_categories</c>), so a player's preferred scan scopes
	/// follow them to every colony. The property names are the saved format,
	/// which <c>LegacyImport</c> also fills: never rename one.
	/// </summary>
	public class CustomScannerCategory {
		/// <summary>
		/// Stable identifier (GUID). Survives renames and is the category's key
		/// in the scan cycle, so two categories never collide.
		/// </summary>
		public string Id { get; set; }

		/// <summary>User-given display name, spoken in the scan cycle.</summary>
		public string Name { get; set; }

		public List<CustomSelector> Selectors { get; set; } = new List<CustomSelector>();

		/// <summary>
		/// Free-text search keywords. Each becomes a subcategory that gathers
		/// every entry whose item name matches the keyword, by the same
		/// name-matching the scanner search uses. Keyword subcategories sort
		/// ahead of the taxonomy selector subcategories in the scan cycle.
		/// </summary>
		public List<string> Keywords { get; set; } = new List<string>();
	}

	/// <summary>
	/// One filter inside a custom category. Subcategory is either a named
	/// taxonomy subcategory key or the literal "all" (the whole category,
	/// every entry regardless of subcategory). A category never holds both
	/// an "all" selector and a named selector for the same Category at once
	/// (the store collapses them), so selectors within a custom category
	/// never overlap.
	/// </summary>
	public class CustomSelector {
		public string Category { get; set; }
		public string Subcategory { get; set; }
	}
}
