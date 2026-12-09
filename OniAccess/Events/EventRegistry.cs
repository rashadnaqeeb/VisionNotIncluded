using System;
using System.Collections.Generic;

namespace OniAccess.Events {
	/// <summary>
	/// The settings layer as the events need it: categories by dot path, and an on/off setting
	/// under one. The path is the saved path, so the implementation adds nothing to it.
	/// </summary>
	public interface IEventSettings {
		/// <summary>Make the category at <paramref name="path"/> if it is not there yet. Its parent
		/// exists. <paramref name="sortPriority"/> is its place among its siblings in the menu,
		/// lower first.</summary>
		void EnsureCategory(string path, Func<string> label, int sortPriority);

		/// <summary>Add an on/off setting to an existing category. Answers a reader of its value,
		/// which reads the live setting every time it is asked.</summary>
		Func<bool> AddBool(string categoryPath, string key, Func<string> label, bool defaultValue);
	}

	/// <summary>
	/// The events and their switches. Registering an event adds its switch to the settings tree:
	/// "Game events", then a group per topic, then a category per event holding its switch. The
	/// saved path is <c>events.&lt;group&gt;.&lt;event&gt;.enabled</c>. The event is a category so that it
	/// can get more settings later without moving the saved switch; a menu shows a category that
	/// holds only a switch named "enabled" as that switch, under the category's name.
	///
	/// Events register before the saved settings load. The dispatcher asks <see cref="Enabled"/>
	/// for each event it is about to announce.
	/// </summary>
	public static class EventRegistry {
		public const string RootKey = "events";
		public const string SwitchKey = "enabled";

		private static readonly Dictionary<EventDef, Func<bool>> _switches = new Dictionary<EventDef, Func<bool>>();
		private static readonly HashSet<string> _paths = new HashSet<string>();

		/// <summary>Where the switches go. Set before the first event registers.</summary>
		public static IEventSettings Settings { get; set; }

		/// <summary>Add an event and its switch. Answers the event, so a declaration can be one
		/// expression.</summary>
		public static EventDef Register(EventDef def) {
			string path = Path(def);
			if (!_paths.Add(path))
				throw new InvalidOperationException("event registered twice: " + path);
			Settings.EnsureCategory(RootKey, () => STRINGS.ONIACCESS.EVENTS.SETTINGS, 0);
			Settings.EnsureCategory(RootKey + "." + def.Group.Key, def.Group.Label, def.Group.Order);
			Settings.EnsureCategory(path, def.Label, 0);
			_switches[def] = Settings.AddBool(path, SwitchKey, () => STRINGS.ONIACCESS.EVENTS.ANNOUNCE, def.DefaultOn);
			return def;
		}

		/// <summary>The saved path of an event's category: <c>events.&lt;group&gt;.&lt;event&gt;</c>. Its
		/// switch is <see cref="SwitchKey"/> under it, and a further setting of the event goes
		/// beside the switch.</summary>
		public static string Path(EventDef def) => RootKey + "." + def.Group.Key + "." + def.Key;

		/// <summary>Whether the player has this event switched on.</summary>
		public static bool Enabled(EventDef def) {
			if (!_switches.TryGetValue(def, out var on))
				throw new InvalidOperationException("event not registered: " + Path(def));
			return on();
		}

		/// <summary>Forget every event (module Dispose). The settings tree is the settings layer's
		/// to undo.</summary>
		public static void Clear() {
			_switches.Clear();
			_paths.Clear();
		}
	}
}
