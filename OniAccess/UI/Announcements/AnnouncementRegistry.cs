using OniAccess.UI.Graph;

namespace OniAccess.UI.Announcements {
	/// <summary>
	/// Which parts of a control's readout are spoken, and the words the announcer adds itself. One
	/// place holds the rule: the role word and the position are spoken only while the verbose
	/// interface is on (<see cref="Verbosity"/>); every other part always is. There are no settings
	/// per kind or per control type: this mod has the one switch.
	///
	/// <see cref="Install"/> gives the graph layer its hooks. It is called when the navigator
	/// starts, so a fresh module (and a module started again after a failed reload) has them.
	/// </summary>
	public static class AnnouncementRegistry {
		/// <summary>Whether a part of this kind is spoken now. A part with no kind always is.</summary>
		public static bool PartEnabled(string kind) =>
			(kind != AnnouncementKinds.Role && kind != AnnouncementKinds.Position) || Verbosity.IsOn;

		public static void Install() {
			GraphAnnouncer.PartFilter = (type, part) => PartEnabled(part.Kind);
			GraphAnnouncer.PositionText = (index, count) => string.Format(STRINGS.ONIACCESS.VERBOSE.POSITION, index, count);
			// Groups are submenus in this mod: a line leads into the lines under it, one level at
			// a time, and nothing is expanded in place. So there is no expanded and collapsed
			// wording. Setting this also switches the announcer to submenu wording; the word
			// itself is spoken by a group that does not say it through its control type.
			GraphAnnouncer.SubmenuText = () => STRINGS.ONIACCESS.VERBOSE.SUBMENU;
			GraphAnnouncer.ExpandedStateText = null;
			GraphBuilder.UnnamedListRole = () => STRINGS.ONIACCESS.VERBOSE.ROLE_LIST;
		}

		/// <summary>Take the hooks out again (module Dispose).</summary>
		public static void Reset() {
			GraphAnnouncer.PartFilter = null;
			GraphAnnouncer.PositionText = null;
			GraphAnnouncer.SubmenuText = null;
			GraphAnnouncer.ExpandedStateText = null;
			GraphBuilder.UnnamedListRole = null;
		}
	}
}
