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
		// The legend's live diagram, found again when the game makes it anew.
		private static DisinfectThresholdDiagram _diagram;

		internal static void RegisterInput() {
			// Shift+G: no game hotkey (bare G, the Dig tool, stays the game's).
			InputManager.Register("map.disinfect_settings", () => STRINGS.ONIACCESS.DISINFECT_SETTINGS.HELP_OPEN, MapInput.Category, Open)
				.AddBinding(KeyCode.G, shift: true);
		}

		private static DisinfectThresholdDiagram Diagram() {
			if (_diagram == null && OverlayLegend.Instance != null)
				_diagram = OverlayLegend.Instance.GetComponentInChildren<DisinfectThresholdDiagram>();
			return _diagram;
		}

		// Every save takes a timelapse screenshot, which turns the overlay off
		// for a frame and makes the diagram anew. The panel waits it out.
		private static bool Timelapsing =>
			Game.Instance.timelapser != null && Game.Instance.timelapser.CapturingTimelapseScreenshot;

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
		public override bool IsActive() =>
			_open && TileCursor.GameReady && (Timelapsing || (InGermOverlay && Diagram() != null));

		public override void OnPop() {
			_open = false;
			_diagram = null;
		}

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Close);
		}

		public override void Build(GraphBuilder b) {
			var diagram = Diagram();
			if (diagram == null) return; // between the old diagram and the new one
			// Keyed by what they are, not by the controls: a save makes the
			// diagram anew, and focus stays on the line the player was on.
			b.Toggle(diagram.toggle, () => STRINGS.ONIACCESS.DISINFECT_SETTINGS.AUTO_DISINFECT,
				id: ControlId.Structural("disinfect.toggle"));
			if (!SaveGame.Instance.enableAutoDisinfect) return;
			// The slider and its number field are one line: "Disinfect At: 10000 Germs".
			// The game shows the units as a label of their own beside the field.
			b.SliderWithField(diagram.slider, diagram.inputField,
				() => STRINGS.UI.OVERLAYS.DISEASE.DISINFECT_THRESHOLD_DIAGRAM.THRESHOLD_PREFIX,
				units: () => " " + STRINGS.UI.OVERLAYS.DISEASE.DISINFECT_THRESHOLD_DIAGRAM.UNITS,
				id: ControlId.Structural("disinfect.threshold"));
		}
	}
}
