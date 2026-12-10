using HarmonyLib;

namespace OniAccess.Map.Building {
	/// <summary>
	/// The game's tutorials open a build category on the plan screen
	/// (<c>Tutorial</c> calls <c>OpenCategoryByName</c> for plumbing, food,
	/// medicine and oxygen). The player gets the action menu on that category
	/// instead; the game's category panel stays shut. The game's copy-building
	/// key opens a category on its way to the building and keeps its call.
	/// </summary>
	[HarmonyPatch(typeof(PlanScreen), nameof(PlanScreen.OpenCategoryByName))]
	internal static class PlanScreen_OpenCategoryByName_Patch {
		private static bool Prefix(string category) {
			if (!ModToggle.IsEnabled || PlanScreen_CopyBuildingOrder_Patch.Running) return true;
			ActionMenu.OpenOn(new HashedString(category));
			return false;
		}
	}

	/// <summary>Marks the copy-building key's own trip through the plan
	/// screen. Placement itself follows the game's tool, whichever way it came on.</summary>
	[HarmonyPatch(typeof(PlanScreen), nameof(PlanScreen.CopyBuildingOrder), typeof(BuildingDef), typeof(string))]
	internal static class PlanScreen_CopyBuildingOrder_Patch {
		internal static bool Running { get; private set; }

		private static void Prefix() => Running = true;

		private static void Finalizer() => Running = false;
	}
}
