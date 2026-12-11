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
		/// That is Tutorials, which the codex's index page lists first;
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
				if (!IsContainerLocked(cc)) return true;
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
}
