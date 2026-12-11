using HarmonyLib;
using OniAccess.Map.Cursor;
using OniAccess.Screens.Details;
using OniAccess.Speech;
using OniAccess.UI.Controls;
using OniAccess.Util;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// Destination mode: a side screen's Change destination (Select
	/// Destination, the flight utility's Select Target) calls the game's
	/// <c>ShowInSelectDestinationMode</c>, which opens the map if it is closed
	/// (and then closes it again after the pick) and asks for a hex.
	///
	/// Enter clicks the game's hex, so the pick is the game's own
	/// <c>SelectHex</c>; before that the path is asked of the game, so a pick
	/// the game will refuse says the game's reason. Escape is the game's, which
	/// cancels the mode, or closes the map when it opened it.
	///
	/// When the map was opened for the pick from the colony, opening it
	/// deselected the thing whose side screen was pressed, and closing it
	/// leaves nothing selected. The thing is selected again then, so the
	/// details screen comes back on the line the player pressed.
	/// </summary>
	internal static class DestinationMode {
		private static bool _active, _announced, _picked;

		/// <summary>From the patch: the mode is about to begin.</summary>
		internal static void Starting(ClusterMapScreen map) {
			// The details screen keeps its place through the craft the game selects
			// for the pick, and the thing is selected again when the map closes.
			if (!map.IsScreenActive()) DetailsReturn.ReselectWhen(() => map != null && map.IsScreenActive());
			_announced = false;
			_picked = false;
		}

		/// <summary>Whether "select destination" is still to be said for this
		/// mode; answering true says it is now.</summary>
		internal static bool Announce() {
			if (_announced) return false;
			_announced = true;
			return true;
		}

		internal static void Pick(ClusterMapScreen map, AxialI location) {
			var path = ClusterGrid.Instance.GetPath(map.m_selectedHex.location, location, map.m_destinationSelector, out string reason);
			if (path == null) {
				MapInput.Refuse(string.IsNullOrEmpty(reason) ? (string)STRINGS.ONIACCESS.CLUSTER_MAP.NO_PATH : reason);
				return;
			}
			string line = Counted.Of(path.Count, STRINGS.ONIACCESS.CLUSTER_MAP.DESTINATION_SET_ONE, STRINGS.ONIACCESS.CLUSTER_MAP.DESTINATION_SET);
			// The game takes a destination beyond the rocket's range and warns of it.
			var range = map.m_selectedEntity != null ? map.m_selectedEntity.GetComponent<IClusterRange>() : null;
			if (range != null && path.Count > range.GetRangeInTiles())
				line += ", " + GameUtil.SafeStringFormat(STRINGS.UI.CLUSTERMAP.TOOLTIP_INVALID_DESTINATION_OUT_OF_RANGE,
					range.GetRangeInTiles(), range.GetMaxRangeInTiles());
			_picked = true;
			Press.Click(map.GetClusterMapHexAtLocation(location));
			if (map.IsScreenActive() && ClusterMapView.InDestinationMode(map)) {
				_picked = false;
				Log.Error("ClusterMap: the game kept destination mode after a pick it had a path for, at " + location);
				return;
			}
			Tts.Speak(line, SpeechKind.KeyAnswer);
		}

		internal static void Tick(ClusterMapScreen map, bool showing) {
			bool active = showing && ClusterMapView.InDestinationMode(map);
			if (active == _active) return;
			_active = active;
			if (active) return;
			// The mode ended without a pick: the game's Escape, or the thing was deselected.
			if (!_picked) Tts.Speak(STRINGS.ONIACCESS.CLUSTER_MAP.DESTINATION_CANCELLED, SpeechKind.KeyAnswer);
			_picked = false;
			_announced = false;
			// The mode ended and the map stays: closing it later is the player's own doing.
			if (showing) DetailsReturn.CancelReselect();
		}
	}

	[HarmonyPatch(typeof(ClusterMapScreen), nameof(ClusterMapScreen.ShowInSelectDestinationMode))]
	internal static class ClusterMapScreen_ShowInSelectDestinationMode_Patch {
		private static void Prefix(ClusterMapScreen __instance) => DestinationMode.Starting(__instance);
	}
}
