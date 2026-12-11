using FMOD;

namespace OniAccess.Audio {
	/// <summary>
	/// The scanner's direction sound: where the entry the scanner has landed
	/// on lies from the scanner's reference cell (<see cref="DirectionTones.ForScanner"/>).
	/// Pure sines. The scanner calls it when a cycle key lands on an entry.
	/// </summary>
	public static class ScannerDirectionEarcon {
		private static readonly Sequencer _sequence = new Sequencer("scanner direction") { Holds = true };
		private static Sound[] _tones;

		internal static void Start() => _tones = ToneGenerator.GenerateSet(DirectionTones.Sine);

		/// <summary>The scanner landed on an entry at <paramref name="toCell"/>,
		/// measured from <paramref name="fromCell"/>.</summary>
		public static void Play(int fromCell, int toCell) {
			_sequence.Cancel();
			if (!AudioSettings.ScannerDirection.On) return;
			int dx = Grid.CellColumn(toCell) - Grid.CellColumn(fromCell);
			int dy = Grid.CellRow(toCell) - Grid.CellRow(fromCell);
			_sequence.Tones(_tones, DirectionTones.ForScanner(dx, dy), AudioSettings.ScannerDirection.Volume);
			_sequence.Start();
		}

		internal static void Tick() => _sequence.Tick();

		internal static void Dispose() {
			_sequence.Cancel();
			ToneGenerator.Release(_tones);
			_tones = null;
		}
	}
}
