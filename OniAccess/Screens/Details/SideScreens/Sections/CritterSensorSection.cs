using System;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using CRITTER_SENSOR = STRINGS.BUILDINGS.PREFABS.LOGICCRITTERCOUNTSENSOR;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>CritterSensorSideScreen</c> (the Critter Sensor, which also shows the
	/// threshold screen): Count Critters and Count Eggs. The toggles' <c>isOn</c>
	/// is never set; the game shows the state only with check marks, so it is
	/// read from the sensor.
	/// </summary>
	internal sealed class CritterSensorSection: SideScreenSection<CritterSensorSideScreen> {
		protected override void Build(GraphBuilder b, CritterSensorSideScreen screen, GameObject target) {
			b.Toggle(screen.countCrittersToggle, () => screen.targetSensor.countCritters,
				Label(screen.countCrittersToggle, () => CRITTER_SENSOR.COUNT_CRITTER_LABEL));
			b.Toggle(screen.countEggsToggle, () => screen.targetSensor.countEggs,
				Label(screen.countEggsToggle, () => CRITTER_SENSOR.COUNT_EGG_LABEL));
		}

		// The text the toggle shows, or the game's name for the setting where it
		// shows none.
		private static Func<string> Label(KToggle toggle, Func<string> name) => () => {
			string shown = Spoken.Texts(toggle);
			return Spoken.IsBlank(shown) ? name() : shown;
		};
	}
}
