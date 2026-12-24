using HarmonyLib;
using OniAccess.Handlers.Notifications;

namespace OniAccess.Patches {
	/// <summary>
	/// Another mod's prefix can keep a notification off the list by skipping the
	/// original, and this postfix runs regardless, so it checks that the list
	/// really took the notification.
	/// </summary>
	[HarmonyPatch(typeof(NotificationScreen), nameof(NotificationScreen.AddNotification))]
	internal static class NotificationScreen_AddNotification_Patch {
		private static void Postfix(NotificationScreen __instance, Notification notification) {
			if (__instance.notifications.Contains(notification))
				NotificationTracker.NotifyShown(notification);
		}
	}

	[HarmonyPatch(typeof(NotificationScreen), nameof(NotificationScreen.RemoveNotification))]
	internal static class NotificationScreen_RemoveNotification_Patch {
		private static void Postfix(Notification notification) {
			NotificationTracker.NotifyRemoved(notification);
		}
	}
}
