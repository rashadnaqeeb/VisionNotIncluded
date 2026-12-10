using System.Collections.Generic;
using HarmonyLib;

namespace OniAccess.Events.Colony {
	/// <summary>
	/// A duplicant trapped, and freed again, on any world. The game's own alert
	/// is a row of the diagnostics sidebar, which flashes only for the active
	/// world and at most once in 300 game seconds: a player looking at another
	/// world could lose a duplicant to a day of silent starvation. The game
	/// evaluates every world's diagnostic all the same, so the change is caught
	/// there. Rocket interiors never count as trapped (the game's own check).
	///
	/// The state per world belongs to one loaded game and starts afresh with
	/// the next. It is kept up to date while a save settles, so the game
	/// replaying its state is not news later; the trapped line itself is held
	/// over a load, since a duplicant trapped in the save must still be told,
	/// and is dropped if the world is no longer trapped when it would be
	/// spoken. While the mod is switched off nothing is kept, so the first
	/// check once it is back on announces what changed meanwhile.
	/// </summary>
	[HarmonyPatch(typeof(TrappedDuplicantDiagnostic), nameof(TrappedDuplicantDiagnostic.CheckTrapped))]
	internal static class TrappedDuplicantDiagnostic_CheckTrapped_Patch {
		private static void Postfix(TrappedDuplicantDiagnostic __instance, ColonyDiagnostic.DiagnosticResult __result) {
			if (!ReferenceEquals(TrappedDuplicants.Game, Game.Instance)) TrappedDuplicants.Restart(Game.Instance);
			bool trapped = __result.opinion == ColonyDiagnostic.DiagnosticResult.Opinion.Bad;
			var duplicant = trapped ? __result.clickThroughTarget?.second : null;
			int worldId = __instance.worldID;
			TrappedDuplicants.Observe(worldId, trapped, ModToggle.IsEnabled,
				() => {
					var identity = duplicant != null ? duplicant.GetComponent<MinionIdentity>() : null;
					return identity != null ? identity.GetProperName() : (string)STRINGS.UI.COLONY_DIAGNOSTICS.TRAPPEDDUPLICANTDIAGNOSTIC.STUCK;
				},
				duplicant != null ? new EventPlace(worldId, Grid.PosToCell(duplicant)) : (EventPlace?)null);
		}
	}

	/// <summary>The trapped state of each world, and the lines its changes raise.</summary>
	public static class TrappedDuplicants {
		private static readonly Dictionary<int, bool> _trappedByWorld = new Dictionary<int, bool>();
		// The name heard when the world's duplicant was trapped, for the freed line.
		private static readonly Dictionary<int, string> _nameByWorld = new Dictionary<int, string>();

		/// <summary>The game the state belongs to.</summary>
		public static object Game { get; private set; }

		public static void Restart(object game) {
			Reset();
			Game = game;
		}

		/// <summary>One check of a world. <paramref name="name"/> is asked only for a newly
		/// trapped world. With the mod off nothing is kept.</summary>
		public static void Observe(int worldId, bool trapped, bool modOn, System.Func<string> name, EventPlace? place) {
			if (!modOn) return;
			_trappedByWorld.TryGetValue(worldId, out bool was);
			_trappedByWorld[worldId] = trapped;
			if (trapped == was) return;

			if (trapped) {
				string who = name();
				_nameByWorld[worldId] = who;
				EventDispatcher.Raise(new EventWithSound(GameEvents.DupeTrapped,
					string.Format(STRINGS.ONIACCESS.SPEECH.DUPE_TRAPPED, who), "Diagnostic_Active_Bad", place,
					stillTrue: () => _trappedByWorld.TryGetValue(worldId, out bool now) && now));
			} else {
				if (!_nameByWorld.TryGetValue(worldId, out string who))
					who = STRINGS.UI.COLONY_DIAGNOSTICS.TRAPPEDDUPLICANTDIAGNOSTIC.STUCK;
				_nameByWorld.Remove(worldId);
				EventDispatcher.Raise(new EventWithSound(GameEvents.DupeFreed,
					string.Format(STRINGS.ONIACCESS.SPEECH.DUPE_UNTRAPPED, who), "HUD_Click", null));
			}
		}

		public static void Reset() {
			_trappedByWorld.Clear();
			_nameByWorld.Clear();
			Game = null;
		}
	}
}
