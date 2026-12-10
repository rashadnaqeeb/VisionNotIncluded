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
	/// What is kept between renders: the frame of the last tab press, the tab
	/// the player last asked for and whether focus still has to land in it, the
	/// subject the screen last started for, the subject it was showing when
	/// a tool took the screen away (<see cref="DetailsReturn"/>), and the control
	/// the player left for a secondary screen.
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
		internal static EntityDetailsScreen Instance { get; private set; }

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

		// The subject this visit is for. The game turns the screen to a new
		// subject a frame before the screen starts afresh for it: until then
		// nothing is declared, or the old focus would settle on, and read, a
		// line of the new subject ahead of its name.
		private GameObject _visitFor;

		protected override void Build(GraphBuilder b, DetailsScreen view) {
			if (Time.frameCount <= _tabPressedFrame) return;
			var target = view.target;
			if (!ReferenceEquals(target, _visitFor)) return;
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
			object stop = (Navigation.Active as GraphNavigator)?.FocusedStop;
			foreach (var tab in Tabs)
				if (Equals(tab.Key, stop)) return tab;
			return FirstShowing();
		}

		/// <summary>Tab and Shift+Tab: the next or previous tab of the part focus is in, going round.</summary>
		internal void CycleTab(int step) {
			var current = CurrentTab();
			if (current == null) return;
			var group = new List<DetailsTab>();
			foreach (var tab in Tabs)
				if (tab.Group == current.Group && tab.Available(View)) group.Add(tab);
			if (group.Count < 2) {
				ReadFocused();
				return;
			}
			int at = group.IndexOf(current) + step;
			bool wrapped = at < 0 || at >= group.Count;
			GoTo(group[(at + group.Count) % group.Count], wrapped);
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
			if (firsts.Count < 2) {
				ReadFocused();
				return;
			}
			int at = firsts.FindIndex(tab => tab.Group == current.Group) + step;
			bool wrapped = at < 0 || at >= firsts.Count;
			GoTo(firsts[(at + firsts.Count) % firsts.Count], wrapped);
		}

		// Nowhere to go: the focused line is read again, as the navigator does
		// for Tab on a screen with one part.
		private static void ReadFocused() {
			var nav = Navigation.Active as GraphNavigator;
			var id = nav?.FocusedNodeId;
			if (id == null) return;
			var node = nav.CurrentRender.NodeAt(id);
			if (node != null) Tts.Speak(GraphAnnouncer.LeafText(node), SpeechKind.KeyAnswer);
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
			_landIn = tab;
			_landing = true;
			// The tab is entered at its top: the place in the tab being left, its
			// open sections and a type-ahead search under way end here.
			Navigation.Blur();
			Navigation.MoveSound(wrapped);
			Tts.Speak(TabLine(tab), SpeechKind.KeyAnswer);
		}

		// ---- landing ----

		// Focus is owed a landing at the top of a tab: of _landIn after a tab key,
		// of the first tab showing when the screen has just opened. The tab's
		// name has been spoken by then (with the screen's name, or by the tab
		// key), so a first line that only repeats it, as the Status tab's
		// "STATUS" header does, is landed on without being read.
		private bool _landing;
		private DetailsTab _landIn;
		// The line to land on in that tab, when it is there: the control the
		// player left for a secondary screen (see OnUnfocus). It is read.
		private ControlId _landAt;

		// The tab focus lands in: the one asked for while the game shows it,
		// else the first tab showing.
		private DetailsTab LandingTab() =>
			_landIn != null && _landIn.Available(View) && _landIn.Showing(View) ? _landIn : FirstShowing();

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
				if (_landAt != null && node.Id.Equals(_landAt)) wanted = node;
			}
			if (first == null) return;
			_landing = false;
			_landIn = null;
			_landAt = null;
			if (wanted != null) Navigation.FocusNode(wanted.Id, quiet: _quiet);
			else Navigation.FocusNode(first.Id, quiet: _quiet || SameSpoken(GraphAnnouncer.FirstPartText(first), tab.Name));
			_quiet = false;
		}

		private static bool SameSpoken(string a, string b) {
			var spoken = GraphAnnouncer.SpokenForm;
			if (spoken != null) {
				a = spoken(a ?? "");
				b = spoken(b ?? "");
			}
			return string.Equals(a?.Trim(), b?.Trim(), System.StringComparison.OrdinalIgnoreCase);
		}

		// The tab's name, and with the verbose interface on its place among the tabs of its part.
		private string TabLine(DetailsTab tab) {
			if (!Verbosity.IsOn) return tab.Name;
			int index = 0, count = 0;
			foreach (var other in Tabs) {
				if (other.Group != tab.Group || !other.Available(View)) continue;
				count++;
				if (other == tab) index = count;
			}
			return count < 2 ? tab.Name : tab.Name + ", " + string.Format(STRINGS.ONIACCESS.VERBOSE.TAB_OF, index, count);
		}

		// ---- coming and going ----

		// The subject the screen was showing when a tool took it off the stack
		// (see DetailsReturn). A reference to the live object, kept only to tell
		// whether the game brings the screen back for the same thing.
		private GameObject _leftFor;
		// This visit continues the one a tool interrupted, and says nothing as it does.
		private bool _resumed, _quiet;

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
			if (_leftFor == null && !AnythingSelected()) _startedFor = null;
		}

		// The thing the screen last started on the Status tab for, until the
		// screen is closed.
		private GameObject _startedFor;

		public override void OnPush() {
			base.OnPush();
			_asked = null;
			_landing = false;
			_landIn = null;
			_landAt = null;
			var target = View.target;
			_visitFor = target;
			_resumed = _leftFor != null && ReferenceEquals(_leftFor, target);
			_restored = false;
			if (_kept != null) {
				switch (_kept.On(target)) {
					case KeptPlace.Visit.Restore:
						// Back for the thing a game action showed others in between:
						// the place it was in, and no name, as after a tool.
						_landIn = (DetailsTab)_kept.Tab;
						_landAt = (ControlId)_kept.Line;
						_restored = true;
						_kept = null;
						break;
					case KeptPlace.Visit.Drop:
						_kept = null;
						break;
				}
			}
			// The game turned to this subject while a secondary screen was up (the
			// module picker's Build selects the new module): the screen starts
			// afresh for it, and focus lands on the control the player left, which
			// the game shows for the new subject too. Its name is said with that tab.
			if (_carryFor != null && ReferenceEquals(_carryFor, target)) {
				_landIn = _carryTab;
				_landAt = _carryAt;
			}
			_carryFor = null;
			_carryTab = null;
			_carryAt = null;
			_quiet = (_resumed || _restored) && DetailsReturn.TakeQuiet();
			bool kept = _leftFor != null;
			_leftFor = null;
			if (_resumed) return;
			if (_restored) {
				if (kept) Navigation.ScreenClosed(this);
				_startedFor = target;
				var tab = _landIn;
				if (tab != null && tab.Available(View) && !tab.Showing(View) && tab.Select(View))
					_tabPressedFrame = Time.frameCount;
				return;
			}
			if (kept) Navigation.ScreenClosed(this); // back for another thing: the kept place is void
			// A new subject starts on the Status tab, whichever tab the game kept.
			// Coming back to the same thing from under a dialog leaves the tabs
			// as they are.
			if (ReferenceEquals(_startedFor, target)) return;
			_startedFor = target;
			if (Status.Available(View) && !Status.Showing(View) && Status.Select(View))
				_tabPressedFrame = Time.frameCount;
		}

		/// <summary>The game did not bring the screen back: drop the kept place.</summary>
		internal void ForgetPlace() {
			_leftFor = null;
			Navigation.ScreenClosed(this);
		}

		public override void OnFocus() {
			// Back after a tool: the player never left, so the name is not said again.
			if (_resumed || _restored) return;
			base.OnFocus();
		}

		// A place kept for one subject through others (DetailsReturn.KeepPlace),
		// and whether this visit restored it.
		private KeptPlace _kept;
		private bool _restored;

		internal void KeepPlace(System.Func<bool> whileTrue) {
			var nav = Navigation.Active as GraphNavigator;
			if (!IsActive() || nav == null || nav.FocusedNodeId == null || ScreenManager.Focused != this) return;
			DetailsTab tab = null;
			foreach (var t in Tabs)
				if (Equals(t.Key, nav.FocusedStop)) tab = t;
			if (tab == null) return;
			_kept = new KeptPlace(View.target, tab, nav.FocusedNodeId, whileTrue);
		}

		// Where focus was, and in which tab, when a secondary screen took the
		// focus; and, once focus is back, the new subject the game turned to
		// meanwhile, with that place carried over to it.
		private ControlId _leftAt, _carryAt;
		private DetailsTab _leftTab, _carryTab;
		private GameObject _carryFor;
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
			var nav = Navigation.Active as GraphNavigator;
			if (nav == null || nav.FocusedNodeId == null) return;
			_leftAt = nav.FocusedNodeId;
			_returnTo = null;
			_leftTab = null;
			foreach (var tab in Tabs)
				if (Equals(tab.Key, nav.FocusedStop)) _leftTab = tab;
		}

		public override void OnUpdate() {
			// The first update since a secondary screen had the focus. With the
			// same subject the navigator has kept the place. With a new one the
			// base class starts the screen afresh, which drops it: carry it over.
			if (_leftTab != null) {
				var back = _returnTo ?? _leftAt;
				if (!ReferenceEquals(View.target, _visitFor)) {
					_carryFor = View.target;
					_carryTab = _leftTab;
					_carryAt = back;
				} else if (!back.Equals(_leftAt)) {
					// The secondary screen moved on to another thing: focus goes
					// to that thing's line, which is read.
					Navigation.FocusNode(back);
				}
				_leftTab = null;
				_leftAt = null;
				_returnTo = null;
			}
			base.OnUpdate();
			_shownUnder = DetailsReturn.ActiveTool();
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

		// ---- copy settings ----

		/// <summary>Backslash: press the user menu's Copy Settings button, which the
		/// game gives the same shortcut (<c>Action.BuildingUtility1</c>).</summary>
		internal void CopySettings() {
			var button = ActionsTab.CopySettingsButton(View);
			if (button == null) {
				Press.Refused();
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.COPY_SETTINGS_UNAVAILABLE, SpeechKind.KeyAnswer);
				return;
			}
			Press.Click(button);
		}

		// ---- copy building ----

		/// <summary>Press the build menu's Copy button, which the game gives the
		/// shortcut <c>Action.CopyBuilding</c>: the game starts placing a copy of
		/// the selected building, with its material and facade. The build tool
		/// takes over and the game hides this screen, which says nothing as it goes.</summary>
		internal void CopyBuilding() {
			var button = ActionsTab.CopyBuildingButton(View);
			if (button == null) {
				Press.Refused();
				Tts.Speak(STRINGS.ONIACCESS.DETAILS.COPY_BUILDING_UNAVAILABLE, SpeechKind.KeyAnswer);
				return;
			}
			Press.Click(button);
		}
	}
}
