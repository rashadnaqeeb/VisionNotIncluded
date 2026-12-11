using System;
using OniAccess.Audio;
using OniAccess.Events;
using OniAccess.Map.Cursor.Tooltip;
using OniAccess.Screens.Details;
using OniAccess.Settings;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Map.Extras.Sweeper {
	/// <summary>
	/// The Auto-Sweeper's entry points: the activity event and its setting, the arm's line at
	/// the front of the I key, the In Range section of the details screen's
	/// Properties tab, and the pickup hook the sound area listens to.
	/// Called from the map extras registration.
	/// </summary>
	public static class Sweepers {
		/// <summary>A pickup or a delivery of the Auto-Sweeper open in the
		/// details screen. Gated while a save settles, as 1.8.2: the game replays
		/// its sweepers' state then.</summary>
		public static readonly EventDef Activity = new EventDef("sweeper_activity", gatedAtLoad: true);

		private static BoolSetting _activityReadout;

		/// <summary>The "Auto-Sweeper activity readout" setting.</summary>
		public static bool ActivityReadout => _activityReadout.Value;

		/// <summary>
		/// An Auto-Sweeper's arm has just closed its claw on something: raised
		/// from the prefix on <c>Pickupable.OnCompleteWork</c>, before the item
		/// moves into the arm, for every sweeper in the colony. The argument is
		/// the sweeper. Not raised while a save loads or settles, or while the
		/// mod is off. A subscriber runs inside the game's pickup: one that
		/// throws is logged and the pickup goes on.
		/// </summary>
		public static event System.Action<GameObject> PickupCompleted;

		internal static void RegisterSettings() {
			// Before the pickup earcon and after the follow earcon, as in 1.8.2.
			_activityReadout = new BoolSetting("sweeper_activity_readout", STRINGS.ONIACCESS.CONFIG.SWEEPER_ACTIVITY_READOUT, true) { SortPriority = 1 };
			ModSettingsRegistry.EnsureCategory(AudioSettings.MiscCategory, STRINGS.ONIACCESS.CONFIG.SECTION_MISC).Add(_activityReadout);
		}

		internal static void RegisterScreens() {
			PropertiesSections.Register(SweeperRangeSection.Declare);
		}

		internal static void Start() {
			TooltipKey.Lead = Lead;
		}

		internal static void Dispose() {
			TooltipKey.Lead = null;
			PickupCompleted = null;
			_activityReadout = null;
		}

		/// <summary>
		/// The arm's state leads the I key's summary only when the summary is
		/// the sweeper's own block, or when nothing was captured at all. Most
		/// overlays answer with their own readout instead, and fronting that
		/// with the arm would answer a question the player did not ask.
		/// </summary>
		private static string Lead(int cell, GameObject described, bool captured) {
			try {
				if (!captured) return SweeperActivity.DescribeAtCell(cell);
				return described != null ? SweeperActivity.DescribeState(described) : null;
			} catch (Exception ex) {
				// The I key goes on without the arm's line.
				Log.Error("Auto-Sweeper arm state could not be read: " + ex);
				return null;
			}
		}

		internal static void RaisePickupCompleted(GameObject worker) {
			var handlers = PickupCompleted;
			if (handlers == null) return;
			if (EventDispatcher.Loading() || EventDispatcher.Settling()) return;
			if (worker.GetComponent<SolidTransferArm>() == null) return;
			foreach (System.Action<GameObject> handler in handlers.GetInvocationList()) {
				try {
					handler(worker);
				} catch (Exception ex) {
					Log.Error("Auto-Sweeper pickup listener failed: " + ex);
				}
			}
		}
	}
}
