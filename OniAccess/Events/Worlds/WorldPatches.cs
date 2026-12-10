using HarmonyLib;
using OniAccess.GameHelpers;

namespace OniAccess.Events.Worlds {
	/// <summary>
	/// The destination's name when the player switches worlds, on both public
	/// ActiveWorldStarWipe overloads (the world list, the game's world hotkeys,
	/// the starmap, a diagnostic or notification click). The postfix runs
	/// before the switch lands, so the name comes before the map core's cell
	/// readout, which waits for the camera to settle.
	///
	/// Nearly every switch answers the player's key or click, and is spoken as
	/// that answer. The game also switches by itself (a logic alarm's zoom, a
	/// teleporter, a collapsed tile's notification going away): then the name
	/// queues as any event does.
	/// </summary>
	[HarmonyPatch]
	internal static class CameraController_ActiveWorldStarWipe_Patch {
		[HarmonyPatch(typeof(CameraController), nameof(CameraController.ActiveWorldStarWipe), typeof(int), typeof(System.Action))]
		[HarmonyPostfix]
		private static void Plain(int id) => Announce(id);

		[HarmonyPatch(typeof(CameraController), nameof(CameraController.ActiveWorldStarWipe), typeof(int), typeof(UnityEngine.Vector3), typeof(float), typeof(System.Action))]
		[HarmonyPostfix]
		private static void Positioned(int id) => Announce(id);

		private static void Announce(int id) {
			if (ClusterManager.Instance.activeWorldId == id) return;
			var world = ClusterManager.Instance.GetWorld(id);
			string name = world.GetComponent<ClusterGridEntity>().Name;
			if (PlayerInput.JustActed) EventDispatcher.RaiseAsAnswer(GameEvents.WorldSwitched, name);
			else EventDispatcher.Raise(GameEvents.WorldSwitched, name);
		}
	}

	/// <summary>
	/// A world other than the active one whose diagnostics got worse (Spaced
	/// Out). The game checks every 4 seconds and flashes that world's row in its
	/// world selector. "{world}: {status}, {opinion}", or "{world}: {opinion}"
	/// when the world shows no status. The place is the world's origin, so the
	/// history can take the player there.
	/// </summary>
	[HarmonyPatch(typeof(WorldSelector), nameof(WorldSelector.TriggerVisualNotification))]
	internal static class WorldSelector_TriggerVisualNotification_Patch {
		private static void Postfix(int worldID, ColonyDiagnostic.DiagnosticResult.Opinion result) {
			var world = ClusterManager.Instance.GetWorld(worldID);
			string name = world.GetComponent<ClusterGridEntity>().Name;
			string opinion = DiagnosticOpinion.OpinionWord(result);
			string status = world.GetStatus();
			string line = string.IsNullOrEmpty(status)
				? string.Format(STRINGS.ONIACCESS.EVENTS.DIAGNOSTIC_LINE, name, opinion)
				: string.Format(STRINGS.ONIACCESS.EVENTS.WORLD_STATUS_LINE, name, status, opinion);
			EventDispatcher.Raise(GameEvents.WorldDiagnostic, line, WorldPlace.Of(world));
		}
	}

	/// <summary>
	/// A newly discovered world (Spaced Out only). SetDiscovered runs again on
	/// worlds already discovered: only the change from undiscovered counts.
	/// </summary>
	[HarmonyPatch(typeof(WorldContainer), nameof(WorldContainer.SetDiscovered))]
	internal static class WorldContainer_SetDiscovered_Patch {
		private static void Prefix(WorldContainer __instance, out bool __state) {
			__state = __instance.IsDiscovered;
		}

		private static void Postfix(WorldContainer __instance, bool __state) {
			if (__state || !DlcManager.FeatureClusterSpaceEnabled()) return;
			string name = __instance.GetComponent<ClusterGridEntity>().Name;
			EventDispatcher.Raise(GameEvents.WorldDiscovered,
				string.Format(STRINGS.ONIACCESS.WORLD_SELECTOR.DISCOVERED, name), WorldPlace.Of(__instance));
		}
	}

	/// <summary>Where an event about a whole world happened: the world, with no
	/// cell (<see cref="EventPlace.Cell"/> is <c>Grid.InvalidCell</c>). Going
	/// there is switching to the world, and the cursor lands where it lands when
	/// the player picks the world from the world list.</summary>
	internal static class WorldPlace {
		public static EventPlace Of(WorldContainer world) => new EventPlace(world.id, Grid.InvalidCell);

		public static bool IsWholeWorld(EventPlace place) => place.Cell == Grid.InvalidCell;
	}
}
