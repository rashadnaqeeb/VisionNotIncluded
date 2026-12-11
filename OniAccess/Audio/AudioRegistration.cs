using System.IO;
using OniAccess.Map.Cursor;
using OniAccess.Map.Cursor.Readout;
using OniAccess.Map.Extras.Sweeper;
using OniAccess.Map.Scanner;

namespace OniAccess.Audio {
	/// <summary>
	/// Sonification and earcons.
	///
	/// The cursor's sounds hang off <see cref="TileCursor.Moved"/> and
	/// <see cref="TileCursor.Blocked"/> (<see cref="LandingAudio"/>). The
	/// scanner calls <see cref="ScannerDirectionEarcon.Play"/>, the Auto-Sweeper
	/// pickup calls <see cref="SweeperPickupEarcon.OnPickup"/>. All sound goes
	/// through the game's FMOD core system, as ONI turns Unity's audio off.
	/// </summary>
	internal sealed class AudioRegistration: Area {
		public override string Name => "audio";
		public override bool TicksWhileAside => true;

		private static bool _stopped;

		public override void RegisterSettings() => AudioSettings.Register();

		public override void Start() {
			AudioLibrary.Load(Path.Combine(Mod.ModDir, "audio"));
			ShapeEarconPlayer.Start();
			ScannerDirectionEarcon.Start();
			FollowMovementEarcon.Start();
			Sonifier.Start();
			TileCursor.Moved += LandingAudio.OnMoved;
			TileCursor.Blocked += LandingAudio.OnBlocked;
			TileCursor.Stayed += LandingAudio.OnStayed;
			Sweepers.PickupCompleted += SweeperPickupEarcon.OnPickup;
			TileScanner.Landed += ScannerDirectionEarcon.Play;
			// The shape is heard, so the readout does not say it.
			LineShapes.ShapesSpoken = () => !AudioSettings.PipeShape.On;
		}

		public override void Tick() {
			// Off, the crash dialog up, or out of a game: nothing sounds, and nothing waits to.
			if (ModToggle.StandsAside || Game.Instance == null) {
				if (!_stopped) StopAll();
				_stopped = true;
				return;
			}
			_stopped = false;
			LandingAudio.Tick();
			FollowMovementEarcon.Tick();
			EarconScheduler.Tick();
			ShapeEarconPlayer.Tick();
			ScannerDirectionEarcon.Tick();
			SonifierController.Tick();
			Sonifier.Tick();
		}

		private static void StopAll() {
			AudioTrace.Write("everything stopped: the mod is off or the game is gone");
			EarconScheduler.StopAll();
			ShapeEarconPlayer.CancelAll();
			SonifierController.Stop();
			LandingAudio.Reset();
			FollowMovementEarcon.Reset();
			// The flow tone's fade needs frames that will not come.
			Sonifier.StopNow();
		}

		public override void Dispose() {
			TileCursor.Moved -= LandingAudio.OnMoved;
			TileCursor.Blocked -= LandingAudio.OnBlocked;
			TileCursor.Stayed -= LandingAudio.OnStayed;
			Sweepers.PickupCompleted -= SweeperPickupEarcon.OnPickup;
			TileScanner.Landed -= ScannerDirectionEarcon.Play;
			LineShapes.Reset();
			LandingAudio.Reset();
			// Channels stopped before the sounds they play are released.
			EarconScheduler.StopAll();
			SonifierController.Stop();
			Sonifier.Dispose();
			ShapeEarconPlayer.Dispose();
			ScannerDirectionEarcon.Dispose();
			FollowMovementEarcon.Dispose();
			AudioLibrary.ReleaseAll();
			AudioSettings.Reset();
			_stopped = false;
		}
	}
}
