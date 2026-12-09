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
		static void Prefix(ButtonSoundPlayer ___soundPlayer, out bool __state) {
			__state = ___soundPlayer.Enabled;
			if (KInputManager.isMousePosLocked)
				___soundPlayer.Enabled = false;
		}

		static void Postfix(ButtonSoundPlayer ___soundPlayer, bool __state) {
			___soundPlayer.Enabled = __state;
		}
	}

	[HarmonyPatch(typeof(KToggle), "OnPointerEnter", new System.Type[0])]
	internal static class KToggle_OnPointerEnter_Patch {
		static void Prefix(ToggleSoundPlayer ___soundPlayer, out bool __state) {
			__state = ___soundPlayer.Enabled;
			if (KInputManager.isMousePosLocked)
				___soundPlayer.Enabled = false;
		}

		static void Postfix(ToggleSoundPlayer ___soundPlayer, bool __state) {
			___soundPlayer.Enabled = __state;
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
