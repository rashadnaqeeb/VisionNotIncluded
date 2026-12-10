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
	/// The game shows one of its menu tabs beside the cluster, by its own state
	/// <c>selectedMenuTabIdx</c>: 1 is the destination (the cluster, Shuffle,
	/// Coordinates, Customize, Launch), 2 the story traits, 3 Scramble DLCs.
	/// Each is a part of this screen, and Tab and Shift+Tab press the game's
	/// next or previous tab and land on its part. Shuffle and Coordinates show
	/// only while the destination tab is selected.
	///
	/// Customize opens the game's settings panel over all of this
	/// (<c>customSettings</c>); while it is open it is the only part, and Escape
	/// presses its close control and lands on Customize.
	///
	/// - The cluster line: Left and Right press the game's own arrows, which
	///   stop at the ends; picking a cluster makes the game reroll the seed.
	///   Enter opens the cluster's details (<see cref="DestinationInfoScreen"/>).
	/// - Shuffle presses the game's button and answers with each world's traits.
	///
	/// On the story and Scramble DLCs parts Escape presses the destination tab.
	/// On the destination part the game's Escape closes the new game flow.
	/// </summary>
	public sealed class DestinationScreen: GameScreen<ColonyDestinationSelectScreen> {
		/// <summary>Tab and Shift+Tab, while the settings panel is not open.</summary>
		internal static readonly InputCategory TabKeys = new InputCategory("colony_setup", () => STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.TITLE, inMenus: true);

		private static readonly InputCategory[] TabCategories = { TabKeys, InputCategory.UI };
		private static readonly InputCategory[] SettingsCategories = { InputCategory.UI };

		// The game's tab indices, in the order Tab walks them.
		private const int DestinationTab = 1;
		private const int StoryTab = 2;
		private const int MixingTab = 3;
		private static readonly int[] TabOrder = { DestinationTab, StoryTab, MixingTab };
		private const string SettingsStop = "settings";

		public DestinationScreen(ColonyDestinationSelectScreen view) : base(view) { }

		internal static void RegisterInput() {
			InputManager.Register("colony_setup.next_tab", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, TabKeys,
				() => (ScreenManager.Focused as DestinationScreen)?.CycleTab(1)).AddBinding(UnityEngine.KeyCode.Tab);
			InputManager.Register("colony_setup.prev_tab", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, TabKeys,
				() => (ScreenManager.Focused as DestinationScreen)?.CycleTab(-1)).AddBinding(UnityEngine.KeyCode.Tab, shift: true);
		}

		public override string ScreenName => STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.TITLE;

		public override IReadOnlyList<InputCategory> InputCategories => SettingsOpen(View) ? SettingsCategories : TabCategories;

		// Escape is the mod's in the settings panel and on the story and Scramble DLCs parts.
		public override bool BackGoesToGame => View == null || !SettingsOpen(View) && View.selectedMenuTabIdx == DestinationTab;

		public override IEnumerable<ElementAction> GetActions() {
			if (View == null) yield break;
			if (SettingsOpen(View)) yield return new ElementAction(ActionIds.Back, CloseSettings);
			else if (View.selectedMenuTabIdx != DestinationTab) yield return new ElementAction(ActionIds.Back, () => GoToTab(DestinationTab, wrapped: false));
		}

		public override void OnUpdate() {
			base.OnUpdate();
			CustomizeParts.Settling.Tick();
		}

		public override void OnPop() {
			base.OnPop();
			CustomizeParts.Settling.Clear();
		}

		public override void OnPush() {
			base.OnPush();
			// A field the game focuses takes the letters meant for type-ahead.
			if (View.coordinate.isFocused) View.coordinate.DeactivateInputField();
		}

		// Asked by the input layer also in the frame the game has destroyed the screen (Start Game).
		private static bool SettingsOpen(ColonyDestinationSelectScreen view) => view != null && view.customSettings != null && view.customSettings.activeSelf;

		/// <summary>The cluster the game has picked, or null before the panel has its clusters.</summary>
		internal static ColonyDestinationAsteroidBeltData Belt(ColonyDestinationSelectScreen view) {
			var panel = view.destinationMapPanel;
			if (panel.clusterKeys == null || panel.selectedIndex < 0 || panel.selectedIndex >= panel.clusterKeys.Count) return null;
			return panel.asteroidData[panel.clusterKeys[panel.selectedIndex]];
		}

		protected override void Build(GraphBuilder b, ColonyDestinationSelectScreen view) {
			// Nothing until the cluster is there, so Shuffle is never read before it.
			if (Belt(view) == null) return;
			if (SettingsOpen(view)) CustomizeParts.Settings(b, view, SettingsStop);
			else if (view.selectedMenuTabIdx == DestinationTab) BuildDestination(b, view);
			else CustomizeParts.Build(b, view, view.selectedMenuTabIdx, StopKey(view.selectedMenuTabIdx));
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
				if (SettingsOpen(view)) Navigation.FocusStop(SettingsStop, byKey: true);
			};

			b.Button(view.launchButton);
			b.Button(view.backButton, label: () => BackLabel(view));
		}

		private static string BackLabel(ColonyDestinationSelectScreen view) {
			string text = Spoken.Texts(view.backButton);
			return Spoken.IsBlank(text) ? (string)STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.CANCEL : text;
		}

		// ---- the tabs and the settings panel ----

		// Tab and Shift+Tab: the next or previous part the game shows a tab for, going round.
		private void CycleTab(int step) {
			var view = View;
			var tabs = new List<int>();
			foreach (int tab in TabOrder)
				if (Press.Shown(view.menuTabs[tab])) tabs.Add(tab);
			int at = tabs.IndexOf(view.selectedMenuTabIdx);
			if (at < 0) at = 0;
			int next = at + step;
			bool wrapped = next < 0 || next >= tabs.Count;
			GoToTab(tabs[(next % tabs.Count + tabs.Count) % tabs.Count], wrapped);
		}

		// Press the game's tab and land on its part.
		private void GoToTab(int tab, bool wrapped) {
			var view = View;
			if (tab != view.selectedMenuTabIdx) Press.Click(view.menuTabs[tab]);
			if (view.selectedMenuTabIdx != tab) {
				Log.Error("Colony setup: the game's tab " + tab + " could not be pressed");
				return;
			}
			Navigation.MoveSound(wrapped);
			Navigation.FocusStop(StopKey(tab), byKey: true);
		}

		// Escape in the settings panel: the panel's own close control (the game's
		// Escape there does the same), then back on Customize.
		private void CloseSettings() {
			var settings = View.newGameSettingsPanel;
			Press.Click(Press.Shown(settings.closeButton) ? settings.closeButton : settings.background);
			if (SettingsOpen(View)) {
				Log.Error("Colony setup: the game's settings panel did not close");
				return;
			}
			Navigation.FocusNode(ControlNodes.Id(View.customizeButton), byKey: true);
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
