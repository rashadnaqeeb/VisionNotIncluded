using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.UI;
using OniAccess.UI.Graph;
using KeyCode = UnityEngine.KeyCode;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Events.Notifications {
	/// <summary>
	/// The notification menu: Shift+N on the map, and its open state. Nothing
	/// in the game says the menu is open; it lists what the game's notification
	/// panel shows.
	/// </summary>
	internal static class NotificationMenu {
		/// <summary>The menu's own key: Delete dismisses the group under focus.</summary>
		public static readonly InputCategory Keys = new InputCategory("notifications", () => STRINGS.ONIACCESS.NOTIFICATIONS.MENU_TITLE, inMenus: true).LiveWith(InputCategory.UI);

		internal const string DismissKey = "notifications.dismiss";

		internal static bool IsOpen { get; private set; }

		internal static void RegisterInput() {
			// Takes the game's Sandbox Sprinkle (sandbox only) on the map.
			InputManager.Register("map.notifications", () => STRINGS.ONIACCESS.NOTIFICATIONS.OPEN_MENU_HELP, MapInput.Category, Open)
				.AddBinding(KeyCode.N, shift: true);
			InputManager.Register(DismissKey, () => STRINGS.ONIACCESS.NOTIFICATIONS.DISMISS_HELP, Keys, () => {
				if (!Navigation.RunKey(DismissKey)) MapInput.Refuse(STRINGS.ONIACCESS.NOTIFICATIONS.CANNOT_DISMISS);
			}).AddBinding(KeyCode.Delete);
		}

		internal static void RegisterScreens() => ScreenManager.Register(new NotificationMenuScreen());

		private static void Open() {
			if (NotificationGroups.Read().Count == 0) {
				MapInput.Refuse(STRINGS.ONIACCESS.NOTIFICATIONS.EMPTY);
				return;
			}
			IsOpen = true;
			MapInput.PlaySound("HUD_Click_Open");
		}

		internal static void Close() {
			IsOpen = false;
			MapInput.PlaySound("HUD_Click_Close");
		}

		/// <summary>The menu closes to open a notification: what follows is the answer.</summary>
		internal static void CloseQuietly() => IsOpen = false;

		/// <summary>The menu left the screen stack, closed or because the game
		/// went away under it.</summary>
		internal static void Closed() => IsOpen = false;
	}

	/// <summary>
	/// One line per title group, in a fixed order. A group of one is its
	/// title, with the notification's own tooltip; Enter opens it. A group of
	/// several is "{title} x{count}" and opens into its members, each named by
	/// what raised it and where, with its own tooltip. Delete dismisses a whole
	/// group with the game's dismiss button, where the game shows one.
	/// </summary>
	internal sealed class NotificationMenuScreen: Screen {
		private static readonly InputCategory[] Categories = { NotificationMenu.Keys, InputCategory.UI };

		public override string Key => "Notifications";
		public override string ScreenName => STRINGS.ONIACCESS.NOTIFICATIONS.MENU_TITLE;
		public override int Layer => Layers.Mod;
		public override bool IsPlayerWindow => true;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;

		public override bool IsActive() => NotificationMenu.IsOpen && TileCursor.GameReady && NotificationScreen.Instance != null;

		public override void OnPop() => NotificationMenu.Closed();

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, NotificationMenu.Close);
		}

		public override void Build(GraphBuilder b) {
			var groups = NotificationGroups.Read();
			// Every notification went while the menu was open.
			if (groups.Count == 0) {
				b.AddItem(ControlId.Structural("empty"), GraphNodes.Text(() => STRINGS.ONIACCESS.NOTIFICATIONS.EMPTY));
				return;
			}
			foreach (var group in groups) {
				// Focus follows the game's entry for the title.
				var id = ControlId.ForObject(group.Entry.label);
				if (group.Members.Count == 1) {
					var only = group.Members[0];
					b.AddItem(id, GraphNodes.Button(() => group.Title, () => Open(group))
						.WithTooltip(() => NotificationGroups.Tooltip(only))
						.On(NotificationMenu.DismissKey, () => Dismiss(group), () => _dismissAnswer));
					continue;
				}
				b.BeginGroup(id, GraphNodes.Group(() => string.Format(STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT, group.Title, group.Members.Count))
					.On(NotificationMenu.DismissKey, () => Dismiss(group), () => _dismissAnswer));
				var members = group.Members;
				for (int i = 0; i < members.Count; i++) {
					var member = members[i];
					int number = i + 1;
					b.AddItem(ControlId.ForObject(member), GraphNodes.Button(() => MemberLabel(group.Title, member, number), () => OpenOne(member))
						.WithTooltip(() => NotificationGroups.Tooltip(member)));
				}
				b.EndGroup();
			}
		}

		// What Delete said, read once by the navigator after the key ran.
		private string _dismissAnswer;

		private void Dismiss(NotificationGroups.Group group) {
			if (NotificationActivator.Dismiss(group)) {
				_dismissAnswer = STRINGS.ONIACCESS.NOTIFICATIONS.DISMISSED;
			} else {
				UI.Controls.Press.Refused();
				_dismissAnswer = STRINGS.ONIACCESS.NOTIFICATIONS.CANNOT_DISMISS;
			}
		}

		private static void Open(NotificationGroups.Group group) {
			NotificationMenu.CloseQuietly();
			NotificationActivator.OpenGroup(group);
		}

		private static void OpenOne(Notification notification) {
			NotificationMenu.CloseQuietly();
			NotificationActivator.OpenOne(notification);
		}

		// A message is named by its own title: its notifier is a piece of the
		// interface. Anything else by what raised it, without the game's leading
		// bullet, and where that is; or by the group's title and its number.
		private static string MemberLabel(string title, Notification notification, int number) {
			if (notification is MessageNotification message) return message.message.GetTitle();
			string name = notification.NotifierName;
			if (name != null && name.StartsWith("• ")) name = name.Substring(2);
			if (string.IsNullOrEmpty(name)) return string.Format(STRINGS.ONIACCESS.NOTIFICATIONS.NUMBERED_ENTRY, title, number);
			if (notification.Notifier == null) return name;
			return name + ", " + GameHelpers.GridCoordinates.Format(Grid.PosToCell(notification.Notifier.transform.GetPosition()));
		}
	}
}
