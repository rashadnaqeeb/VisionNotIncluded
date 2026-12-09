using HarmonyLib;

namespace OniAccess.Input {
	/// <summary>
	/// The game's input system has started: put the mod's router into its input
	/// tree. A module loaded later (a reload) registers the router itself.
	/// </summary>
	[HarmonyPatch(typeof(InputInit), nameof(InputInit.Awake))]
	internal static class InputInit_Awake_Patch {
		private static void Postfix() => ModInputRouter.Register();
	}
}
