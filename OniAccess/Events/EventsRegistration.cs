namespace OniAccess.Events {
	/// <summary>
	/// The events area's entry points, called from <see cref="ModuleMain"/>: the history's keys, the
	/// events and their switches, the per-frame tick, and the undoing of all of it.
	/// </summary>
	internal static class EventsRegistration {
		public static void RegisterInput() { }

		/// <summary>Every event and its switch. Before the saved settings load.</summary>
		public static void RegisterSettings() { }

		public static void RegisterScreens() { }

		/// <summary>After the saved settings have loaded: the dispatcher and the history.</summary>
		public static void Start() {
			EventDispatcher.Now = () => UnityEngine.Time.unscaledTimeAsDouble;
			EventDispatcher.Start();
		}

		public static void Tick() => EventDispatcher.Tick();

		public static void Dispose() {
			EventDispatcher.Dispose();
			EventRegistry.Clear();
		}
	}
}
