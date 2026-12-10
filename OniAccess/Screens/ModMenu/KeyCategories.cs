using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Util;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// What the key list says of each input category: its name, and whether its
	/// keys act in a menu, where a bare letter is the type-ahead search's and
	/// never reaches a key. Categories are matched by their id; a test checks
	/// that every category the areas register has an entry.
	/// </summary>
	internal static class KeyCategories {
		private sealed class Entry {
			public Func<string> Name;
			public bool InMenus;
		}

		private static readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry> {
			{ "always", Menu(() => STRINGS.ONIACCESS.KEY_CATEGORIES.EVERYWHERE) },
			{ "global", Menu(() => STRINGS.ONIACCESS.KEY_CATEGORIES.EVERYWHERE) },
			{ "ui", Menu(() => STRINGS.ONIACCESS.KEY_CATEGORIES.MENUS) },
			{ "text_edit", Menu(() => STRINGS.ONIACCESS.KEY_CATEGORIES.TEXT_EDIT) },
			{ "details", Menu(() => STRINGS.ONIACCESS.HANDLERS.DETAILS_SCREEN) },
			{ "priorities", Menu(() => STRINGS.ONIACCESS.PRIORITY_SCREEN.HANDLER_NAME) },
			{ "diagnostics", Menu(() => STRINGS.ONIACCESS.HANDLERS.DIAGNOSTICS) },
			{ "report", Menu(() => STRINGS.ONIACCESS.REPORT.HANDLER_NAME) },
			{ "management_tables", Menu(() => STRINGS.ONIACCESS.KEY_CATEGORIES.MANAGEMENT_TABLES) },
			{ "schedule", Menu(() => STRINGS.ONIACCESS.SCHEDULE.HANDLER_NAME) },
			{ "resources", Menu(() => STRINGS.ONIACCESS.RESOURCES.BROWSER_TITLE) },
			{ "recipe_queue", Menu(() => STRINGS.ONIACCESS.KEY_CATEGORIES.RECIPE_QUEUE) },
			{ "key_bindings", Menu(() => STRINGS.ONIACCESS.HANDLERS.KEY_BINDINGS) },
			{ "notifications", Menu(() => STRINGS.ONIACCESS.NOTIFICATIONS.MENU_TITLE) },
			{ "colony_setup", Menu(() => STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.TITLE) },
			{ "knowledge_tree", Menu(() => STRINGS.ONIACCESS.KEY_CATEGORIES.KNOWLEDGE_TREE) },
			{ "codex", Menu(() => STRINGS.UI.CODEX.TITLE) },
			{ "map", Map(() => STRINGS.ONIACCESS.HANDLERS.COLONY_VIEW) },
			{ "tools", Map(() => STRINGS.ONIACCESS.KEY_CATEGORIES.TOOLS) },
			{ "armed_tool", Map(() => STRINGS.ONIACCESS.KEY_CATEGORIES.ARMED_TOOL) },
			{ "sandbox", Map(() => STRINGS.ONIACCESS.KEY_CATEGORIES.SANDBOX) },
			{ "build", Map(() => STRINGS.ONIACCESS.KEY_CATEGORIES.BUILD) },
			// The base game's starmap is a menu, Spaced Out's cluster map a map; a game has one of them.
			{ "starmap", Menu(() => STRINGS.ONIACCESS.STARMAP.HANDLER_NAME) },
			{ "cluster_map", Map(() => STRINGS.ONIACCESS.STARMAP.HANDLER_NAME) },
		};

		private static Entry Menu(Func<string> name) => new Entry { Name = name, InMenus = true };
		private static Entry Map(Func<string> name) => new Entry { Name = name, InMenus = false };

		/// <summary>Whether the key list knows this category.</summary>
		public static bool Known(InputCategory category) => _entries.ContainsKey(category.Id);

		private static readonly HashSet<string> _warned = new HashSet<string>();

		/// <summary>The category's name in the key list. A category with no entry
		/// is named by its id, with a warning once: the list is still usable.</summary>
		public static string Name(InputCategory category) {
			if (_entries.TryGetValue(category.Id, out var entry)) return entry.Name();
			if (_warned.Add(category.Id)) Log.Warn("Key list: no name for the input category \"" + category.Id + "\"");
			return category.Id;
		}

		/// <summary>Whether the category's keys act while a menu has the keyboard,
		/// so a bare letter given to one of them would be search text.</summary>
		public static bool InMenus(InputCategory category) =>
			!_entries.TryGetValue(category.Id, out var entry) || entry.InMenus;

		/// <summary>The categories in the order the key list shows them: the keys
		/// that act everywhere, then the menus', then the rest as registered.</summary>
		public static int Order(InputCategory category) {
			if (category == InputCategory.Always || category == InputCategory.Global) return 0;
			if (category == InputCategory.UI) return 1;
			return 2;
		}
	}
}
