using System.IO;
using OniAccess.Map.Cursor;
using OniAccess.Map.Cursor.Readout;
using OniAccess.Map.Extras.Sweeper;
using OniAccess.Map.Scanner;

namespace OniAccess.Audio {
	/// <summary>
	/// Sonification and earcons.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	///
	/// The cursor's sounds hang off <see cref="TileCursor.Moved"/> and
	/// <see cref="TileCursor.Blocked"/> (<see cref="LandingAudio"/>). The
	/// scanner calls <see cref="ScannerDirectionEarcon.Play"/>, the Auto-Sweeper
	/// pickup calls <see cref="SweeperPickupEarcon.OnPickup"/>. All sound goes
	/// through the game's FMOD core system, as ONI turns Unity's audio off.
	/// </summary>
	internal static class AudioRegistration {
		private static bool _stopped;

		/// <summary>The area's keys: <c>InputManager.Register(...)</c>, and its own input categories.</summary>
		public static void RegisterInput() { }

		/// <summary>The area's settings and events, before the saved settings load.</summary>
		public static void RegisterSettings() => AudioSettings.Register();

		/// <summary>The area's screens: <c>ScreenManager.RegisterGame</c> and <c>ScreenManager.Register</c>.</summary>
		public static void RegisterScreens() { }

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() {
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

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() {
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

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself.</summary>
		public static void Dispose() {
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
