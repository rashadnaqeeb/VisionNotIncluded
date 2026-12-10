using System.Collections.Generic;

namespace OniAccess.Events.Notifications {
	/// <summary>
	/// Announces each notification the game adds, as an event: its title, which
	/// the dispatcher's batch collapses into "Stress Alert x3" when several of
	/// one title arrive together. Removals are silent.
	///
	/// The game's NotificationManager raises <c>notificationAdded</c> when a
	/// notification is ready to show. One restored from a save may already stand
	/// when the colony view comes up: those are raised once, when the manager is
	/// first seen. The event is held at a load, so what stands then is spoken
	/// once the game runs. A module reload finds the game already running and
	/// raises nothing for what already stands.
	///
	/// Holds a reference to the live manager only, to notice that a load has
	/// made another one.
	/// </summary>
	internal static class NotificationTracker {
		private static NotificationManager _manager;

		/// <summary>The module starts: a manager already there belongs to a game in
		/// progress, whose notifications have been heard.</summary>
		internal static void Start() {
			var manager = Live;
			if (manager != null && !App.isLoading) Attach(manager, announceStanding: false);
		}

		/// <summary>Every frame: follow the live manager.</summary>
		internal static void Tick() {
			if (App.isLoading) return;
			var manager = Live;
			if (ReferenceEquals(manager, _manager)) return;
			Detach();
			if (manager != null) Attach(manager, announceStanding: true);
		}

		internal static void Dispose() => Detach();

		// The manager, or null for none and for one Unity has destroyed.
		private static NotificationManager Live {
			get {
				var manager = NotificationManager.Instance;
				return manager != null ? manager : null;
			}
		}

		private static void Attach(NotificationManager manager, bool announceStanding) {
			_manager = manager;
			manager.notificationAdded += OnAdded;
			if (!announceStanding) return;
			foreach (var notification in manager.notifications)
				EventDispatcher.Raise(new NotificationEvent(notification));
		}

		private static void Detach() {
			if (ReferenceEquals(_manager, null)) return;
			_manager.notificationAdded -= OnAdded;
			_manager = null;
		}

		private static void OnAdded(Notification notification) => EventDispatcher.Raise(new NotificationEvent(notification));

		/// <summary>Whether a notification still stands in the live manager.</summary>
		internal static bool Standing(Notification notification) {
			var manager = Live;
			return manager != null && manager.notifications.Contains(notification);
		}
	}

	/// <summary>One notification, announced by its title. Dropped when the game
	/// has taken it away again before it was spoken.</summary>
	internal sealed class NotificationEvent: ModEvent {
		private readonly Notification _notification;

		public NotificationEvent(Notification notification) : base(GameEvents.Notification) {
			_notification = notification;
		}

		public override bool Visible => NotificationTracker.Standing(_notification);

		public override string GetMessage() => _notification.titleText;

		public override EventPlace? Place => NotificationPlaces.Of(_notification);
	}

	/// <summary>Where a notification is about, for the history and for the
	/// cursor when it is opened.</summary>
	internal static class NotificationPlaces {
		/// <summary>The cell of the notification's click focus, else of the object
		/// that raised it; null when neither is on a world (a message, a rocket in
		/// space).</summary>
		public static EventPlace? Of(Notification notification) {
			if (notification.clickFocus != null) return At(notification.clickFocus.gameObject);
			// A message notification's notifier is a piece of the interface, not a place.
			if (notification is MessageNotification || notification.Notifier == null) return null;
			return At(notification.Notifier.gameObject);
		}

		private static EventPlace? At(UnityEngine.GameObject go) {
			int worldId = go.GetMyWorldId();
			if (worldId == -1) return null;
			return new EventPlace(worldId, Grid.PosToCell(go));
		}
	}

	/// <summary>
	/// The notifications the game's notification panel shows, read live from
	/// it: one group per title, in the panel's order (by type, then by age), each
	/// with its members and the panel's own entry, whose buttons are pressed.
	/// </summary>
	internal static class NotificationGroups {
		internal readonly struct Group {
			public readonly string Title;
			public readonly NotificationScreen.Entry Entry;

			public Group(string title, NotificationScreen.Entry entry) {
				Title = title;
				Entry = entry;
			}

			public List<Notification> Members => Entry.notifications;
			public HierarchyReferences Refs => Entry.label.GetComponent<HierarchyReferences>();
		}

		public static List<Group> Read() {
			var groups = new List<Group>();
			var screen = NotificationScreen.Instance;
			if (screen == null) return groups;
			var seen = new HashSet<string>();
			foreach (var notification in screen.notifications) {
				if (!seen.Add(notification.titleText)) continue;
				if (!screen.entriesByMessage.TryGetValue(notification.titleText, out var entry) || entry == null) continue;
				groups.Add(new Group(notification.titleText, entry));
			}
			return groups;
		}

		/// <summary>One member's own tooltip. The game evaluates a group's tooltip
		/// with every member; automation notifiers carry the player's text only in
		/// their own, so each member is evaluated alone.</summary>
		public static string Tooltip(Notification notification) =>
			notification.ToolTip?.Invoke(new List<Notification> { notification }, notification.tooltipData);
	}
}
