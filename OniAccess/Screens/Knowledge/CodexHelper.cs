using System.Collections.Generic;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// What the mod knows about the codex's data: which entries, sub-entries,
	/// containers and widgets the game shows, and what they are called. Every
	/// call reads <c>CodexCache</c> and the save's unlocks at the moment it runs.
	/// </summary>
	internal static class CodexHelper {
		/// <summary>Order top-level categories: by where the game's navigator shows their
		/// headers (<see cref="NoHeader"/> for a category it has none for), then by sort
		/// string, else by name.</summary>
		internal static int CompareCategories(int placeA, string sortA, int placeB, string sortB) {
			if (placeA != placeB) return placeA.CompareTo(placeB);
			return string.Compare(sortA, sortB);
		}

		/// <summary>The place of a category the game's navigator has no header for: first.
		/// That is Tutorials, which the codex's index page lists first and 1.8.2 put first;
		/// the navigator shows its parts (Tips, Videos) under headers of their own.</summary>
		internal const int NoHeader = -1;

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
	/// The codex's tree as the categories list shows it: the top-level categories,
	/// the entries of a category and the sub-entries of an entry. Which entries
	/// belong to which category, and where the game's navigator puts each category,
	/// is the game's layout, which it builds once when the codex is first shown and
	/// never changes: this is read once per opening of the screen. What shows (the
	/// save can unlock an entry at any moment) is read again on every render:
	/// <see cref="Refresh"/> drops it.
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

		// Where the game's navigator shows each category's header, by category string.
		private readonly Dictionary<string, int> _place = new Dictionary<string, int>();

		// The stand-in entries of lore categories that have no entry of their own.
		private readonly Dictionary<string, CodexEntry> _standIns = new Dictionary<string, CodexEntry>();

		public CodexTree(CodexScreen view) {
			// A header holds its entries' buttons under its Content reference; its place
			// among its siblings is where the game shows it.
			var places = new Dictionary<UnityEngine.Transform, int>();
			foreach (var header in view.categoryHeaders)
				places[header.GetComponent<HierarchyReferences>().GetReference("Content").transform] = header.transform.GetSiblingIndex();
			foreach (var kv in view.entryButtons) {
				string category = string.IsNullOrEmpty(kv.Key.category) ? "Root" : kv.Key.category;
				if (!_place.ContainsKey(category) && places.TryGetValue(kv.Value.transform.parent, out int place))
					_place[category] = place;
			}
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
					if (!_standIns.TryGetValue(category, out var standIn)) {
						standIn = new CodexEntry(category, new List<ContentContainer>(), CodexHelper.CategoryName(category));
						standIn.id = category;
						_standIns[category] = standIn;
					}
					top.Add(standIn);
				}
			}

			top.Sort((a, b) => CodexHelper.CompareCategories(Place(a.id), a.sortString ?? a.name, Place(b.id), b.sortString ?? b.name));
			return top;
		}

		private int Place(string category) => _place.TryGetValue(category, out int place) ? place : CodexHelper.NoHeader;

		/// <summary>Forget what showed: called at the start of every render.</summary>
		public void Refresh() => _visibleByCategory.Clear();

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
