using System;

namespace OniAccess.Events {
	/// <summary>Where on the map an event happened: the id of the world and the cell of the
	/// game's grid. Plain numbers, so the event core needs no game type.</summary>
	public readonly struct EventPlace: IEquatable<EventPlace> {
		public readonly int WorldId;
		public readonly int Cell;

		public EventPlace(int worldId, int cell) { WorldId = worldId; Cell = cell; }

		public bool Equals(EventPlace other) => WorldId == other.WorldId && Cell == other.Cell;
		public override bool Equals(object obj) => obj is EventPlace other && Equals(other);
		public override int GetHashCode() => WorldId * 397 ^ Cell;
		public override string ToString() => "world " + WorldId + ", cell " + Cell;
	}

	/// <summary>A topic the events' switches are listed under in the settings.</summary>
	public sealed class EventGroup {
		/// <summary>The group's name. It is part of the saved settings path
		/// (<c>events.&lt;group&gt;.&lt;event&gt;.enabled</c>), so it does not change once released.</summary>
		public string Key { get; }

		/// <summary>The group's name in the settings menu. A function, because the game replaces a
		/// <c>LocString</c> field's object when a translation loads: read the field each time.</summary>
		public Func<string> Label { get; }

		/// <summary>The group's place among the groups in the menu: lower first.</summary>
		public int Order { get; }

		public EventGroup(string key, Func<string> label, int order) {
			Key = key;
			Label = label;
			Order = order;
		}
	}

	/// <summary>
	/// One kind of game event the mod announces: its name, where its switch sits in the settings,
	/// and how the pipeline treats it.
	/// </summary>
	public sealed class EventDef {
		/// <summary>The event's name. It is the last part of the saved settings path
		/// (<c>events.&lt;group&gt;.&lt;key&gt;.enabled</c>), so it does not change once released.</summary>
		public string Key { get; }

		/// <summary>The settings group the switch is listed under.</summary>
		public EventGroup Group { get; }

		/// <summary>The name of the switch in the settings menu. A function for the same reason as
		/// <see cref="EventGroup.Label"/>.</summary>
		public Func<string> Label { get; }

		/// <summary>Whether the event is announced until the player says otherwise.</summary>
		public bool DefaultOn { get; }

		/// <summary>Order among lines spoken together: lower first. Lines of equal priority keep the
		/// order the game raised them in.</summary>
		public int Priority { get; }

		/// <summary>A line with the same text as one this event spoke less than this many seconds
		/// ago is dropped. Zero repeats freely. For sources that flicker (an alert that goes and
		/// comes back).</summary>
		public double RepeatSeconds { get; }

		/// <summary>What happens to this event when it is raised just after a save has loaded,
		/// before the game has run (<see cref="EventDispatcher.Settling"/>), when
		/// <see cref="GatedAtLoad"/> is not set: true, it waits and is spoken once the game runs,
		/// for what the player must still be told (the notifications standing at load); false, the
		/// default, it is spoken whenever it happens, paused or not.</summary>
		public bool HeldAtLoad { get; }

		/// <summary>Dropped while a save settles: the game restores this state through the code
		/// that raises the event, and none of it is news. Only for the events 1.8.2 gated
		/// (discoveries, diagnostics, the sweeper's activity); nothing else is withheld.</summary>
		public bool GatedAtLoad { get; }

		public EventDef(string key, EventGroup group, Func<string> label, bool defaultOn = true, int priority = 0, double repeatSeconds = 0, bool heldAtLoad = false, bool gatedAtLoad = false) {
			Key = key;
			Group = group;
			Label = label;
			DefaultOn = defaultOn;
			Priority = priority;
			RepeatSeconds = repeatSeconds;
			HeldAtLoad = heldAtLoad;
			GatedAtLoad = gatedAtLoad;
		}
	}

	/// <summary>One thing that happened, on its way to speech and to the history.</summary>
	public sealed class EventLine {
		public EventDef Event { get; }

		/// <summary>The spoken text, already localized.</summary>
		public string Text { get; }

		/// <summary>More about it, kept in the history after the text and not spoken when it
		/// happens (a notification's tooltip).</summary>
		public string Detail { get; set; }

		/// <summary>Where it happened, when it has a place.</summary>
		public EventPlace? Place { get; set; }

		/// <summary>Kept in the history without being spoken.</summary>
		public bool Silent { get; set; }

		/// <summary>Spoken without being kept in the history (a summary of lines that are kept one
		/// by one).</summary>
		public bool Unrecorded { get; set; }

		/// <summary>How many identical lines this one stands for.</summary>
		public int Count { get; internal set; } = 1;

		public EventLine(EventDef def, string text) {
			Event = def;
			Text = text;
		}
	}

	/// <summary>One line of the history: what was said, when, and where it happened.</summary>
	public readonly struct EventRecord {
		public readonly string Text;

		/// <summary>The dispatcher's clock when the line was spoken, in seconds.</summary>
		public readonly double Time;

		/// <summary>Where it happened, when it has a place.</summary>
		public readonly EventPlace? Place;

		public EventRecord(string text, double time, EventPlace? place) {
			Text = text;
			Time = time;
			Place = place;
		}
	}
}
