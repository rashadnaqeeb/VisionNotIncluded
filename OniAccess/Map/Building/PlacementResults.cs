using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace OniAccess.Map.Building {
	/// <summary>
	/// What the game built in answer to one of the mod's clicks, read from the
	/// build tools themselves: the build tool hands every placement's result
	/// to <c>PostProcessBuild</c> (the built object, or null when nothing was
	/// placed), and the utility tools lay their whole path in <c>BuildPath</c>.
	/// The mod's click runs the tool synchronously, so the result is in by the
	/// time the click returns. Nothing is recorded outside a click of the mod.
	/// </summary>
	internal static class PlacementResults {
		/// <summary>Whether one of the mod's clicks is being answered now.</summary>
		internal static bool Listening { get; private set; }

		/// <summary>Placements the game made during the click.</summary>
		internal static int Built { get; private set; }

		/// <summary>Whether the game had the materials for what it placed, by
		/// its own test (the test that decides its "no material" pop-up).</summary>
		internal static bool MaterialsAvailable { get; private set; } = true;

		/// <summary>Start listening for the result of one click.</summary>
		internal static void Begin() {
			Listening = true;
			Built = 0;
			MaterialsAvailable = true;
		}

		internal static void End() => Listening = false;

		internal static void Reset() {
			Listening = false;
			Built = 0;
			MaterialsAvailable = true;
		}

		// The game's own test, the one PostProcessBuild and BuildPath make
		// before they show "no material".
		private static bool HaveMaterials(BuildingDef def, IList<Tag> elements) =>
			def.MaterialsAvailable(elements, ClusterManager.Instance.activeWorld)
				|| DebugHandler.InstantBuildMode || Game.Instance.SandboxModeActive;

		internal static void RecordBuild(BuildTool tool, GameObject builtItem) {
			if (!Listening || builtItem == null) return;
			Built++;
			if (!HaveMaterials(tool.def, tool.selectedElements)) MaterialsAvailable = false;
		}

		/// <summary>Sandbox or debug instant build replacing a solid tile: the
		/// game builds once the old tile is gone, after the click returns.</summary>
		internal static void RecordDeferredBuild() {
			if (Listening) Built++;
		}

		internal static void RecordPath(BaseUtilityBuildTool tool, int laid) {
			if (!Listening) return;
			Built += laid;
			if (laid > 0 && !HaveMaterials(tool.def, tool.selectedElements)) MaterialsAvailable = false;
		}
	}

	/// <summary>The build tool's result for one placement: the object it
	/// built, or null.</summary>
	[HarmonyPatch(typeof(BuildTool), nameof(BuildTool.PostProcessBuild))]
	internal static class BuildTool_PostProcessBuild_Patch {
		private static void Prefix(BuildTool __instance, GameObject builtItem) =>
			PlacementResults.RecordBuild(__instance, builtItem);
	}

	/// <summary>Instant build replacing a tile that holds a cell of the
	/// simulation: the game destroys it and builds in its callback, so
	/// <c>PostProcessBuild</c> first sees null.</summary>
	[HarmonyPatch(typeof(BuildTool), nameof(BuildTool.InstantBuildReplace))]
	internal static class BuildTool_InstantBuildReplace_Patch {
		private static void Postfix(GameObject __result, GameObject tile) {
			if (__result == null && tile.GetComponent<SimCellOccupier>() != null)
				PlacementResults.RecordDeferredBuild();
		}
	}

	/// <summary>
	/// A utility tool laying its path. A cell counts as laid when the line or
	/// replacement layer holds a new object afterwards; a cell that already
	/// held a line is only reconnected by the game.
	/// </summary>
	[HarmonyPatch(typeof(BaseUtilityBuildTool), nameof(BaseUtilityBuildTool.BuildPath))]
	internal static class BaseUtilityBuildTool_BuildPath_Patch {
		private static void Prefix(BaseUtilityBuildTool __instance, out List<KeyValuePair<int, GameObject[]>> __state) {
			__state = null;
			if (!PlacementResults.Listening) return;
			var def = __instance.def;
			__state = new List<KeyValuePair<int, GameObject[]>>();
			foreach (var node in __instance.path)
				__state.Add(new KeyValuePair<int, GameObject[]>(node.cell, Layers(def, node.cell)));
		}

		private static void Postfix(BaseUtilityBuildTool __instance, List<KeyValuePair<int, GameObject[]>> __state) {
			if (__state == null) return;
			var def = __instance.def;
			int laid = 0;
			foreach (var before in __state) {
				var after = Layers(def, before.Key);
				for (int i = 0; i < after.Length; i++)
					if (after[i] != null && after[i] != before.Value[i]) {
						laid++;
						break;
					}
			}
			PlacementResults.RecordPath(__instance, laid);
		}

		private static GameObject[] Layers(BuildingDef def, int cell) => new[] {
			Grid.Objects[cell, (int)def.ObjectLayer],
			Grid.Objects[cell, (int)def.TileLayer],
			def.ReplacementLayer != ObjectLayer.NumLayers ? Grid.Objects[cell, (int)def.ReplacementLayer] : null,
		};
	}

	/// <summary>
	/// A building tool coming on or going off. The game switches the overlay
	/// inside this call (a building's own view on the way in, the default
	/// view on the way out), before the mode can say the building or
	/// "canceled"; the overlay's name is queued behind that line.
	/// </summary>
	[HarmonyPatch(typeof(PlayerController), nameof(PlayerController.ActivateTool))]
	internal static class PlayerController_ActivateTool_Patch {
		private static void Prefix(PlayerController __instance, InterfaceTool tool) {
			if (!ModToggle.IsEnabled || __instance.activeTool == tool) return;
			if (Placement.IsBuildingTool(__instance.activeTool) != Placement.IsBuildingTool(tool))
				OniAccess.Map.Cursor.MapOverlay.QueueNext();
		}
	}
}
