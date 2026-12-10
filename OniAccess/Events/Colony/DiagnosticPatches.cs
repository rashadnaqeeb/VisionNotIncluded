using HarmonyLib;
using OniAccess.GameHelpers;

namespace OniAccess.Events.Colony {
	/// <summary>
	/// A worsening diagnostic, caught where the game flashes its row in the
	/// colony diagnostics sidebar. That inherits the game's rules: only rows the
	/// sidebar shows, only the active world, only when the opinion got worse,
	/// at most once per 300 game seconds per row. "{name}: {message}", or the
	/// opinion word when the game has no message.
	/// </summary>
	[HarmonyPatch(typeof(ColonyDiagnosticScreen.DiagnosticRow), nameof(ColonyDiagnosticScreen.DiagnosticRow.TriggerVisualNotification))]
	internal static class DiagnosticRow_TriggerVisualNotification_Patch {
		private static void Postfix(ColonyDiagnosticScreen.DiagnosticRow __instance) {
			var diagnostic = __instance.diagnostic;
			string message = diagnostic.LatestResult.Message;
			if (string.IsNullOrWhiteSpace(message))
				message = DiagnosticOpinion.OpinionWord(diagnostic.LatestResult.opinion);
			EventDispatcher.Raise(GameEvents.DiagnosticWorsened,
				string.Format(STRINGS.ONIACCESS.EVENTS.DIAGNOSTIC_LINE, diagnostic.name, message));
		}
	}
}
