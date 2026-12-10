using HarmonyLib;

namespace OniAccess.Events.Story {
	/// <summary>
	/// Demolior, the large impactor of the Prehistoric Planet pack: detected
	/// (its notification's reveal sequence has played), the impact, its
	/// destruction, and its health at each 10 percent step down.
	/// </summary>
	[HarmonyPatch(typeof(LargeImpactorNotificationMonitor), nameof(LargeImpactorNotificationMonitor.CompleteSequence))]
	internal static class LargeImpactorNotificationMonitor_CompleteSequence_Patch {
		private static void Postfix(LargeImpactorNotificationMonitor.Instance smi) {
			var status = smi.GetSMI<LargeImpactorStatus.Instance>();
			string cycles = GameUtil.GetFormattedCycles(status.TimeRemainingBeforeCollision);
			EventDispatcher.Raise(GameEvents.DemoliorDetected, string.Format(STRINGS.ONIACCESS.DEMOLIOR.DISCOVERED, cycles));
		}
	}

	[HarmonyPatch(typeof(LargeImpactorEvent), nameof(LargeImpactorEvent.InitializeLandingSequence))]
	internal static class LargeImpactorEvent_InitializeLandingSequence_Patch {
		private static void Postfix(LargeImpactorEvent.StatesInstance smi) {
			var stamp = smi.impactorInstance.GetComponent<LargeImpactorCrashStamp>();
			int cell = Grid.XYToCell(stamp.stampLocation.x, stamp.stampLocation.y);
			EventDispatcher.Raise(GameEvents.DemoliorImpacted, STRINGS.ONIACCESS.DEMOLIOR.IMPACTED,
				new EventPlace(smi.eventInstance.worldId, cell));
		}
	}

	[HarmonyPatch(typeof(LargeImpactorEvent), nameof(LargeImpactorEvent.UnlockWinAchievement))]
	internal static class LargeImpactorEvent_UnlockWinAchievement_Patch {
		private static void Postfix() {
			EventDispatcher.Raise(GameEvents.DemoliorDestroyed, STRINGS.ONIACCESS.DEMOLIOR.DESTROYED);
		}
	}

	/// <summary>
	/// Each hit: the 10 percent step the health fell to, when it crossed one.
	/// The health before the hit is the only state, so nothing carries over
	/// from one loaded game to the next. Reaching zero is the destroyed line's.
	/// </summary>
	[HarmonyPatch(typeof(LargeImpactorStatus.Instance), nameof(LargeImpactorStatus.Instance.DealDamage))]
	internal static class LargeImpactorStatus_Instance_DealDamage_Patch {
		private static void Prefix(LargeImpactorStatus.Instance __instance, out int __state) {
			__state = __instance.Health;
		}

		private static void Postfix(LargeImpactorStatus.Instance __instance, int __state) {
			int after = HealthStep.Crossed(__state, __instance.Health, __instance.def.MAX_HEALTH);
			if (after < 0) return;
			EventDispatcher.Raise(GameEvents.DemoliorHealth, string.Format(STRINGS.ONIACCESS.DEMOLIOR.HEALTH, after));
		}
	}

	/// <summary>The 10 percent steps of a health bar.</summary>
	public static class HealthStep {
		/// <summary>When a fall from <paramref name="before"/> to <paramref name="after"/>
		/// takes the health into a lower 10 percent band, that band's floor in percent
		/// (90 for anything from 99 down to 90); else -1. Zero is never a step.</summary>
		public static int Crossed(int before, int after, int max) {
			if (after <= 0 || after >= before) return -1;
			int bandBefore = before * 100 / max / 10 * 10;
			int bandAfter = after * 100 / max / 10 * 10;
			return bandAfter < bandBefore ? bandAfter : -1;
		}
	}
}
