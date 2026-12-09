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
	/// <see cref="CycleGroup"/>). The player's place in each tab is kept while
	/// the same thing stays selected.
	///
	/// What is kept between renders: the frame of the last tab press, the tab
	/// the player last asked for, and the subject the screen was showing when a
	/// tool took the screen away (<see cref="DetailsReturn"/>).
	/// </summary>
	public sealed class EntityDetailsScreen: GameScreen<DetailsScreen> {
		/// <summary>The tabs, in the order they are cycled: the main panel's, the
		/// side screen panel's, then the user menu.</summary>
		internal static readonly DetailsTab[] Tabs = {
			new StatusTab(), new PersonalityTab(), new ChoresTab(), new PropertiesTab(),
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

		public override object InitialFocusStop => FirstShowing()?.Key;

		/// <summary>"Name, tab": the thing's name as the title bar gives it (with a
		/// duplicant's hat and skills, a critter's or plant's subtitle), then the
		/// tab focus starts in.</summary>
		public override string ScreenName {
			get {
				string name = SubjectName(View.target);
				var tab = FirstShowing();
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

		protected override void Build(GraphBuilder b, DetailsScreen view) {
			if (Time.frameCount <= _tabPressedFrame) return;
			var target = view.target;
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
			if (group.Count < 2) return;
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
			if (firsts.Count < 2) return;
			int at = firsts.FindIndex(tab => tab.Group == current.Group) + step;
			bool wrapped = at < 0 || at >= firsts.Count;
			GoTo(firsts[(at + firsts.Count) % firsts.Count], wrapped);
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
			Navigation.MoveSound(wrapped);
			Tts.Speak(TabLine(tab), SpeechKind.KeyAnswer);
			// The tab's first line, or the player's place in it, is read when focus lands.
			Navigation.FocusStop(tab.Key);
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

		public override bool KeepStateOnPop => _leftFor != null;

		public override void OnPop() {
			base.OnPop();
			// Hidden because a tool took over from the select tool (copy settings,
			// move to, the cluster map's destination pick): the player has not
			// closed the screen, and the game may bring it straight back.
			_leftFor = DetailsReturn.ToolTookOver() ? View.target : null;
			_asked = null;
		}

		public override void OnPush() {
			base.OnPush();
			_asked = null;
			_resumed = _leftFor != null && _leftFor == View.target;
			_quiet = _resumed && DetailsReturn.TakeQuiet();
			bool kept = _leftFor != null;
			_leftFor = null;
			if (_resumed) return;
			if (kept) Navigation.ScreenClosed(this); // back for another thing: the kept place is void
			// A new subject starts on the Status tab, whichever tab the game kept.
			var status = Tabs[0];
			if (status.Available(View) && !status.Showing(View) && status.Select(View))
				_tabPressedFrame = Time.frameCount;
		}

		/// <summary>The game did not bring the screen back: drop the kept place.</summary>
		internal void ForgetPlace() {
			_leftFor = null;
			Navigation.ScreenClosed(this);
		}

		public override void OnFocus() {
			// Back after a tool: the player never left, so the name is not said again.
			if (_resumed) return;
			base.OnFocus();
		}

		public override void OnUpdate() {
			base.OnUpdate();
			var nav = Navigation.Active as GraphNavigator;
			if (nav == null) return;
			if (_asked != null && Equals(nav.FocusedStop, _asked.Key)) _asked = null;
			if (_quiet) {
				// The control focus comes back to was heard before the tool: not again.
				_quiet = false;
				if (nav.CursorId != null) Navigation.FocusNode(nav.CursorId, quiet: true);
			}
		}

		// ---- copy settings ----

		/// <summary>Backslash: press the user menu's Copy Settings button, which the
		/// game gives the same shortcut (<c>Action.BuildingUtility1</c>).</summary>
		internal void CopySettings() {
			var button = ActionsTab.CopySettingsButton(View);
			if (button == null) {
				PlaySound("Negative");
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.COPY_SETTINGS_UNAVAILABLE, SpeechKind.KeyAnswer);
				return;
			}
			Press.Click(button);
		}

		internal static void PlaySound(string name) {
			try {
				KFMOD.PlayUISound(GlobalAssets.GetSound(name));
			} catch (System.Exception e) {
				// What the sound goes with is spoken; only the sound is lost.
				Log.Warn("The sound " + name + " could not be played: " + e.Message);
			}
		}
	}
}
