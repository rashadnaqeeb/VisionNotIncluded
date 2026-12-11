using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// What is said of a duplicant or a bot when the tracking keys land on it,
	/// and its current errand. Everything is read from the live object.
	/// </summary>
	internal static class TrackedLines {
		private const string Separator = ", ";

		/// <summary>
		/// A duplicant: name, trapped, critical statuses, where it is from the
		/// cursor, errand. A bot: name (numbered among bots of the same name),
		/// statuses, where it is, errand.
		/// </summary>
		internal static string Announcement(GameObject target, List<GameObject> list, int cursorCell) {
			var parts = new List<string> { Name(target, list) };
			var minion = target.GetComponent<MinionIdentity>();
			if (minion != null) {
				if (IsTrapped(minion)) parts.Add(STRINGS.UI.COLONY_DIAGNOSTICS.TRAPPEDDUPLICANTDIAGNOSTIC.ALL_NAME);
				AddDuplicantStatuses(minion, parts);
			} else {
				AddBotStatuses(target, parts);
			}
			string position = GridDistance.FormatDistance(cursorCell, Grid.PosToCell(target));
			if (position.Length > 0) parts.Add(position);
			string errand = Errand(target);
			if (errand.Length > 0) parts.Add(errand);
			return string.Join(Separator, parts);
		}

		/// <summary>The name, with a number where two bots in the list share it
		/// ("Sweepy 2"), numbered in the order the game made them.</summary>
		internal static string Name(GameObject target, List<GameObject> list) {
			string name = target.GetProperName();
			if (target.GetComponent<MinionIdentity>() != null) return name;
			int number = 0, count = 0;
			foreach (var other in list) {
				if (other.GetProperName() != name) continue;
				count++;
				if (other == target) number = count;
			}
			return count > 1 ? string.Format(STRINGS.ONIACCESS.BOTS.NUMBERED, name, number) : name;
		}

		// ---- the errand ----

		/// <summary>
		/// The current errand: its type, then what it is for when that is not
		/// the worker itself (where a fetch delivers to), then for a duplicant
		/// the work's progress when the game shows a progress bar. "idle" when
		/// there is none, as a key press must be answered. Empty for an errand the game gives no name
		/// (a bot's own work).
		/// </summary>
		internal static string Errand(GameObject worker) => CurrentErrand(worker) ?? STRINGS.ONIACCESS.DUPES.IDLE;

		/// <summary>What a follow says when an errand has begun and
		/// <paramref name="errand"/> is the current one. With none, a bot is
		/// "idle", as the game names no errand for it; of a duplicant nothing is
		/// said (null), as the game's own Idle errand follows and is named.</summary>
		internal static string ErrandBegun(string errand, bool isDuplicant) =>
			errand ?? (isDuplicant ? null : (string)STRINGS.ONIACCESS.DUPES.IDLE);

		/// <summary>The current errand as <see cref="Errand"/> says it, or null when there is none.</summary>
		internal static string CurrentErrand(GameObject worker) {
			var driver = worker.GetComponent<ChoreDriver>();
			var chore = driver == null ? null : driver.GetCurrentChore();
			if (chore == null) return null;
			string task = chore.choreType.Name;
			string target = ChoreTarget(chore, worker);
			// A dig is done on the dig order, which is named "Dig" too.
			if (!string.IsNullOrEmpty(target) && target != task)
				task = task.Length == 0 ? target : task + Separator + target;
			if (worker.GetComponent<MinionIdentity>() != null) {
				var workable = worker.GetComponent<WorkerBase>().GetWorkable();
				if (workable != null && workable.showProgressBar) {
					float done = workable.GetPercentComplete();
					if (done >= 0f) task += Separator + GameUtil.GetFormattedPercent((int)(done * 100));
				}
			}
			return task;
		}

		private static string ChoreTarget(Chore chore, GameObject worker) {
			if (chore is FetchAreaChore fetchArea && fetchArea.smi.deliveries.Count > 0) {
				var destination = fetchArea.smi.deliveries[0].destination;
				if (destination != null) return destination.gameObject.GetProperName();
			}
			if (chore is FetchChore fetch && fetch.destination != null)
				return fetch.destination.gameObject.GetProperName();
			string target = chore.gameObject.GetProperName();
			return target == worker.GetProperName() ? null : target;
		}

		// ---- duplicants ----

		/// <summary>
		/// Trapped, by the game's own test (the Trapped Duplicants diagnostic):
		/// only a duplicant that is as good as idle, never in a rocket, and not
		/// when it can reach a busy duplicant, the Printing Pod, a warp receiver
		/// or its own bed.
		/// </summary>
		internal static bool IsTrapped(MinionIdentity minion) {
			var navigator = minion.GetComponent<Navigator>();
			int worldId = navigator.GetMyWorldId();
			if (ClusterManager.Instance.GetWorld(worldId).IsModuleInterior) return false;
			if (!ColonyDiagnosticUtility.Instance.worldDiagnostics.TryGetValue(worldId, out var diagnostics)) return false;
			var diagnostic = (TrappedDuplicantDiagnostic)diagnostics.Find(d => d is TrappedDuplicantDiagnostic);
			if (diagnostic == null) return false;
			// The diagnostic's own CheckTrapped answers for the whole world; its
			// two private tests answer for one duplicant.
			if (!diagnostic.CheckMinionBasicallyIdle(minion)) return false;
			foreach (var other in Components.LiveMinionIdentities.GetWorldItems(worldId))
				if (other != minion && !diagnostic.CheckMinionBasicallyIdle(other) && navigator.CanReach(other.GetComponent<IApproachable>()))
					return false;
			return !diagnostic.CanReachAnyEscape(minion, navigator);
		}

		private abstract class Check {
			public abstract string Read(MinionIdentity minion, KSelectable selectable);
		}

		private sealed class ItemCheck: Check {
			private readonly StatusItem _item;
			private readonly System.Func<string> _label;
			public ItemCheck(StatusItem item, System.Func<string> label) { _item = item; _label = label; }
			public override string Read(MinionIdentity minion, KSelectable selectable) => selectable.HasStatusItem(_item) ? _label() : null;
		}

		private sealed class TestCheck: Check {
			private readonly System.Func<MinionIdentity, bool> _test;
			private readonly System.Func<string> _label;
			public TestCheck(System.Func<MinionIdentity, bool> test, System.Func<string> label) { _test = test; _label = label; }
			public override string Read(MinionIdentity minion, KSelectable selectable) => _test(minion) ? _label() : null;
		}

		private sealed class NameCheck: Check {
			private readonly System.Func<MinionIdentity, string> _name;
			public NameCheck(System.Func<MinionIdentity, string> name) { _name = name; }
			public override string Read(MinionIdentity minion, KSelectable selectable) => _name(minion);
		}

		// The statuses a duplicant is announced with, in speaking order. Built
		// on first use: the game's database is not up when the module loads.
		private static Check[] _duplicantChecks;

		private static Check[] DuplicantChecks() {
			if (_duplicantChecks != null) return _duplicantChecks;
			var items = Db.Get().DuplicantStatusItems;
			var creatures = Db.Get().CreatureStatusItems;
			_duplicantChecks = new Check[] {
				new NameCheck(m => LiveName(m, items.SuffocatingIncapacitated)),
				new TestCheck(m => m.GetComponent<Health>().State == Health.HealthState.Incapacitated, () => STRINGS.ONIACCESS.DUPES.INCAPACITATED),
				new TestCheck(m => m.GetComponent<Health>().State == Health.HealthState.Critical, () => STRINGS.ONIACCESS.DUPES.HEALTH_CRITICAL),
				new TestCheck(m => m.GetComponent<Health>().State == Health.HealthState.Injured, () => STRINGS.ONIACCESS.DUPES.HEALTH_INJURED),
				new ItemCheck(items.SevereWounds, () => STRINGS.DUPLICANTS.STATUSITEMS.SEVEREWOUNDS.NAME),
				new ItemCheck(items.Suffocating, () => STRINGS.DUPLICANTS.STATUSITEMS.SUFFOCATING.NAME),
				new ItemCheck(items.HoldingBreath, () => STRINGS.DUPLICANTS.STATUSITEMS.HOLDINGBREATH.NAME),
				new ItemCheck(items.NervousBreakdown, () => STRINGS.DUPLICANTS.STATUSITEMS.NERVOUSBREAKDOWN.NAME),
				new ItemCheck(items.Stressed, () => STRINGS.DUPLICANTS.STATUSITEMS.STRESSED.NAME),
				new ItemCheck(creatures.Scalding, () => STRINGS.CREATURES.STATUSITEMS.SCALDING.NAME),
				new ItemCheck(items.ExitingHot, () => STRINGS.DUPLICANTS.STATUSITEMS.EXITINGHOT.NAME),
				new ItemCheck(items.ExitingCold, () => STRINGS.DUPLICANTS.STATUSITEMS.EXITINGCOLD.NAME),
				new TestCheck(m => m.GetComponent<MinionModifiers>().sicknesses.IsInfected(), () => STRINGS.ONIACCESS.DUPES.SICK),
				new ItemCheck(items.Starving, () => STRINGS.DUPLICANTS.STATUSITEMS.STARVING.NAME),
				new ItemCheck(items.EntombedChore, () => STRINGS.DUPLICANTS.STATUSITEMS.ENTOMBEDCHORE.NAME),
				new ItemCheck(items.Fleeing, () => STRINGS.DUPLICANTS.STATUSITEMS.FLEEING.NAME),
				new ItemCheck(items.BionicCriticalBattery, () => STRINGS.DUPLICANTS.STATUSITEMS.BIONICCRITICALBATTERY.NAME),
				new ItemCheck(items.BionicOfflineIncapacitated, () => STRINGS.DUPLICANTS.STATUSITEMS.BIONICOFFLINEINCAPACITATED.NAME),
				new NameCheck(WornSuit.GetName),
			};
			return _duplicantChecks;
		}

		private static void AddDuplicantStatuses(MinionIdentity minion, List<string> parts) {
			var selectable = minion.GetComponent<KSelectable>();
			foreach (var check in DuplicantChecks()) {
				string label = check.Read(minion, selectable);
				if (!string.IsNullOrEmpty(label)) parts.Add(label);
			}
		}

		// Read through the live entry: the item's own name holds a placeholder
		// (the time until death) that only the game fills in.
		private static string LiveName(MinionIdentity minion, StatusItem item) {
			foreach (var entry in minion.GetComponent<KSelectable>().GetStatusItemGroup())
				if (entry.item == item) return entry.GetName().Trim();
			return null;
		}

		// ---- bots ----

		private static StatusItem[] _botItems;

		// The statuses a bot is announced with, in speaking order, by the
		// status item's own name.
		private static StatusItem[] BotItems() {
			if (_botItems != null) return _botItems;
			var robots = Db.Get().RobotStatusItems;
			var creatures = Db.Get().CreatureStatusItems;
			var duplicants = Db.Get().DuplicantStatusItems;
			_botItems = new[] {
				robots.LowBattery,
				robots.LowBatteryNoCharge,
				robots.DeadBattery,
				robots.DeadBatteryFlydo,
				robots.CantReachStation,
				robots.DustBinFull,
				robots.Working,
				robots.UnloadingStorage,
				robots.MovingToChargeStation,
				creatures.HealthStatus,
				duplicants.UnreachableDock,
				duplicants.NoHomeDock,
				duplicants.RemoteWorkerLowPower,
				duplicants.RemoteWorkerOutOfPower,
				duplicants.RemoteWorkerHighGunkLevel,
				duplicants.RemoteWorkerFullGunkLevel,
				duplicants.RemoteWorkerLowOil,
				duplicants.RemoteWorkerOutOfOil,
			};
			return _botItems;
		}

		private static void AddBotStatuses(GameObject bot, List<string> parts) {
			var selectable = bot.GetComponent<KSelectable>();
			foreach (var item in BotItems())
				if (selectable.HasStatusItem(item)) parts.Add(item.Name);
		}

		internal static void Reset() {
			_duplicantChecks = null;
			_botItems = null;
		}
	}
}
