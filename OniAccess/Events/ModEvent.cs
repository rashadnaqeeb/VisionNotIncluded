namespace OniAccess.Events {
	/// <summary>
	/// One thing that happened (a game event we hook, or one we raise ourselves), queued through
	/// <see cref="EventDispatcher"/> and read out. A subclass per kind of
	/// event that has something to work out; <see cref="EventDispatcher.Raise(EventDef, string)"/>
	/// covers the event whose text is known when it happens.
	/// </summary>
	public abstract class ModEvent {
		/// <summary>The kind of event this is.</summary>
		public EventDef Def { get; }

		protected ModEvent(EventDef def) { Def = def; }

		/// <summary>The spoken line, or null/empty to skip. Asked once, on the dispatcher's tick
		/// after the event was raised, so the game has finished what it was doing when it raised it.</summary>
		public abstract string GetMessage();
	}
}
