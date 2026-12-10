using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// Silences the game's confirm sound while the tool mode submits every
	/// rectangle but the last, so a confirm of several rectangles plays the
	/// sound once. <c>DragTool.OnLeftClickUp</c> plays
	/// <c>GetConfirmSound()</c>; a null name plays nothing
	/// (<c>GlobalAssets.GetSound</c> answers null for it).
	/// </summary>
	[HarmonyPatch]
	internal static class DragTool_GetConfirmSound_Patch {
		/// <summary>True while the mode submits a rectangle that is not the last.</summary>
		internal static bool Suppress;

		// The base method and every override: patching the base alone leaves the
		// cancel, deconstruct and disconnect tools' own sounds playing.
		private static IEnumerable<MethodBase> TargetMethods() {
			yield return AccessTools.Method(typeof(DragTool), nameof(DragTool.GetConfirmSound));
			yield return AccessTools.Method(typeof(CancelTool), nameof(CancelTool.GetConfirmSound));
			yield return AccessTools.Method(typeof(DeconstructTool), nameof(DeconstructTool.GetConfirmSound));
			yield return AccessTools.Method(typeof(DisconnectTool), nameof(DisconnectTool.GetConfirmSound));
		}

		private static bool Prefix(ref string __result) {
			if (!Suppress) return true;
			__result = null;
			return false;
		}
	}

	internal static class DragToolPatches {
		internal static bool SuppressConfirmSound {
			get => DragTool_GetConfirmSound_Patch.Suppress;
			set => DragTool_GetConfirmSound_Patch.Suppress = value;
		}
	}
}
