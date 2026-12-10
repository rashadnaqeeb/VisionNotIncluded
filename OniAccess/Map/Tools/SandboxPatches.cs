using HarmonyLib;
using OniAccess.Events;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Tools {
	/// <summary>"sandbox tools on" and "sandbox tools off", as an event.</summary>
	internal static class SandboxToggle {
		public static EventDef Toggled { get; private set; }

		// True while the game's tool menu handles a key: its sandbox hotkey is
		// what turns sandbox mode on and off there, so the line answers that key.
		internal static bool InHotkey;

		internal static void RegisterEvent() {
			Toggled = EventRegistry.Register(new EventDef("sandbox_toggled", MapOverlay.Group, () => STRINGS.ONIACCESS.EVENTS.SANDBOX_TOGGLED));
		}

		internal static void Raise(bool on) {
			string line = on ? STRINGS.ONIACCESS.SANDBOX.TOOLS_ON : STRINGS.ONIACCESS.SANDBOX.TOOLS_OFF;
			if (InHotkey) EventDispatcher.RaiseAsAnswer(Toggled, line);
			else EventDispatcher.Raise(Toggled, line);
		}

		internal static void Reset() {
			Toggled = null;
			InHotkey = false;
		}
	}

	/// <summary>The game's sandbox hotkey and the top bar's sandbox button both
	/// set <c>Game.SandboxModeActive</c>.</summary>
	[HarmonyPatch(typeof(Game), nameof(Game.SandboxModeActive), MethodType.Setter)]
	internal static class Game_SandboxModeActive_Patch {
		private static void Postfix(Game __instance) => SandboxToggle.Raise(__instance.SandboxModeActive);
	}

	[HarmonyPatch(typeof(ToolMenu), nameof(ToolMenu.OnKeyDown))]
	internal static class ToolMenu_OnKeyDown_Patch {
		private static void Prefix() => SandboxToggle.InHotkey = true;

		private static void Finalizer() => SandboxToggle.InHotkey = false;
	}
}
