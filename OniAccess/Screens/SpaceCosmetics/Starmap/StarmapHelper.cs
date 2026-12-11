using System.Collections.Generic;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// What the base game starmap says about rockets and destinations, read from the game's
	/// spacecraft and destination data: their lines in the lists, and why a launch was
	/// refused. Their details are <see cref="StarmapSections"/>.
	/// </summary>
	internal static class StarmapHelper {
		// ---- destinations ----

		internal static List<SpaceDestination> Destinations => SpacecraftManager.instance.destinations;

		internal static bool IsAnalyzed(SpaceDestination dest) =>
			SpacecraftManager.instance.GetDestinationAnalysisState(dest) == SpacecraftManager.DestinationAnalysisState.Complete;

		/// <summary>The distances destinations are at (one-based), each once, nearest first.</summary>
		internal static List<int> Tiers(IEnumerable<int> distances) {
			var tiers = new SortedSet<int>(distances);
			return new List<int>(tiers);
		}

		internal static List<int> PopulatedTiers() {
			var distances = new List<int>();
			foreach (var dest in Destinations) distances.Add(dest.OneBasedDistance);
			return Tiers(distances);
		}

		internal static string TierLabel(int oneBasedDistance) => DisplayDistance(oneBasedDistance * 10000f);

		/// <summary>A destination's type name once analysed, else the game's unknown destination.
		/// Its name and its type name are always the same, so it is said once.</summary>
		internal static string DestinationName(SpaceDestination dest) =>
			IsAnalyzed(dest) ? dest.GetDestinationType().Name : (string)STRINGS.UI.STARMAP.UNKNOWN_DESTINATION;

		/// <summary>How far analysis has gone, in percent, from the game's score.</summary>
		internal static float AnalysisPercent(float score) => score / TUNING.ROCKETRY.DESTINATION_ANALYSIS.COMPLETE * 100f;

		internal static string AnalysisAmount(SpaceDestination dest) =>
			string.Format(STRINGS.UI.STARMAP.ANALYSIS_AMOUNT,
				GameUtil.GetFormattedPercent(AnalysisPercent(SpacecraftManager.instance.GetDestinationAnalysisScore(dest.id))));

		/// <summary>The list's label: the type name when analysed, the analysis progress when
		/// discovered, else the game's unknown destination.</summary>
		internal static string DestinationLabel(SpaceDestination dest) {
			switch (SpacecraftManager.instance.GetDestinationAnalysisState(dest)) {
				case SpacecraftManager.DestinationAnalysisState.Complete: return dest.GetDestinationType().Name;
				case SpacecraftManager.DestinationAnalysisState.Discovered: return AnalysisAmount(dest);
				default: return STRINGS.UI.STARMAP.UNKNOWN_DESTINATION;
			}
		}

		// ---- rockets ----

		internal static string StatusText(Spacecraft rocket) => StarmapScreen.GetTextForState(rocket.state, rocket).first;

		internal static string TimeLeft(Spacecraft rocket) {
			string boosted = rocket.controlStationBuffTimeRemaining > 0f ? STRINGS.UI.STARMAP.ROCKETSTATUS.BOOSTED_TIME_MODIFIER.text : "";
			return boosted + GameUtil.GetFormattedCycles(rocket.GetTimeLeft());
		}

		internal static string Progress(Spacecraft rocket) {
			float duration = rocket.GetDuration();
			float done = duration == 0f ? 0f : (1f - rocket.GetTimeLeft() / duration) * 100f;
			return GameUtil.GetFormattedPercent(done);
		}

		/// <summary>"{name}, {status}", and in flight the time left and how far it has come.</summary>
		internal static string RocketLabel(Spacecraft rocket) {
			string label = rocket.GetRocketName() + ", " + StatusText(rocket);
			if (rocket.state == Spacecraft.MissionState.Grounded) return label;
			return string.Format(STRINGS.ONIACCESS.STARMAP.ROCKET_IN_FLIGHT, label, TimeLeft(rocket), Progress(rocket));
		}

		/// <summary>A launch checklist line. The game's message is the same in every state and only
		/// a coloured dot differs, so the state leads and the tooltip, which differs, follows; the
		/// message stands in where the tooltip is empty.</summary>
		internal static string ChecklistLine(ProcessCondition.Status status, string message, string tooltip) {
			string detail = string.IsNullOrEmpty(tooltip) ? message : tooltip;
			string state;
			switch (status) {
				case ProcessCondition.Status.Ready: state = STRINGS.ONIACCESS.STARMAP.CHECK_READY; break;
				case ProcessCondition.Status.Warning: state = STRINGS.ONIACCESS.STARMAP.CHECK_WARNING; break;
				default: state = STRINGS.ONIACCESS.STARMAP.CHECK_NOT_READY; break;
			}
			return state + ": " + detail;
		}

		// ---- launch ----

		/// <summary>The launch conditions that fail or warn now, as the game lists them: each
		/// module's preparation and storage conditions (<c>GetLaunchConditionList</c>, which
		/// <c>CheckReadyToLaunch</c> checks), then each module's flight conditions
		/// (<c>CheckAbleToFly</c>). A condition the game lists twice is listed twice. A
		/// warning does not block a launch; it is listed with the failures so nothing the
		/// game shows is left out.</summary>
		internal static List<LaunchProblem> LaunchProblems(LaunchConditionManager lcm) {
			var problems = new List<LaunchProblem>();
			var conditions = lcm.GetLaunchConditionList();
			foreach (var module in lcm.rocketModules)
				module.PopulateConditionSet(ProcessCondition.ProcessConditionType.RocketFlight, conditions);
			foreach (var condition in conditions) {
				var status = condition.EvaluateCondition();
				if (status == ProcessCondition.Status.Ready) continue;
				problems.Add(new LaunchProblem {
					Warning = status == ProcessCondition.Status.Warning,
					Message = condition.GetStatusMessage(status),
					Tooltip = condition.GetStatusTooltip(status),
				});
			}
			return problems;
		}

		internal struct LaunchProblem {
			public bool Warning;
			public string Message;
			public string Tooltip;
		}

		/// <summary>Why a launch was refused: each failing condition as "{message}: {tooltip}"
		/// (the message alone where the tooltip is empty), and each warning as the checklist
		/// says it, joined with commas in the game's order. Null when nothing fails.</summary>
		internal static string RefusalText(IEnumerable<LaunchProblem> problems) {
			var parts = new List<string>();
			bool failing = false;
			foreach (var p in problems) {
				if (p.Warning) {
					parts.Add(ChecklistLine(ProcessCondition.Status.Warning, p.Message, p.Tooltip));
					continue;
				}
				failing = true;
				parts.Add(string.IsNullOrEmpty(p.Tooltip) ? p.Message : p.Message + ": " + p.Tooltip);
			}
			return failing ? string.Join(", ", parts) : null;
		}

		// ---- formatting ----

		// As the game writes a distance on the starmap's rows.
		private static string DisplayDistance(float distanceInKm) => $"{distanceInKm:0} {STRINGS.UI.UNITSUFFIXES.DISTANCE.KILOMETER}";
	}
}
