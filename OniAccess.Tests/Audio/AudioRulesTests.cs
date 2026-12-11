using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.Audio;
using OniAccess.Map.Cursor;
using OniAccess.Map.Cursor.Skip;
using OniAccess.Settings;
using OniAccess.Tests.GameHelpers;
using OniAccess.Util;
using Xunit;

namespace OniAccess.Tests.Audio {
	/// <summary>
	/// What the mod's sounds play, worked out without FMOD: which sounds each
	/// cause of a cursor move plays, the tones of a line's shape, the
	/// scanner's direction and a follow step, the temperature band earcon,
	/// the tone samples, and the settings with their 1.8.2 defaults.
	/// </summary>
	public class AudioRulesTests {
		// ---- the moved event, per cause ----

		// The rule per cause, as 1.8.2 played it from each path. Columns: lands,
		// band reset, shape tones, footstep, follow tone.
		[Theory]
		[InlineData(MoveCause.Step, true, false, true, true, false)]
		[InlineData(MoveCause.Skip, true, false, true, true, false)]
		[InlineData(MoveCause.Jump, true, true, true, true, false)]
		[InlineData(MoveCause.CameraPan, true, true, true, true, false)]
		[InlineData(MoveCause.WorldSwitch, true, true, true, true, false)]
		[InlineData(MoveCause.ScannerAutoMove, true, true, false, false, false)]
		[InlineData(MoveCause.FromScreen, true, true, true, false, false)]
		[InlineData(MoveCause.FollowStep, false, false, false, false, true)]
		[InlineData(MoveCause.CameraPanStep, false, false, false, false, false)]
		public void EachCausePlaysWhatItDidIn182(MoveCause cause, bool lands, bool resetsBand,
				bool shape, bool footstep, bool followTone) {
			var rule = LandingAudio.For(cause);
			Assert.Equal(lands, rule.Lands);
			Assert.Equal(resetsBand, rule.ResetsBand);
			Assert.Equal(shape, rule.ShapeTones);
			Assert.Equal(footstep, rule.Footstep);
			Assert.Equal(followTone, rule.FollowTone);
		}

		// A landing that went on past the fog test would read the overlay, which throws with no game.
		[Fact]
		public void NoLandingSoundsOnACellInTheFog() {
			var log = Log.LogFn;
			try {
				var heard = new List<string>();
				Log.LogFn = heard.Add;
				using (var grid = new TestGrid()) {
					grid.Hide(5);
					foreach (MoveCause cause in Enum.GetValues(typeof(MoveCause))) {
						if (!LandingAudio.For(cause).Lands) continue;
						heard.Clear();
						LandingAudio.OnMoved(new CursorMoved(Grid.InvalidCell, 5, cause));
						Assert.Single(heard.Where(line => line.Contains("unrevealed: all stopped")));
					}
					heard.Clear();
					LandingAudio.OnStayed(new CursorMoved(5, 5, MoveCause.ScannerAutoMove));
					Assert.Single(heard.Where(line => line.Contains("unrevealed: all stopped")));
				}
			} finally {
				Log.LogFn = log;
			}
		}

		// A cause added to the cursor needs a decision here, not a silent default.
		[Fact]
		public void EveryCauseHasARule() {
			foreach (MoveCause cause in Enum.GetValues(typeof(MoveCause)))
				LandingAudio.For(cause);
		}

		// Footsteps never play where 1.8.2 had none: only on the player's own
		// moves and the arrivals that ended them.
		[Fact]
		public void NoFootstepOnMovesThatHadNone() {
			var withFootsteps = Enum.GetValues(typeof(MoveCause)).Cast<MoveCause>()
				.Where(c => LandingAudio.For(c).Footstep).OrderBy(c => c).ToArray();
			Assert.Equal(new[] { MoveCause.Step, MoveCause.Skip, MoveCause.Jump, MoveCause.CameraPan, MoveCause.WorldSwitch }
				.OrderBy(c => c).ToArray(), withFootsteps);
		}

