using System.Collections.Generic;

namespace OniAccess.Events.Notifications {
	/// <summary>
	/// Follows the game's live NotificationManager and feeds its arrivals to a
	/// <see cref="NotificationAnnouncer"/>. Holds a reference to the live
	/// manager only, to notice that a load has made another one.
	///
	/// A manager first seen when a game comes up may already hold notifications
	/// restored from the save: they are announced (held over the load by the
	/// event, so spoken once the game runs). So is what stands when the mod is
	/// switched back on. A module reload finds the game already running: what
	/// stands then has been heard and is only counted.
	/// </summary>
	internal static class NotificationTracker {
		private static NotificationManager _manager;
		private static NotificationAnnouncer _announcer;
		// The mod's switch at the last tick: switched back on, the player hears
		// again what stands (as 1.8.2 did), once the game runs.
		private static bool _wasOn = true;

		/// <summary>The module starts: a manager already there belongs to a game in
		/// progress, whose notifications have been heard.</summary>
		internal static void Start() {
			var manager = Live;
			if (manager != null && !App.isLoading) Attach(manager, announceStanding: false);
		}

		/// <summary>Every frame: follow the live manager, and let the announcer speak.</summary>
		internal static void Tick() {
			if (App.isLoading) return;
			var manager = Live;
			if (!ReferenceEquals(manager, _manager)) {
				Detach();
				if (manager != null) Attach(manager, announceStanding: true);
			}
			bool on = ModToggle.IsEnabled;
			if (on && !_wasOn) _announcer?.AnnounceAll();
			_wasOn = on;
			_announcer?.Tick();
		}

		internal static void Dispose() {
			Detach();
			_wasOn = true;
		}

		// The manager, or null for none and for one Unity has destroyed.
		private static NotificationManager Live {
			get {
				var manager = NotificationManager.Instance;
				return manager != null ? manager : null;
			}
		}

		private static void Attach(NotificationManager manager, bool announceStanding) {
			_manager = manager;
			_announcer = new NotificationAnnouncer(
				() => UnityEngine.Time.unscaledTimeAsDouble,
				EventDispatcher.Settling,
				() => Shown(manager),
				(title, text, first) => EventDispatcher.Raise(new NotificationEvent(text, first, () => Stands(manager, title))));
			manager.notificationAdded += OnAdded;
			if (announceStanding) _announcer.Arrived();
			else _announcer.Adopt();
		}

		private static void Detach() {
			if (!ReferenceEquals(_manager, null)) _manager.notificationAdded -= OnAdded;
			_manager = null;
			_announcer = null;
		}

		private static void OnAdded(Notification notification) => _announcer.Arrived();

		// What the game's notification panel shows, which the menu lists. The
		// manager goes on holding a notification the panel has let expire.
		private static List<Notification> Shown(NotificationManager manager) {
			var screen = NotificationScreen.Instance;
			return screen != null ? screen.notifications : manager.notifications;
		}

		private static bool Stands(NotificationManager manager, string title) {
			foreach (var notification in Shown(manager))
				if (notification.titleText == title) return true;
			return false;
		}
	}

	/// <summary>
	/// When notifications are spoken, and how. The game's notifications come in
	/// bursts and the game takes many away and adds them again all the time (a
	/// building that lacks resources), so a notification is not spoken as it
	/// arrives. Each arrival starts a quiet window, and a further arrival starts
	/// it again; when it has passed, each title whose number standing rose since
	/// it was last spoken is spoken, as its title alone or as "{title} x{count}"
	/// with the number standing. A title whose number fell or stayed is not
	/// spoken, removals are silent, and a title that went away entirely is
	/// spoken again when it comes back. Titles are taken in the game's order.
	///
	/// While a loaded save settles the game brings its notifications back a few
	/// at a time; nothing is counted until it has settled, so what stood at the
	/// load is said once, with its full numbers, as 1.8.2 did. The first count
	/// after a load also waits for a longer quiet (the game goes on adding them
	/// for a few seconds once it runs).
	///
	/// No speech of its own: each line is raised as an event.
	/// </summary>
	public sealed class NotificationAnnouncer {
		public const double QuietSeconds = 0.2;
		public const double QuietAfterLoadSeconds = 1.0;

		private readonly System.Func<double> _now;
		private readonly System.Func<bool> _settling;
		private readonly System.Func<IEnumerable<Notification>> _standing;
		private readonly System.Action<string, string, Notification> _raise;
		// The number standing of each title when it was last counted.
		private readonly Dictionary<string, int> _known = new Dictionary<string, int>();
		private bool _pending;
		private double _lastArrival;
		// The next count is the first since a load.
		private bool _afterLoad;

		/// <param name="now">A clock in seconds.</param>
		/// <param name="settling">Whether a loaded save is still settling.</param>
		/// <param name="standing">The notifications standing now.</param>
		/// <param name="raise">Announce one title: the title, the line, its first notification.</param>
		public NotificationAnnouncer(System.Func<double> now, System.Func<bool> settling, System.Func<IEnumerable<Notification>> standing,
			System.Action<string, string, Notification> raise) {
			_now = now;
			_settling = settling;
			_standing = standing;
			_raise = raise;
		}

		/// <summary>A notification has arrived.</summary>
		public void Arrived() {
			_pending = true;
			_lastArrival = _now();
		}

