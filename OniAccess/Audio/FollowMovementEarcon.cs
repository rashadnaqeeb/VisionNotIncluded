using FMOD;

namespace OniAccess.Audio {
	/// <summary>
	/// While the camera follows something (the mod's follow or the game's own
	/// Follow Cam), each cell the cursor is taken along plays one tone for the
	/// direction of the move (<see cref="DirectionTones.ForMove"/>), from the
	/// second step on. A new move stops the last tone. Pure sines.
	/// </summary>
	internal static class FollowMovementEarcon {
		private static readonly Sequencer _sequence = new Sequencer("follow") { Holds = true };
		private static Sound[] _tones;
		// The camera has taken the cursor along at least once in this follow.
		private static bool _following;

		public static void Start() => _tones = ToneGenerator.GenerateSet(DirectionTones.Sine);

		/// <summary>A move of the cursor's own, or the follow has ended: the next
		/// follow step starts a follow.</summary>
		public static void Reset() => _following = false;

		/// <summary>Every frame: the follow ends when the camera follows nothing.</summary>
		public static void Tick() {
			if (_following && CameraController.Instance.followTarget == null) _following = false;
		}

		public static void Play(int fromCell, int toCell) {
			// The first step of a follow is the camera catching up with what it
			// follows, from wherever the cursor was: no direction to hear.
			if (!_following) {
				_following = true;
				return;
			}
			_sequence.Cancel();
			if (!AudioSettings.FollowMovement.On) return;
			int dx = Grid.CellColumn(toCell) - Grid.CellColumn(fromCell);
			int dy = Grid.CellRow(toCell) - Grid.CellRow(fromCell);
			if (!DirectionTones.ForMove(dx, dy, out var step)) return;
			_sequence.Play(_tones[step.Tone], DirectionTones.Name(step.Tone), AudioSettings.FollowMovement.Volume, step.Pan);
			_sequence.Start();
		}

		public static void Dispose() {
			_following = false;
			_sequence.Cancel();
			ToneGenerator.Release(_tones);
			_tones = null;
		}
	}
}
