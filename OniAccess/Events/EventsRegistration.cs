using OniAccess.Events.History;
using OniAccess.Events.Notifications;

namespace OniAccess.Events {
	/// <summary>
	/// The events area: the notification system (announcements, the menu on
	/// Shift+N, opening and dismissing), the event history on Shift+L, the
	/// events with no other home (<see cref="GameEvents"/>), and the game fixes
	/// no other area owns.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. The dispatcher itself is not started or
	/// ticked here (<see cref="EventsCore"/>): it is ready before any area's
	/// <see cref="RegisterSettings"/> runs, so every area registers its own events.
	/// The Harmony patches of the area are applied and removed by the module;
	/// everything else the area hooks is undone in <see cref="Dispose"/>, or a
	/// module reload doubles it.
	/// </summary>
	internal static class EventsRegistration {
		/// <summary>The area's keys: the notification menu and the history, both map keys.</summary>
		public static void RegisterInput() {
			NotificationMenu.RegisterInput();
			EventHistoryMenu.RegisterInput();
		}

		/// <summary>The area's events and settings, before the saved settings load.</summary>
		public static void RegisterSettings() => GameEvents.Register();

		/// <summary>The area's screens.</summary>
		public static void RegisterScreens() {
			NotificationMenu.RegisterScreens();
			EventHistoryMenu.RegisterScreens();
		}

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() => NotificationTracker.Start();

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() => NotificationTracker.Tick();

		/// <summary>Undo what the area hooked.</summary>
		public static void Dispose() {
			NotificationTracker.Dispose();
			Colony.TrappedDuplicantDiagnostic_CheckTrapped_Patch.Reset();
			NotificationMenu.Closed();
			EventHistoryMenu.Closed();
			GameEvents.Reset();
		}
	}
}
