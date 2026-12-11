using OniAccess.Events.Notifications;

namespace OniAccess.Events {
	/// <summary>
	/// The events area: the notification system (announcements, the menu on
	/// Shift+N, opening and dismissing), the events with no other home
	/// (<see cref="GameEvents"/>), and the game fixes no other area owns.
	///
	/// The dispatcher itself is not started or ticked here (<see cref="EventsCore"/>).
	/// </summary>
	internal sealed class EventsRegistration: Area {
		public override string Name => "events";

		/// <summary>The area's keys: the notification menu's.</summary>
		public override void RegisterInput() => NotificationMenu.RegisterInput();

		public override void RegisterScreens() => NotificationMenu.RegisterScreens();

		public override void Start() => NotificationTracker.Start();

		public override void Tick() => NotificationTracker.Tick();

		public override void Dispose() {
			NotificationTracker.Dispose();
			Colony.TrappedDuplicants.Reset();
			NotificationMenu.Closed();
		}
	}
}
