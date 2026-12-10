using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The destination screen of a new game (<c>ColonyDestinationSelectScreen</c>).
	///
	/// Which part the game shows is its own state, <c>selectedMenuTabIdx</c>:
	/// 1 is the destination (the cluster, Shuffle, Coordinates, Customize,
	/// Launch); 4, 3 and 2 are the customize parts (Settings, Scramble DLCs,
	/// Story Traits), which the game shows on its menu tabs once Customize has
	/// been pressed. The screen declares the part the game shows.
	///
	/// - The cluster line: Left and Right press the game's own arrows, which
	///   stop at the ends; picking a cluster makes the game reroll the seed.
	///   Enter opens the cluster's details (<see cref="DestinationInfoScreen"/>).
	/// - Shuffle presses the game's button and answers with each world's traits.
	/// - Customize presses the game's button, then the Settings tab. In the
	///   customize view Tab and Shift+Tab press the game's tabs, and Escape
	///   presses the Destination tab and the game's close control: the game's
	///   own close leaves the last tab selected, which hides Shuffle and
	///   Coordinates.
	///
	/// Everywhere else the game's Escape closes the new game flow.
	/// </summary>
	public sealed class DestinationScreen: GameScreen<ColonyDestinationSelectScreen> {
		/// <summary>Tab and Shift+Tab in the customize view.</summary>
		internal static readonly InputCategory CustomizeKeys = new InputCategory("colony_setup");

		private static readonly InputCategory[] CustomizeCategories = { CustomizeKeys, InputCategory.UI };
		private static readonly InputCategory[] MainCategories = { InputCategory.UI };

		// The game's tab indices, in the order Tab walks them.
		private const int DestinationTab = 1;
		private const int StoryTab = 2;
		private const int MixingTab = 3;
		private const int SettingsTab = 4;
		private static readonly int[] CustomizeOrder = { SettingsTab, MixingTab, StoryTab };

		public DestinationScreen(ColonyDestinationSelectScreen view) : base(view) { }

		internal static void RegisterInput() {
			InputManager.Register("colony_setup.next_tab", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, CustomizeKeys,
				() => (ScreenManager.Focused as DestinationScreen)?.CycleCustomize(1)).AddBinding(UnityEngine.KeyCode.Tab);
			InputManager.Register("colony_setup.prev_tab", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, CustomizeKeys,
				() => (ScreenManager.Focused as DestinationScreen)?.CycleCustomize(-1)).AddBinding(UnityEngine.KeyCode.Tab, shift: true);
		}

		public override string ScreenName => STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.TITLE;

		public override IReadOnlyList<InputCategory> InputCategories => Customizing(View) ? CustomizeCategories : MainCategories;

		// In the customize view Escape is the mod's (see CloseCustomize).
		public override bool BackGoesToGame => !Customizing(View);

		public override IEnumerable<ElementAction> GetActions() {
			if (Customizing(View)) yield return new ElementAction(ActionIds.Back, CloseCustomize);
		}

		public override void OnPush() {
			base.OnPush();
			// A field the game focuses takes the letters meant for type-ahead.
			if (View.coordinate.isFocused) View.coordinate.DeactivateInputField();
		}

		private static bool Customizing(ColonyDestinationSelectScreen view) {
			int tab = view.selectedMenuTabIdx;
			return tab == SettingsTab || tab == MixingTab || tab == StoryTab;
		}

		/// <summary>The cluster the game has picked, or null before the panel has its clusters.</summary>
		internal static ColonyDestinationAsteroidBeltData Belt(ColonyDestinationSelectScreen view) {
			var panel = view.destinationMapPanel;
			if (panel.clusterKeys == null || panel.selectedIndex < 0 || panel.selectedIndex >= panel.clusterKeys.Count) return null;
			return panel.asteroidData[panel.clusterKeys[panel.selectedIndex]];
		}

		protected override void Build(GraphBuilder b, ColonyDestinationSelectScreen view) {
			// Nothing until the cluster is there, so Shuffle is never read before it.
			if (Belt(view) == null) return;
			if (Customizing(view)) CustomizeParts.Build(b, view, view.selectedMenuTabIdx, StopKey(view.selectedMenuTabIdx));
			else BuildDestination(b, view);
		}

		internal static string StopKey(int tab) => "tab" + tab;

		// ---- the destination ----

		private static readonly ControlId ClusterId = ControlId.Structural("cluster");

		private void BuildDestination(GraphBuilder b, ColonyDestinationSelectScreen view) {
			b.BeginStop(StopKey(DestinationTab));
			var panel = view.destinationMapPanel;

			// The cluster's name and details are the line's value, so a cluster
			// picked with Left or Right, or rerolled by the game, is spoken.
			var cluster = GraphNodes.Picker(() => null, () => ClusterReadout.Summary(Belt(view)),
				sign => {
					if (!Press.Click(sign > 0 ? panel.rightArrowButton : panel.leftArrowButton)) Press.Refused();
				});
			cluster.SearchText = () => ClusterReadout.Name(Belt(view));
			cluster.OnActivate = () => PushChild(new DestinationInfoScreen(this));
			b.AddItem(ClusterId, cluster.WithTooltip(() => STRINGS.ONIACCESS.COLONY_SETUP.CLUSTER_SELECTOR_HINT));

			// The game rerolls the seed at once; the answer is the new traits.
			var shuffle = b.Button(view.shuffleButton);
			var refused = shuffle.StateText;
			shuffle.StateText = () => refused?.Invoke() ?? ClusterReadout.WorldTraits(Belt(view));

			b.TextField(view.coordinate, () => STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.COORDINATE);

			var customize = b.Button(view.customizeButton);
			var press = customize.OnActivate;
			customize.OnActivate = () => {
				press();
				OpenCustomize(view);
			};

			b.Button(view.launchButton);
			b.Button(view.backButton, label: () => BackLabel(view));
		}

		private static string BackLabel(ColonyDestinationSelectScreen view) {
			string text = Spoken.Texts(view.backButton);
			return Spoken.IsBlank(text) ? (string)STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.CANCEL : text;
		}

		// ---- the customize view ----

		// After the Customize button: the game shows its tabs with the
		// destination still selected. The Settings tab is pressed, as the player
		// would.
		private void OpenCustomize(ColonyDestinationSelectScreen view) {
			if (!view.customSettings.activeSelf) return; // the game refused the press
			if (!Customizing(view)) {
				if (!Press.Click(view.menuTabs[SettingsTab])) {
					Log.Error("Colony setup: the game's Settings tab is not showing after Customize was pressed");
					return;
				}
			}
			Navigation.FocusStop(StopKey(view.selectedMenuTabIdx), byKey: true);
		}

		// Tab and Shift+Tab: the next or previous customize part the game shows a tab for, going round.
		private void CycleCustomize(int step) {
			var view = View;
			var tabs = new List<int>();
			foreach (int tab in CustomizeOrder)
				if (Press.Shown(view.menuTabs[tab])) tabs.Add(tab);
			int at = tabs.IndexOf(view.selectedMenuTabIdx);
			if (at < 0) {
				Log.Error("Colony setup: the game's tab " + view.selectedMenuTabIdx + " is selected but not showing");
				return;
			}
			int next = at + step;
			bool wrapped = next < 0 || next >= tabs.Count;
			int target = tabs[(next % tabs.Count + tabs.Count) % tabs.Count];
			if (target != view.selectedMenuTabIdx && !Press.Click(view.menuTabs[target])) {
				Log.Error("Colony setup: the game's tab " + target + " could not be pressed");
				return;
			}
			Navigation.MoveSound(wrapped);
			Navigation.FocusStop(StopKey(target), byKey: true);
		}

		// Escape in the customize view: the Destination tab, then the game's
		// close control. The game's own close (CustomizeClose, its Escape here)
		// keeps the last tab selected. The Destination tab is pressed again
		// after the close where the game shows it only then.
		private void CloseCustomize() {
			var view = View;
			var destination = view.menuTabs[DestinationTab];
			if (Press.Shown(destination)) Press.Click(destination);
			var settings = view.newGameSettingsPanel;
			var close = Press.Shown(settings.closeButton) ? settings.closeButton : settings.background;
			if (Press.Shown(close)) Press.Click(close);
			if (view.selectedMenuTabIdx != DestinationTab && !Press.Click(destination)) {
				Log.Error("Colony setup: the game's Destination tab could not be pressed, so Shuffle and Coordinates stay hidden");
				return;
			}
			Navigation.FocusNode(ControlNodes.Id(view.customizeButton), byKey: true);
		}
	}

	/// <summary>
	/// The details of the cluster the game has picked ("Target Details"): its
	/// description and difficulty, the asteroids near and far, then each world,
	/// the start world first, with its description and traits. Escape goes back
	/// to the cluster line.
	/// </summary>
	internal sealed class DestinationInfoScreen: Screen {
		private readonly DestinationScreen _parent;

		public DestinationInfoScreen(DestinationScreen parent) {
			_parent = parent;
		}

		public override string Key => "DestinationInfo";

		public override string ScreenName => STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.SELECTED_CLUSTER_TRAITS_HEADER;

		public override bool IsActive() => _parent.IsActive();

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => ParentScreen?.RemoveChild(this));
		}

		public override void Build(GraphBuilder b) {
			var belt = DestinationScreen.Belt(_parent.View);
			if (belt == null) return;
			b.BeginStop("info");
			ClusterReadout.Details(b, belt);
		}
	}
}
