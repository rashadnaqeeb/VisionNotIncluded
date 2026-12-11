using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The details screen: the panel the game shows for whatever is selected.
	/// The game has one instance, shown and hidden, which turns to a new subject
	/// when another thing is selected; the screen then starts afresh in place,
	/// on the Status tab.
	///
	/// The game shows three parts at once: the main panel, the side screen
	/// panel and the user menu. The first two have a tab strip each. Every tab
	/// the game is showing is a Tab stop here, so at most three are declared:
	/// Tab and Shift+Tab press the game's next tab button of the part focus is
	/// in, and Ctrl+Tab moves between the parts (<see cref="CycleTab"/>,
	/// <see cref="CycleGroup"/>).
	///
	/// A tab is entered at its top, as a new subject is.
	///
	/// What is kept between renders says where focus is to land: the tab the
	/// player has just asked for, and the place to come back to after a tool or a
	/// game action (<see cref="DetailsReturn"/>) or a secondary screen. Each is
	/// declared beside the code that uses it.
	/// </summary>
	public sealed class EntityDetailsScreen: GameScreen<DetailsScreen> {
		/// <summary>The tabs, in the order they are cycled: the main panel's, the
		/// side screen panel's, then the user menu.</summary>
		private static readonly DetailsTab Status = new StatusTab();

		internal static readonly DetailsTab[] Tabs = {
			Status, new PersonalityTab(), new ChoresTab(), new PropertiesTab(),
			new ConfigTab(), new ErrandsTab(), new MaterialTab(), new BlueprintTab(),
			new ActionsTab(),
		};

		/// <summary>The screen over the game's one details screen, once the game has shown it.</summary>
		internal static EntityDetailsScreen Instance { get; set; }

		public EntityDetailsScreen(DetailsScreen view) : base(view) {
			Instance = this;
		}

		// ---- what the screen is ----

		private static readonly InputCategory[] Categories = { DetailsRegistration.Keys, InputCategory.UI };

		public override IReadOnlyList<InputCategory> InputCategories => Categories;

		// The game shows the panel only while something is selected.
		protected override bool Shown(DetailsScreen view) => view.target != null;

		protected override object Subject(DetailsScreen view) => view.target;

		// Up and Down stay inside the section focus is in, below the section's own lines.
		public override CrossingScope Crossing => CrossingScope.WithinGrandparent;

		public override SearchScope SearchScope => SearchScope.CurrentLevel;

		public override object InitialFocusStop => LandingTab()?.Key;

		/// <summary>"Name, tab": the thing's name as the title bar gives it (with a
		/// duplicant's hat and skills, a critter's or plant's subtitle), then the
		/// tab focus starts in.</summary>
		public override string ScreenName {
			get {
				string name = SubjectName(View.target);
				var tab = LandingTab();
				return tab == null ? name : string.Format(STRINGS.ONIACCESS.DETAILS.ENTITY_TAB, name, tab.Name);
			}
		}

		private static string SubjectName(GameObject target) {
			string name = DebrisNameHelper.GetDisplayName(target);
			var resume = target.GetComponent<MinionResume>();
			if (resume != null) {
				string hat = HatName(resume);
				return hat != null
					? string.Format(STRINGS.ONIACCESS.DETAILS.DUPE_HAT_SUBTITLE, name, hat, resume.GetSkillsSubtitle())
					: string.Format(STRINGS.ONIACCESS.DETAILS.DUPE_SUBTITLE, name, resume.GetSkillsSubtitle());
			}
			string subtitle = InfoSubtitle(target);
			return subtitle == null ? name : string.Format(STRINGS.ONIACCESS.DETAILS.ENTITY_SUBTITLE, name, subtitle);
		}

		// The skill whose hat the duplicant wears.
		private static string HatName(MinionResume resume) {
			if (resume.CurrentHat == null) return null;
			foreach (var skill in Db.Get().Skills.resources)
				if (skill.hat == resume.CurrentHat) return skill.Name;
			return null;
		}

		// The subtitle the game shows under a critter's or plant's name. As in
		// DetailsScreen.UpdateTitle, things the player can name, rocket modules
		// and rocket doors show other text there.
		private static string InfoSubtitle(GameObject target) {
			if (target.GetComponent<UserNameable>() != null || target.GetComponent<CommandModule>() != null
				|| target.GetComponent<ClustercraftExteriorDoor>() != null) return null;
			var info = target.GetComponent<InfoDescription>();
			return info == null || string.IsNullOrEmpty(info.subtitle) ? null : info.subtitle;
		}

		// ---- content ----

		// The frame of the last press of one of the game's tab buttons. The game
		// fills a tab's body after its button is pressed, so nothing is declared
		// on that frame: focus waits for the new tab instead of falling into another.
		private int _tabPressedFrame = -1;

		// The subject the screen last started for, until it is closed for good. The
		// game turns the screen to a new subject a frame before the screen starts
		// afresh for it: until then nothing is declared, or the old focus would
		// settle on, and read, a line of the new subject ahead of its name.
		private GameObject _visitFor;

		protected override void Build(GraphBuilder b, DetailsScreen view) {
			if (Time.frameCount <= _tabPressedFrame) return;
			var target = view.target;
			if (target is null || !ReferenceEquals(target, _visitFor)) return;
			foreach (var tab in Tabs) {
				if (!tab.Available(view) || !tab.Showing(view)) continue;
				b.BeginStop(tab.Key);
				var writer = new TabWriter(b, tab.Name, tab.SectionsAreGroups);
				tab.Build(writer, view, target);
				writer.EndSection();
				// A tab with nothing in it still has a line, so focus can be in it.
				if (writer.Count == 0) {
					string text = tab.EmptyText;
					b.AddLabel(ControlId.Structural("empty:" + tab.Key), () => text);
				}
			}
		}

		private DetailsTab FirstShowing() {
			foreach (var tab in Tabs)
				if (tab.Available(View) && tab.Showing(View)) return tab;
			return null;
		}

		// ---- Escape ----

		// The game's details screen has no Escape of its own: over the cluster map
		// the game's Escape closes the map under it. So Escape presses the
		// screen's close button, wherever the screen is up.
		public override bool BackGoesToGame => false;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => Press.Click(View.CloseButton));
		}

		// ---- the tabs' keys ----

		// The tab the player last asked for, until focus is seen in it. A second
		// press before focus has landed goes on from it.
		private DetailsTab _asked;

		private DetailsTab CurrentTab() {
			if (_asked != null && _asked.Available(View)) return _asked;
			return FocusedTab() ?? FirstShowing();
		}

		private static DetailsTab FocusedTab() {
			object stop = (Navigation.Active as GraphNavigator)?.FocusedStop;
			return System.Array.Find(Tabs, tab => Equals(tab.Key, stop));
		}

		// The tabs of one part that the game offers.
		private List<DetailsTab> TabsOf(TabGroup group) {
			var tabs = new List<DetailsTab>();
			foreach (var tab in Tabs)
				if (tab.Group == group && tab.Available(View)) tabs.Add(tab);
			return tabs;
		}

		/// <summary>Tab and Shift+Tab: the next or previous tab of the part focus is in, going round.</summary>
		internal void CycleTab(int step) {
			var current = CurrentTab();
			if (current == null) return;
			var tabs = TabsOf(current.Group);
			Cycle(tabs, tabs.IndexOf(current), step);
		}

		/// <summary>Ctrl+Tab and Ctrl+Shift+Tab: the first tab of the next or previous part, going round.</summary>
		internal void CycleGroup(int step) {
			var current = CurrentTab();
			if (current == null) return;
			var firsts = new List<DetailsTab>();
			foreach (var tab in Tabs) {
				if (!tab.Available(View)) continue;
				if (firsts.Count == 0 || firsts[firsts.Count - 1].Group != tab.Group) firsts.Add(tab);
			}
			Cycle(firsts, firsts.FindIndex(tab => tab.Group == current.Group), step);
		}

		private void Cycle(List<DetailsTab> tabs, int from, int step) {
			// Nowhere to go: silent, as on a screen with one part.
			if (tabs.Count < 2) return;
			int at = from + step;
			bool wrapped = at < 0 || at >= tabs.Count;
			GoTo(tabs[(at + tabs.Count) % tabs.Count], wrapped);
		}

		private void GoTo(DetailsTab tab, bool wrapped) {
			if (!tab.Showing(View)) {
				if (!tab.Select(View)) {
					Log.Error("The details screen's " + tab.Key + " tab button could not be pressed");
					return;
				}
				_tabPressedFrame = Time.frameCount;
			}
			_asked = tab;
			_landing = true;
			_landOn = new DetailsPlace(tab);
			// The tab is entered at its top: the place in the tab being left, its
			// open sections and a type-ahead search under way end here.
			Navigation.Blur();
			Navigation.MoveSound(wrapped);
			Tts.Speak(TabLine(tab), SpeechKind.KeyAnswer);
		}

		// ---- landing ----

		// Whether focus still has to land, and where: null is the top of the first
		// tab showing. The tab's name has been spoken by then (with the screen's
		// name, or by the tab key), so a top line that only repeats it, as the
		// Status tab's "STATUS" header does, is landed on without being read.
		// A line asked for is always read.
		private bool _landing;
		private DetailsPlace _landOn;

		// The tab focus lands in: the one asked for while the game shows it,
		// else the first tab showing.
		private DetailsTab LandingTab() {
			var asked = _landOn?.Tab;
			return asked != null && asked.Available(View) && asked.Showing(View) ? asked : FirstShowing();
		}

		private void Land(GraphNavigator nav) {
			if (Time.frameCount <= _tabPressedFrame) return; // the tab's body is not there yet
			var tab = LandingTab();
			if (tab == null) return;
			var render = nav.PeekRender();
			if (render == null) return;
			GraphNode first = null, wanted = null;
			foreach (var node in render.Order) {
				if (!Equals(node.StopKey, tab.Key)) continue;
				if (first == null) first = node;
				if (_landOn?.Line != null && node.Id.Equals(_landOn.Line)) wanted = node;
			}
			if (first == null) return;
			_landing = false;
			_landOn = null;
			if (wanted != null) Navigation.FocusNode(wanted.Id, quiet: _quiet);
			else Navigation.FocusNode(first.Id, quiet: _quiet || GraphAnnouncer.SameText(GraphAnnouncer.FirstPartText(first), tab.Name));
			_quiet = false;
		}

		// The tab's name, and with the verbose interface on its place among the tabs of its part.
		private string TabLine(DetailsTab tab) {
			if (!Verbosity.IsOn) return tab.Name;
			var tabs = TabsOf(tab.Group);
			return tabs.Count < 2 ? tab.Name
				: tab.Name + ", " + string.Format(STRINGS.ONIACCESS.VERBOSE.TAB_OF, tabs.IndexOf(tab) + 1, tabs.Count);
		}

		// ---- coming and going ----

		// The subject the screen was showing when a tool took it off the stack
		// (see DetailsReturn). A reference to the live object, kept only to tell
		// whether the game brings the screen back for the same thing.
		private GameObject _leftFor;
		// This visit continues an earlier one (back after a tool, or at a place kept
		// by DetailsReturn.KeepPlace): the name is not said again, and while _quiet
		// the line focus comes back to is not either.
		private bool _continued, _quiet;

		internal bool PlaceKept => _leftFor != null;

		// The tool that was active while the screen had the focus: the select
		// tool on the map, the cluster map's own select tool on the starmap.
		private InterfaceTool _shownUnder;

		/// <summary>Whether another tool is active than the one the screen was
		/// shown under: what the game does when a tool is started from the
		/// details screen. False again once that tool has ended.</summary>
		internal bool ToolTookOver() {
			var tool = DetailsReturn.ActiveTool();
			return _shownUnder != null && tool != null && !ReferenceEquals(tool, _shownUnder);
		}

		private static bool AnythingSelected() =>
			SelectTool.Instance.selected != null || ClusterMapSelectTool.Instance.GetSelected() != null;

		public override bool KeepStateOnPop => _leftFor != null;

		public override void OnPop() {
			base.OnPop();
			// Hidden because a tool took over from the select tool (copy settings,
			// move to, the cluster map's destination pick): the player has not
			// closed the screen, and the game may bring it straight back.
			_leftFor = ToolTookOver() ? View.target : null;
			_asked = null;
			// Closed for good (nothing is selected any more), not merely covered:
			// the next visit is a new one, even for the same object. The game
			// shares one selection object between all tiles.
			if (_leftFor == null && !AnythingSelected()) _visitFor = null;
		}

		public override void OnPush() {
			base.OnPush();
			var target = View.target;
			bool placeKept = PlaceKept;
			bool resumed = placeKept && ReferenceEquals(_leftFor, target);
			_leftFor = null;
			var restored = KeptPlace.Take(ref _kept, target);
			var carried = KeptPlace.Take(ref _carried, target);
			_asked = null;
			_landing = false;
			_landOn = carried ?? restored;
			_continued = resumed || restored != null;
			_quiet = _continued && DetailsReturn.TakeQuiet();
			bool started = ReferenceEquals(_visitFor, target);
			_visitFor = target;
			if (!started) {
				// Left when the screen closed under a secondary screen: a place of that visit's.
				_left = null;
				_returnTo = null;
			}

			if (resumed) return;
			// Not the visit the tool interrupted: the place kept for that one is void.
			if (placeKept) Navigation.ScreenClosed(this);
			// A new subject starts on the Status tab, whichever tab the game kept.
			// Coming back to the same thing from under a dialog leaves the tabs
			// as they are.
			if (restored != null) ShowTab(_landOn.Tab);
			else if (!started) ShowTab(Status);
		}

		private void ShowTab(DetailsTab tab) {
			if (tab.Available(View) && !tab.Showing(View) && tab.Select(View))
				_tabPressedFrame = Time.frameCount;
		}

		/// <summary>The game did not bring the screen back: drop the kept place.</summary>
		internal void ForgetPlace() {
			_leftFor = null;
			Navigation.ScreenClosed(this);
		}

		public override void OnFocus() {
			if (_continued) return;
			base.OnFocus();
		}

		// Where focus is now, or null where that is in no tab.
		private static DetailsPlace FocusedPlace() {
			var line = (Navigation.Active as GraphNavigator)?.FocusedNodeId;
			var tab = FocusedTab();
			return line == null || tab == null ? null : new DetailsPlace(tab, line);
		}

		// The place kept for one subject through others (DetailsReturn.KeepPlace).
		private KeptPlace _kept;

		internal void KeepPlace(System.Func<bool> whileTrue) {
			if (!IsActive() || ScreenManager.Focused != this) return;
			var place = FocusedPlace();
			if (place != null) _kept = new KeptPlace(View.target, place, whileTrue);
		}

		// ---- secondary screens ----

		// Where focus was when a secondary screen took it.
		private DetailsPlace _left;
		// That place, carried over to the new subject the game turned to while the
		// secondary screen was up (the module picker's Build selects the new
		// module). The screen starts afresh for it, and focus lands on the control
		// the player left, which the game shows for the new subject too; its name
		// is said with that tab.
		private KeptPlace _carried;
		// The line the secondary screen says stands for what it shows now, when
		// that is not the line that opened it (the recipe queue cycled to
		// another recipe).
		private ControlId _returnTo;

		/// <summary>From the secondary screen that has the focus: the line focus
		/// returns to when it closes, or null for the line that opened it.</summary>
		internal void ReturnTo(ControlId line) => _returnTo = line;

		public override void OnUnfocus() {
			base.OnUnfocus();
			// Only for a secondary screen: any other screen over this one leaves
			// the subject alone.
			if (View.activeSideScreen2 == null) return;
			_left = FocusedPlace();
			_returnTo = null;
		}

		public override void OnUpdate() {
			// The first update since a secondary screen had the focus. With the
			// same subject the navigator has kept the place. With a new one the
			// base class starts the screen afresh, which drops it: carry it over.
			if (_left != null) {
				var back = _returnTo ?? _left.Line;
				if (!ReferenceEquals(View.target, _visitFor)) {
					// Only for the next start, whatever that is for.
					_carried = new KeptPlace(View.target, new DetailsPlace(_left.Tab, back), () => false);
				} else if (!back.Equals(_left.Line)) {
					// The secondary screen moved on to another thing: focus goes
					// to that thing's line, which is read.
					Navigation.FocusNode(back);
				}
				_left = null;
				_returnTo = null;
			}
			base.OnUpdate();
			_shownUnder = DetailsReturn.ActiveTool();
			ActionsTab.WatchTitleEdit(View);
			var nav = Navigation.Active as GraphNavigator;
			if (nav == null) return;
			if (_asked != null && Equals(nav.FocusedStop, _asked.Key)) _asked = null;
			if (_quiet && nav.CursorId != null) {
				// The control focus comes back to was heard before the tool: not again.
				_quiet = false;
				Navigation.FocusNode(nav.CursorId, quiet: true);
			}
			// Nothing is focused: the screen has just opened, or started afresh for
			// a new subject. (A screen that comes back with its place kept has a
			// focus already.)
			if (nav.CursorId == null) _landing = true;
			if (_landing) Land(nav);
		}

		// ---- copy settings and copy building ----

		/// <summary>Backslash: press the user menu's Copy Settings button, which the
		/// game gives the same shortcut (<c>Action.BuildingUtility1</c>).</summary>
		internal void CopySettings() {
			PressFor(ActionsTab.CopySettingsButton(View), STRINGS.ONIACCESS.TOOLS.COPY_SETTINGS_UNAVAILABLE);
		}

		/// <summary>Press the build menu's Copy button, which the game gives the
		/// shortcut <c>Action.CopyBuilding</c>: the game starts placing a copy of
		/// the selected building, with its material and facade. The build tool
		/// takes over and the game hides this screen, which says nothing as it goes.</summary>
		internal void CopyBuilding() {
			PressFor(ActionsTab.CopyBuildingButton(View), STRINGS.ONIACCESS.DETAILS.COPY_BUILDING_UNAVAILABLE);
		}

		private static void PressFor(Component button, string unavailable) {
			if (button == null) {
				Press.Refused();
				Tts.Speak(unavailable, SpeechKind.KeyAnswer);
				return;
			}
			Press.Click(button);
		}
	}
}