		// A key that leaves the cursor where it is replays the cell by the rule
		// of the move it would have been (1.8.2 ran the same cell update after
		// it): a skip at the edge keeps the band history, a jump with nowhere
		// to go resets it, an auto-move onto the cursor's cell plays no
		// footstep or shape. No other cause is reported as a stay.
		[Theory]
		[InlineData(MoveCause.Skip, true, false, true, true)]
		[InlineData(MoveCause.Jump, true, true, true, true)]
		[InlineData(MoveCause.ScannerAutoMove, true, true, false, false)]
		[InlineData(MoveCause.Step, false, false, false, false)]
		[InlineData(MoveCause.FromScreen, false, false, false, false)]
		[InlineData(MoveCause.FollowStep, false, false, false, false)]
		[InlineData(MoveCause.CameraPan, false, false, false, false)]
		[InlineData(MoveCause.CameraPanStep, false, false, false, false)]
		[InlineData(MoveCause.WorldSwitch, false, false, false, false)]
		public void AStayReplaysTheCellByItsMovesRule(MoveCause cause, bool lands, bool resetsBand,
				bool shape, bool footstep) {
			var rule = LandingAudio.ForStay(cause);
			Assert.Equal(lands, rule.Lands);
			Assert.Equal(resetsBand, rule.ResetsBand);
			Assert.Equal(shape, rule.ShapeTones);
			Assert.Equal(footstep, rule.Footstep);
			Assert.False(rule.FollowTone);
		}

		// ---- tone sequences ----

		private static string Describe(ToneStep[] steps) =>
			steps == null ? "none" : string.Join(", ", steps.Select(s =>
				(s.Tone == DirectionTones.ToneUp ? "up" : s.Tone == DirectionTones.ToneDown ? "down"
					: s.Pan < 0 ? "left" : s.Pan > 0 ? "right" : "centre")));

		[Theory]
		[InlineData((UtilityConnections)0, "none")]
		[InlineData(UtilityConnections.Up, "up")]
		[InlineData(UtilityConnections.Down, "down")]
		[InlineData(UtilityConnections.Left, "left")]
		[InlineData(UtilityConnections.Right, "right")]
		[InlineData(UtilityConnections.Up | UtilityConnections.Down, "up, down")]
		[InlineData(UtilityConnections.Left | UtilityConnections.Right, "left, right")]
		[InlineData(UtilityConnections.Up | UtilityConnections.Left, "up, left")]
		[InlineData(UtilityConnections.Up | UtilityConnections.Right, "up, right")]
		[InlineData(UtilityConnections.Down | UtilityConnections.Left, "left, down")]
		[InlineData(UtilityConnections.Down | UtilityConnections.Right, "right, down")]
		[InlineData(UtilityConnections.Down | UtilityConnections.Left | UtilityConnections.Right, "left, down, right")]
		[InlineData(UtilityConnections.Up | UtilityConnections.Left | UtilityConnections.Right, "left, up, right")]
		[InlineData(UtilityConnections.Up | UtilityConnections.Down | UtilityConnections.Right, "up, right, down")]
		[InlineData(UtilityConnections.Up | UtilityConnections.Down | UtilityConnections.Left, "up, left, down")]
		[InlineData(UtilityConnections.Up | UtilityConnections.Down | UtilityConnections.Left | UtilityConnections.Right, "up, right, down, left")]
		public void ShapeTonesFollowTheConnections(UtilityConnections connections, string expected) {
			Assert.Equal(expected, Describe(DirectionTones.ForShape(connections)));
		}

		[Fact]
		public void ScannerDirectionOnTheSameCellIsOneCentredTone() {
			var steps = DirectionTones.ForScanner(0, 0);
			Assert.Single(steps);
			Assert.Equal(DirectionTones.ToneHorizontal, steps[0].Tone);
			Assert.Equal(DirectionTones.PanCenter, steps[0].Pan);
			Assert.Equal(1f, steps[0].Volume);
		}

		// A diagonal: the vertical tone, then the horizontal one panned to its
		// side, each quieter with the distance along its own axis.
		[Fact]
		public void ScannerDirectionDiagonalIsVerticalThenSide() {
			var steps = DirectionTones.ForScanner(-150, 50);
			Assert.Equal("up, left", Describe(steps));
			Assert.Equal(0.55f, steps[0].Volume, 3);
			Assert.Equal(0.1f, steps[1].Volume, 3);
		}

		[Theory]
		[InlineData(0, -3, "down")]
		[InlineData(4, 0, "right")]
		public void ScannerDirectionStraightIsOneTone(int dx, int dy, string expected) {
			Assert.Equal(expected, Describe(DirectionTones.ForScanner(dx, dy)));
		}

