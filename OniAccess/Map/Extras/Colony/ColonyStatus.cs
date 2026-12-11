using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Speech;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// The colony status keys on the map: Q the cycle and the hour, Shift+Q the
	/// time played, S a summary of the world being looked at. All read live
	/// from the game when the key is pressed.
	/// </summary>
	internal static class ColonyStatus {
		internal static void RegisterInput() {
			// Q takes the game's MoveRelocateTo on the map; Move To stays in the selected thing's actions.
			InputManager.Register("map.cycle_status", () => STRINGS.ONIACCESS.GAME_STATE.READ_CYCLE_STATUS, MapInput.Category, CycleStatus)
				.AddBinding(KeyCode.Q);
			InputManager.Register("map.time_played", () => STRINGS.ONIACCESS.GAME_STATE.READ_TIME_PLAYED, MapInput.Category, TimePlayed)
				.AddBinding(KeyCode.Q, shift: true);
			// S takes the game's camera pan down, which the mod has no use for.
			InputManager.Register("map.colony_status", () => STRINGS.ONIACCESS.GAME_STATE.READ_COLONY_STATUS, MapInput.Category, Summary)
				.AddBinding(KeyCode.S);
		}

		// "Block 5, cycle 12", then the world's alert. The cycle is the one the
		// clock shows: GameClock's own count starts at zero.
		private static void CycleStatus() {
			string line = string.Format(STRINGS.ONIACCESS.GAME_STATE.CYCLE_STATUS, GameUtil.GetCurrentCycle(), ScheduleManager.GetCurrentHour());
			var world = ClusterManager.Instance.activeWorld;
			if (world.IsRedAlert()) line += ", " + STRINGS.MISC.NOTIFICATIONS.REDALERT.NAME;
			else if (world.IsYellowAlert()) line += ", " + STRINGS.MISC.NOTIFICATIONS.YELLOWALERT.NAME;
			Tts.Speak(line, SpeechKind.KeyAnswer);
		}

		private static void TimePlayed() {
			float hours = GameClock.Instance.GetTimePlayedInSeconds() / 3600f;
			Tts.Speak(string.Format(STRINGS.UI.ASTEROIDCLOCK.TIME_PLAYED, hours.ToString("0.00")), SpeechKind.KeyAnswer);
		}

		private static void Summary() {
			var parts = new List<string>();
			int worldId = ClusterManager.Instance.activeWorldId;
			Part(parts, "demolior", Demolior);
			Part(parts, "dupes", () => Duplicants(worldId));
			Part(parts, "sick", () => Sick(worldId));
			Part(parts, "rations", () => Rations(worldId));
			Part(parts, "stress", () => Stress(worldId));
			Part(parts, "electrobanks", () => Electrobanks(worldId));
			if (parts.Count == 0) return;
			string status = string.Join(", ", parts);
			// The world's name, where there is another world to tell it from.
			var active = ClusterManager.Instance.activeWorld;
			if (ClusterManager.Instance.WorldContainers.Exists(w => w != active && w.IsDiscovered))
				status = string.Format(STRINGS.ONIACCESS.GAME_STATE.WORLD_STATUS, active.GetComponent<ClusterGridEntity>().Name, status);
			Tts.Speak(status, SpeechKind.KeyAnswer);
		}

		// Each part on its own: one that fails costs the player only that part.
		private static void Part(List<string> parts, string name, System.Func<string> read) {
			try {
				string part = read();
				if (part != null) parts.Add(part);
			} catch (System.Exception e) {
				Log.Error("ColonyStatus: the " + name + " part failed: " + e);
			}
		}

		// Prehistoric Planet: the impactor's health and the time to impact.
		private static string Demolior() {
			if (!Game.IsDlcActiveForCurrentSave(DlcManager.DLC4_ID)) return null;
			var instance = GameplayEventManager.Instance.GetGameplayEventInstance(Db.Get().GameplayEvents.LargeImpactor.Id);
			if (instance == null) return null;
			var smi = (LargeImpactorEvent.StatesInstance)instance.smi;
			if (smi.impactorInstance == null) return null;
			var status = smi.impactorInstance.GetSMI<LargeImpactorStatus.Instance>();
			if (status == null) return null;
			int percent = status.Health * 100 / status.def.MAX_HEALTH;
			return string.Format(STRINGS.ONIACCESS.DEMOLIOR.STATUS, percent, GameUtil.GetFormattedCycles(status.TimeRemainingBeforeCollision));
		}

		// With Spaced Out, this world's count over the colony's.
		private static string Duplicants(int worldId) {
			int here = Components.LiveMinionIdentities.GetWorldItems(worldId).Count;
			if (DlcManager.FeatureClusterSpaceEnabled())
				return string.Format(STRINGS.ONIACCESS.GAME_STATE.DUPES_CLUSTER, here, Components.LiveMinionIdentities.Count);
			return string.Format(here == 1 ? STRINGS.ONIACCESS.BIG_CURSOR.DUPE_SINGULAR : STRINGS.ONIACCESS.BIG_CURSOR.DUPE_PLURAL, here);
		}

		private static string Sick(int worldId) {
			int sick = 0;
			foreach (var minion in Components.LiveMinionIdentities.GetWorldItems(worldId))
				if (minion.GetComponent<MinionModifiers>().sicknesses.IsInfected()) sick++;
			return sick > 0 ? string.Format(STRINGS.ONIACCESS.GAME_STATE.SICK, sick) : null;
		}

		private static string Rations(int worldId) {
			var inventory = ClusterManager.Instance.GetWorld(worldId).worldInventory;
			float kcal = WorldResourceAmountTracker<RationTracker>.Get().CountAmount(null, inventory);
			string line = string.Format(STRINGS.ONIACCESS.GAME_STATE.RATIONS, GameUtil.GetFormattedCalories(kcal));
			return WithTrend(line, TrackerTool.Instance.GetWorldTracker<KCalTracker>(worldId), 500f);
		}

		// The highest stress on the world.
		private static string Stress(int worldId) {
			float stress = Mathf.Round(GameUtil.GetMaxStressInActiveWorld());
			string line = string.Format(STRINGS.ONIACCESS.GAME_STATE.STRESS, (int)stress);
			return WithTrend(line, TrackerTool.Instance.GetWorldTracker<StressTracker>(worldId), 1f);
		}

		// Bionic Booster: the electrobanks' charge, while a bionic duplicant lives on the world.
		private static string Electrobanks(int worldId) {
			if (!Game.IsDlcActiveForCurrentSave(DlcManager.DLC3_ID) || WorldResourceAmountTracker<ElectrobankTracker>.Get() == null)
				return null;
			bool bionic = false;
			foreach (var minion in Components.LiveMinionIdentities.GetWorldItems(worldId))
				if (minion.model == BionicMinionConfig.MODEL) {
					bionic = true;
					break;
				}
			if (!bionic) return null;
			var inventory = ClusterManager.Instance.GetWorld(worldId).worldInventory;
			float joules = WorldResourceAmountTracker<ElectrobankTracker>.Get().CountAmount(null, out _, inventory, true);
			string line = string.Format(STRINGS.ONIACCESS.GAME_STATE.ELECTROBANKS, GameUtil.GetFormattedJoules(joules));
			return WithTrend(line, TrackerTool.Instance.GetWorldTracker<ElectrobankJoulesTracker>(worldId), 10000f);
		}

		/// <summary>
		/// "rising" or "falling" when the average of the last 30 game seconds is
		/// beyond the threshold from that of the last 150. The tracker's own
		/// delta is not used: its baseline starts at -1 and reads as a rise
		/// until it has a full history.
		/// </summary>
		private static string WithTrend(string line, WorldTracker tracker, float threshold) {
			if (tracker == null) return line;
			float change = tracker.GetAverageValue(30f) - tracker.GetAverageValue(150f);
			if (change > threshold) return line + ", " + STRINGS.ONIACCESS.RESOURCES.RISING;
			if (change < -threshold) return line + ", " + STRINGS.ONIACCESS.RESOURCES.FALLING;
			return line;
		}
	}
}
