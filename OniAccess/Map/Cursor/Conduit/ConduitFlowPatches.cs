using HarmonyLib;

namespace OniAccess.Map.Cursor.ConduitTracking {
	/// <summary>A game is starting: its conduit flows exist from here on.</summary>
	[HarmonyPatch(typeof(Game), nameof(Game.OnPrefabInit))]
	internal static class Game_OnPrefabInit_Patch {
		private static void Postfix(Game __instance) {
			FlowCapture.Attach(__instance);
		}
	}

	/// <summary>
	/// The game calls this five times a second but moves the contents only
	/// when the time it has added up reaches one second. The prefix makes the
	/// same test before the body spends that second, so the postfix samples
	/// once per real step.
	/// </summary>
	[HarmonyPatch(typeof(ConduitFlow), nameof(ConduitFlow.Sim200ms))]
	internal static class ConduitFlow_Sim200ms_Patch {
		private static void Prefix(ConduitFlow __instance, float dt,
				ref bool __state) {
			__state = dt > 0f && __instance.elapsedTime + dt >= 1f;
		}

		private static void Postfix(ConduitFlow __instance, bool __state) {
			if (__state) FlowCapture.SampleFluid(__instance);
		}
	}

	/// <summary>The rail flow steps by the same rule as the pipes'.</summary>
	[HarmonyPatch(typeof(SolidConduitFlow),
		nameof(SolidConduitFlow.Sim200ms))]
	internal static class SolidConduitFlow_Sim200ms_Patch {
		private static void Prefix(SolidConduitFlow __instance, float dt,
				ref bool __state) {
			__state = dt > 0f && __instance.elapsedTime + dt >= 1f;
		}

		private static void Postfix(SolidConduitFlow __instance,
				bool __state) {
			if (__state) FlowCapture.SampleSolid(__instance);
		}
	}

	/// <summary>
	/// A liquid or gas bridge moving its input cell's contents to its output
	/// cell (limit valves carry the same component). A transfer is noted only
	/// when the input cell's mass fell: the bridge runs every step, blocked or
	/// not.
	/// </summary>
	[HarmonyPatch(typeof(ConduitBridge), nameof(ConduitBridge.ConduitUpdate))]
	internal static class ConduitBridge_ConduitUpdate_Patch {
		private static void Prefix(ConduitBridge __instance,
				ref ConduitFlow.ConduitContents __state) {
			__state = global::Conduit.GetFlowManager(__instance.type)
				.GetContents(__instance.inputCell);
		}

		private static void Postfix(ConduitBridge __instance,
				ConduitFlow.ConduitContents __state) {
			if (__state.element == SimHashes.Vacuum) return;
			int inputCell = __instance.inputCell;
			var after = global::Conduit.GetFlowManager(__instance.type)
				.GetContents(inputCell);
			if (after.mass >= __state.mass) return;

			// The way from the input cell to the output cell.
			int outputCell = __instance.outputCell;
			int dx = Grid.CellColumn(outputCell) - Grid.CellColumn(inputCell);
			int dy = Grid.CellRow(outputCell) - Grid.CellRow(inputCell);
			int dir;
			if (dx > 0) dir = FlowTracker.DirRight;
			else if (dx < 0) dir = FlowTracker.DirLeft;
			else if (dy > 0) dir = FlowTracker.DirUp;
			else dir = FlowTracker.DirDown;

			BridgeFlowCapture.Record(inputCell, __state.element, dir);
		}
	}
}
