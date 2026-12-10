using HarmonyLib;

namespace OniAccess.Events.GameFixes {
	/// <summary>
	/// The game muffles every sound while paused (its SpeedPausedMigrated mixer
	/// snapshot). A blind player pauses to listen, so the snapshot is stopped as
	/// soon as it starts: the game's sounds and the mod's earcons play clearly
	/// while paused. Not tied to the mod's on and off switch.
	/// </summary>
	[HarmonyPatch(typeof(SpeedControlScreen), nameof(SpeedControlScreen.Pause))]
	internal static class SpeedControlScreen_Pause_Patch {
		static void Postfix() {
			AudioMixer.instance.Stop(AudioMixerSnapshots.Get().SpeedPausedMigrated,
				FMOD.Studio.STOP_MODE.IMMEDIATE);
		}
	}
}
