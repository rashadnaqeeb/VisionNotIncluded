using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using LIMIT_VALVE = STRINGS.UI.UISIDESCREENS.LIMIT_VALVE_SIDE_SCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>LimitValveSideScreen</c> (Liquid Meter Valve, Gas Meter Valve, Conveyor
	/// Meter): the amount passed so far, the reset button, the limit slider and
	/// its number field.
	///
	/// The slider is a <c>NonLinearSlider</c> whose value is a 0 to 100 position;
	/// the setting is the valve's <c>Limit</c>, which is what is spoken, in units
	/// on the Conveyor Meter and as a mass on the others. The slider's
	/// <c>onMove</c> turns the position into a whole-number limit and sets it; a
	/// step sends the move (<see cref="Set.Slider"/>). The minimum and maximum
	/// labels are not lines of their own.
	/// </summary>
	internal sealed class LimitValveSection: SideScreenSection<LimitValveSideScreen> {
		protected override void Build(GraphBuilder b, LimitValveSideScreen screen, GameObject target) {
			b.Line(screen.amountLabel);
			b.Button(screen.resetButton);
			b.Slider(screen.limitSlider, () => LIMIT_VALVE.LIMIT, () => Limit(screen.targetLimitValve));
			SliderLines.NumberField(b, screen.numberInput, () => LIMIT_VALVE.LIMIT, () => Spoken.Text(screen.unitsLabel));
		}

		// As the building settings readout writes it.
		private static string Limit(LimitValve valve) => valve.displayUnitsInsteadOfMass
			? GameUtil.GetFormattedUnits(valve.Limit)
			: GameUtil.GetFormattedMass(valve.Limit);
	}
}