		/// <summary>Everything standing is news again: it is spoken at the next count
		/// (the mod switched back on).</summary>
		public void AnnounceAll() {
			_known.Clear();
			Arrived();
		}

		/// <summary>Count what stands as heard, without a word.</summary>
		public void Adopt() {
			_pending = false;
			Count(speak: false);
		}

		public void Tick() {
			if (_settling()) {
				// The quiet is counted from when the game runs.
				_afterLoad = true;
				_lastArrival = _now();
				return;
			}
			if (!_pending || _now() < _lastArrival + (_afterLoad ? QuietAfterLoadSeconds : QuietSeconds)) return;
			_pending = false;
			_afterLoad = false;
			Count(speak: true);
		}

		private void Count(bool speak) {
			var groups = NotificationGroups.ByTitle(_standing());
			var present = new HashSet<string>();
			foreach (var group in groups) {
				present.Add(group.Key);
				int count = group.Value.Count;
				_known.TryGetValue(group.Key, out int known);
				_known[group.Key] = count;
				if (!speak || count <= known) continue;
				string text = count > 1 ? string.Format(STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT, group.Key, count) : group.Key;
				_raise(group.Key, text, group.Value[0]);
			}
			var gone = new List<string>();
			foreach (string title in _known.Keys)
				if (!present.Contains(title)) gone.Add(title);
			foreach (string title in gone) _known.Remove(title);
		}
	}

	/// <summary>One title of notifications, announced. Dropped when the game has
	/// taken every notification of the title away again before it was spoken
	/// (<paramref name="stands"/> answers whether any still stands).</summary>
	public sealed class NotificationEvent: ModEvent {
		private readonly string _text;
		private readonly Notification _first;
		private readonly System.Func<bool> _stands;

		public NotificationEvent(string text, Notification first, System.Func<bool> stands) : base(GameEvents.Notification) {
			_text = text;
			_first = first;
			_stands = stands;
		}

		public override bool Visible => _stands();

		public override string GetMessage() => _text;

		public override EventPlace? Place => NotificationPlaces.Of(_first);
	}

	/// <summary>Where a notification is about, for the history and for the
	/// cursor when it is opened.</summary>
	internal static class NotificationPlaces {
		/// <summary>The cell of the notification's click focus, else of the object
		/// that raised it; null when neither is on a world (a message, a rocket in
		/// space).</summary>
		public static EventPlace? Of(Notification notification) {
			// An unset field is passed over before Unity's own null test, which
			// also answers for an object destroyed since it was set.
			var focus = notification.clickFocus;
			if (!ReferenceEquals(focus, null)) return focus != null ? At(focus.gameObject) : null;
			// A message notification's notifier is a piece of the interface, not a place.
			if (notification is MessageNotification) return null;
			var notifier = notification.Notifier;
			if (ReferenceEquals(notifier, null) || notifier == null) return null;
			return At(notifier.gameObject);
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
	public static class NotificationGroups {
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

		/// <summary>The groups of the game's panel, in the order of
		/// <see cref="ByTitle"/>.</summary>
		internal static List<Group> Read() {
			var groups = new List<Group>();
			var screen = NotificationScreen.Instance;
			if (screen == null) return groups;
			foreach (var title in ByTitle(screen.notifications)) {
				if (!screen.entriesByMessage.TryGetValue(title.Key, out var entry) || entry == null) continue;
				groups.Add(new Group(title.Key, entry));
			}
			return groups;
		}

		/// <summary>
		/// Notifications grouped by title, in a fixed order: by type as the game
		/// sorts them, then the title that has stood longest, then by title. The
		/// game's own panel order within one type is not fixed (its sort ties
		/// every notification, since their index is never counted up), and would
		/// reorder the menu from one opening to the next.
		/// </summary>
		public static List<KeyValuePair<string, List<Notification>>> ByTitle(IEnumerable<Notification> notifications) {
			var byTitle = new Dictionary<string, List<Notification>>();
			var order = new List<KeyValuePair<string, List<Notification>>>();
			foreach (var notification in notifications) {
				if (!byTitle.TryGetValue(notification.titleText, out var members)) {
					members = new List<Notification>();
					byTitle[notification.titleText] = members;
					order.Add(new KeyValuePair<string, List<Notification>>(notification.titleText, members));
				}
				members.Add(notification);
			}
			order.Sort((a, b) => {
				var x = a.Value[0];
				var y = b.Value[0];
				if (x.Type != y.Type) return x.Type.CompareTo(y.Type);
				int age = Oldest(a.Value).CompareTo(Oldest(b.Value));
				return age != 0 ? age : string.CompareOrdinal(a.Key, b.Key);
			});
			return order;
		}

		private static float Oldest(List<Notification> members) {
			float oldest = float.MaxValue;
			foreach (var member in members)
				if (member.Time < oldest) oldest = member.Time;
			return oldest;
		}

		/// <summary>One member's own tooltip. The game evaluates a group's tooltip
		/// with every member; automation notifiers carry the player's text only in
		/// their own, so each member is evaluated alone.</summary>
		public static string Tooltip(Notification notification) =>
			notification.ToolTip?.Invoke(new List<Notification> { notification }, notification.tooltipData);
	}
}
