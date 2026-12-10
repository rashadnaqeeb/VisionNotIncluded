#if DEBUG
using System;
using OniAccess.Util;

namespace OniAccess.Dev {
	/// <summary>
	/// Holds everything the game plays muted while the driver has the game, and
	/// gives it back when the player takes over.
	///
	/// Two mute flags are held, and no level is written: FMOD's master channel
	/// group, which every sound ends in (the mod's earcons play on the core
	/// system and never pass a Studio bus), and the Studio master bus. The game
	/// sets neither flag anywhere, so clearing them returns the audio to exactly
	/// what the player's volume settings say. Nothing in the game plays through
	/// Unity's own audio: its video players are set to no audio output.
	///
	/// The flags are read back and set again every frame, so whatever resets
	/// them (a new audio device from the options screen, a bank reload) costs at
	/// most one frame.
	/// </summary>
	public sealed class DevAudioMute {
		private const string MasterBus = "bus:/";

		private readonly Func<bool> _ready;
		private readonly Func<bool> _muted;
		private readonly Func<bool, string> _set;
		private bool _held;
		private bool _failed;

		/// <summary>The live FMOD system.</summary>
		public DevAudioMute() : this(FmodReady, FmodMuted, FmodSet) { }

		/// <summary>The seam for the offline tests: <paramref name="set"/>
		/// returns null, or what went wrong.</summary>
		public DevAudioMute(Func<bool> ready, Func<bool> muted, Func<bool, string> set) {
			_ready = ready;
			_muted = muted;
			_set = set;
		}

		/// <summary>Once per frame, with whether the driver has the game.</summary>
		public void Tick(bool quiet) {
			if (quiet) {
				if (!_ready()) return;
				if (!_muted()) Set(true);
				_held = true;
			} else if (_held) {
				_held = false;
				if (_ready()) Set(false);
			}
		}

		/// <summary>What the flags say now, for the routes that report state.</summary>
		public string Describe() {
			if (!_ready()) return "no, FMOD is not up yet";
			return _muted() ? "yes" : "no";
		}

		private void Set(bool on) {
			string problem = _set(on);
			if (problem == null) {
				_failed = false;
				return;
			}
			// Once per run of failures, not once per frame.
			if (!_failed) Log.Error("Dev audio mute: could not " + (on ? "mute" : "unmute") + " the game's audio: " + problem);
			_failed = true;
		}

		// IsInitialized reads the manager without creating it; every other member
		// of RuntimeManager would start FMOD early.
		private static bool FmodReady() => FMODUnity.RuntimeManager.IsInitialized;

		private static bool FmodMuted() {
			if (FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out FMOD.ChannelGroup group) != FMOD.RESULT.OK)
				return false;
			if (group.getMute(out bool groupMuted) != FMOD.RESULT.OK || !groupMuted) return false;
			// No master bus before the master bank is loaded: nothing of Studio's to mute yet.
			if (FMODUnity.RuntimeManager.StudioSystem.getBus(MasterBus, out FMOD.Studio.Bus bus) != FMOD.RESULT.OK)
				return true;
			return bus.getMute(out bool busMuted) == FMOD.RESULT.OK && busMuted;
		}

		private static string FmodSet(bool on) {
			FMOD.RESULT r = FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out FMOD.ChannelGroup group);
			if (r != FMOD.RESULT.OK) return "getMasterChannelGroup: " + r;
			if (on) NoteWhen(group);
			r = group.setMute(on);
			if (r != FMOD.RESULT.OK) return "master channel group setMute: " + r;
			if (FMODUnity.RuntimeManager.StudioSystem.getBus(MasterBus, out FMOD.Studio.Bus bus) != FMOD.RESULT.OK)
				return null;
			r = bus.setMute(on);
			return r == FMOD.RESULT.OK ? null : "master bus setMute: " + r;
		}

		// One log line each time audible sound is about to be muted: how long the
		// game had been running, and how many sounds were playing. Zero channels
		// means nothing was heard before the mute took hold.
		private static void NoteWhen(FMOD.ChannelGroup group) {
			if (group.getMute(out bool already) == FMOD.RESULT.OK && already) return;
			FMODUnity.RuntimeManager.CoreSystem.getChannelsPlaying(out int playing, out int _);
			Log.Info("Dev audio mute: muted " + UnityEngine.Time.realtimeSinceStartup.ToString("0.00")
				+ " s after the game started, frame " + UnityEngine.Time.frameCount + ", " + playing + " channels playing then");
		}
	}
}
#endif
