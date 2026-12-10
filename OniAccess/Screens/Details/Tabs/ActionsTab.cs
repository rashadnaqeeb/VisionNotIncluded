using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The actions tab: the game's user menu for the selected thing, in the
	/// game's order, then the priority control the user menu holds, the build
	/// menu's Copy button for a building it can copy, then the
	/// title bar's buttons (the database entry, the resource pin and rename)
	/// while the game shows them.
	///
	/// The user menu is the one <c>UserMenuScreen</c> the root menu makes under
	/// the details screen's user menu panel (<c>RootMenu.userMenu</c>). It throws
	/// its buttons away and makes new ones on every refresh, and every press
	/// refreshes it, so nothing here holds on to a button: a line knows its
	/// button by a key (<see cref="KeyOf"/>) and finds the live one each time it
	/// speaks or is pressed.
	/// </summary>
	internal sealed class ActionsTab: DetailsTab {
		public override string Key => "actions";
		public override TabGroup Group => TabGroup.Actions;
		public override string Name => STRINGS.ONIACCESS.DETAILS.ACTIONS_TAB;
		public override string EmptyText => STRINGS.ONIACCESS.DETAILS.NO_ACTIONS;

		public override bool Available(DetailsScreen view) => true;
		public override bool Showing(DetailsScreen view) => true;
		public override bool Select(DetailsScreen view) => true;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) {
			var menu = Menu();
			DeclareMenuButtons(w, menu, view);
			DeclarePriority(w, menu, view);
			DeclareCopyBuilding(w, view);
			DeclareTitleButtons(w, view);
		}

		// ---- copy building ----

		/// <summary>
		/// The build menu's Copy button, while it would copy the selected thing:
		/// the game offers it for the building selected last that the build menu
		/// can build (<c>PlanScreen.RefreshCopyBuildingButton</c>), and keeps
		/// offering that building after something else is selected. Null when the
		/// selected thing is not that building, or the game does not show the button.
		/// </summary>
		internal static MultiToggle CopyBuildingButton(DetailsScreen view) {
			var plan = PlanScreen.Instance;
			var building = view.target.GetComponent<Building>();
			if (building == null || plan.lastSelectedBuilding != building) return null;
			var button = plan.copyBuildingButton.GetComponent<MultiToggle>();
			return Press.Shown(button) ? button : null;
		}

		// The button is a picture: its name is the game's word for it, and its
		// tooltip says what it does.
		private static void DeclareCopyBuilding(TabWriter w, DetailsScreen view) {
			var button = CopyBuildingButton(view);
			if (button == null) return;
			w.Line(ControlNodes.Id(button), ControlNodes.Button(button, label: () => global::STRINGS.UI.COPY_BUILDING));
		}

		/// <summary>The live button of the user menu's Copy Settings, which the game
		/// gives the shortcut <c>Action.BuildingUtility1</c>. Null when the selected
		/// thing has none.</summary>
		internal static KButton CopySettingsButton(DetailsScreen view) {
			var menu = Menu();
			if (!Current(menu, view)) return null;
			foreach (var info in menu.buttonInfos)
				if (info != null && info.shortcutKey == global::Action.BuildingUtility1) return ButtonOf(info);
			return null;
		}

		/// <summary>For the module's unload: stop waiting for the title's edit to start.</summary>
		internal static void Reset() => _editAwaited = null;

		private static UserMenuScreen Menu() => RootMenu.Instance.userMenu;

		// The game shows the details screen before it gives the user menu the new
		// selection, and the menu ignores a refresh for any other object: until
		// then its buttons and its priority control are the last object's.
		private static bool Current(UserMenuScreen menu, DetailsScreen view) =>
			view.target != null && menu.selected == view.target;

		// ---- the user menu's buttons ----

		private static void DeclareMenuButtons(TabWriter w, UserMenuScreen menu, DetailsScreen view) {
			if (!Current(menu, view)) return;
			var infos = menu.buttonInfos;
			for (int i = 0; i < infos.Count; i++) {
				var info = infos[i];
				// The menu itself skips an empty entry, and an entry has no object
				// until the menu has made its buttons.
				if (info == null || info.buttonGo == null || !info.buttonGo.activeInHierarchy) continue;
				var key = KeyOf(infos, i);
				w.Line(Id(info.buttonGo, key), MenuButton(menu, view, key));
			}
		}

		// A button's key: its picture's name, and its place among the menu's
		// buttons with that picture. The game gives both states of a button the
		// same picture and another text (Deconstruct and Cancel Deconstruct,
		// Enable and Disable Building), so the key stays when a press flips it.
		// A button with no picture has only its text.
		private static (string, int) KeyOf(List<KIconButtonMenu.ButtonInfo> infos, int index) {
			string family = Family(infos[index]);
			int earlier = 0;
			for (int i = 0; i < index; i++)
				if (infos[i] != null && Family(infos[i]) == family) earlier++;
			return (family, earlier);
		}

		private static string Family(KIconButtonMenu.ButtonInfo info) =>
			string.IsNullOrEmpty(info.iconName) ? "text:" + info.text : info.iconName;

		private static ControlId Id(GameObject button, (string, int) key) =>
			ControlId.Referenced(button, ("usermenu", key.Item1, key.Item2));

		// The menu's button with this key now, or null: the button is gone, or
		// the menu has turned to another object.
		private static KIconButtonMenu.ButtonInfo Find(UserMenuScreen menu, DetailsScreen view, (string, int) key) {
			if (!Current(menu, view)) return null;
			int earlier = 0;
			foreach (var info in menu.buttonInfos) {
				if (info == null || Family(info) != key.Item1) continue;
				if (earlier++ == key.Item2) return info;
			}
			return null;
		}

		private static List<(string, int)> Keys(UserMenuScreen menu, DetailsScreen view) {
			var keys = new List<(string, int)>();
			if (!Current(menu, view)) return keys;
			var infos = menu.buttonInfos;
			for (int i = 0; i < infos.Count; i++)
				if (infos[i] != null) keys.Add(KeyOf(infos, i));
			return keys;
		}

		private static KButton ButtonOf(KIconButtonMenu.ButtonInfo info) =>
			info == null || info.buttonGo == null ? null : info.buttonGo.GetComponent<KButton>();

		// "text[, unavailable], tooltip". Every part finds the live button by its
		// key when it speaks. The text is watched, so a change the game makes
		// later (a queued toggle a duplicant carries out) is spoken. A press is
		// answered with the whole line as it reads after the click, changed or
		// not, as 1.8.2 read the item again after every press: "Empty Storage"
		// changes nothing on its line and is still answered.
		private static NodeVtable MenuButton(UserMenuScreen menu, DetailsScreen view, (string, int) key) {
			var at = key;         // the button's key now: a press may move it (see OnActivate)
			bool refused = false; // the press found the button disabled
			Func<KIconButtonMenu.ButtonInfo> info = () => Find(menu, view, at);
			Func<string> label = () => Label(info(), view.target);
			NodeVtable node = null;
			return node = new NodeVtable {
				ControlType = ControlTypes.Button,
				Announcements = new List<NodeAnnouncement> {
					new NodeAnnouncement(label, live: true, kind: AnnouncementKinds.Label),
					GraphNodes.DisabledPart(() => {
						var button = ButtonOf(info());
						return button == null || Press.Enabled(button);
					}),
					GraphNodes.TooltipPart(() => Tooltip(info())),
				},
				SearchText = label,
				StateText = () => refused ? GraphNodes.Unavailable() : GraphAnnouncer.LeafText(new GraphNode { Vtable = node }),
				OnActivate = () => {
					var button = ButtonOf(info());
					refused = !Press.Enabled(button);
					string pressed = label();
					var had = Keys(menu, view);
					if (!Press.Click(button)) {
						Log.Error("The user menu button \"" + pressed + "\" is not there to be pressed");
						return;
					}
					// The click has made the menu rebuild itself. A button that
					// changes its picture with its state (a direction button, a
					// rocket's usage restriction) has another key now: this key is
					// gone and the menu has exactly one it did not have. Focus
					// goes with the button; the answer to the press reads it.
					if (Find(menu, view, key) != null) return;
					var moved = OnlyNew(Keys(menu, view), had);
					if (moved == null) return;
					at = moved.Value;
					Navigation.FocusNode(Id(null, at), quiet: true);
				},
			};
		}

		private static (string, int)? OnlyNew(List<(string, int)> now, List<(string, int)> had) {
			(string, int)? found = null;
			foreach (var key in now) {
				if (had.Contains(key)) continue;
				if (found != null) return null;
				found = key;
			}
			return found;
		}

		// A direction button names the direction the next press sets, so the
		// current one is said first.
		private static string Label(KIconButtonMenu.ButtonInfo info, GameObject target) {
			if (info == null) return null;
			string current = CurrentDirection(info, target);
			return current == null ? info.text : string.Format(STRINGS.ONIACCESS.DETAILS.DIRECTION_BUTTON, current, info.text);
		}

		private static string CurrentDirection(KIconButtonMenu.ButtonInfo info, GameObject target) {
			var control = target.GetComponent<DirectionControl>();
			if (control == null) return null;
			foreach (var direction in control.directionInfos)
				if (direction.iconName == info.iconName)
					return string.Format(STRINGS.ONIACCESS.DETAILS.CURRENT_DIRECTION, DirectionWord(control.allowedDirection));
			return null;
		}

		private static string DirectionWord(WorkableReactable.AllowedDirection direction) {
			switch (direction) {
				case WorkableReactable.AllowedDirection.Left: return DirectionNames.Name(StepDirection.Left);
				case WorkableReactable.AllowedDirection.Right: return DirectionNames.Name(StepDirection.Right);
				default: return STRINGS.ONIACCESS.DETAILS.DIRECTION_BOTH;
			}
		}

		// What the menu puts in the button's tooltip: the button's own tooltip
		// text, or its name where it has none, with the game's hotkey filled in.
		private static string Tooltip(KIconButtonMenu.ButtonInfo info) =>
			info == null ? null : Spoken.CleanTooltip(info.GetTooltipText());

		// ---- priority ----

		// The steps of the priority control: the menu's nine numbered buttons, then its emergency button.
		private const int EmergencyStep = 9;

		private static void DeclarePriority(TabWriter w, UserMenuScreen menu, DetailsScreen view) {
			if (!Current(menu, view)) return;
			var prioritizable = view.target.GetComponent<Prioritizable>();
			if (prioritizable == null || !prioritizable.IsPrioritizable()) return;
			var screen = menu.priorityScreen;
			if (!screen.gameObject.activeInHierarchy) return;
			w.Line(ControlNodes.Id(screen), GraphNodes.Slider(
				() => STRINGS.ONIACCESS.DETAILS.PRIORITY,
				() => PriorityFormat.FormatPriority(prioritizable.GetMasterPriority()),
				Adjust.OneSize(sign => StepPriority(screen, prioritizable, sign))));
		}

		// One step up or down, by a click on the game's own button for the new
		// priority: it sets the priority and plays the game's confirm sound. At
		// either end nothing is pressed, and the slider's boundary sound plays.
		private static bool StepPriority(PriorityScreen screen, Prioritizable prioritizable, int sign) {
			int at = StepOf(screen, prioritizable.GetMasterPriority());
			int to = Mathf.Clamp(at + sign, 0, EmergencyStep);
			if (to == at) {
				Press.Sound(Set.SliderSound(at, 0, EmergencyStep, sign));
				return false;
			}
			if (!Press.Click(PriorityButtonAt(screen, to).toggle))
				Log.Error("The user menu's priority button for step " + to + " is not there to be pressed");
			return true;
		}

		private static PriorityButton PriorityButtonAt(PriorityScreen screen, int step) =>
			step == EmergencyStep ? screen.button_emergency : screen.buttons_basic[step];

		// The step of the game's button that holds this priority. A priority
		// none of them holds counts as 5.
		private static int StepOf(PriorityScreen screen, PrioritySetting priority) {
			for (int step = 0; step <= EmergencyStep; step++)
				if (PriorityButtonAt(screen, step).priority == priority) return step;
			// The player's step starts from a priority that is not the thing's.
			Log.Error("The priority " + priority.priority_class + " " + priority.priority_value
				+ " is on none of the user menu's priority buttons: stepping from 5");
			return 4;
		}

		// ---- the title bar's buttons ----

		private static void DeclareTitleButtons(TabWriter w, DetailsScreen view) {
			// The game disables the database button for a thing with no entry and
			// says so in its tooltip.
			DeclareButton(w, view.CodexEntryButton, () => global::STRINGS.UI.TOOLTIPS.OPEN_CODEX_ENTRY);
			DeclareButton(w, view.PinResourceButton, () => STRINGS.ONIACCESS.DETAILS.PIN_RESOURCE);
			var bar = view.TabTitle;
			// The game shows the title's shuffle button only while the title is
			// being edited and for ten frames after, when this screen has no
			// keys: it is not declared.
			DeclareNaming(w, bar, bar.editNameButton, () => STRINGS.ONIACCESS.PANELS.RENAME);
		}

		private static void DeclareButton(TabWriter w, KButton button, Func<string> fallback) {
			if (!Press.Shown(button)) return;
			w.Line(ControlNodes.Id(button), ControlNodes.Button(button, label: NameOf(button, fallback)));
		}

		// The title bar's buttons are pictures: the text a button shows, or the name given here.
		private static Func<string> NameOf(KButton button, Func<string> fallback) => () => {
			string text = Spoken.Texts(button);
			return Spoken.IsBlank(text) ? fallback() : text;
		};

		// ---- renaming ----

		// A button that puts the title into its input field.
		private static void DeclareNaming(TabWriter w, EditableTitleBar bar, KButton button, Func<string> fallback) {
			if (!Press.Shown(button)) return;
			w.Line(ControlNodes.Id(button), GraphNodes.Button(NameOf(button, fallback),
				() => PressToEdit(bar, button), () => Press.Enabled(button))
				.WithTooltip(() => Spoken.Tooltip(button)));
		}

		// The edit button turns the title into its input field at the end of the
		// frame (EditableTitleBar.PreToggleNameEditingRoutine), with the name in
		// it and the keyboard on it: typing starts on it then (WatchTitleEdit).
		private static void PressToEdit(EditableTitleBar bar, KButton button) {
			if (!Press.Enabled(button)) {
				Press.Click(button); // the button's own refusal
				return;
			}
			// A title already showing its field: the edit button would put the
			// field away again. It is typed into as it is.
			if (button == bar.editNameButton && bar.inputField.gameObject.activeInHierarchy) {
				BeginTitleEdit(bar);
				return;
			}
			_editAwaited = bar;
			Press.Click(button);
		}

		// The title bar whose edit a press has asked for, until the edit starts or
		// the game has turned the press down.
		private static EditableTitleBar _editAwaited;

		/// <summary>From the details screen's update, while it has the focus: once
		/// the game has shown the title's field after a press, typing starts on it.
		/// The edit button's own routine runs at the end of the frame
		/// (<c>preToggleNameEditing</c> is set until then); with it done and no
		/// field shown, the game did not start an edit, and nothing waits any more.</summary>
		internal static void WatchTitleEdit(DetailsScreen view) {
			var bar = _editAwaited;
			if (bar == null) return;
			if (!ReferenceEquals(bar, view.TabTitle)) {
				_editAwaited = null;
				return;
			}
			if (bar.preToggleNameEditing != null) return;
			_editAwaited = null;
			if (bar.inputField.gameObject.activeInHierarchy) BeginTitleEdit(bar);
		}

		private static void BeginTitleEdit(EditableTitleBar bar) {
			if (!TextEdit.Begin(bar.inputField))
				Log.Error("The title's name field has the keyboard but its edit could not be started");
		}
	}
}
