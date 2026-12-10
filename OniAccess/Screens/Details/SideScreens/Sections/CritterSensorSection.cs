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
				() => ControlNodes.NameOf(screen.countCrittersToggle, () => CRITTER_SENSOR.COUNT_CRITTER_LABEL));
			b.Toggle(screen.countEggsToggle, () => screen.targetSensor.countEggs,
				() => ControlNodes.NameOf(screen.countEggsToggle, () => CRITTER_SENSOR.COUNT_EGG_LABEL));
		}
	}
}
