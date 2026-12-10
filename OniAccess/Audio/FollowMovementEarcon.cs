using FMOD;

namespace OniAccess.Audio {
	/// <summary>
	/// While the camera follows something (the mod's follow or the game's own
	/// Follow Cam), each cell the cursor is taken along plays one tone for the
	/// direction of the move (<see cref="DirectionTones.ForMove"/>). A new
	/// move stops the last tone. Pure sines.
	/// </summary>
	internal static class FollowMovementEarcon {
		private static readonly Sequencer _sequence = new Sequencer("follow") { Holds = true };
		private static Sound[] _tones;

		public static void Start() => _tones = ToneGenerator.GenerateSet(DirectionTones.Sine);

		public static void Play(int fromCell, int toCell) {
			_sequence.Cancel();
			if (!AudioSettings.FollowMovement) return;
			int dx = Grid.CellColumn(toCell) - Grid.CellColumn(fromCell);
			int dy = Grid.CellRow(toCell) - Grid.CellRow(fromCell);
			if (!DirectionTones.ForMove(dx, dy, out var step)) return;
			_sequence.Play(_tones[step.Tone], DirectionTones.Name(step.Tone), AudioSettings.FollowMovementVolume, step.Pan);
			_sequence.Start();
		}

		public static void Dispose() {
			_sequence.Cancel();
			ToneGenerator.Release(_tones);
			_tones = null;
		}
	}
}
