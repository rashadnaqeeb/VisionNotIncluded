namespace OniAccess.Events {
	/// <summary>
	/// One thing that happened (a game event we hook, or one we raise ourselves), queued through
	/// <see cref="EventDispatcher"/> and read out per its event's setting. A subclass per kind of
	/// event that has something to work out; <see cref="EventDispatcher.Raise(EventDef, string, EventPlace?)"/>
	/// covers the event whose text is known when it happens.
	/// </summary>
	public abstract class ModEvent {
		/// <summary>The kind of event this is: its switch, its priority, its repeat time.</summary>
		public EventDef Def { get; }

		protected ModEvent(EventDef def) { Def = def; }

		/// <summary>The spoken line, or null/empty to skip. Asked once, on the dispatcher's tick
		/// after the event was raised, so the game has finished what it was doing when it raised it.
		/// Not asked when the event is switched off or not <see cref="Visible"/>.</summary>
		public abstract string GetMessage();

		/// <summary>Where it happened, for the event's repeat rule. Null when it has no place.</summary>
		public virtual EventPlace? Place => null;

		/// <summary>Whether this event should be read right now. The dispatcher drops it when
		/// false. Override for event-specific rules.</summary>
		public virtual bool Visible => true;
	}
}
