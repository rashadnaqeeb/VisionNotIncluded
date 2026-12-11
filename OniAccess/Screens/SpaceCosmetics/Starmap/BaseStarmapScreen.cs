using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The base game starmap (the game's <c>StarmapScreen</c>), in three parts:
	///  - Rockets: each rocket with its state; going into one makes it the game's selected rocket
	///    (its row in the game's list is pressed) and lists its details.
	///  - Destinations: by distance; Enter presses the destination's planet on the game's map,
	///    which selects it and, for a grounded selected rocket, makes it that rocket's
	///    destination. Focus then goes to the details.
	///  - Destination details: the selected destination's details, then the game's analyze
	///    button.
	/// Space launches the selected rocket from anywhere in the screen by pressing the game's
	/// launch button.
	///
	/// The selected rocket and destination are the game's own (the screen's current launch
	/// condition manager and selected destination), which its launch and analyze buttons act on.
	/// The game brings a selected command module's rocket and destination when the screen opens;
	/// with no rocket, the telescope's analysis target is selected. The screen opens on the
	/// details when a destination is selected and no rocket is.
	/// </summary>
	public sealed class BaseStarmapScreen: GameScreen<StarmapScreen> {
		public static readonly InputCategory Keys = new InputCategory("starmap", () => STRINGS.ONIACCESS.STARMAP.HANDLER_NAME, inMenus: true).LiveWith(InputCategory.UI);
		private static readonly InputCategory[] Categories = { Keys, InputCategory.UI };
		private const string RocketsStop = "rockets";
		private const string DestinationsStop = "destinations";
		private const string DetailsStop = "details";

		// The rockets whose details the player has opened, by spacecraft id: going into a rocket
		// also selects it in the game, so whether its group is open is the screen's own.
		private readonly HashSet<int> _open = new HashSet<int>();

		public BaseStarmapScreen(StarmapScreen view) : base(view) { }

		public static void RegisterInput() {
			InputManager.Register("starmap.launch", () => STRINGS.ONIACCESS.STARMAP.LAUNCH_HELP, Keys, () => {
				if (ScreenManager.Focused is BaseStarmapScreen screen) screen.Launch();
			}).AddBinding(KeyCode.Space);
		}

		public override string ScreenName => Spoken.Text(View.titleBarLabel);
		public override IReadOnlyList<InputCategory> InputCategories => Categories;

		public override object InitialFocusStop =>
			View.currentLaunchConditionManager == null && View.selectedDestination != null ? DetailsStop : RocketsStop;

		// Destinations are found by name inside their distance; rockets and the details' sections
		// by their own lines, from any depth.
		public override SearchScope SearchScope =>
			Equals(Navigation.FocusedStop, DestinationsStop) ? SearchScope.Leaves : SearchScope.Roots;

		public override void OnPush() {
			base.OnPush();
			_open.Clear();
			// With no rocket selected, the telescope's target, as the telescope's button opens it.
			var view = View;
			var manager = SpacecraftManager.instance;
			if (view.currentLaunchConditionManager != null || !manager.HasAnalysisTarget()) return;
			var target = manager.GetDestination(manager.GetStarmapAnalysisDestinationID());
			if (view.selectedDestination != target && !Press.Click(PlanetButton(view, target)))
				Log.Error("Starmap: the telescope's target is not shown on the map; its details are not selected");
		}

		private static Spacecraft ActiveRocket(StarmapScreen view) =>
			view.currentLaunchConditionManager == null ? null
				: SpacecraftManager.instance.GetSpacecraftFromLaunchConditionManager(view.currentLaunchConditionManager);

		private static MultiToggle PlanetButton(StarmapScreen view, SpaceDestination dest) =>
			view.planetWidgets[dest].visualizers[0].button;

		protected override void Build(GraphBuilder b, StarmapScreen view) {
			var active = ActiveRocket(view);
			Rockets(b, view);
			Destinations(b, view, active);
			Details(b, view, active);
		}

		// ---- rockets ----

		private void Rockets(GraphBuilder b, StarmapScreen view) {
			b.BeginStop(RocketsStop);
			b.PushContext(STRINGS.ONIACCESS.STARMAP.ROCKETS_TAB, null);
			var rockets = SpacecraftManager.instance.GetSpacecraft();
			if (rockets.Count == 0) b.Line("rockets.none", () => STRINGS.ONIACCESS.STARMAP.NO_ROCKETS);
			foreach (var rocket in rockets) {
				var header = GraphNodes.Group(() => StarmapHelper.RocketLabel(rocket));
				header.Announcements = new List<NodeAnnouncement>(header.Announcements) {
					GraphNodes.SelectedPart(() => ActiveRocket(View) == rocket),
				};
				header.SearchText = () => rocket.GetRocketName();
				header.Target = RowToggle(view, rocket);
				header.OnOpen = () => Open(rocket);
				header.OnClose = () => _open.Remove(rocket.id);
				string key = "rocket:" + rocket.id;
				b.BeginGroup(ControlId.Referenced(rocket.launchConditions, key), header, open: _open.Contains(rocket.id));
				// A closed rocket's sections are not built: type-ahead finds rockets by name.
				if (_open.Contains(rocket.id))
					foreach (var section in StarmapSections.Of(rocket)) Section(b, rocket.launchConditions, key, section);
				b.EndGroup();
			}
			b.PopContext();
		}

		private static MultiToggle RowToggle(StarmapScreen view, Spacecraft rocket) =>
			view.listRocketRows[rocket].GetComponent<MultiToggle>();

		// Going into a rocket selects it in the game, by its row in the game's rocket list. While
		// the game shows another rocket's details its list is hidden: its button back to the list
		// is pressed first, as a player would.
		private void Open(Spacecraft rocket) {
			_open.Add(rocket.id);
			var view = View;
			if (view.currentLaunchConditionManager == rocket.launchConditions) return;
			if (!view.listPanel.activeInHierarchy) Press.Click(view.showRocketsButton);
			Press.Click(RowToggle(view, rocket));
			if (view.currentLaunchConditionManager != rocket.launchConditions)
				Log.Error("Starmap: pressing the row of " + rocket.GetRocketName() + " did not select it; Space would launch another rocket");
		}

		// ---- destinations ----

		private void Destinations(GraphBuilder b, StarmapScreen view, Spacecraft active) {
			b.BeginStop(DestinationsStop);
			b.PushContext(active != null && active.state == Spacecraft.MissionState.Grounded
				? string.Format(STRINGS.ONIACCESS.STARMAP.DESTINATIONS_TAB_WITH_ROCKET, active.GetRocketName())
				: (string)STRINGS.ONIACCESS.STARMAP.DESTINATIONS_TAB, null);
			var destinations = StarmapHelper.Destinations;
			if (destinations.Count == 0) b.Line("destinations.none", () => STRINGS.ONIACCESS.STARMAP.NO_DESTINATIONS);
			foreach (int tier in StarmapHelper.PopulatedTiers()) {
				int t = tier;
				b.BeginGroup(ControlId.Structural("tier:" + t), GraphNodes.Group(() => StarmapHelper.TierLabel(t)));
				foreach (var dest in destinations) {
					if (dest.OneBasedDistance != t) continue;
					var planet = PlanetButton(view, dest);
					// The game gives a planet beyond the explored distances no click.
					var node = GraphNodes.Button(() => StarmapHelper.DestinationLabel(dest), () => Choose(dest),
						() => planet.onClick != null, () => STRINGS.ONIACCESS.STARMAP.TOO_FAR);
					node.Target = planet;
					b.AddItem(ControlId.Referenced(dest, "destination:" + dest.id), node);
				}
				b.EndGroup();
			}
			b.PopContext();
		}

		// The game's planet is pressed, not SpacecraftManager.SetSpacecraftDestination called: its
		// click is StarmapScreen.SelectDestination, which selects the destination (what the analyze
		// button acts on) and assigns it to a grounded selected rocket. The game picks nothing for a
		// rocket in flight; its button back to the rocket list is pressed first, as a player would,
		// and no rocket is selected then.
		private void Choose(SpaceDestination dest) {
			var view = View;
			var rocket = ActiveRocket(view);
			if (rocket != null && rocket.state != Spacecraft.MissionState.Grounded) Press.Click(view.showRocketsButton);
			var planet = PlanetButton(view, dest);
			if (!Press.Click(planet)) {
				Log.Error("Starmap: the planet of " + StarmapHelper.DestinationName(dest) + " is not shown on the map; it cannot be picked");
				return;
			}
			if (view.selectedDestination != dest) {
				Press.Refused();
				// A planet too far out: the line's own "unavailable" and reason answer.
				if (planet.onClick != null) Tts.Speak(STRINGS.ONIACCESS.STARMAP.ROCKET_NOT_GROUNDED, SpeechKind.KeyAnswer);
				return;
			}
			rocket = ActiveRocket(view);
			string name = StarmapHelper.DestinationName(dest);
			bool assigned = rocket != null && SpacecraftManager.instance.GetSpacecraftDestination(rocket.launchConditions) == dest;
			Tts.Speak(assigned ? string.Format(STRINGS.ONIACCESS.STARMAP.DESTINATION_ASSIGNED, name, rocket.GetRocketName()) : name,
				SpeechKind.KeyAnswer);
			Navigation.FocusStop(DetailsStop);
		}

		// ---- destination details ----

		private static void Details(GraphBuilder b, StarmapScreen view, Spacecraft active) {
			b.BeginStop(DetailsStop);
			b.PushContext(STRINGS.ONIACCESS.STARMAP.DETAILS_TAB, null);
			var dest = view.selectedDestination;
			if (dest == null) {
				b.Line("details.none", () => STRINGS.ONIACCESS.STARMAP.NO_DESTINATION_SELECTED);
			} else {
				string key = "destination:" + dest.id;
				// The game names the button by what a press does now: analyse, pause analysis, or
				// analysis complete (no click then). Enter on any line of the details presses it too.
				var analyze = view.analyzeButton;
				foreach (var section in StarmapSections.Of(dest, active))
					Section(b, dest, key, section, () => AnalyzeFromLine(analyze, dest));
				b.Button(analyze, () => analyze.onClick != null);
			}
			b.PopContext();
		}

		// ---- shared ----

		private static void Section(GraphBuilder b, object owner, string key, StarmapSection section, System.Action activate = null) {
			string sectionKey = key + ":" + section.Key;
			b.BeginGroup(ControlId.Referenced(owner, sectionKey), GraphNodes.Group(section.Name));
			foreach (var line in section.Lines) {
				var node = GraphNodes.Text(line.Text);
				if (activate != null) node.OnActivate = activate;
				b.AddItem(ControlId.Referenced(line.Ref ?? owner, sectionKey + ":" + line.Key), node);
			}
			b.EndGroup();
		}

		// Enter on a line of a destination's details: the game's analyze button, as from the
		// button itself. The press is answered from where it left the analysis, since the
		// focused line is not the button.
		private static void AnalyzeFromLine(MultiToggle analyze, SpaceDestination dest) {
			if (StarmapHelper.IsAnalyzed(dest)) {
				Press.Refused();
				Tts.Speak(STRINGS.UI.STARMAP.ANALYSIS_COMPLETE, SpeechKind.KeyAnswer);
				return;
			}
			Press.Click(analyze);
			bool analyzing = SpacecraftManager.instance.GetStarmapAnalysisDestinationID() == dest.id;
			Tts.Speak(analyzing ? STRINGS.ONIACCESS.STARMAP.ANALYSIS_STARTED : STRINGS.ONIACCESS.STARMAP.ANALYSIS_SUSPENDED, SpeechKind.KeyAnswer);
		}

		// ---- launch ----

		// The game's launch button, which launches the selected rocket to its destination. The
		// game refuses in silence when a condition fails; LaunchWatch says which.
		private void Launch() {
			var view = View;
			var rocket = ActiveRocket(view);
			if (rocket == null) {
				Press.Refused();
				Tts.Speak(STRINGS.ONIACCESS.STARMAP.NO_ROCKET_SELECTED, SpeechKind.KeyAnswer);
				return;
			}
			if (rocket.state != Spacecraft.MissionState.Grounded) {
				Press.Refused();
				Tts.Speak(STRINGS.ONIACCESS.STARMAP.ROCKET_NOT_GROUNDED, SpeechKind.KeyAnswer);
				return;
			}
			if (!Press.Click(view.launchButton)) {
				Log.Error("Starmap: the launch button is not shown while " + rocket.GetRocketName() + " is selected; it cannot be launched");
				return;
			}
			// The button refuses with the game's own sound.
			if (SpacecraftManager.instance.GetSpacecraftDestination(rocket.launchConditions) == null) {
				Tts.Speak(STRINGS.UI.STARMAP.ROCKETSTATUS.NODESTINATION, SpeechKind.KeyAnswer);
				return;
			}
			LaunchWatch.Start(rocket);
		}
	}
}
