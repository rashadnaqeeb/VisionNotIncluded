namespace OniAccess.Events {
	/// <summary>
	/// One kind of game event the mod announces, and how the dispatcher and the pipeline
	/// treat it.
	/// </summary>
	public sealed class EventDef {
		/// <summary>The event's name, for the log.</summary>
		public string Key { get; }

		/// <summary>Order among lines spoken together: lower first. Lines of equal priority keep the
		/// order the game raised them in.</summary>
		public int Priority { get; }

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

		public EventDef(string key, int priority = 0, bool heldAtLoad = false, bool gatedAtLoad = false) {
			Key = key;
			Priority = priority;
			HeldAtLoad = heldAtLoad;
			GatedAtLoad = gatedAtLoad;
		}
	}

	/// <summary>One thing that happened, on its way to speech.</summary>
	public sealed class EventLine {
		public EventDef Event { get; }

		/// <summary>The spoken text, already localized.</summary>
		public string Text { get; }


		/// <summary>How many identical lines this one stands for.</summary>
		public int Count { get; internal set; } = 1;

		public EventLine(EventDef def, string text) {
			Event = def;
			Text = text;
		}
	}
}