		// A diagonal follow step is the vertical tone panned to the side.
		[Theory]
		[InlineData(1, 1, DirectionTones.ToneUp, DirectionTones.PanRight)]
		[InlineData(-2, -1, DirectionTones.ToneDown, DirectionTones.PanLeft)]
		[InlineData(-1, 0, DirectionTones.ToneHorizontal, DirectionTones.PanLeft)]
		[InlineData(0, 3, DirectionTones.ToneUp, DirectionTones.PanCenter)]
		public void FollowStepTone(int dx, int dy, int tone, float pan) {
			Assert.True(DirectionTones.ForMove(dx, dy, out var step));
			Assert.Equal(tone, step.Tone);
			Assert.Equal(pan, step.Pan);
		}

		[Fact]
		public void FollowStepWithoutMoveIsSilent() {
			Assert.False(DirectionTones.ForMove(0, 0, out _));
		}

		// ---- temperature band ----

		[Theory]
		[InlineData(2, 3, "temp_rising")]
		[InlineData(5, 1, "temp_falling")]
		[InlineData(3, 3, null)]
		[InlineData(TemperatureBand.Vacuum, 4, null)]
		[InlineData(4, TemperatureBand.Vacuum, null)]
		public void TemperatureBandClip(int previous, int band, string expected) {
			Assert.Equal(expected, TemperatureBandEarconSet.Clip(previous, band));
		}

		// ---- the tones themselves ----

		// 55 ms with 5 ms fades: silent at both ends, so a tone never clicks.
		[Fact]
		public void SegmentToneFadesInAndOut() {
			var samples = ToneGenerator.SegmentSamples(709f, DirectionTones.SegmentSeconds, DirectionTones.FadeSeconds, new[] { 1f, 0.9f });
			Assert.Equal((int)(ToneGenerator.SampleRate * DirectionTones.SegmentSeconds), samples.Length);
			Assert.Equal(0f, samples[0]);
			Assert.True(Math.Abs(samples[samples.Length - 1]) < 0.01f);
			Assert.True(samples.Max(Math.Abs) > 1f); // the second harmonic adds to the first
		}

		// The flow tone's loop holds whole cycles: the sample after the last is
		// the first again, so the loop has no seam.
		[Fact]
		public void FlowToneLoopsWithoutASeam() {
			var samples = ToneGenerator.LoopSamples(262f, 1f);
			double next = Math.Sin(2.0 * Math.PI * 262f * samples.Length / ToneGenerator.SampleRate);
			Assert.True(Math.Abs(next - samples[0]) < 1e-3);
		}

		// ---- settings ----

		[Theory]
		[InlineData("tile_cursor.passability_earcons", false, "tile_cursor.passability_volume", 25)]
		[InlineData("tile_cursor.footstep_earcons", true, "tile_cursor.footstep_volume", 150)]
		[InlineData("tile_cursor.temperature_band_earcons", false, "tile_cursor.temperature_band_volume", 25)]
		[InlineData("scanner.scanner_direction_earcons", false, "scanner.scanner_direction_volume", 15)]
		[InlineData("utility.utility_presence_earcons", false, "utility.utility_presence_volume", 100)]
		[InlineData("utility.pipe_shape_earcons", false, "utility.pipe_shape_volume", 15)]
		[InlineData("utility.flow_sonification", false, "utility.flow_sonification_volume", 5)]
		[InlineData("misc.follow_movement_earcons", false, "misc.follow_movement_volume", 11)]
		[InlineData("misc.sweeper_pickup_earcons", true, "misc.sweeper_pickup_volume", 100)]
		public void EarconSettingsKeepTheir182Defaults(string switchPath, bool on, string volumePath, int percent) {
			ModSettings.Reset();
			try {
				AudioSettings.Register();
				ModSettings.Reindex();
				Assert.Equal(on, ModSettings.GetSetting<BoolSetting>(switchPath).Default);
				var volume = ModSettings.GetSetting<IntSetting>(volumePath);
				Assert.Equal(percent, volume.Default);
				Assert.Equal(0, volume.Min);
				Assert.Equal(200, volume.Max);
			} finally {
				AudioSettings.Reset();
				ModSettings.Reset();
			}
		}
	}
}
