using HarmonyLib;
using UnityEngine.EventSystems;

namespace OniAccess.UI.Controls {
	// The game's hover sounds are silent while the mouse position is locked,
	// which it is whenever the mod's focus stands in for the mouse: on a menu's
	// focused control (FocusPointer) and on the map's cursor cell. The navigator
	// and the cursor play the one sound of a move themselves.

	[HarmonyPatch(typeof(KButton), nameof(KButton.OnPointerEnter),
		typeof(PointerEventData))]
	internal static class KButton_OnPointerEnter_Patch {
		static void Prefix(KButton __instance, out bool __state) {
			__state = __instance.soundPlayer.Enabled;
			if (KInputManager.isMousePosLocked)
				__instance.soundPlayer.Enabled = false;
		}

		static void Postfix(KButton __instance, bool __state) {
			__instance.soundPlayer.Enabled = __state;
		}
	}

	[HarmonyPatch(typeof(KToggle), nameof(KToggle.OnPointerEnter), new System.Type[0])]
	internal static class KToggle_OnPointerEnter_Patch {
		static void Prefix(KToggle __instance, out bool __state) {
			__state = __instance.soundPlayer.Enabled;
			if (KInputManager.isMousePosLocked)
				__instance.soundPlayer.Enabled = false;
		}

		static void Postfix(KToggle __instance, bool __state) {
			__instance.soundPlayer.Enabled = __state;
		}
	}

	[HarmonyPatch(typeof(KSelectable), nameof(KSelectable.Hover))]
	internal static class KSelectable_Hover_Patch {
		static void Prefix(ref bool playAudio) {
			if (KInputManager.isMousePosLocked)
				playAudio = false;
		}
	}

}
