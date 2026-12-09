using System;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Common.Options {
	/// <summary>
	/// Game options: tutorials, camera speed, key bindings, temperature units,
	/// then the part that belongs to the loaded colony (autosave, timelapse,
	/// sandbox), cloud saves, and Done. From the main menu the game hides the
	/// colony's part and shows a line saying so; every control is declared only
	/// while the game shows it.
	///
	/// The game shows the names of most of these controls in texts the screen
	/// has no field for, so the names are the game's own strings.
	/// </summary>
	public sealed class GameOptionsReader: GameScreen<GameOptionsScreen> {
		public GameOptionsReader(GameOptionsScreen view) : base(view) { }

		// The screen has no title field.
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.GAME_OPTIONS;

		protected override void Build(GraphBuilder b, GameOptionsScreen view) {
			b.BeginStop("options");
			CheckBox(b, view.showTutorialToggle, () => STRINGS.UI.FRONTEND.GAME_OPTIONS_SCREEN.SHOW_TUTORIALS);
			// The game shows this slider's name and value as one text.
			b.WholeSlider(view.cameraSpeedSlider, null, () => Spoken.Text(view.cameraSpeedSliderLabel))
				.SearchText = () => Spoken.Text(view.cameraSpeedSliderLabel);
			b.Button(view.controlsButton, () => STRINGS.UI.FRONTEND.GAME_OPTIONS_SCREEN.CONTROLS_DESCRIPTION);
			TemperatureUnits(b, view.unitConfiguration);

			var save = view.saveConfiguration;
			b.Line(save.disabledContentWarning.transform);
			b.Line(save.perSaveWarning.transform);
			b.WholeSlider(save.autosaveFrequencySlider, () => STRINGS.UI.FRONTEND.COLONY_SAVE_OPTIONS_SCREEN.AUTOSAVE_FREQUENCY,
				() => Spoken.Text(save.autosaveDescriptionLabel));
			b.WholeSlider(save.timelapseResolutionSlider, () => STRINGS.UI.FRONTEND.COLONY_SAVE_OPTIONS_SCREEN.TIMELAPSE_RESOLUTION,
				() => Spoken.Text(save.timelapseDescriptionLabel));
			// Sandbox cannot be turned off again: once on, the game disables the button.
			b.Toggle(view.sandboxButton,
				() => view.sandboxButton.GetComponent<HierarchyReferences>().GetReference("Checkmark").gameObject.activeSelf,
				() => STRINGS.UI.FRONTEND.GAME_OPTIONS_SCREEN.SANDBOX_DESCRIPTION);
			CheckBox(b, view.defaultToCloudSaveToggle, () => STRINGS.UI.FRONTEND.GAME_OPTIONS_SCREEN.DEFAULT_TO_CLOUD_SAVES);
			b.Button(view.doneButton);
		}

		// A check box here is a button under the holder and a check mark the game
		// shows and hides. The game itself allows for a prefab without one.
		private static void CheckBox(GraphBuilder b, GameObject holder, Func<string> label) {
			if (holder == null || !holder.activeInHierarchy) return;
			var check = holder.GetComponent<HierarchyReferences>().GetReference("Checkmark").gameObject;
			b.Toggle(holder.GetComponentInChildren<KButton>(), () => check.activeSelf, label);
		}

		// The three unit buttons as one picker: the unit whose check mark the game
		// shows is the value, and a step clicks the next or the previous unit's
		// button. The tooltip is the chosen unit's.
		private static void TemperatureUnits(GraphBuilder b, UnitConfigurationScreen units) {
			if (!units.toggleGroup.activeInHierarchy) return;
			var members = new[] { units.celsiusToggle, units.kelvinToggle, units.fahrenheitToggle };
			Func<int> chosen = () => Array.FindIndex(members,
				m => m.GetComponent<HierarchyReferences>().GetReference("Checkmark").gameObject.activeSelf);
			b.AddItem(ControlId.ForObject(units.toggleGroup), GraphNodes.Picker(
				() => STRINGS.UI.FRONTEND.GAME_OPTIONS_SCREEN.TEMPERATURE_UNITS,
				() => Spoken.Text(members[chosen()].GetComponentInChildren<LocText>()),
				sign => Press.Click(members[(chosen() + sign + members.Length) % members.Length].GetComponentInChildren<KButton>()))
				.WithTooltip(() => Spoken.Tooltip(members[chosen()].transform)));
		}
	}
}
