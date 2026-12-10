using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// The priorities table (<c>JobsTableScreen</c>): a row per duplicant, a column per errand
	/// type, read from the game's own rows in the game's order.
	///
	/// Above the table, the game's options (reset, proximity); then the header row, whose
	/// cells press the game's sort toggles; then a region per world (Spaced Out) and the
	/// stored duplicants; then the default row for new duplicants.
	///
	/// The keys:
	///  - 0 to 5 set the focused cell. The game has no control that sets a priority to a
	///    value; this is the end state's allowed direct call, <c>IPersonalPriorityManager.SetPersonalPriority</c>.
	///  - Shift+Up and Shift+Down press the cell (a left click raises, a right click lowers).
	///    At 5 and at 0 the cell is not pressed, because the game's click goes round.
	///  - Shift+0 to 5 press the column header's priority list, which sets the whole column.
	///  - Ctrl+Left and Ctrl+Right press the row's own raise and lower buttons.
	///  - Ctrl+Up and Ctrl+Down raise or lower the whole column by one. The game has no such
	///    control: a mod invention, kept as an allowed direct call (<c>SetPersonalPriority</c>).
	///  - Ctrl+R presses the game's reset button.
	/// </summary>
	public sealed class PrioritiesScreen: DupeTableScreen<JobsTableScreen> {
		public static readonly InputCategory Keys = new InputCategory("priorities", () => STRINGS.ONIACCESS.PRIORITY_SCREEN.HANDLER_NAME, inMenus: true);
		private static readonly InputCategory[] Categories = { Keys, DupeTables.Keys, InputCategory.UI };

		private const string Stop = "priorities";
		private const string SetKey = "priorities.set";
		private const string AdjustKey = "priorities.adjust";
		private const string ColumnSetKey = "priorities.column_set";
		private const string ColumnAdjustKey = "priorities.column_adjust";
		private const string RowAdjustKey = "priorities.row_adjust";

		// The argument of the key being run: the digit or the step. Set by the key's handler
		// just before it runs the focused cell's entry.
		private static int _arg;
		// What the entry has to say, read by its state line right after it ran.
		private static string _answer;

		public PrioritiesScreen(JobsTableScreen view) : base(view) { }

		public static void RegisterInput() {
			for (int digit = 0; digit <= 5; digit++) {
				int n = digit;
				InputManager.Register("priorities.set_" + n, () => STRINGS.ONIACCESS.PRIORITY_SCREEN.SET_PRIORITY, Keys, () => Run(SetKey, n))
					.AddBinding(KeyCode.Alpha0 + n).AddBinding(KeyCode.Keypad0 + n);
				InputManager.Register("priorities.column_set_" + n, () => STRINGS.ONIACCESS.PRIORITY_SCREEN.SET_COLUMN, Keys, () => Run(ColumnSetKey, n))
					.AddBinding(KeyCode.Alpha0 + n, shift: true).AddBinding(KeyCode.Keypad0 + n, shift: true);
			}
			InputManager.Register("priorities.cell_up", () => STRINGS.ONIACCESS.PRIORITY_SCREEN.ADJUST_CELL, Keys, () => Run(AdjustKey, 1))
				.AddBinding(KeyCode.UpArrow, shift: true).Repeating();
			InputManager.Register("priorities.cell_down", () => STRINGS.ONIACCESS.PRIORITY_SCREEN.ADJUST_CELL, Keys, () => Run(AdjustKey, -1))
				.AddBinding(KeyCode.DownArrow, shift: true).Repeating();
			InputManager.Register("priorities.column_up", () => STRINGS.ONIACCESS.PRIORITY_SCREEN.ADJUST_COLUMN, Keys, () => Run(ColumnAdjustKey, 1))
				.AddBinding(KeyCode.UpArrow, ctrl: true);
			InputManager.Register("priorities.column_down", () => STRINGS.ONIACCESS.PRIORITY_SCREEN.ADJUST_COLUMN, Keys, () => Run(ColumnAdjustKey, -1))
				.AddBinding(KeyCode.DownArrow, ctrl: true);
			InputManager.Register("priorities.row_up", () => STRINGS.ONIACCESS.PRIORITY_SCREEN.ADJUST_ROW, Keys, () => Run(RowAdjustKey, 1))
				.AddBinding(KeyCode.RightArrow, ctrl: true);
			InputManager.Register("priorities.row_down", () => STRINGS.ONIACCESS.PRIORITY_SCREEN.ADJUST_ROW, Keys, () => Run(RowAdjustKey, -1))
				.AddBinding(KeyCode.LeftArrow, ctrl: true);
			// Ctrl+R stays Control on the Mac (KeyboardBinding.ForPlatform), as today.
			InputManager.Register("priorities.reset", () => STRINGS.ONIACCESS.PRIORITY_SCREEN.RESET, Keys, Reset)
				.AddBinding(KeyCode.R, ctrl: true);
		}

		private static void Run(string key, int arg) {
			_arg = arg;
			_answer = null;
			// The toolbar and the names have nothing for most of these keys.
			if (!Navigation.RunKey(key)) Press.Refused();
		}

		private static void Reset() {
			if (!(ScreenManager.Focused is PrioritiesScreen screen)) return;
			screen.PressOption(screen.View.resetSettingsButton);
			Speech.Tts.Speak(STRINGS.UI.JOBSSCREEN.RESET_SETTINGS, Speech.SpeechKind.KeyAnswer);
		}

		public override string ScreenName => STRINGS.ONIACCESS.PRIORITY_SCREEN.HANDLER_NAME;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override object InitialFocusStop => Stop;

		// ---- the table ----

		private static List<ChoreGroup> Groups() {
			var groups = new List<ChoreGroup>();
			// Db order is the game's column order: its own sort of this list is thrown away.
			foreach (var group in Db.Get().ChoreGroups.resources)
				if (group.userPrioritizable) groups.Add(group);
			return groups;
		}

		protected override void Build(GraphBuilder b, JobsTableScreen view) {
			if (view.header_row == null) return; // the game fills the table on its first update
			ChooseFilter();
			var groups = Groups();
			var columns = new List<PrioritizationGroupTableColumn>();
			var names = new string[groups.Count];
			for (int i = 0; i < groups.Count; i++) {
				columns.Add((PrioritizationGroupTableColumn)view.columns[groups[i].Id]);
				names[i] = groups[i].Name;
			}

			b.BeginStop(Stop);
			var sheet = new GraphSheet(b, "priorities") { SearchColumns = true };

			sheet.Region(STRINGS.ONIACCESS.PRIORITY_SCREEN.TOOLBAR);
			sheet.Row(ResetNode(), view.resetSettingsButton, new[] { ProximityNode() });

			sheet.Region(null, names);
			var header = view.header_row.GetComponent<TableRow>();
			var headerCells = new NodeVtable[groups.Count];
			for (int i = 0; i < groups.Count; i++) headerCells[i] = HeaderCell(view, header, groups[i], columns[i]);
			sheet.HeaderRow(DupeTables.NameHeader(view), headerCells);

			var worlds = DupeTables.Rows(View);
			var landing = DupeTables.Landing(worlds, Filter);
			bool labels = WorldHeadings;
			foreach (var world in worlds) {
				if (!Shows(world.World)) continue;
				sheet.Region(labels ? DupeTables.WorldName(world.World) : null, names);
				foreach (var row in world.Rows) {
					var primary = NameCell(row);
					var cells = new NodeVtable[groups.Count];
					for (int i = 0; i < groups.Count; i++) cells[i] = DupeCell(view, row, groups[i], columns[i]);
					// The first errand type, as today.
					if (ReferenceEquals(row.Identity, landing)) cells[0].LandHere = () => true;
					sheet.Row(primary, row.Identity, cells);
				}
			}

			if (view.default_row != null) {
				var defaults = view.default_row.GetComponent<TableRow>();
				sheet.Region(null, names);
				var cells = new NodeVtable[groups.Count];
				for (int i = 0; i < groups.Count; i++) cells[i] = DefaultCell(view, defaults, groups[i], columns[i]);
				var primary = GraphNodes.Text(() => STRINGS.UI.JOBSCREEN_DEFAULT)
					.On(RowAdjustKey, () => _answer = AdjustRow(view, defaults, _arg), () => _answer);
				sheet.Row(primary, defaults, cells);
			}
			sheet.Finish();
		}

		// ---- the options row ----

		// The reset and proximity buttons sit in the game's options panel, which its options
		// button opens. A press opens the panel first when it is closed, as a player would.
		private void PressOption(KButton button) {
			if (!button.gameObject.activeInHierarchy && View.settingsButton != null) Press.ClickKeepingSelection(View.settingsButton);
			if (!Press.Click(button)) Log.Error("The priorities option " + button.name + " is not shown after its panel was opened");
		}

		private NodeVtable ResetNode() {
			var node = GraphNodes.Button(() => STRINGS.UI.JOBSSCREEN.RESET_SETTINGS, () => PressOption(View.resetSettingsButton))
				.WithTooltip(() => STRINGS.UI.JOBSSCREEN.RESET_SETTINGS_TOOLTIP);
			node.StateText = () => STRINGS.UI.JOBSSCREEN.RESET_SETTINGS;
			node.Target = View.resetSettingsButton;
			return node;
		}

		private NodeVtable ProximityNode() {
			System.Func<string> label = () => Game.Instance.advancedPersonalPriorities
				? (string)STRINGS.ONIACCESS.PRIORITY_SCREEN.PROXIMITY_ON
				: (string)STRINGS.ONIACCESS.PRIORITY_SCREEN.PROXIMITY_OFF;
			var node = GraphNodes.Button(label, () => PressOption(View.toggleAdvancedModeButton))
				.WithTooltip(() => STRINGS.UI.JOBSSCREEN.TOGGLE_ADVANCED_MODE_TOOLTIP);
			node.StateText = label;
			node.Target = View.toggleAdvancedModeButton;
			return node;
		}

		// ---- the header ----

		private NodeVtable HeaderCell(JobsTableScreen view, TableRow header, ChoreGroup group, PrioritizationGroupTableColumn column) {
			var node = GraphSheet.SortHeader(() => group.Name,
				// The game's comparison puts the highest priority first.
				() => DupeTables.SortOf(view, column, firstIsDescending: true),
				() => Press.Click(column.column_sort_toggle))
				.WithTooltip(() => group.description + ". " + string.Format(STRINGS.ONIACCESS.PRIORITY_SCREEN.AFFECTED_ERRANDS, Errands(group)))
				.On(ColumnSetKey, () => _answer = SetColumn(view, header, group, column, _arg), () => _answer)
				.On(ColumnAdjustKey, () => _answer = AdjustColumn(group, _arg), () => _answer);
			node.Target = column.column_sort_toggle;
			return node;
		}

		// Each errand once, as the game's header tooltip lists them; ". " between them so line
		// review steps one errand per line.
		private static string Errands(ChoreGroup group) {
			var seen = new List<string>();
			foreach (var type in group.choreTypes)
				if (!seen.Contains(type.Name)) seen.Add(type.Name);
			return string.Join(". ", seen.ToArray());
		}

		// ---- the cells ----

		private NodeVtable NameCell(DupeTables.DupeRow row) {
			var names = (TableColumn)View.columns["Names"];
			var node = GraphNodes.Text(() => row.Identity.GetProperName())
				.On(RowAdjustKey, () => _answer = AdjustRow(View, row.Row, _arg), () => _answer);
			node.Target = row.Row.GetWidget(names);
			return node;
		}

		private NodeVtable DupeCell(JobsTableScreen view, DupeTables.DupeRow row, ChoreGroup group, PrioritizationGroupTableColumn column) {
			var node = new NodeVtable {
				ControlType = ControlTypes.Text,
				Announcements = new[] { GraphNodes.ValuePart(() => CellText(view, row.Row, row.Identity, group)) },
			}
				.On(SetKey, () => _answer = SetCell(view, row.Row, row.Identity, group, column, _arg), () => _answer)
				.On(AdjustKey, () => _answer = AdjustCell(view, row.Row, row.Identity, group, column, _arg), () => _answer)
				.On(ColumnSetKey, () => _answer = SetColumn(view, view.header_row.GetComponent<TableRow>(), group, column, _arg), () => _answer)
				.On(ColumnAdjustKey, () => _answer = AdjustColumn(group, _arg), () => _answer)
				.On(RowAdjustKey, () => _answer = AdjustRow(view, row.Row, _arg), () => _answer);
			node.Target = row.Row.GetWidget(column);
			return node;
		}

		private NodeVtable DefaultCell(JobsTableScreen view, TableRow defaults, ChoreGroup group, PrioritizationGroupTableColumn column) {
			var node = new NodeVtable {
				ControlType = ControlTypes.Text,
				Announcements = new[] { GraphNodes.ValuePart(() => CellText(view, defaults, null, group)) },
			}
				.On(SetKey, () => _answer = SetCell(view, defaults, null, group, column, _arg), () => _answer)
				.On(AdjustKey, () => _answer = AdjustCell(view, defaults, null, group, column, _arg), () => _answer)
				.On(ColumnSetKey, () => _answer = SetColumn(view, view.header_row.GetComponent<TableRow>(), group, column, _arg), () => _answer)
				.On(ColumnAdjustKey, () => _answer = AdjustColumn(group, _arg), () => _answer)
				.On(RowAdjustKey, () => _answer = AdjustRow(view, defaults, _arg), () => _answer);
			node.Target = defaults.GetWidget(column);
			return node;
		}

		/// <summary>What a cell says: the priority's name, then the skill level; a job a trait
		/// rules out says so with the trait's name.</summary>
		private static string CellText(JobsTableScreen view, TableRow row, IAssignableIdentity identity, ChoreGroup group) {
			var manager = view.GetPriorityManager(row);
			if (manager.IsChoreGroupDisabled(group))
				return string.Format(STRINGS.ONIACCESS.PRIORITY_SCREEN.DISABLED_TRAIT, DisablingTrait(identity, group));
			string name = view.GetPriorityStr(manager.GetPersonalPriority(group));
			if (!(identity is MinionIdentity)) return name; // stored duplicants and new ones have no skill to show
			return name + ", " + string.Format(STRINGS.ONIACCESS.PRIORITY_SCREEN.SKILL, manager.GetAssociatedSkillLevel(group));
		}

		private static string DisablingTrait(IAssignableIdentity identity, ChoreGroup group) {
			// A stored duplicant's traits are not loaded: the game gives no name.
			if (identity is MinionIdentity live && live.GetComponent<Klei.AI.Traits>().IsChoreGroupDisabled(group, out var trait))
				return trait.Name;
			return STRINGS.ONIACCESS.STATES.DISABLED;
		}

		// A stored duplicant's priorities cannot change (the game's SetPersonalPriority does
		// nothing for one), nor can a job a trait rules out: both are refused with the game's
		// sound and its reason.
		private static string Refusal(JobsTableScreen view, TableRow row, IAssignableIdentity identity, ChoreGroup group) {
			if (identity is StoredMinionIdentity stored) {
				Press.Refused();
				return string.Format(STRINGS.UI.JOBSSCREEN.CANNOT_ADJUST_PRIORITY, stored.GetProperName(), stored.GetStorageReason());
			}
			if (group != null && view.GetPriorityManager(row).IsChoreGroupDisabled(group)) {
				Press.Refused();
				return string.Format(STRINGS.ONIACCESS.PRIORITY_SCREEN.DISABLED_TRAIT, DisablingTrait(identity, group));
			}
			return null;
		}

		private static string SetCell(JobsTableScreen view, TableRow row, IAssignableIdentity identity, ChoreGroup group, TableColumn column, int value) {
			string refusal = Refusal(view, row, identity, group);
			if (refusal != null) return refusal;
			// Allowed direct call: the game has no control that sets a priority to a value
			// (its cell only steps). Stands in for JobsTableScreen.ChangePersonalPriority.
			view.GetPriorityManager(row).SetPersonalPriority(group, value);
			column.MarkDirty(); // the game redraws the column's widgets on its next update
			Press.Sound("HUD_Click");
			return CellText(view, row, identity, group);
		}

		private static string AdjustCell(JobsTableScreen view, TableRow row, IAssignableIdentity identity, ChoreGroup group, TableColumn column, int delta) {
			string refusal = Refusal(view, row, identity, group);
			if (refusal != null) return refusal;
			int now = view.GetPriorityManager(row).GetPersonalPriority(group);
			// The game's click goes round from Very High to Disallowed; the keys stop at the ends.
			if ((delta > 0 && now >= 5) || (delta < 0 && now <= 0)) return CellText(view, row, identity, group);
			var cell = row.GetWidget(column).GetComponent<OptionSelector>().selectedItem.GetComponent<KButton>();
			Press.Click(cell, delta > 0 ? PointerEventData.InputButton.Left : PointerEventData.InputButton.Right);
			return CellText(view, row, identity, group);
		}

		private static string AdjustRow(JobsTableScreen view, TableRow row, int delta) {
			string refusal = Refusal(view, row, row.GetIdentity(), null);
			if (refusal != null) return refusal;
			var refs = row.GetWidget(view.columns["prioritize_row"]).GetComponent<HierarchyReferences>();
			Press.Click(refs.GetReference<KButton>(delta > 0 ? "UpButton" : "DownButton"));
			return delta > 0 ? STRINGS.ONIACCESS.PRIORITY_SCREEN.ROW_INCREASED : STRINGS.ONIACCESS.PRIORITY_SCREEN.ROW_DECREASED;
		}

		// The header's priority list: its button opens the list, and an entry sets every row.
		// The entries are made from Very High down to Disallowed.
		private static string SetColumn(JobsTableScreen view, TableRow header, ChoreGroup group, TableColumn column, int value) {
			var refs = header.GetWidget(column).GetComponent<HierarchyReferences>();
			var list = ((HierarchyReferences)refs.GetReference("PrioritizationWidget")).GetReference("ItemPanel").gameObject;
			// The list closes itself when it loses the selection, which a plain press clears.
			if (!list.activeInHierarchy) Press.ClickKeepingSelection(refs.GetReference<KButton>("PrioritizeButton"));
			if (!Press.Click(list.transform.GetChild(5 - value).GetComponent<KButton>())) {
				Log.Error("The priority list of " + group.Name + " did not open");
				Press.Refused();
				return null;
			}
			return group.Name + ", " + string.Format(STRINGS.ONIACCESS.PRIORITY_SCREEN.COLUMN_SET, view.GetPriorityStr(value));
		}

		private string AdjustColumn(ChoreGroup group, int delta) {
			var view = View;
			// Allowed direct call: the game has no control that steps a whole column (a mod
			// invention the owner kept). Stands in for SetPersonalPriority on each row the world
			// filter shows and on the new duplicants' row, skipping stored duplicants and jobs a
			// trait rules out, as today.
			var rows = new List<TableRow>();
			foreach (var world in DupeTables.Rows(view))
				if (Shows(world.World))
					foreach (var row in world.Rows)
						if (row.Live != null) rows.Add(row.Row);
			if (view.default_row != null) rows.Add(view.default_row.GetComponent<TableRow>());
			foreach (var row in rows) {
				var manager = view.GetPriorityManager(row);
				if (manager.IsChoreGroupDisabled(group)) continue;
				manager.SetPersonalPriority(group, Mathf.Clamp(manager.GetPersonalPriority(group) + delta, 0, 5));
			}
			view.columns[group.Id].MarkDirty();
			Press.Sound(delta > 0 ? "HUD_Click" : "HUD_Click_Deselect");
			return delta > 0 ? STRINGS.ONIACCESS.PRIORITY_SCREEN.COLUMN_INCREASED : STRINGS.ONIACCESS.PRIORITY_SCREEN.COLUMN_DECREASED;
		}
	}
}
