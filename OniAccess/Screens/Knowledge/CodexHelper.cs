using System.Collections.Generic;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// What the mod knows about the codex's data: which entries, sub-entries,
	/// containers and widgets the game shows, and what they are called. Every
	/// call reads <c>CodexCache</c> and the save's unlocks at the moment it runs.
	/// </summary>
	internal static class CodexHelper {
		/// <summary>
		/// The order of the top-level categories. The game's navigator puts the
		/// last of its SetupCategory calls first, so this list is those calls in
		/// reverse. Categories not in the list follow, by sort string or name.
		/// </summary>
		internal static readonly string[] CategoryOrder = {
			"Root", "LESSONS", "CREATURES::GeneralInfo", "MYLOG",
			"INVESTIGATIONS", "EMAILS", "JOURNALS", "RESEARCHNOTES",
			"NOTICES", "CREATURES", "PLANTS",
		};

		internal static int CategoryPriority(string id) {
			for (int i = 0; i < CategoryOrder.Length; i++)
				if (CategoryOrder[i] == id) return i;
			return CategoryOrder.Length;
		}

		/// <summary>Order top-level categories: the fixed order first, then the
		/// rest by sort string, else by name.</summary>
		internal static int CompareCategories(string idA, string sortA, string idB, string sortB) {
			int ia = CategoryPriority(idA);
			int ib = CategoryPriority(idB);
			if (ia != ib) return ia.CompareTo(ib);
			return string.Compare(sortA, sortB);
		}

		/// <summary>
		/// Whether a top-level category shows. A <c>CategoryEntry</c> always has
		/// an ungated title container; any other entry is tested as an entry.
		/// </summary>
		internal static bool IsTopCategoryVisible(CodexEntry entry) {
			if (entry is CategoryEntry)
				return !entry.disabled && Game.IsCorrectDlcActiveForCurrentSave(entry);
			return IsEntryVisible(entry);
		}

		/// <summary>
		/// Whether the game's navigator shows an entry: not disabled, right for
		/// the save's DLC, and with at least one container that is ungated or
		/// unlocked (the game's <c>CodexScreen.HasUnlockedCategoryEntries</c>).
		/// </summary>
		internal static bool IsEntryVisible(CodexEntry entry) {
			if (entry.disabled) return false;
			if (!Game.IsCorrectDlcActiveForCurrentSave(entry)) return false;
			if (entry.contentContainers == null) return false;
			foreach (var cc in entry.contentContainers)
				if (string.IsNullOrEmpty(cc.lockID) || Game.Instance.unlocks.IsUnlocked(cc.lockID))
					return true;
			return false;
		}

		/// <summary>
		/// A category's name: the entry's own name when there is an entry with the
		/// category's id, else the game's <c>STRINGS.UI.CODEX.CATEGORYNAMES</c>
		/// string, which is how the game's navigator names its headers.
		/// </summary>
		internal static string CategoryName(string categoryId) {
			if (CodexCache.entries.TryGetValue(categoryId, out var catEntry))
				return EntryName(catEntry);
			string loc = Strings.Get("STRINGS.UI.CODEX.CATEGORYNAMES." + categoryId.ToUpper());
			if (!string.IsNullOrEmpty(loc)) return loc;
			return categoryId;
		}

		/// <summary>An entry's name, falling back to its title string.</summary>
		internal static string EntryName(CodexEntry entry) {
			if (!string.IsNullOrEmpty(entry.name)) return entry.name;
			if (!string.IsNullOrEmpty(entry.title)) return Strings.Get(entry.title);
			return entry.id;
		}

		/// <summary>Whether the game lays out a container: right for the save's DLC.</summary>
		internal static bool IsContainerVisible(ContentContainer cc) => Game.IsCorrectDlcActiveForCurrentSave(cc);

		/// <summary>Whether a container is behind a lock the save has not opened.</summary>
		internal static bool IsContainerLocked(ContentContainer cc) =>
			!string.IsNullOrEmpty(cc.lockID) && !Game.Instance.unlocks.IsUnlocked(cc.lockID);

		/// <summary>Whether the game lays out a widget: right for the save's DLC.</summary>
		internal static bool IsWidgetVisible(ICodexWidget widget) =>
			Game.IsCorrectDlcActiveForCurrentSave(widget as IHasDlcRestrictions);

		/// <summary>Whether a sub-entry shows: not disabled, right for the DLC, unlocked.</summary>
		internal static bool IsSubEntryVisible(SubEntry sub) {
			if (sub.disabled) return false;
			if (!Game.IsCorrectDlcActiveForCurrentSave(sub)) return false;
			if (!string.IsNullOrEmpty(sub.lockID) && !Game.Instance.unlocks.IsUnlocked(sub.lockID))
				return false;
			return true;
		}

		/// <summary>A sub-entry's name, falling back to its title string.</summary>
		internal static string SubEntryName(SubEntry sub) {
			if (!string.IsNullOrEmpty(sub.name)) return sub.name;
			if (!string.IsNullOrEmpty(sub.title)) return Strings.Get(sub.title);
			return sub.id;
		}

		/// <summary>Whether a link id leads to an entry or a sub-entry. Sub-entry ids
		/// are matched without case, as the game's <c>ChangeArticle</c> does.</summary>
		internal static bool IsLinkTarget(string id) =>
			!string.IsNullOrEmpty(id) && (CodexCache.entries.ContainsKey(id) || CodexCache.FindSubEntry(id) != null);
	}

	/// <summary>
	/// The codex's tree as the categories list shows it, for one render: the
	/// top-level categories, the entries of a category and the sub-entries of an
	/// entry. Made fresh for each render and dropped after it, because the save
	/// can unlock entries at any moment.
	///
	/// The top level joins the <c>CategoryEntry</c> children of HOME with the
	/// categories the game finds from entries' <c>category</c> strings (the lore:
	/// My Log, E-mails, Journals and the rest), which are not under HOME. A
	/// category id that is itself a <c>CategoryEntry</c> is nested under another
	/// (VIDEOTUTORIALS under LESSONS) and is not promoted.
	/// </summary>
	internal sealed class CodexTree {
		// Entries by their category string, made with one pass over the cache. Only
		// entries the game lists in its navigator (not searchOnly), never a
		// category's own entry.
		private readonly Dictionary<string, List<CodexEntry>> _byCategory = new Dictionary<string, List<CodexEntry>>();

		// The visible children of a category string, filtered on first use.
		private readonly Dictionary<string, List<CodexEntry>> _visibleByCategory = new Dictionary<string, List<CodexEntry>>();

		public CodexTree() {
			foreach (var entry in CodexCache.entries.Values) {
				if (entry.searchOnly || string.IsNullOrEmpty(entry.category)) continue;
				if (entry.id == entry.category) continue;
				if (!_byCategory.TryGetValue(entry.category, out var list)) {
					list = new List<CodexEntry>();
					_byCategory[entry.category] = list;
				}
				list.Add(entry);
			}
		}

		/// <summary>
		/// The top-level categories in the game's order. A lore category with no
		/// entry of its own gets a stand-in entry with no content, named as the
		/// game names its header.
		/// </summary>
		public List<CodexEntry> TopCategories() {
			var seen = new HashSet<string>();
			var top = new List<CodexEntry>();

			if (CodexCache.entries.TryGetValue("HOME", out var home) && home is CategoryEntry homeCategory) {
				foreach (var entry in homeCategory.entriesInCategory) {
					if (!CodexHelper.IsTopCategoryVisible(entry)) continue;
					if (seen.Add(entry.id)) top.Add(entry);
				}
			}

			foreach (var category in _byCategory.Keys) {
				if (category == "Root" || seen.Contains(category)) continue;
				if (CodexCache.entries.TryGetValue(category, out var existing) && existing is CategoryEntry) continue;
				if (VisibleIn(category).Count == 0) continue;
				seen.Add(category);
				if (existing != null) {
					top.Add(existing);
				} else {
					var standIn = new CodexEntry(category, new List<ContentContainer>(), CodexHelper.CategoryName(category));
					standIn.id = category;
					top.Add(standIn);
				}
			}

			top.Sort((a, b) => CodexHelper.CompareCategories(a.id, a.sortString ?? a.name, b.id, b.sortString ?? b.name));
			return top;
		}

		/// <summary>A category's name in the list: a <c>CategoryEntry</c>'s own name, else
		/// the category string's name.</summary>
		public static string CategoryName(CodexEntry category) =>
			category is CategoryEntry ? CodexHelper.EntryName(category) : CodexHelper.CategoryName(category.id);

		/// <summary>Whether an entry is a category with entries under it: a
		/// <c>CategoryEntry</c>, or an entry whose id other entries name as their category.</summary>
		public bool IsCategory(CodexEntry entry) => entry is CategoryEntry || VisibleIn(entry.id).Count > 0;

		/// <summary>The entries a category shows: a <c>CategoryEntry</c>'s own list, else
		/// the entries whose category string is the category's id.</summary>
		public List<CodexEntry> EntriesIn(CodexEntry category) {
			if (category is CategoryEntry cat) {
				var list = new List<CodexEntry>();
				foreach (var entry in cat.entriesInCategory)
					if (CodexHelper.IsEntryVisible(entry)) list.Add(entry);
				return list;
			}
			return VisibleIn(category.id);
		}

		private List<CodexEntry> VisibleIn(string category) {
			if (_visibleByCategory.TryGetValue(category, out var visible)) return visible;
			visible = new List<CodexEntry>();
			if (_byCategory.TryGetValue(category, out var all))
				foreach (var entry in all)
					if (CodexHelper.IsEntryVisible(entry)) visible.Add(entry);
			_visibleByCategory[category] = visible;
			return visible;
		}

		/// <summary>
		/// The sub-entries the list offers under an entry: only where an entry has
		/// two or more (a single one is the entry's own content) and is not a
		/// category, and only those that show.
		/// </summary>
		public List<SubEntry> SubEntriesOf(CodexEntry entry) {
			var result = new List<SubEntry>();
			if (entry.subEntries == null || entry.subEntries.Count <= 1 || IsCategory(entry)) return result;
			foreach (var sub in entry.subEntries)
				if (CodexHelper.IsSubEntryVisible(sub)) result.Add(sub);
			return result;
		}
	}
}
