using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace OniAccess.Handlers.Tools {
	/// <summary>
	/// Describes the drag tool of the Suppress Notifications mod (Steam Workshop
	/// 1832319118), which copies suppression from one critter, plant, duplicant
	/// or geyser to others. Its buildings use the game's own CopySettingsTool.
	/// </summary>
	internal static class SuppressNotificationsCopyTool {
		private const string TypeName = "SuppressNotifications.CopyEntitySettingsTool";

		internal static bool Matches(InterfaceTool tool) =>
			tool.GetType().FullName == TypeName;

		internal static ModToolInfo BuildInfo(InterfaceTool tool) {
			var source = Source(tool);
			string label = source == null
				? (string)STRINGS.UI.USERMENUACTIONS.COPY_BUILDING_SETTINGS.NAME
				: string.Format((string)STRINGS.ONIACCESS.TOOLS.COPY_SETTINGS_ACTIVATION,
					source.GetComponent<KSelectable>().GetName());
			return new ModToolInfo("CopyEntitySettingsTool", label, tool.GetType(),
				false, false, false, false, "Tile_Drag", "Tile_Confirm",
				"{0} {2}, " + (string)STRINGS.UI.COPIED_SETTINGS, null) {
				CountTargetsInCells = cells => CountTargets(Source(tool), cells)
			};
		}

		private static GameObject Source(InterfaceTool tool) =>
			Traverse.Create(tool).Field<GameObject>("sourceGameObject").Value;

		/// <summary>
		/// Mirrors the tool's OnDragComplete: everything of the source's kind
		/// (any critter for a critter) standing in the cells. The source counts
		/// as no target, since copying onto itself changes nothing.
		/// </summary>
		private static int CountTargets(GameObject source, HashSet<int> cells) {
			if (source == null) return 0;
			if (source.GetComponent<CreatureBrain>() != null)
				return Count<CreatureBrain>(Components.Brains, source, cells);
			if (source.GetComponent<Uprootable>() != null)
				return Count<Uprootable>(Components.Uprootables, source, cells);
			if (source.GetComponent<MinionIdentity>() != null)
				return Count<MinionIdentity>(Components.MinionIdentities, source, cells);
			if (source.GetComponent<Geyser>() != null)
				return Count<Geyser>(Components.Geysers.GetItems(source.GetMyWorldId()),
					source, cells);
			return 0;
		}

		private static int Count<T>(IEnumerable things, GameObject source,
				HashSet<int> cells) where T : KMonoBehaviour {
			int count = 0;
			foreach (var thing in things) {
				if (thing is T match && match.gameObject != source
						&& !match.HasTag(GameTags.Dead)
						&& cells.Contains(Grid.PosToCell(match)))
					count++;
			}
			return count;
		}
	}
}
