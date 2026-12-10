using System.Collections.Generic;
using OniAccess.Map.Cursor;
using OniAccess.UI.Controls;
using OniAccess.Util;
using UnityEngine.UI;

namespace OniAccess.Events.Notifications {
	/// <summary>
	/// Opening a notification from the notification menu, and dismissing its
	/// group.
	///
	/// A group of one is opened by a click on its entry's own button in the
	/// game's notification panel: the game's sound and everything the game
	/// does come along. One notification out of a group cannot be: the entry's
	/// button opens its members in turn. That one is opened by doing what the
	/// game's click does (<c>NotificationScreen.OnClick</c>) for that member
	/// alone, with the game's own <c>NotificationScreen.ShowMessage</c> for a
	/// message. This is the allowed direct call "opening one notification out
	/// of a group".
	///
	/// Either way the tile cursor goes where the camera is sent, across worlds
	/// too, and Backspace returns.
	/// </summary>
	internal static class NotificationActivator {
		// The Demolior notification of the Prehistoric Planet pack: a Custom
		// notification with no click focus.
		private const string LargeImpactId = LargeImpactorNotificationMonitor.NOTIFICATION_PREFAB_ID;

		/// <summary>Open a group of one with its entry's button.</summary>
		internal static void OpenGroup(NotificationGroups.Group group) {
			var notification = group.Members[0];
			if (notification.customNotificationID == LargeImpactId) {
				OpenLargeImpact(notification);
				return;
			}
			var jump = Prepare(notification);
			if (!Press.Click(group.Refs.GetReference<Button>("MainButton")))
				Log.Error("Notifications: the game's entry for '" + group.Title + "' could not be clicked");
			Land(jump);
		}

		/// <summary>Open one member of a group, as the game's click does for one
		/// notification (<c>NotificationScreen.OnClick</c>).</summary>
		internal static void OpenOne(Notification notification) {
			if (notification.customNotificationID == LargeImpactId) {
				OpenLargeImpact(notification);
				return;
			}
			var screen = NotificationScreen.Instance;
			KMonoBehaviour.PlaySound(GlobalAssets.GetSound("HUD_Click_Open"));
			var jump = Prepare(notification);
			if (notification.customClickCallback != null) {
				notification.customClickCallback(notification.customClickData);
			} else {
				if (notification.clickFocus != null) {
					var focus = notification.clickFocus;
					var position = focus.GetPosition();
					position.z = -40f;
					var clusterEntity = focus.GetComponent<ClusterGridEntity>();
					var selectable = focus.GetComponent<KSelectable>();
					bool inSpace = DlcManager.FeatureClusterSpaceEnabled() && clusterEntity != null && clusterEntity.IsVisible;
					int worldId = focus.gameObject.GetMyWorldId();
					if (worldId != -1) {
						GameUtil.FocusCameraOnWorld(worldId, position);
					} else if (inSpace) {
						ManagementMenu.Instance.OpenClusterMap();
						ClusterMapScreen.Instance.SetTargetFocusPosition(clusterEntity.Location);
					}
					if (selectable != null) {
						if (inSpace) ClusterMapSelectTool.Instance.Select(selectable);
						else SelectTool.Instance.Select(selectable);
					}
				} else if (notification.Notifier != null) {
					SelectTool.Instance.Select(notification.Notifier.GetComponent<KSelectable>());
				}
				if (notification.Type == NotificationType.Messages)
					screen.ShowMessage((MessageNotification)notification);
			}
			if (notification.clearOnClick) notification.Clear();
			Land(jump);
		}

		/// <summary>The game's dismiss button on the group's entry, which clears
		/// every member of the group. False when the game shows none for it.</summary>
		internal static bool Dismiss(NotificationGroups.Group group) {
			var button = group.Refs.GetReference<Button>("DismissButton");
			if (!Press.Shown(button)) return false;
			if (!Press.Click(button))
				Log.Error("Notifications: the game's dismiss button for '" + group.Title + "' could not be clicked");
			return true;
		}

		// ---- the cursor ----

		private readonly struct Jump {
			public readonly int WorldId;
			public readonly int Cell;
			public Jump(int worldId, int cell) { WorldId = worldId; Cell = cell; }
			public bool Any => Cell != Grid.InvalidCell;
		}

		// Before the click: where the camera will be sent, and, for another
		// world, the cell parked for when the switch lands. Also the
		// achievements a message is about to show, before opening it clears them.
		private static Jump Prepare(Notification notification) {
			if (notification.customClickCallback != null) return None;
			UnityEngine.Transform focus = notification.clickFocus;
			if (notification is MessageNotification message) {
				if (message.message is AchievementEarnedMessage) AnnounceAchievements();
				// A message with a place of its own sends the camera there when opened.
				if (message.message is GenericMessage generic) {
					var target = generic.clickFocus.Get();
					if (target != null) focus = target.transform;
				}
			}
			if (focus == null) return None;
			int worldId = focus.gameObject.GetMyWorldId();
			if (worldId == -1) return None;
			var jump = new Jump(worldId, Grid.PosToCell(focus.GetPosition()));
			if (worldId != ClusterManager.Instance.activeWorldId)
				TileCursor.SetPendingJump(worldId, jump.Cell, MoveCause.FromScreen);
			return jump;
		}

		private static readonly Jump None = new Jump(-1, Grid.InvalidCell);

		// After the click: on this world the cursor goes there now, ending the
		// camera's pan; on another the switch takes it there.
		private static void Land(Jump jump) {
			if (!jump.Any || jump.WorldId != ClusterManager.Instance.activeWorldId) return;
			ReturnPoint.Arm(TileCursor.Cell);
			TileCursor.JumpTo(jump.Cell, MoveCause.FromScreen);
		}

		// The Demolior notification has no click focus, and the game's click
		// only selects the impactor. The player is taken to the sky above its
		// landing zone instead: GameUtil.FocusCamera stands in for the camera
		// focus the notification does not have.
		private static void OpenLargeImpact(Notification notification) {
			KMonoBehaviour.PlaySound(GlobalAssets.GetSound("HUD_Click_Open"));
			var eventInstance = GameplayEventManager.Instance.GetGameplayEventInstance(Db.Get().GameplayEvents.LargeImpactor.Id);
			var smi = (LargeImpactorEvent.StatesInstance)eventInstance.smi;
			var stamp = smi.impactorInstance.GetComponent<LargeImpactorCrashStamp>();
			int cell = Grid.XYToCell(stamp.stampLocation.x, stamp.stampLocation.y);
			int sky = Grid.FindMidSkyCellAlignedWithCellInWorld(cell, eventInstance.worldId);
			if (eventInstance.worldId != ClusterManager.Instance.activeWorldId)
				TileCursor.SetPendingJump(eventInstance.worldId, sky, MoveCause.FromScreen);
			GameUtil.FocusCamera(sky);
			Land(new Jump(eventInstance.worldId, sky));
			if (notification.clearOnClick) notification.Clear();
		}

		// ---- achievements ----

		// An achievement message opens the colony summary, which shows the
		// achievements just earned. Their names are said as events.
		// S5: hand the ids to the colony summary's achievement reader instead, once it exists.
		private static void AnnounceAchievements() {
			var tracker = SaveGame.Instance.ColonyAchievementTracker;
			var ids = new List<string>(tracker.achievementsToDisplay);
			foreach (string id in ids)
				EventDispatcher.Raise(GameEvents.AchievementEarned,
					string.Format(STRINGS.ONIACCESS.NOTIFICATIONS.ACHIEVEMENT_EARNED, Db.Get().ColonyAchievements.Get(id).Name));
		}
	}
}
