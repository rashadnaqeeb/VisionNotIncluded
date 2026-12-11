using System;
using OniAccess.UI.Graph;

namespace OniAccess.UI {
	/// <summary>
	/// The control-type registry: each entry is a <see cref="ControlType"/> value: the speak
	/// order of its announcement kinds, and the part common to every control of the type (the
	/// role word). A node factory sets the type and gets the role word and the ordering for free.
	///
	/// The role word is spoken only while the verbose interface is on, and then after the
	/// control's own text, so the distinguishing word is never delayed.
	/// <see cref="Announcements.AnnouncementRegistry"/> decides that; nothing here does.
	/// </summary>
	public static class ControlTypes {
		// The control's own text and state, then the role word, then the tooltip, then the counts. A position sorts last whatever is listed
		// here (the announcer's rule).
		private static readonly string[] StandardOrder = {
			AnnouncementKinds.Label,
			AnnouncementKinds.Value,
			AnnouncementKinds.Selected,
			AnnouncementKinds.Enabled,
			AnnouncementKinds.Role,
			AnnouncementKinds.Tooltip,
			AnnouncementKinds.Position,
		};

		// The word is a function, read when spoken: the game replaces a LocString field's object
		// when a translation loads. The part itself is made once per type.
		private static ControlType Type(Func<string> roleWord) => new ControlType {
			Order = StandardOrder,
			Common = roleWord == null ? null : new[] { new NodeAnnouncement(roleWord, kind: AnnouncementKinds.Role) },
		};

		public static readonly ControlType Button = Type(() => STRINGS.ONIACCESS.VERBOSE.ROLE_BUTTON);

		/// <summary>An on and off switch: the value part says on or off.</summary>
		public static readonly ControlType Toggle = Type(() => STRINGS.ONIACCESS.VERBOSE.ROLE_TOGGLE);

		/// <summary>A number the player changes with Left and Right.</summary>
		public static readonly ControlType Slider = Type(() => STRINGS.ONIACCESS.VERBOSE.ROLE_SLIDER);

		/// <summary>One option of a single-select group (a dropdown's options, a choice list).</summary>
		public static readonly ControlType RadioButton = Type(() => STRINGS.ONIACCESS.VERBOSE.ROLE_RADIO);

		/// <summary>A dropdown: the value part is the current option, and Enter opens the list of
		/// options. Its role word is "picker".</summary>
		public static readonly ControlType ComboBox = Type(() => STRINGS.ONIACCESS.VERBOSE.ROLE_PICKER);

		/// <summary>A tab in a tab strip.</summary>
		public static readonly ControlType Tab = Type(() => STRINGS.ONIACCESS.VERBOSE.ROLE_TAB);

		/// <summary>A text field: the value part is its text, and Enter starts typing in it. No
		/// role word.</summary>
		public static readonly ControlType TextField = Type(null);

		/// <summary>A group header: a line that leads into the lines under it. Its role word is
		/// "submenu".</summary>
		public static readonly ControlType Group = Type(() => STRINGS.ONIACCESS.VERBOSE.SUBMENU);

		/// <summary>A read-only text line: no role word.</summary>
		public static readonly ControlType Text = Type(null);

		/// <summary>A column header of a table that sorts the table on Enter.</summary>
		public static readonly ControlType SortHeader = Type(() => STRINGS.ONIACCESS.VERBOSE.SORT_BUTTON);
	}
}
