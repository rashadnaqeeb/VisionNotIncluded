using OniAccess.Map.Cursor;
using UnityEngine;

namespace OniAccess.Audio {
	/// <summary>
	/// Sounds the moment an Auto-Sweeper under the tile cursor closes its claw
	/// on something.
	///
	/// The arm swings all cycle and none of that motion reaches the player, so
	/// a sweeper that has just taken an item reads exactly like one that has
	/// been idle for hours. The earcon marks the one moment that changes: from
	/// here the info key has something to report about what is in the claw.
	/// Only pickups fire it: deliveries and empty swings stay silent, so the
	/// sound always means the same thing.
	/// </summary>
	public static class SweeperPickupEarcon {
		private const string ClipName = "auto-sweeper";

		/// <summary>
		/// An Auto-Sweeper completed a pickup. Called for every sweeper in the
		/// colony, inside the game's pickup; the setting and the grid lookup
		/// turn away all but the arm under the cursor.
		/// </summary>
		public static void OnPickup(GameObject sweeper) {
			if (!AudioSettings.SweeperPickup.On || !TileCursor.Active) return;
			// A sweeper claims every cell it covers on the building layer, so
			// this matches wherever along the arm the cursor sits.
			if (Grid.Objects[TileCursor.Cell, (int)ObjectLayer.Building] != sweeper) return;
			EarconScheduler.PlayOneShot(ClipName, AudioSettings.SweeperPickup.Volume);
		}
	}
}
