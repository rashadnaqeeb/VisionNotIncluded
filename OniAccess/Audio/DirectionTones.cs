namespace OniAccess.Audio {
	/// <summary>One tone of a direction sound: which of the three, and where it sits.</summary>
	public readonly struct ToneStep {
		/// <summary><see cref="DirectionTones.ToneUp"/>, <see cref="DirectionTones.ToneDown"/>
		/// or <see cref="DirectionTones.ToneHorizontal"/>.</summary>
		public readonly int Tone;
		public readonly float Pan;
		/// <summary>A fraction of the setting's volume.</summary>
		public readonly float Volume;

		public ToneStep(int tone, float pan, float volume = 1f) {
			Tone = tone;
			Pan = pan;
			Volume = volume;
		}

		public override string ToString() => DirectionTones.Name(Tone) + " " + Pan.ToString("0.00") + " " + Volume.ToString("0.00");
	}

	/// <summary>
	/// The three tones shared by the pipe shape, scanner direction and follow
	/// movement sounds: up 709 Hz, down 297 Hz, horizontal 457 Hz, each 55 ms
	/// with 5 ms fades, the horizontal one panned to its side; and which of
	/// them each sound plays. No FMOD here: <see cref="ToneGenerator.GenerateSet"/>
	/// builds the sounds.
	/// </summary>
	public static class DirectionTones {
		public const float SegmentSeconds = 0.055f;
		public const float FadeSeconds = 0.005f;
		/// <summary>The silence between two tones of one sound.</summary>
		public const float GapSeconds = 0.01f;

		public const float PanLeft = -0.79f;
		public const float PanRight = 0.79f;
		public const float PanCenter = 0f;

		public const int ToneUp = 0;
		public const int ToneDown = 1;
		public const int ToneHorizontal = 2;
		public const int TonesPerSet = 3;

		internal static readonly float[] Frequencies = { 709f, 297f, 457f };
		private static readonly string[] Names = { "up tone", "down tone", "horizontal tone" };

		/// <summary>A pure sine.</summary>
		public static readonly float[] Sine = { 1.0f };

		public static string Name(int tone) => Names[tone];

		/// <summary>
		/// The follow movement tone for a move of the camera: by the sign of the
		/// move, up or down centred, left or right the horizontal tone panned,
		/// a diagonal the vertical tone panned to its side. False for no move.
		/// </summary>
		public static bool ForMove(int dx, int dy, out ToneStep step) {
			float pan = dx > 0 ? PanRight : dx < 0 ? PanLeft : PanCenter;
			if (dy > 0) step = new ToneStep(ToneUp, pan);
			else if (dy < 0) step = new ToneStep(ToneDown, pan);
			else if (dx != 0) step = new ToneStep(ToneHorizontal, pan);
			else {
				step = default;
				return false;
			}
			return true;
		}

		// ---- the scanner's direction ----

		private const float MinVolumeRatio = 0.1f;
		private const float MaxDistanceTiles = 100f;

		/// <summary>
		/// The scanner direction sound from the scanner's reference cell to an
		/// entry, <paramref name="dx"/> and <paramref name="dy"/> cells away
		/// (up and right positive). The same cell: one centred horizontal tone.
		/// Straight up, down, left or right: one tone. A diagonal: the vertical
		/// tone, then the horizontal one panned to its side. Each tone's volume
		/// falls with the distance along its own axis, from the full setting
		/// at 0 cells to a tenth of it at 100 and beyond.
		/// </summary>
		public static ToneStep[] ForScanner(int dx, int dy) {
			if (dx == 0 && dy == 0) return new[] { new ToneStep(ToneHorizontal, PanCenter) };
			var vertical = new ToneStep(dy > 0 ? ToneUp : ToneDown, PanCenter, VolumeForDistance(System.Math.Abs(dy)));
			var horizontal = new ToneStep(ToneHorizontal, dx > 0 ? PanRight : PanLeft, VolumeForDistance(System.Math.Abs(dx)));
			if (dx == 0) return new[] { vertical };
			if (dy == 0) return new[] { horizontal };
			return new[] { vertical, horizontal };
		}

		internal static float VolumeForDistance(int tiles) {
			float t = System.Math.Min(tiles / MaxDistanceTiles, 1f);
			return 1f + (MinVolumeRatio - 1f) * t;
		}

		// ---- a line's shape ----

		// One sequence for each set of connections, indexed by the game's
		// UtilityConnections bits (left 1, right 2, up 4, down 8).
		private static readonly ToneStep[][] Shapes = BuildShapes();

		/// <summary>
		/// The pipe shape sound for a line's connections, or null for none.
		/// One connection: its tone. Up and down: up, down. Left and right:
		/// left, right. A corner with up: up, then the side. A corner with
		/// down: the side, then down. A T without up: left, down, right.
		/// Without down: left, up, right. Without left: up, right, down.
		/// Without right: up, left, down. A cross: up, right, down, left.
		/// </summary>
		public static ToneStep[] ForShape(UtilityConnections connections) {
			var steps = Shapes[(int)connections & 15];
			return steps.Length == 0 ? null : steps;
		}

		private static ToneStep[][] BuildShapes() {
			var u = new ToneStep(ToneUp, PanCenter);
			var d = new ToneStep(ToneDown, PanCenter);
			var l = new ToneStep(ToneHorizontal, PanLeft);
			var r = new ToneStep(ToneHorizontal, PanRight);
			var shapes = new ToneStep[16][];
			for (int mask = 0; mask < 16; mask++) {
				bool left = (mask & (int)UtilityConnections.Left) != 0;
				bool right = (mask & (int)UtilityConnections.Right) != 0;
				bool up = (mask & (int)UtilityConnections.Up) != 0;
				bool down = (mask & (int)UtilityConnections.Down) != 0;
				int count = (up ? 1 : 0) + (down ? 1 : 0) + (left ? 1 : 0) + (right ? 1 : 0);
				ToneStep[] steps;
				switch (count) {
					case 0: steps = new ToneStep[0]; break;
					case 1: steps = new[] { up ? u : down ? d : left ? l : r }; break;
					case 2:
						if (up && down) steps = new[] { u, d };
						else if (left && right) steps = new[] { l, r };
						// Corners with up lead with up; corners with down lead with
						// the side, as the T shapes do.
						else if (up) steps = new[] { u, left ? l : r };
						else steps = new[] { left ? l : r, d };
						break;
					case 3:
						if (!up) steps = new[] { l, d, r };
						else if (!down) steps = new[] { l, u, r };
						else if (!left) steps = new[] { u, r, d };
						else steps = new[] { u, l, d };
						break;
					default: steps = new[] { u, r, d, l }; break;
				}
				shapes[mask] = steps;
			}
			return shapes;
		}
	}
}
