using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.Map.Scanner.Core;
using OniAccess.Util;

namespace OniAccess.Map.Scanner.Custom {
	/// <summary>
	/// The player's own scanner categories: reading, changing and saving them,
	/// and the rules of their selectors. They are the player's settings, not the
	/// game's state, and are kept in the mod's settings (one setting holding the
	/// list, in the shape 1.8.2 saved it). Every change is saved at once and
	/// counts from the next scanner key.
	///
	/// The rules (<see cref="ApplyAll"/>, <see cref="ApplySub"/>, the keyword rules)
	/// are pure functions over one category.
	/// </summary>
	public static class CustomCategoryStore {
		/// <summary>Where the list is kept: read and write the whole list.</summary>
		public interface IBacking {
			List<CustomScannerCategory> Load();
			void Save(List<CustomScannerCategory> categories);
		}

		internal static IBacking Backing;

		private static List<CustomScannerCategory> Load() {
			var list = Backing.Load() ?? new List<CustomScannerCategory>();
			foreach (var c in list) {
				if (c.Selectors == null) c.Selectors = new List<CustomSelector>();
				if (c.Keywords == null) c.Keywords = new List<string>();
			}
			return list;
		}

		// ===== Queries =====

		/// <summary>Every category, by name without regard to case: the order of the
		/// category cycle and the manager's list.</summary>
		public static List<CustomScannerCategory> GetAll() =>
			Load().OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();

		public static CustomScannerCategory Find(string id) => Load().FirstOrDefault(c => c.Id == id);

		/// <summary>The categories as the scanner's core takes them, in cycle order.</summary>
		public static List<ScanCustomDef> Definitions() {
			var defs = new List<ScanCustomDef>();
			foreach (var c in GetAll()) {
				var def = new ScanCustomDef { Key = KeyOf(c.Id), Name = c.Name ?? "" };
				foreach (var s in c.Selectors) def.Selectors.Add(new ScanSelector { Category = s.Category, Subcategory = s.Subcategory });
				def.Keywords.AddRange(c.Keywords);
				defs.Add(def);
			}
			return defs;
		}

		/// <summary>A custom category's key in the category cycle.</summary>
		public static string KeyOf(string id) => "custom:" + id;

		/// <summary>"Custom category N" with the lowest N no category is named.</summary>
		public static string NextDefaultName() {
			var names = new HashSet<string>(Load().Select(c => c.Name), StringComparer.OrdinalIgnoreCase);
			for (int n = 1; ; n++) {
				string name = string.Format((string)STRINGS.ONIACCESS.CUSTOM_CATEGORY.DEFAULT_NAME, n);
				if (!names.Contains(name)) return name;
			}
		}

		// ===== Changing one category =====

		private static bool Change(string id, string what, Action<CustomScannerCategory> change) {
			var list = Load();
			var category = list.FirstOrDefault(c => c.Id == id);
			if (category == null) {
				Log.Warn("CustomCategoryStore." + what + ": unknown id " + id);
				return false;
			}
			change(category);
			Backing.Save(list);
			return true;
		}

		public static CustomScannerCategory Add(string name) {
			var list = Load();
			var category = new CustomScannerCategory { Id = Guid.NewGuid().ToString("N"), Name = name };
			list.Add(category);
			Backing.Save(list);
			return category;
		}

		/// <summary>False, and nothing changes, for an id that is gone: the editor
		/// never says a rename happened that did not.</summary>
		public static bool Rename(string id, string newName) => Change(id, "Rename", c => c.Name = newName);

		/// <summary>False for an id that is gone.</summary>
		public static bool Delete(string id) {
			var list = Load();
			if (list.RemoveAll(c => c.Id == id) == 0) {
				Log.Warn("CustomCategoryStore.Delete: unknown id " + id);
				return false;
			}
			Backing.Save(list);
			return true;
		}

		public enum KeywordResult { Added, Blank, Duplicate, Gone }

		/// <summary>Add a keyword, trimmed. A blank one, or one already there without
		/// regard to case, is refused.</summary>
		public static KeywordResult AddKeyword(string id, string keyword) {
			var result = KeywordResult.Gone;
			Change(id, "AddKeyword", c => result = ApplyAddKeyword(c, keyword));
			return result;
		}

		public static KeywordResult ApplyAddKeyword(CustomScannerCategory c, string keyword) {
			keyword = keyword.Trim();
			if (keyword.Length == 0) return KeywordResult.Blank;
			if (c.Keywords.Any(k => string.Equals(k, keyword, StringComparison.OrdinalIgnoreCase)))
				return KeywordResult.Duplicate;
			c.Keywords.Add(keyword);
			return KeywordResult.Added;
		}

		/// <summary>Remove a keyword, without regard to case.</summary>
		public static void RemoveKeyword(string id, string keyword) =>
			Change(id, "RemoveKeyword", c => c.Keywords.RemoveAll(k => string.Equals(k, keyword, StringComparison.OrdinalIgnoreCase)));

		public static void SetAll(string id, string category, bool on) => Change(id, "SetAll", c => ApplyAll(c, category, on));

		public static void SetSub(string id, string category, string subcategory, bool on) =>
			Change(id, "SetSub", c => ApplySub(c, category, subcategory, on));

		// ===== The selector rules =====

		/// <summary>Whether the whole category ("all") is selected.</summary>
		public static bool IsAllSelected(CustomScannerCategory c, string category) =>
			c.Selectors.Any(s => s.Category == category && s.Subcategory == ScanTaxonomy.All);

		/// <summary>A named subcategory reads on when its own selector is set, or the
		/// whole category's.</summary>
		public static bool IsSubSelected(CustomScannerCategory c, string category, string subcategory) {
			if (IsAllSelected(c, category)) return true;
			return c.Selectors.Any(s => s.Category == category && s.Subcategory == subcategory);
		}

		/// <summary>The whole category on replaces its named selectors; off clears the
		/// category.</summary>
		public static void ApplyAll(CustomScannerCategory c, string category, bool on) {
			c.Selectors.RemoveAll(s => s.Category == category);
			if (on) c.Selectors.Add(new CustomSelector { Category = category, Subcategory = ScanTaxonomy.All });
		}

		/// <summary>
		/// One named subcategory on or off. While the whole category is on, it is
		/// first spelled out as every named subcategory, then the one toggle
		/// applies, so what reads on stays true: the player has gone from "the
		/// whole category" to "these subcategories".
		/// </summary>
		public static void ApplySub(CustomScannerCategory c, string category, string subcategory, bool on) {
			if (IsAllSelected(c, category)) {
				var def = ScannerSources.Taxonomy.Find(category);
				var named = new List<string>();
				if (def != null) foreach (var sub in def.Subcategories) named.Add(sub.Key);
				// The spelling out can only reproduce subcategories the taxonomy
				// knows; one it does not would be dropped without a trace.
				if (!named.Contains(subcategory))
					Log.Warn("CustomCategoryStore.ApplySub: subcategory '" + subcategory
						+ "' is not in the taxonomy for '" + category + "', toggle dropped");
				c.Selectors.RemoveAll(s => s.Category == category);
				foreach (var sub in named) {
					bool keep = sub == subcategory ? on : true;
					if (keep) c.Selectors.Add(new CustomSelector { Category = category, Subcategory = sub });
				}
				return;
			}
			bool present = c.Selectors.Any(s => s.Category == category && s.Subcategory == subcategory);
			if (on && !present)
				c.Selectors.Add(new CustomSelector { Category = category, Subcategory = subcategory });
			else if (!on && present)
				c.Selectors.RemoveAll(s => s.Category == category && s.Subcategory == subcategory);
		}
	}
}
