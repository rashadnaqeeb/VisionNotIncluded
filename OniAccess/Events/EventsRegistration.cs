namespace OniAccess.Events {
	/// <summary>
	/// The events area: the notification system, the history's keys, and the
	/// events with no other home.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. The dispatcher itself is not started or
	/// ticked here (<see cref="EventsCore"/>): it is ready before any area's
	/// <see cref="RegisterSettings"/> runs, so every area registers its own events.
	/// What the area hooks into the game or the host is undone in
	/// <see cref="Dispose"/>, or a module reload doubles it.
	/// </summary>
	internal static class EventsRegistration {
		/// <summary>The area's keys: the history's step and jump keys.</summary>
		public static void RegisterInput() { }

		/// <summary>The area's events and settings, before the saved settings load.</summary>
		public static void RegisterSettings() { }

		/// <summary>The area's screens.</summary>
		public static void RegisterScreens() { }

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() { }

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() { }

		/// <summary>Undo what the area hooked.</summary>
		public static void Dispose() { }
	}
}
