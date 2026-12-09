using System;
using System.Collections.Generic;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The registry of side screen sections: one entry for every side screen
	/// class of the game. An entry is a section for the configuration tab, or a
	/// statement that the class is read in another tab, is never shown by the
	/// game, or is still owed by a thread of the rewrite.
	///
	/// The offline registration test takes the list of classes from the game's
	/// assembly and fails for any class without an entry, so a side screen a
	/// game update adds breaks the build and not the player's session.
	///
	/// A class is looked up by its exact type, then by its nearest base class
	/// with an entry. A class from a Workshop mod therefore uses the section of
	/// the game class it derives from; one that derives from none goes to the
	/// reader for unknown side screens (<see cref="Unknown"/>). A game class
	/// that is read by its base class's section says so with a line of its own
	/// (<see cref="ReadByBase{T}"/>).
	/// </summary>
	public static class SideScreens {
		public enum Kind {
			/// <summary>Read by a section in the configuration tab.</summary>
			Section,
			/// <summary>Read by the section of the side screen class it derives from.</summary>
			BaseSection,
			/// <summary>Read by another tab of the details screen.</summary>
			OtherTab,
			/// <summary>The game never shows the class.</summary>
			NeverShown,
			/// <summary>Not written yet.</summary>
			Pending,
		}

		public sealed class Entry {
			public Type ScreenType;
			public Kind Kind;
			public SideScreenSection Section;
			/// <summary>Why the class is never shown, which tab reads it, or who owes it.</summary>
			public string Note;
		}

		private static readonly Dictionary<Type, Entry> _entries = new Dictionary<Type, Entry>();
		// A class to the entry of its nearest base class that has one, or null.
		private static readonly Dictionary<Type, Entry> _resolved = new Dictionary<Type, Entry>();

		/// <summary>The reader for a side screen no entry covers: one a Workshop mod
		/// added. It says the screen is unverified. Set by its owner.</summary>
		public static SideScreenSection Unknown;

		public static IEnumerable<Entry> Entries => _entries.Values;

		/// <summary>Register the section for a side screen class.</summary>
		public static void Register(SideScreenSection section) =>
			Add(new Entry { ScreenType = section.ScreenType, Kind = Kind.Section, Section = section });

		/// <summary>The class adds nothing the player meets to the side screen class
		/// it derives from: that class's section reads it.</summary>
		public static void ReadByBase<T>() where T : SideScreenContent =>
			Add(new Entry { ScreenType = typeof(T), Kind = Kind.BaseSection, Note = typeof(T).BaseType.Name });

		/// <summary>The class is read by another tab of the details screen, named in <paramref name="tab"/>.</summary>
		public static void ReadByTab<T>(string tab) where T : SideScreenContent =>
			Add(new Entry { ScreenType = typeof(T), Kind = Kind.OtherTab, Note = tab });

		/// <summary>The game never shows the class, for the stated reason.</summary>
		public static void NeverShown<T>(string reason) where T : SideScreenContent =>
			Add(new Entry { ScreenType = typeof(T), Kind = Kind.NeverShown, Note = reason });

		/// <summary>The class has no section yet. <paramref name="owner"/> is the thread that owes it.</summary>
		public static void Pending<T>(string owner) where T : SideScreenContent =>
			Add(new Entry { ScreenType = typeof(T), Kind = Kind.Pending, Note = owner });

		private static void Add(Entry entry) {
			if (_entries.ContainsKey(entry.ScreenType))
				throw new ArgumentException("side screen class registered twice: " + entry.ScreenType.Name);
			_entries[entry.ScreenType] = entry;
			_resolved.Clear();
		}

		/// <summary>The entry that covers a side screen class: its own, or its
		/// nearest base class's. An entry that hands the class to its base class
		/// is passed over. Null when no entry covers it.</summary>
		public static Entry Find(Type screenType) {
			if (_resolved.TryGetValue(screenType, out var known)) return known;
			Entry found = null;
			for (var t = screenType; t != null && t != typeof(SideScreenContent); t = t.BaseType) {
				if (_entries.TryGetValue(t, out var entry) && entry.Kind != Kind.BaseSection) {
					found = entry;
					break;
				}
			}
			_resolved[screenType] = found;
			return found;
		}

		/// <summary>The class's own entry, or null. The registration test asks
		/// this of every side screen class of the game: a class a game update adds
		/// needs a line of its own, even where it derives from a registered one.</summary>
		public static Entry Own(Type screenType) => _entries.TryGetValue(screenType, out var entry) ? entry : null;

		/// <summary>Forget every entry (module unload, and between tests).</summary>
		public static void Reset() {
			_entries.Clear();
			_resolved.Clear();
			Unknown = null;
		}
	}
}
