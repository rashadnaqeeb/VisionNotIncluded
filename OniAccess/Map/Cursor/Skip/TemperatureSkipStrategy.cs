namespace OniAccess.Map.Cursor.Skip {
	/// <summary>
	/// Skips until the temperature band changes. Uses 8 absolute
	/// bands matching the game's SimDebugView color intervals. Vacuum
	/// counts as the coldest band.
	/// </summary>
	public class TemperatureSkipStrategy: ISkipStrategy {
		public object GetSignature(int cell) => Band(Grid.Temperature[cell]);

		internal static int Band(float kelvin) {
			int band = TemperatureBand.OfKelvin(kelvin);
			return band == TemperatureBand.Vacuum ? 0 : band;
		}
	}
}
