using System;
using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>One line: what it stands for (a module, a condition; null for the section's
	/// own subject), a key stable for that thing, and its text.</summary>
	internal struct StarmapLine {
		public object Ref;
		public string Key;
		public Func<string> Text;
	}

	/// <summary>A titled list of lines (the game's breakdown lists).</summary>
	internal sealed class StarmapSection {
		public readonly string Key;
		public readonly Func<string> Name;
		public readonly List<StarmapLine> Lines = new List<StarmapLine>();

		public StarmapSection(string key, Func<string> name) {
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
			Lines.Add(new StarmapLine { Ref = reference, Key = seen == 0 ? key : key + "#" + seen, Text = text });
		}

		private static int ObjectKey(object reference) =>
			reference is UnityEngine.Object unity ? unity.GetInstanceID() : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(reference);
	}

	/// <summary>
	/// The details of a rocket and of a destination on the base game starmap, under the game's
	/// list titles. Every line is a function read when it is spoken; the lists only say which
	/// lines there are now.
	/// </summary>
	internal static class StarmapSections {
		/// <summary>The rocket's details, in the game's list titles and order: mission status,
		/// launch checklist, range, mass, fuel, oxidizer, storage, passengers, modules. A list
		/// with nothing in it is left out.</summary>
		internal static List<StarmapSection> Of(Spacecraft rocket) {
			var cmd = rocket.launchConditions.GetComponent<CommandModule>();
			var stats = cmd.rocketStats;
			var modules = Modules(cmd);
			var sections = new List<StarmapSection> { MissionStatus(rocket), Checklist(rocket), Range(stats), Mass(stats) };
			AddFilled(sections, Fuel(modules, stats));
			AddFilled(sections, Oxidizer(modules));
			AddFilled(sections, Cargo(modules));
			AddFilled(sections, Passengers(rocket));
			AddFilled(sections, ModuleNames(modules));
			return sections;
		}

		/// <summary>The destination's details: a section named after it (distance, description,
		/// and "locked in" while the active rocket flies to it), analysis, and once analysed
		/// research, mass, composition, resources and artifacts. With a grounded active rocket,
		/// composition and resources say whether it has the cargo bay for each.</summary>
		internal static List<StarmapSection> Of(SpaceDestination dest, Spacecraft activeRocket) {
			var sections = new List<StarmapSection> { Header(dest, activeRocket), Analysis(dest) };
			if (!StarmapHelper.IsAnalyzed(dest)) return sections;
			AddFilled(sections, Research(dest));
			sections.Add(Mass(dest));
			AddFilled(sections, Composition(dest, activeRocket));
			AddFilled(sections, Resources(dest, activeRocket));
			AddFilled(sections, Artifacts(dest));
			return sections;
		}

		private static void AddFilled(List<StarmapSection> sections, StarmapSection section) {
			if (section.Lines.Count > 0) sections.Add(section);
		}

		// A game label and its value. Some of the game's labels end in a colon of their own.
		private static string Labelled(string label, string value) =>
			label.TrimEnd().EndsWith(":") ? label.TrimEnd() + " " + value : label + ": " + value;

		private static string Tonnes(float kg) => GameUtil.GetFormattedMass(kg, GameUtil.TimeSlice.None, GameUtil.MetricMassFormat.Tonne);

		// ---- a rocket ----

		private static List<GameObject> Modules(CommandModule cmd) {
			var network = new List<GameObject>();
			AttachableBuilding.CollectAttachedBuildings(cmd.GetComponent<AttachableBuilding>(), network);
			return network;
		}

		private static StarmapSection MissionStatus(Spacecraft rocket) {
			var status = new StarmapSection("status", () => STRINGS.UI.STARMAP.LISTTITLES.MISSIONSTATUS);
			status.Add("state", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATUS.STATUS, StarmapHelper.StatusText(rocket)));
			if (rocket.state != Spacecraft.MissionState.Grounded)
				status.Add("time", () => string.Format(STRINGS.ONIACCESS.STARMAP.TIME_LEFT,
					STRINGS.UI.STARMAP.ROCKETSTATUS.TIMEREMAINING, StarmapHelper.TimeLeft(rocket), StarmapHelper.Progress(rocket)));
			return status;
		}

		private static StarmapSection Checklist(Spacecraft rocket) {
			var checklist = new StarmapSection("checklist", () => STRINGS.UI.STARMAP.LISTTITLES.LAUNCHCHECKLIST);
			foreach (var condition in rocket.launchConditions.GetLaunchConditionList())
				checklist.Add("check", () => {
					var state = condition.EvaluateCondition();
					return StarmapHelper.ChecklistLine(state, condition.GetStatusMessage(state), condition.GetStatusTooltip(state));
				}, condition);
			return checklist;
		}

		private static StarmapSection Range(RocketStats stats) {
			var range = new StarmapSection("range", () => STRINGS.UI.STARMAP.LISTTITLES.MAXRANGE);
			range.Add("oxidizable", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.TOTAL_OXIDIZABLE_FUEL, GameUtil.GetFormattedMass(stats.GetTotalOxidizableFuel())));
			range.Add("engine", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.ENGINE_EFFICIENCY, GameUtil.GetFormattedEngineEfficiency(stats.GetEngineEfficiency())));
			range.Add("oxidizer", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.OXIDIZER_EFFICIENCY, GameUtil.GetFormattedPercent(stats.GetAverageOxidizerEfficiency())));
			if (stats.GetBoosterThrust() != 0f)
				range.Add("booster", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.SOLID_BOOSTER, GameUtil.GetFormattedDistance(stats.GetBoosterThrust() * 1000f)));
			range.Add("thrust", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.TOTAL_THRUST, GameUtil.GetFormattedDistance(stats.GetTotalThrust() * 1000f)));
			range.Add("total", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.TOTAL_RANGE, GameUtil.GetFormattedDistance(stats.GetRocketMaxDistance() * 1000f)));
			return range;
		}

		private static StarmapSection Mass(RocketStats stats) {
			var mass = new StarmapSection("mass", () => STRINGS.UI.STARMAP.LISTTITLES.MASS);
			mass.Add("dry", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.DRY_MASS, Tonnes(stats.GetDryMass())));
			mass.Add("wet", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATS.WET_MASS, Tonnes(stats.GetWetMass())));
			mass.Add("total", () => Labelled(STRINGS.UI.STARMAP.ROCKETSTATUS.TOTAL, Tonnes(stats.GetTotalMass())));
			return mass;
		}

		private static StarmapSection Fuel(List<GameObject> modules, RocketStats stats) {
			var fuel = new StarmapSection("fuel", () => STRINGS.UI.STARMAP.LISTTITLES.FUEL);
			foreach (var module in modules) {
				var tank = module.GetComponent<IFuelTank>();
				if (!tank.IsNullOrDestroyed()) fuel.Add("fuel", () => FuelLine(module, tank, stats.GetEngineFuelTag()), module);
			}
			return fuel;
		}

		private static StarmapSection Oxidizer(List<GameObject> modules) {
			var oxidizer = new StarmapSection("oxidizer", () => STRINGS.UI.STARMAP.LISTTITLES.OXIDIZER);
			foreach (var module in modules) {
				var tank = module.GetComponent<OxidizerTank>();
				if (tank == null) continue;
				foreach (var held in tank.GetOxidizersAvailable()) {
					if (held.Value <= 0f) continue;
					var tag = held.Key;
					oxidizer.Add("oxidizer:" + tag.Name, () => $"{module.GetProperName()} ({tag.Name}): {Tonnes(OxidizerHeld(tank, tag))}", module);
				}
			}
			return oxidizer;
		}

		private static StarmapSection Cargo(List<GameObject> modules) {
			var cargo = new StarmapSection("storage", () => STRINGS.UI.STARMAP.LISTTITLES.STORAGE);
			foreach (var module in modules) {
				if (module.GetComponent<CargoBay>() == null) continue;
				var held = module.GetComponent<Storage>();
				cargo.Add("storage", () => $"{module.GetProperName()}: {GameUtil.GetFormattedMass(held.MassStored())} / {GameUtil.GetFormattedMass(held.capacityKg)}", module);
			}
			return cargo;
		}

		private static StarmapSection Passengers(Spacecraft rocket) {
			var passengers = new StarmapSection("passengers", () => STRINGS.UI.STARMAP.LISTTITLES.PASSENGERS);
			var crew = rocket.launchConditions.GetComponent<MinionStorage>();
			if (crew != null && crew.GetStoredMinionInfo().Count > 0)
				passengers.Add("count", () => crew.GetStoredMinionInfo().Count.ToString());
			return passengers;
		}

		private static StarmapSection ModuleNames(List<GameObject> modules) {
			var names = new StarmapSection("modules", () => STRINGS.UI.STARMAP.LISTTITLES.MODULES);
			foreach (var module in modules) names.Add("module", () => module.GetProperName(), module);
			return names;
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

		// ---- a destination ----

		private static StarmapSection Header(SpaceDestination dest, Spacecraft activeRocket) {
			var header = new StarmapSection("header", () => StarmapHelper.DestinationName(dest));
			header.Add("distance", () => StarmapHelper.TierLabel(dest.OneBasedDistance));
			var type = dest.GetDestinationType();
			if (StarmapHelper.IsAnalyzed(dest) && !string.IsNullOrEmpty(type.description)) header.Add("description", () => type.description);
			if (activeRocket != null && activeRocket.state != Spacecraft.MissionState.Grounded
				&& SpacecraftManager.instance.GetSpacecraftDestination(activeRocket.launchConditions) == dest)
				header.Add("lockedin", () => STRINGS.UI.STARMAP.ROCKETSTATUS.LOCKEDIN);
			return header;
		}

		private static StarmapSection Analysis(SpaceDestination dest) {
			var analysis = new StarmapSection("analysis", () => STRINGS.UI.STARMAP.LISTTITLES.ANALYSIS);
			analysis.Add("amount", () => StarmapHelper.IsAnalyzed(dest) ? (string)STRINGS.UI.STARMAP.ANALYSIS_COMPLETE : StarmapHelper.AnalysisAmount(dest));
			if (SpacecraftManager.instance.GetStarmapAnalysisDestinationID() == dest.id)
				analysis.Add("telescope", () => STRINGS.ONIACCESS.STARMAP.ANALYZING_THIS);
			return analysis;
		}

		private static StarmapSection Research(SpaceDestination dest) {
			var research = new StarmapSection("research", () => STRINGS.UI.STARMAP.LISTTITLES.RESEARCH);
			foreach (var opportunity in dest.researchOpportunities)
				research.Add("research", () => ResearchLine(opportunity), opportunity);
			return research;
		}

		private static StarmapSection Mass(SpaceDestination dest) {
			var type = dest.GetDestinationType();
			var mass = new StarmapSection("mass", () => STRINGS.UI.STARMAP.LISTTITLES.MASS);
			mass.Add("current", () => Labelled(STRINGS.UI.STARMAP.CURRENT_MASS, Tonnes(dest.CurrentMass)));
			mass.Add("maximum", () => Labelled(STRINGS.UI.STARMAP.MAXIMUM_MASS, Tonnes(type.maxiumMass)));
			mass.Add("minimum", () => Labelled(STRINGS.UI.STARMAP.MINIMUM_MASS, Tonnes(type.minimumMass)));
			mass.Add("replenish", () => Labelled(STRINGS.UI.STARMAP.REPLENISH_RATE, GameUtil.GetFormattedMass(type.replishmentPerCycle, GameUtil.TimeSlice.None, GameUtil.MetricMassFormat.Kilogram)));
			return mass;
		}

		private static StarmapSection Composition(SpaceDestination dest, Spacecraft activeRocket) {
			var composition = new StarmapSection("composition", () => STRINGS.UI.STARMAP.LISTTITLES.WORLDCOMPOSITION);
			foreach (var held in dest.recoverableElements) {
				var element = ElementLoader.FindElementByHash(held.Key);
				// Some elements have no name; the game's list shows them blank.
				if (element == null || string.IsNullOrEmpty(ElementName(element))) continue;
				composition.Add("element:" + held.Key, () => CompositionLine(dest, element, held.Key, activeRocket));
			}
			foreach (var opportunity in dest.researchOpportunities)
				if (!opportunity.completed && opportunity.discoveredRareResource != SimHashes.Void)
					composition.Add("undiscovered", () => Labelled(STRINGS.UI.STARMAP.COMPOSITION_UNDISCOVERED, STRINGS.UI.STARMAP.COMPOSITION_UNDISCOVERED_AMOUNT), opportunity);
			return composition;
		}

		private static StarmapSection Resources(SpaceDestination dest, Spacecraft activeRocket) {
			var resources = new StarmapSection("resources", () => STRINGS.UI.STARMAP.LISTTITLES.RESOURCES);
			foreach (var entity in dest.GetRecoverableEntities()) {
				var prefab = Assets.GetPrefab(entity.Key);
				resources.Add("entity:" + entity.Key.Name, () => EntityCompatibility(prefab.GetProperName(), activeRocket));
			}
			return resources;
		}

		private static StarmapSection Artifacts(SpaceDestination dest) {
			var artifacts = new StarmapSection("artifacts", () => STRINGS.UI.STARMAP.LISTTITLES.ARTIFACTS);
			var drops = dest.GetDestinationType().artifactDropTable;
			if (drops != null)
				foreach (var rate in drops.rates)
					artifacts.Add("tier:" + rate.first.name_key, () => $"{Strings.Get(rate.first.name_key)}: {GameUtil.GetFormattedPercent(rate.second / drops.totalWeight * 100f)}");
			return artifacts;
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
	}
}
