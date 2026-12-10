using OniAccess.GameHelpers;
using OniAccess.Map.Cursor;

namespace OniAccess.Audio {
	/// <summary>What the cursor's sound does for one cause of a move.</summary>
	public readonly struct LandingRule {
		/// <summary>The landing audio plays: the earcon sequence and the flow tone, and
		/// the shape tones and footstep where they say so.</summary>
		public readonly bool Lands;
		/// <summary>The temperature band history starts afresh first, so no band
		/// tone follows a jump: only a step or a skip compares two cells.</summary>
		public readonly bool ResetsBand;
		/// <summary>An unrevealed cell plays nothing and resets the band history.
		/// Off for moves to a place another list chose, as in 1.8.2.</summary>
		public readonly bool FogTest;
		public readonly bool ShapeTones;
		public readonly bool Footstep;
		/// <summary>The follow movement tone, for the direction of the move.</summary>
		public readonly bool FollowTone;

		public LandingRule(bool lands, bool resetsBand, bool fogTest, bool shapeTones, bool footstep, bool followTone) {
			Lands = lands;
			ResetsBand = resetsBand;
			FogTest = fogTest;
			ShapeTones = shapeTones;
			Footstep = footstep;
			FollowTone = followTone;
		}

		public override string ToString() =>
			(Lands ? "lands" : "no landing") + (ResetsBand ? ", band reset" : "") + (FogTest ? ", fog test" : "")
			+ (ShapeTones ? ", shape" : "") + (Footstep ? ", footstep" : "") + (FollowTone ? ", follow tone" : "");
	}

	/// <summary>
	/// The sound of the cursor's moves, hung off <see cref="TileCursor.Moved"/>,
	/// so no path that moves the cursor can skip it. What plays differs by
	/// cause, as it did in 1.8.2, where each path called the players itself:
	///
	/// - A step or a skip: everything, comparing the temperature band with the last cell.
	/// - A jump, a pan's arrival and a world switch: everything, the band history reset first.
	///   A move onto another world lands when the camera has settled there, as
	///   the cursor's readout does: at the pan's arrival, or at once with no pan.
	/// - A scanner auto-move: the earcon sequence and the flow tone only, no fog test.
	/// - A jump from another screen: no footstep, no fog test.
	/// - A follow step: only the follow movement tone, from the second step of a
	///   follow on (the first is the camera catching up with what it follows).
	/// - A pan step: nothing; the pan's arrival plays.
	/// - A key that leaves the cursor where it is (<see cref="TileCursor.Stayed"/>):
	///   the cell again, by the rule of the move it would have been.
	/// </summary>
	internal static class LandingAudio {
		private static readonly LandingRule Nothing = new LandingRule(false, false, false, false, false, false);

		/// <summary>The rule for a cause. Every cause has a row: a new cause
		/// with none fails the test that walks the enum.</summary>
		public static LandingRule For(MoveCause cause) {
			switch (cause) {
				//                                   lands  reset  fog    shape  step   follow
				case MoveCause.Step: return new LandingRule(true, false, true, true, true, false);
				case MoveCause.Skip: return new LandingRule(true, false, true, true, true, false);
				case MoveCause.Jump: return new LandingRule(true, true, true, true, true, false);
				case MoveCause.CameraPan: return new LandingRule(true, true, true, true, true, false);
				case MoveCause.WorldSwitch: return new LandingRule(true, true, true, true, true, false);
				case MoveCause.ScannerAutoMove: return new LandingRule(true, true, false, false, false, false);
				case MoveCause.FromScreen: return new LandingRule(true, true, false, true, false, false);
				case MoveCause.FollowStep: return new LandingRule(false, false, false, false, false, true);
				case MoveCause.CameraPanStep: return Nothing;
				default: throw new System.ArgumentOutOfRangeException(nameof(cause), cause, "no landing rule");
			}
		}

		/// <summary>
		/// The rule for a key that would have moved the cursor by this cause and
		/// left it where it is: the cell's sounds play again, as 1.8.2 played
		/// them after every such key, by the rule of the move. An arrow at the
		/// edge is not a stay: it stops the sounds (<see cref="OnBlocked"/>).
		/// Causes no key reports as a stay play nothing.
		/// </summary>
		public static LandingRule ForStay(MoveCause cause) {
			switch (cause) {
				case MoveCause.Skip:
				case MoveCause.Jump:
				case MoveCause.ScannerAutoMove:
					return For(cause);
				default:
					return Nothing;
			}
		}

		internal static void OnStayed(CursorMoved stay) {
			var rule = ForStay(stay.Cause);
			if (!rule.Lands) return;
			AudioTrace.Write("stayed " + stay.Cause + " at " + stay.Cell + ": " + rule);
			if (rule.ResetsBand) EarconScheduler.ResetTransitionState();
			Land(stay.Cell, rule);
		}

		// A move onto another world whose landing waits for the camera.
		private static bool _arrivalDue;
		private static LandingRule _arrivalRule;

		internal static void OnMoved(CursorMoved move) {
			var rule = For(move.Cause);
			if (move.Cause != MoveCause.FollowStep) FollowMovementEarcon.Reset();
			// A pan's steps, every frame of a pan, play nothing and log nothing.
			if (!rule.Lands && !rule.FollowTone) return;
			AudioTrace.Write("moved " + move.Cause + " from " + move.From + " to " + move.Cell + ": " + rule);
			if (rule.FollowTone) FollowMovementEarcon.Play(move.From, move.Cell);
			if (!rule.Lands) return;
			if (rule.ResetsBand) EarconScheduler.ResetTransitionState();
			_arrivalDue = false;
			// The cursor reads a new world only where the camera settles (TileCursor
			// speaks it then): the sound waits for the same moment, and a pan's
			// arrival plays it in place of this move.
			if (Grid.IsValidCell(move.From) && Grid.WorldIdx[move.From] != Grid.WorldIdx[move.Cell]) {
				AudioTrace.Write("landing waits for the camera");
				_arrivalDue = true;
				_arrivalRule = rule;
				return;
			}
			Land(move.Cell, rule);
		}

		/// <summary>Every frame: a world switch with no pan after it lands where it is.</summary>
		internal static void Tick() {
			if (!_arrivalDue || !TileCursor.Active || CameraController.Instance.isTargetPosSet) return;
			_arrivalDue = false;
			AudioTrace.Write("arrived at " + TileCursor.Cell + " with no pan");
			Land(TileCursor.Cell, _arrivalRule);
		}

		internal static void Reset() => _arrivalDue = false;

		private static void Land(int cell, LandingRule rule) {
			if (rule.FogTest && !Fog.IsRevealed(cell)) {
				AudioTrace.Write("unrevealed: all stopped, band reset");
				EarconScheduler.CancelAll();
				EarconScheduler.ResetTransitionState();
				ShapeEarconPlayer.CancelAll();
				SonifierController.Stop();
				return;
			}
			var overlay = UtilityNetworks.ActiveOverlay;
			EarconScheduler.PlayForCell(cell, overlay);
			if (rule.ShapeTones) ShapeEarconPlayer.OnCursorMoved(cell, overlay);
			if (rule.Footstep) FootstepPlayer.Play(cell);
			SonifierController.OnCursorMoved(cell, overlay);
		}

		/// <summary>An arrow at the world's edge: the cell's sounds stop.</summary>
		internal static void OnBlocked(StepDirection direction) {
			AudioTrace.Write("blocked " + direction + ": all stopped");
			EarconScheduler.CancelAll();
			ShapeEarconPlayer.CancelAll();
			SonifierController.Stop();
		}
	}
}
