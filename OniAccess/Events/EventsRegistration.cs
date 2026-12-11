using OniAccess.Events.Notifications;

namespace OniAccess.Events {
	/// <summary>
	/// The events area: the notification system (announcements, the menu on
	/// Shift+N, opening and dismissing), the events with no other home
	/// (<see cref="GameEvents"/>), and the game fixes no other area owns.
	///
	/// The dispatcher itself is not started or ticked here (<see cref="EventsCore"/>).
	/// </summary>
	internal static class EventsRegistration {
		/// <summary>The area's keys: the notification menu's.</summary>
		public static void RegisterInput() => NotificationMenu.RegisterInput();

		/// <summary>The area's settings, before the saved settings load.</summary>
		public static void RegisterSettings() { }

		/// <summary>The area's screens.</summary>
		public static void RegisterScreens() => NotificationMenu.RegisterScreens();

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() => NotificationTracker.Start();

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() => NotificationTracker.Tick();

		/// <summary>Undo what the area hooked.</summary>
		public static void Dispose() {
			NotificationTracker.Dispose();
			Colony.TrappedDuplicants.Reset();
			NotificationMenu.Closed();
		}
	}
}
