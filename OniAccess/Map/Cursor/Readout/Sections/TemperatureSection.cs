using System.Collections.Generic;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The cell's temperature, and a warning when its element is within five
	/// percent of the temperature at which it changes state. A vacuum has no
	/// temperature and reads nothing.
	/// </summary>
	public sealed class TemperatureSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			float kelvin = Grid.Temperature[cell];
			if (kelvin <= 0f) return;

			into.Add(GameUtil.GetFormattedTemperature(kelvin));

			// An element with no colder or hotter state has no transition there.
			Element element = Grid.Element[cell];
			if (kelvin < element.lowTemp + element.lowTemp * 0.05f && element.lowTempTransition != null)
				into.Add(STRINGS.ONIACCESS.TEMPERATURE.NEAR_FREEZING);
			if (kelvin > element.highTemp - element.highTemp * 0.05f && element.highTempTransition != null)
				into.Add(STRINGS.ONIACCESS.TEMPERATURE.NEAR_BOILING);
		}
	}
}
