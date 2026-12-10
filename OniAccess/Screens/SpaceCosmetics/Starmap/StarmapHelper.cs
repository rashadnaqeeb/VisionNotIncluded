using System;
using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// What the base game starmap says about rockets and destinations, read from the game's
	/// spacecraft and destination data. Every line is a function read when it is spoken; the
	/// lists only say which lines there are now.
	/// </summary>
	internal static class StarmapHelper {
		/// <summary>One line: what it stands for (a module, a condition; null for the section's
		/// own subject), a key stable for that thing, and its text.</summary>
		internal struct Line {
			public object Ref;
			public string Key;
			public Func<string> Text;
		}

		/// <summary>A titled list of lines (the game's breakdown lists).</summary>
		internal sealed class Section {
			public readonly string Key;
			public readonly Func<string> Name;
			public readonly List<Line> Lines = new List<Line>();

			public Section(string key, Func<string> name) {
				Key = key;
				Name = name;
			}

			/// <summary>Add a line. A line's key must be unique in the section, as
			/// identities are compared by key: a line that stands for an object (a
			/// condition, a module, a research opportunity) has the object's own id in
			/// its key, and an object the game lists twice gets the number of the
			/// repeat. Every line is kept, as the game lists it.</summary>
			public void Add(string key, Func<string> text, object reference = null) {
				if (reference != null) key += ":" + ObjectKey(reference);
				int seen = 0;
				foreach (var line in Lines)
					if (line.Key == key || line.Key.StartsWith(key + "#", StringComparison.Ordinal)) seen++;
				Lines.Add(new Line { Ref = reference, Key = seen == 0 ? key : key + "#" + seen, Text = text });
			}

			private static int ObjectKey(object reference) =>
				reference is UnityEngine.Object unity ? unity.GetInstanceID() : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(reference);
		}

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

		private static string AnalysisAmount(SpaceDestination dest) =>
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

		private static string TimeLeft(Spacecraft rocket) {
			string boosted = rocket.controlStationBuffTimeRemaining > 0f ? STRINGS.UI.STARMAP.ROCKETSTATUS.BOOSTED_TIME_MODIFIER.text : "";
			return boosted + GameUtil.GetFormattedCycles(rocket.GetTimeLeft());
		}

		private static string Progress(Spacecraft rocket) {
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

		private static List<GameObject> Modules(CommandModule cmd) {
			var network = new List<GameObject>();
			AttachableBuilding.CollectAttachedBuildings(cmd.GetComponent<AttachableBuilding>(), network);
			return network;
		}

		// A game label and its value. Some of the game's labels end in a colon of their own.
		private static string Labelled(string label, string value) =>
			label.TrimEnd().EndsWith(":") ? label.TrimEnd() + " " + value : label + ": " + value;

		private static string Tonnes(float kg) => GameUtil.GetFormattedMass(kg, GameUtil.TimeSlice.None, GameUtil.MetricMassFormat.Tonne);

		/// <summary>The rocket's details, in the game's list titles and order: mission status,
		/// launch checklist, range, mass, fuel, oxidizer, storage, passengers, modules. A list
		/// with nothing in it is left out.</summary>
		internal static List<Section> RocketSections(Spacecraft rocket) {
			var sections = new List<Section>();
			var lcm = rocket.launchConditions;
			var cmd = lcm.GetComponent<CommandModule>();
			var stats = cmd.rocketStats;

			var status = new Section("status", () => STRINGS.UI.STARMAP.LISTTITLES.MISSIONSTATUS);
			status.Add("state", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATUS.STATUS, StatusText(rocket)));
			if (rocket.state != Spacecraft.MissionState.Grounded)
				status.Add("time", () => string.Format(STRINGS.ONIACCESS.STARMAP.TIME_LEFT,
					STRINGS.UI.STARMAP.ROCKETSTATUS.TIMEREMAINING, TimeLeft(rocket), Progress(rocket)));
			sections.Add(status);

			var checklist = new Section("checklist", () => STRINGS.UI.STARMAP.LISTTITLES.LAUNCHCHECKLIST);
			foreach (var condition in lcm.GetLaunchConditionList()) {
				var c = condition;
				checklist.Add("check", () => {
					var state = c.EvaluateCondition();
					return ChecklistLine(state, c.GetStatusMessage(state), c.GetStatusTooltip(state));
				}, c);
			}
			sections.Add(checklist);

			var range = new Section("range", () => STRINGS.UI.STARMAP.LISTTITLES.MAXRANGE);
			range.Add("oxidizable", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.TOTAL_OXIDIZABLE_FUEL, GameUtil.GetFormattedMass(stats.GetTotalOxidizableFuel())));
			range.Add("engine", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.ENGINE_EFFICIENCY, GameUtil.GetFormattedEngineEfficiency(stats.GetEngineEfficiency())));
			range.Add("oxidizer", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.OXIDIZER_EFFICIENCY, GameUtil.GetFormattedPercent(stats.GetAverageOxidizerEfficiency())));
			if (stats.GetBoosterThrust() != 0f)
				range.Add("booster", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.SOLID_BOOSTER, GameUtil.GetFormattedDistance(stats.GetBoosterThrust() * 1000f)));
			range.Add("thrust", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.TOTAL_THRUST, GameUtil.GetFormattedDistance(stats.GetTotalThrust() * 1000f)));
			range.Add("total", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.TOTAL_RANGE, GameUtil.GetFormattedDistance(stats.GetRocketMaxDistance() * 1000f)));
			sections.Add(range);

			var mass = new Section("mass", () => STRINGS.UI.STARMAP.LISTTITLES.MASS);
			mass.Add("dry", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.DRY_MASS, Tonnes(stats.GetDryMass())));
			mass.Add("wet", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.WET_MASS, Tonnes(stats.GetWetMass())));
			mass.Add("total", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATUS.TOTAL, Tonnes(stats.GetTotalMass())));
			sections.Add(mass);

			var modules = Modules(cmd);
			var fuel = new Section("fuel", () => STRINGS.UI.STARMAP.LISTTITLES.FUEL);
			var oxidizer = new Section("oxidizer", () => STRINGS.UI.STARMAP.LISTTITLES.OXIDIZER);
			var storage = new Section("storage", () => STRINGS.UI.STARMAP.LISTTITLES.STORAGE);
			var names = new Section("modules", () => STRINGS.UI.STARMAP.LISTTITLES.MODULES);
			foreach (var module in modules) {
				var m = module;
				var tank = m.GetComponent<IFuelTank>();
				if (!tank.IsNullOrDestroyed()) fuel.Add("fuel", () => FuelLine(m, tank, stats.GetEngineFuelTag()), m);
				var oxTank = m.GetComponent<OxidizerTank>();
				if (oxTank != null)
					foreach (var held in oxTank.GetOxidizersAvailable()) {
						if (held.Value <= 0f) continue;
						var tag = held.Key;
						oxidizer.Add("oxidizer:" + tag.Name, () => $"{m.GetProperName()} ({tag.Name}): {Tonnes(OxidizerHeld(oxTank, tag))}", m);
					}
				var bay = m.GetComponent<CargoBay>();
				if (bay != null) {
					var held = m.GetComponent<Storage>();
					storage.Add("storage", () => $"{m.GetProperName()}: {GameUtil.GetFormattedMass(held.MassStored())} / {GameUtil.GetFormattedMass(held.capacityKg)}", m);
				}
				names.Add("module", () => m.GetProperName(), m);
			}
			if (fuel.Lines.Count > 0) sections.Add(fuel);
			if (oxidizer.Lines.Count > 0) sections.Add(oxidizer);
			if (storage.Lines.Count > 0) sections.Add(storage);

			var crew = lcm.GetComponent<MinionStorage>();
			if (crew != null && crew.GetStoredMinionInfo().Count > 0) {
				var passengers = new Section("passengers", () => STRINGS.UI.STARMAP.LISTTITLES.PASSENGERS);
				passengers.Add("count", () => crew.GetStoredMinionInfo().Count.ToString());
				sections.Add(passengers);
			}
			if (names.Lines.Count > 0) sections.Add(names);
			return sections;
		}

		// The tank lists only what it holds: an oxidizer used up since the list was made holds none.
		private static float OxidizerHeld(OxidizerTank tank, Tag tag) =>
			tank.GetOxidizersAvailable().TryGetValue(tag, out float kg) ? kg : 0f;

		// "{module} ({fuel}): {mass}", or the game's "no engine" where the rocket has no engine
		// to name a fuel, as the game's own fuel list says.
		private static string FuelLine(GameObject module, IFuelTank tank, Tag fuelTag) {
			if (!fuelTag.IsValid) return $"{module.GetProperName()}: {STRINGS.UI.STARMAP.ROCKETSTATS.NO_ENGINE}";
			return $"{module.GetProperName()} ({ElementLoader.GetElement(fuelTag).name}): {Tonnes(tank.Storage.GetAmountAvailable(fuelTag))}";
		}

		// ---- destination details ----

		/// <summary>The destination's details, as today: a section named after it (distance,
		/// description, and "locked in" while the active rocket flies to it), analysis, and once
		/// analysed research, mass, composition, resources and artifacts. With a grounded active
		/// rocket, composition and resources say whether it has the cargo bay for each.</summary>
		internal static List<Section> DestinationSections(SpaceDestination dest, Spacecraft activeRocket) {
			var sections = new List<Section>();
			var type = dest.GetDestinationType();
			bool analyzed = IsAnalyzed(dest);

			var header = new Section("header", () => DestinationName(dest));
			header.Add("distance", () => TierLabel(dest.OneBasedDistance));
			if (analyzed && !string.IsNullOrEmpty(type.description)) header.Add("description", () => type.description);
			if (activeRocket != null && activeRocket.state != Spacecraft.MissionState.Grounded
				&& SpacecraftManager.instance.GetSpacecraftDestination(activeRocket.launchConditions) == dest)
				header.Add("lockedin", () => STRINGS.UI.STARMAP.ROCKETSTATUS.LOCKEDIN);
			sections.Add(header);

			var analysis = new Section("analysis", () => STRINGS.UI.STARMAP.LISTTITLES.ANALYSIS);
			analysis.Add("amount", () => IsAnalyzed(dest) ? (string)STRINGS.UI.STARMAP.ANALYSIS_COMPLETE : AnalysisAmount(dest));
			if (SpacecraftManager.instance.GetStarmapAnalysisDestinationID() == dest.id)
				analysis.Add("telescope", () => STRINGS.ONIACCESS.STARMAP.ANALYZING_THIS);
			sections.Add(analysis);

			if (!analyzed) return sections;

			if (dest.researchOpportunities.Count > 0) {
				var research = new Section("research", () => STRINGS.UI.STARMAP.LISTTITLES.RESEARCH);
				foreach (var opportunity in dest.researchOpportunities) {
					var o = opportunity;
					research.Add("research", () => ResearchLine(o), o);
				}
				sections.Add(research);
			}

			var mass = new Section("mass", () => STRINGS.UI.STARMAP.LISTTITLES.MASS);
			mass.Add("current", () => Labelled(STRINGS.UI.STARMAP.CURRENT_MASS, Tonnes(dest.CurrentMass)));
			mass.Add("maximum", () => Labelled(STRINGS.UI.STARMAP.MAXIMUM_MASS, Tonnes(type.maxiumMass)));
			mass.Add("minimum", () => Labelled(STRINGS.UI.STARMAP.MINIMUM_MASS, Tonnes(type.minimumMass)));
			mass.Add("replenish", () => Labelled(STRINGS.UI.STARMAP.REPLENISH_RATE, GameUtil.GetFormattedMass(type.replishmentPerCycle, GameUtil.TimeSlice.None, GameUtil.MetricMassFormat.Kilogram)));
			sections.Add(mass);

			var composition = new Section("composition", () => STRINGS.UI.STARMAP.LISTTITLES.WORLDCOMPOSITION);
			foreach (var held in dest.recoverableElements) {
				var element = ElementLoader.FindElementByHash(held.Key);
				// Some elements have no name; the game's list shows them blank.
				if (element == null || string.IsNullOrEmpty(ElementName(element))) continue;
				var hash = held.Key;
				composition.Add("element:" + hash, () => CompositionLine(dest, element, hash, activeRocket));
			}
			foreach (var opportunity in dest.researchOpportunities) {
				if (opportunity.completed || opportunity.discoveredRareResource == SimHashes.Void) continue;
				var o = opportunity;
				composition.Add("undiscovered", () => Labelled(STRINGS.UI.STARMAP.COMPOSITION_UNDISCOVERED, STRINGS.UI.STARMAP.COMPOSITION_UNDISCOVERED_AMOUNT), o);
			}
			if (composition.Lines.Count > 0) sections.Add(composition);

			var resources = new Section("resources", () => STRINGS.UI.STARMAP.LISTTITLES.RESOURCES);
			foreach (var entity in dest.GetRecoverableEntities()) {
				var prefab = Assets.GetPrefab(entity.Key);
				resources.Add("entity:" + entity.Key.Name, () => EntityCompatibility(prefab.GetProperName(), activeRocket));
			}
			if (resources.Lines.Count > 0) sections.Add(resources);

			var drops = type.artifactDropTable;
			if (drops != null && drops.rates.Count > 0) {
				var artifacts = new Section("artifacts", () => STRINGS.UI.STARMAP.LISTTITLES.ARTIFACTS);
				foreach (var rate in drops.rates) {
					var r = rate;
					artifacts.Add("tier:" + r.first.name_key, () => $"{Strings.Get(r.first.name_key)}: {GameUtil.GetFormattedPercent(r.second / drops.totalWeight * 100f)}");
				}
				sections.Add(artifacts);
			}
			return sections;
		}

		private static string ResearchLine(SpaceDestination.ResearchOpportunity o) {
			bool rare = o.discoveredRareResource != SimHashes.Void;
			string format = o.completed
				? (rare ? STRINGS.ONIACCESS.STARMAP.RESEARCH_COMPLETE_RARE : STRINGS.ONIACCESS.STARMAP.RESEARCH_COMPLETE)
				: (rare ? STRINGS.ONIACCESS.STARMAP.RESEARCH_INCOMPLETE_RARE : STRINGS.ONIACCESS.STARMAP.RESEARCH_INCOMPLETE);
			return string.Format(format, o.description, o.dataValue);
		}

		private static string ElementName(Element element) =>
			string.IsNullOrEmpty(element.name) ? element.tag.ProperName() : element.name;

		private static string CompositionLine(SpaceDestination dest, Element element, SimHashes hash, Spacecraft rocket) {
			float total = dest.GetTotalMass();
			float percent = total > 0f ? dest.GetResourceValue(hash, dest.recoverableElements[hash]) / total * 100f : 0f;
			string amount = percent <= 1f ? (string)STRINGS.UI.STARMAP.COMPOSITION_SMALL_AMOUNT : GameUtil.GetFormattedPercent(percent);
			return CargoCompatibility($"{ElementName(element)}: {amount}", element, rocket);
		}

		// ---- cargo ----

		private static bool HasBay(Spacecraft rocket, CargoBay.CargoType type) {
			foreach (var module in Modules(rocket.launchConditions.GetComponent<CommandModule>())) {
				var bay = module.GetComponent<CargoBay>();
				if (bay != null && bay.storageType == type) return true;
			}
			return false;
		}

		private static string Compatibility(string line, Spacecraft rocket, CargoBay.CargoType type, string bayPrefab) {
			if (rocket == null || rocket.state != Spacecraft.MissionState.Grounded) return line;
			return HasBay(rocket, type)
				? string.Format(STRINGS.ONIACCESS.STARMAP.LINE_CAN_CARRY, line)
				: string.Format(STRINGS.ONIACCESS.STARMAP.LINE_NEEDS_BAY, line, Assets.GetPrefab(bayPrefab.ToTag()).GetProperName());
		}

		// The line with "(can carry)" or "(needs: {bay})" for a grounded active rocket, by the
		// game's cargo bay for the element's state.
		private static string CargoCompatibility(string line, Element element, Spacecraft rocket) {
			if (element.IsGas) return Compatibility(line, rocket, CargoBay.CargoType.Gasses, "GasCargoBay");
			if (element.IsLiquid) return Compatibility(line, rocket, CargoBay.CargoType.Liquids, "LiquidCargoBay");
			if (element.IsSolid) return Compatibility(line, rocket, CargoBay.CargoType.Solids, "CargoBay");
			return line;
		}

		private static string EntityCompatibility(string line, Spacecraft rocket) =>
			Compatibility(line, rocket, CargoBay.CargoType.Entities, DlcManager.IsPureVanilla() ? "SpecialCargoBay" : "SpecialCargoBayCluster");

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
			return failing ? string.Join(", ", parts.ToArray()) : null;
		}

		// ---- formatting ----

		// As the game writes a distance on the starmap's rows.
		private static string DisplayDistance(float distanceInKm) => $"{distanceInKm:0} {STRINGS.UI.UNITSUFFIXES.DISTANCE.KILOMETER}";
	}
}
