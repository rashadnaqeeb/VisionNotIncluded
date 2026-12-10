using OniAccess.Map.Cursor.Skip;

namespace OniAccess.Audio {
	/// <summary>
	/// A cell in another temperature band than the last cell: rising into a
	/// warmer band, falling into a cooler one. All overlays. Vacuum on either
	/// side is silent and the next cell is compared with nothing, so crossing
	/// vacuum never sounds. The history is the last band heard, reset by jumps
	/// and the fog.
	/// </summary>
	internal sealed class TemperatureBandEarconSet: EarconSet {
		private int _lastBand = TemperatureBand.Vacuum;

		public override bool IsEnabled => AudioSettings.TemperatureBand;
		public override float Volume => AudioSettings.TemperatureBandVolume;
		public override bool IsActive(HashedString overlayMode) => true;

		public void Reset() => _lastBand = TemperatureBand.Vacuum;

		public override void AddBatches(int cell, EarconBatches into) {
			int band = TemperatureBand.Classify(cell);
			string clip = Clip(_lastBand, band);
			_lastBand = band;
			if (clip == null) return;
			into.Begin();
			into.Clip(clip);
		}

		/// <summary>The clip for a move from one band to another, or null.</summary>
		public static string Clip(int previous, int band) {
			if (previous == TemperatureBand.Vacuum || band == TemperatureBand.Vacuum || band == previous) return null;
			return band > previous ? "temp_rising" : "temp_falling";
		}
	}
}
