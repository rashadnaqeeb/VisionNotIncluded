using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using KeyCode = UnityEngine.KeyCode;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// The germ overlay's disinfect panel (Shift+G), the game's
	/// <c>DisinfectThresholdDiagram</c> in the overlay legend: the
	/// auto-disinfect toggle, and while it is on the threshold slider and its
	/// number field. Each line is the game's own control.
	/// </summary>
	internal sealed class DisinfectPanel: Screen {
		private static bool _open;

		internal static void RegisterInput() {
			// Shift+G: no game hotkey (bare G, the Dig tool, stays the game's).
			InputManager.Register("map.disinfect_settings", () => STRINGS.ONIACCESS.DISINFECT_SETTINGS.HELP_OPEN, MapInput.Category, Open)
				.AddBinding(KeyCode.G, shift: true);
		}

		private static DisinfectThresholdDiagram Diagram() =>
			OverlayLegend.Instance == null ? null : OverlayLegend.Instance.GetComponentInChildren<DisinfectThresholdDiagram>();

		private static bool InGermOverlay => OverlayScreen.Instance.mode == OverlayModes.Disease.ID;

		private static void Open() {
			if (!InGermOverlay || Diagram() == null) {
				MapInput.Refuse(STRINGS.ONIACCESS.DISINFECT_SETTINGS.NEEDS_OVERLAY);
				return;
			}
			_open = true;
			MapInput.PlaySound("HUD_Click_Open");
		}

		private static void Close() {
			_open = false;
			MapInput.PlaySound("HUD_Click_Close");
		}

		public override string Key => "DisinfectSettings";
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.DISINFECT_SETTINGS;
		public override int Layer => Layers.Mod;
		public override bool IsPlayerWindow => true;

		// The panel goes with the overlay: another overlay closes it.
		public override bool IsActive() => _open && TileCursor.GameReady && InGermOverlay && Diagram() != null;

		public override void OnPop() => _open = false;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Close);
		}

		public override void Build(GraphBuilder b) {
			// A timelapse screenshot turns the overlay off and on, which makes the
			// diagram anew: it is found on every render.
			var diagram = Diagram();
			if (diagram == null) return;
			b.Toggle(diagram.toggle, () => STRINGS.ONIACCESS.DISINFECT_SETTINGS.AUTO_DISINFECT);
			if (!SaveGame.Instance.enableAutoDisinfect) return;
			b.Slider(diagram.slider, () => STRINGS.UI.OVERLAYS.DISEASE.DISINFECT_THRESHOLD_DIAGRAM.THRESHOLD_PREFIX, Threshold);
			b.TextField(diagram.inputField, () => STRINGS.ONIACCESS.DISINFECT_SETTINGS.THRESHOLD_INPUT);
		}

		// "10000 Germs": the threshold as the game keeps it.
		private static string Threshold() =>
			SaveGame.Instance.minGermCountForDisinfect + " " + STRINGS.UI.OVERLAYS.DISEASE.DISINFECT_THRESHOLD_DIAGRAM.UNITS;
	}
}
