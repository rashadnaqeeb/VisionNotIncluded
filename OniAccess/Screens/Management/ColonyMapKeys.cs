using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Speech;
using OniAccess.UI.Controls;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// The map keys that read or open the colony's diagnostics and resources:
	///  - D reads the diagnostics the sidebar shows, worst first.
	///  - Shift+D opens the diagnostics browser, Shift+I the resource browser, each by its
	///    sidebar panel's "see all" toggle.
	///  - Shift+P reads the resources pinned on the active world.
	/// </summary>
	internal static class ColonyMapKeys {
		public static void RegisterInput() {
			// Takes the game's PanRight (D) on the map: the tile cursor replaces camera panning.
			InputManager.Register("map.read_diagnostics", () => STRINGS.ONIACCESS.DIAGNOSTICS.HELP_READ, MapInput.Category, ReadDiagnostics)
				.AddBinding(KeyCode.D);
			// Takes the game's Disconnect tool (Shift+D) on the map.
			InputManager.Register("map.diagnostics_browser", () => STRINGS.ONIACCESS.DIAGNOSTICS.HELP_OPEN_BROWSER, MapInput.Category, OpenDiagnostics)
				.AddBinding(KeyCode.D, shift: true);
			InputManager.Register("map.resource_browser", () => STRINGS.ONIACCESS.RESOURCES.HELP_OPEN, MapInput.Category, OpenResources)
				.AddBinding(KeyCode.I, shift: true);
			InputManager.Register("map.read_pinned_resources", () => STRINGS.ONIACCESS.RESOURCES.HELP_READ_PINNED, MapInput.Category, ReadPinned)
				.AddBinding(KeyCode.P, shift: true);
		}

		/// <summary>Each diagnostic the sidebar shows for the active world: those set to
		/// always, and those set to alert only that are below normal. Worst first.</summary>
		private static void ReadDiagnostics() {
			int world = ClusterManager.Instance.activeWorldId;
			var shown = new List<ColonyDiagnostic>();
			foreach (var kv in ColonyDiagnosticUtility.Instance.diagnosticDisplaySettings[world]) {
				if (ColonyDiagnosticUtility.Instance.IsDiagnosticTutorialDisabled(kv.Key)) continue;
				if (kv.Value == ColonyDiagnosticUtility.DisplaySetting.Never) continue;
				var diagnostic = ColonyDiagnosticUtility.Instance.GetDiagnostic(kv.Key, world);
				if (diagnostic == null) continue;
				if (kv.Value == ColonyDiagnosticUtility.DisplaySetting.AlertOnly
					&& diagnostic.LatestResult.opinion >= ColonyDiagnostic.DiagnosticResult.Opinion.Normal) continue;
				shown.Add(diagnostic);
			}
			if (shown.Count == 0) {
				Tts.Speak(STRINGS.ONIACCESS.DIAGNOSTICS.NO_ALERTS, SpeechKind.KeyAnswer);
				return;
			}
			shown.Sort((x, y) => x.LatestResult.opinion.CompareTo(y.LatestResult.opinion));
			var parts = new List<string>();
			foreach (var diagnostic in shown) {
				string message = diagnostic.LatestResult.Message;
				string entry = diagnostic.name + ": "
					+ (string.IsNullOrWhiteSpace(message) ? DiagnosticOpinion.OpinionWord(diagnostic.LatestResult.opinion) : message);
				string value = DiagnosticText.GetPresentedValue(diagnostic);
				if (!string.IsNullOrEmpty(value)) entry += ", " + value;
				parts.Add(entry);
			}
			Tts.Speak(string.Join(". ", parts.ToArray()), SpeechKind.KeyAnswer);
		}

		private static void OpenDiagnostics() {
			var panel = ColonyDiagnosticScreen.Instance;
			if (panel != null && PressSeeAll(panel.seeAllButton)) return;
			// Allowed direct call (the end state's list): with the sidebar gone (screenshot mode) there is
			// no control to press. Stands in for ColonyDiagnosticScreen.seeAllButton, whose onClick
			// runs exactly this.
			Log.Warn("The diagnostics panel's see-all toggle cannot be pressed; opening the diagnostics browser directly");
			AllDiagnosticsScreen.Instance.Show(true);
		}

		private static void OpenResources() {
			var panel = PinnedResourcesPanel.Instance;
			if (panel != null && PressSeeAll(panel.seeAllButton)) return;
			// Allowed direct call (the end state's list): with the sidebar gone (screenshot mode) there is
			// no control to press. Stands in for PinnedResourcesPanel.seeAllButton, whose onClick
			// runs exactly this.
			Log.Warn("The pinned resources panel's see-all toggle cannot be pressed; opening the resource browser directly");
			AllResourcesScreen.Instance.Show(true);
		}

		// A sidebar panel's see-all toggle. A panel the player has folded hides it; the panel's
		// own header is pressed to unfold it first, as a player would.
		private static bool PressSeeAll(MultiToggle seeAll) {
			if (!Press.Shown(seeAll)) {
				var fold = FoldOf(seeAll.transform);
				if (fold == null) return false;
				var header = fold.GetComponentInChildren<MultiToggle>();
				if (!Press.Shown(header)) return false;
				Press.Click(header);
				if (!Press.Shown(seeAll)) return false;
			}
			return Press.Click(seeAll);
		}

		private static FoldOutPanel FoldOf(Transform from) {
			for (var t = from.parent; t != null; t = t.parent) {
				var fold = t.GetComponent<FoldOutPanel>();
				if (fold != null) return fold;
			}
			return null;
		}

		private static void ReadPinned() => Tts.Speak(ResourceHelper.BuildPinnedSpeech(), SpeechKind.KeyAnswer);
	}
}
