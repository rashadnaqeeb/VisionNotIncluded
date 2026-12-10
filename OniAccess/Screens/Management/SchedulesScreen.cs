using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// The schedule screen (the game's <c>ScheduleScreen</c>), in two parts:
	///  - Schedules: a grid of 24 blocks per timetable row, the rows of each schedule under its
	///    name, then "add new schedule". Each block says its group, its hour, morning or night,
	///    then the schedule's no-time warnings.
	///  - Duplicants: each duplicant with its schedule; Left and Right pick the previous or
	///    next schedule in the duplicant's own drop-down in the game's list.
	///
	/// The grid's keys: 1 to 4 press the paint buttons (the brush); Space paints the focused
	/// block; Shift+Left and Shift+Right move and paint, the sound counting up as a drag does;
	/// Shift+Home and Shift+End paint to the row's start or end; Home and End go there.
	/// Painting is the game's drag, so it is an allowed direct call (<c>Schedule.SetBlockGroup</c>).
	/// Ctrl+Left and Ctrl+Right press the row's rotate buttons, Shift+Up and Shift+Down its
	/// shift buttons. Ctrl+Up and Ctrl+Down move the whole schedule up or down the list: the
	/// game has no control for that, a mod invention the owner kept. Enter on a block opens the
	/// schedule's options, each pressing the game's own control.
	/// </summary>
	public sealed class SchedulesScreen: GameScreen<ScheduleScreen> {
		public static readonly InputCategory Keys = new InputCategory("schedule", () => STRINGS.ONIACCESS.SCHEDULE.HANDLER_NAME, inMenus: true);
		private static readonly InputCategory[] Categories = { Keys, InputCategory.UI };
		private const string GridStop = "schedules";
		private const string DupesStop = "duplicants";

		private const string PaintKey = "schedule.paint";
		private const string PaintMoveKey = "schedule.paint_move";
		private const string PaintRangeKey = "schedule.paint_range";
		private const string EdgeKey = "schedule.edge";
		private const string RotateKey = "schedule.rotate";
		private const string ShiftKey = "schedule.shift_row";
		private const string ReorderKey = "schedule.reorder";

		// The argument of the key being run, and what its entry has to say.
		private static int _arg;
		private static string _answer;
		// The drag the paint-and-move keys make: the block painted last and how many in a row.
		private static object _dragRow;
		private static int _dragColumn = -1;
		private static int _dragCount;

		public SchedulesScreen(ScheduleScreen view) : base(view) { }

		public static void RegisterInput() {
			InputManager.Register("schedule.options_back", () => STRINGS.ONIACCESS.HELP.GO_BACK, OptionsKeys, () => {
				if (ScreenManager.Focused is OptionsScreen options) options.InvokeAction(ActionIds.Back);
			}).AddBinding(KeyCode.LeftArrow);
			for (int i = 0; i < ScheduleHelper.BrushGroupIds.Length; i++) {
				int n = i;
				InputManager.Register("schedule.brush_" + (n + 1), () => STRINGS.ONIACCESS.SCHEDULE.HELP_SELECT_BRUSH, Keys, () => Brush(n))
					.AddBinding(KeyCode.Alpha1 + n).AddBinding(KeyCode.Keypad1 + n);
			}
			LineKey(PaintKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_PAINT, 0, KeyCode.Space);
			LineKey(PaintMoveKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_PAINT_MOVE, -1, KeyCode.LeftArrow, shift: true).Repeating();
			LineKey(PaintMoveKey + "_right", PaintMoveKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_PAINT_MOVE, 1, KeyCode.RightArrow, shift: true).Repeating();
			LineKey(PaintRangeKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_PAINT_RANGE, 0, KeyCode.Home, shift: true);
			LineKey(PaintRangeKey + "_end", PaintRangeKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_PAINT_RANGE, 23, KeyCode.End, shift: true);
			LineKey(EdgeKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_JUMP_BLOCK, 0, KeyCode.Home);
			LineKey(EdgeKey + "_end", EdgeKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_JUMP_BLOCK, 1, KeyCode.End);
			LineKey(RotateKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_ROTATE, -1, KeyCode.LeftArrow, ctrl: true);
			LineKey(RotateKey + "_right", RotateKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_ROTATE, 1, KeyCode.RightArrow, ctrl: true);
			LineKey(ShiftKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_MOVE_ROW, -1, KeyCode.UpArrow, shift: true);
			LineKey(ShiftKey + "_down", ShiftKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_MOVE_ROW, 1, KeyCode.DownArrow, shift: true);
			LineKey(ReorderKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_REORDER_SCHEDULE, -1, KeyCode.UpArrow, ctrl: true);
			LineKey(ReorderKey + "_down", ReorderKey, () => STRINGS.ONIACCESS.SCHEDULE.HELP_REORDER_SCHEDULE, 1, KeyCode.DownArrow, ctrl: true);
		}

		private static InputAction LineKey(string id, System.Func<string> help, int arg, KeyCode key, bool ctrl = false, bool shift = false) =>
			LineKey(id, id, help, arg, key, ctrl, shift);

		// A key that runs the focused line's entry for runKey with arg.
		private static InputAction LineKey(string id, string runKey, System.Func<string> help, int arg, KeyCode key, bool ctrl = false, bool shift = false) {
			return InputManager.Register(id, help, Keys, () => {
				_arg = arg;
				_answer = null;
				// Home and End leave the duplicant list to the menu's own keys.
				if (!Navigation.RunKey(runKey) && runKey != EdgeKey) Press.Refused();
				if (runKey == EdgeKey && !Equals(Navigation.FocusedStop, GridStop)) EdgeOfList(arg);
			}).AddBinding(key, ctrl: ctrl, shift: shift);
		}

		/// <summary>The options list's keys: Left closes it, as Escape does (as today).</summary>
		public static readonly InputCategory OptionsKeys = new InputCategory("schedule_options", () => STRINGS.ONIACCESS.SCHEDULE.HANDLER_NAME, inMenus: true);
		private static readonly InputCategory[] OptionsCategories = { OptionsKeys, InputCategory.UI };

		public override string ScreenName => STRINGS.ONIACCESS.SCHEDULE.HANDLER_NAME;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override object InitialFocusStop => GridStop;

		public override void OnPush() {
			base.OnPush();
			// The brush is the game's selected paint; where that is none of the four, Work.
			if (System.Array.IndexOf(ScheduleHelper.BrushGroupIds, View.SelectedPaint) < 0) PressPaint(View, 0);
			_dragColumn = -1;
		}

		public override void OnFocus() {
			bool regained = ScreenManager.Regained || ScreenManager.ReturningFromChild;
			base.OnFocus();
			if (!regained) Tts.Speak(string.Format(STRINGS.ONIACCESS.SCHEDULE.BRUSH_ACTIVE, ScheduleHelper.GetGroupName(View.SelectedPaint)), SpeechKind.ScreenChange);
		}

		// The paint buttons are on every schedule; any of them sets the one brush.
		private static void PressPaint(ScheduleScreen view, int brush) {
			if (view.scheduleEntries.Count == 0) return;
			Press.Click(view.scheduleEntries[0].paintButtons[ScheduleHelper.BrushGroupIds[brush]].GetComponent<MultiToggle>());
		}

		private static void Brush(int brush) {
			if (!(ScreenManager.Focused is SchedulesScreen screen)) return;
			PressPaint(screen.View, brush);
			Tts.Speak(ScheduleHelper.GetGroupName(ScheduleHelper.BrushGroupIds[brush]), SpeechKind.KeyAnswer);
		}

		// Home and End on the duplicant list: its first and last line.
		private static void EdgeOfList(int last) {
			var nav = Navigation.Active as GraphNavigator;
			var render = nav?.CurrentRender;
			if (render == null) return;
			GraphNode target = null;
			foreach (var node in render.Order)
				if (Equals(node.StopKey, DupesStop) && (target == null || last == 1)) target = node;
			if (target != null) Navigation.FocusNode(target.Id, byKey: true);
		}

		// ---- the grid ----

		private struct Row {
			public ScheduleScreenEntry Entry;
			public int Index;
			public GameObject Object => Entry.timetableRows[Index];
			public Schedule Schedule => Entry.schedule;
			// The row stands for a schedule's n-th timetable row: the game makes its objects anew
			// whenever the list of schedules changes.
			public object Key => (Entry.schedule, Index);
			public HierarchyReferences Refs => Object.GetComponent<HierarchyReferences>();
		}

		protected override void Build(GraphBuilder b, ScheduleScreen view) {
			b.BeginStop(GridStop);
			b.PushContext(STRINGS.ONIACCESS.SCHEDULE.SCHEDULES_TAB, null);
			var sheet = new GraphSheet(b, "schedule");
			int hour = ScheduleManager.GetCurrentHour();
			bool landed = false;
			foreach (var entry in view.scheduleEntries) {
				var schedule = entry.schedule;
				int rows = ScheduleHelper.GetTimetableCount(schedule);
				b.PushContext(schedule.name, null);
				for (int i = 0; i < rows && i < entry.timetableRows.Count; i++) {
					var row = new Row { Entry = entry, Index = i };
					sheet.Region(rows > 1 ? string.Format(STRINGS.ONIACCESS.SCHEDULE.ROW_LABEL, i + 1) : null);
					var cells = new NodeVtable[23];
					var first = Block(view, row, 0);
					for (int c = 1; c < 24; c++) cells[c - 1] = Block(view, row, c);
					if (!landed) {
						(hour == 0 ? first : cells[hour - 1]).LandHere = () => true;
						landed = true;
					}
					sheet.Row(first, row.Key, cells);
				}
				sheet.Finish();
				b.PopContext();
			}
			sheet.Region(null);
			var add = GraphNodes.Button(() => STRINGS.ONIACCESS.SCHEDULE.ADD_SCHEDULE, () => AddSchedule(view));
			add.Target = view.addScheduleButton;
			add.ExcludeFromSearch = true;
			sheet.Line(add);
			sheet.Finish();
			b.PopContext();

			Duplicants(b, view);
		}

		private static string CellText(Row row, int column) {
			string cell = ScheduleHelper.BuildCellLabel(row.Schedule, row.Index, column);
			string warnings = ScheduleHelper.BuildWarnings(row.Schedule);
			return warnings != null ? cell + ". " + warnings : cell;
		}

		private NodeVtable Block(ScheduleScreen view, Row row, int column) {
			var node = new NodeVtable {
				ControlType = ControlTypes.Text,
				Announcements = new[] { GraphNodes.ValuePart(() => CellText(row, column)) },
				OnActivate = () => PushChild(new OptionsScreen(this, row.Schedule, row.Index)),
			}
				.On(PaintKey, () => _answer = Paint(view, row, column), () => _answer)
				.On(PaintMoveKey, () => _answer = PaintAndMove(view, row, column, _arg), () => _answer)
				.On(PaintRangeKey, () => _answer = PaintRange(view, row, column, _arg), () => _answer)
				.On(EdgeKey, () => Navigation.FocusRow(row.Key, _arg == 0 ? 0 : 23, byKey: true), null)
				.On(RotateKey, () => _answer = Rotate(row, column, _arg), () => _answer)
				.On(ShiftKey, () => _answer = ShiftRow(row, _arg), () => _answer)
				.On(ReorderKey, () => _answer = Reorder(row, _arg), () => _answer);
			node.Target = row.Entry.blockButtonsByTimetableRow[row.Object][column];
			// Blocks are not searched: letters on the grid do nothing, so a search cannot take
			// the Space that paints.
			node.ExcludeFromSearch = true;
			return node;
		}

		private static string GroupOf(ScheduleScreen view) => ScheduleHelper.GetGroupName(view.SelectedPaint);

		// Allowed direct call: the game paints by dragging over the blocks (ScheduleBlockPainter
		// calling ScheduleScreenEntry.PaintBlock, which calls Schedule.SetBlockGroup).
		private static void SetBlock(ScheduleScreen view, Row row, int column) =>
			row.Schedule.SetBlockGroup(row.Index * 24 + column, Db.Get().ScheduleGroups.Get(view.SelectedPaint));

		private static string Paint(ScheduleScreen view, Row row, int column) {
			_dragColumn = -1;
			if (row.Schedule.GetBlock(row.Index * 24 + column).GroupId == view.SelectedPaint) {
				ScheduleHelper.PlayPaintNoneSound();
				return string.Format(STRINGS.ONIACCESS.SCHEDULE.BLOCK_ALREADY, column, GroupOf(view));
			}
			SetBlock(view, row, column);
			ScheduleHelper.PlayPaintSound(0);
			return string.Format(STRINGS.ONIACCESS.SCHEDULE.BLOCK_LABEL, GroupOf(view), column);
		}

		// Move one block, going round, and paint it. Presses in a row on from the last block
		// painted raise the sound's drag count, as a drag over the blocks does.
		private static string PaintAndMove(ScheduleScreen view, Row row, int column, int direction) {
			bool dragging = _dragColumn == column && Equals(_dragRow, row.Key);
			_dragCount = dragging ? _dragCount + 1 : 0;
			int target = (column + direction + 24) % 24;
			SetBlock(view, row, target);
			ScheduleHelper.PlayPaintSound(_dragCount);
			_dragRow = row.Key;
			_dragColumn = target;
			Navigation.FocusRow(row.Key, target, quiet: true);
			return string.Format(STRINGS.ONIACCESS.SCHEDULE.BLOCK_LABEL, GroupOf(view), target);
		}

		private static string PaintRange(ScheduleScreen view, Row row, int column, int target) {
			_dragColumn = -1;
			int from = Mathf.Min(column, target), to = Mathf.Max(column, target);
			for (int c = from; c <= to; c++) SetBlock(view, row, c);
			ScheduleHelper.PlayPaintSound(0);
			Navigation.FocusRow(row.Key, target, quiet: true);
			return string.Format(STRINGS.ONIACCESS.SCHEDULE.PAINTED_RANGE, GroupOf(view), from, to);
		}

		private static string Rotate(Row row, int column, int direction) {
			Press.Click(row.Refs.GetReference<KButton>(direction < 0 ? "RotateLeftButton" : "RotateRightButton"));
			return CellText(row, column);
		}

		// The row's shift buttons swap it with its neighbour; focus goes with it. Silent at the
		// ends and with one row, as today.
		private static string ShiftRow(Row row, int direction) {
			int target = row.Index + direction;
			if (target < 0 || target >= ScheduleHelper.GetTimetableCount(row.Schedule)) return null;
			Press.Click(row.Refs.GetReference<KButton>(direction < 0 ? "ShiftUpButton" : "ShiftDownButton"));
			Navigation.FocusRow((row.Schedule, target), quiet: true);
			return string.Format(STRINGS.ONIACCESS.SCHEDULE.ROW_LABEL, target + 1);
		}

		private static string Reorder(Row row, int direction) {
			var schedules = ScheduleManager.Instance.GetSchedules();
			int from = schedules.IndexOf(row.Schedule);
			int to = from + direction;
			if (to < 0 || to >= schedules.Count) return null;
			// Allowed direct call: the game has no control that moves a schedule in its list (a mod
			// invention the owner kept). The list is the manager's own, and the screen rebuilds its
			// entries from onSchedulesChanged.
			schedules.RemoveAt(from);
			schedules.Insert(to, row.Schedule);
			// A field-like event cannot be raised from outside its class, even publicized, so its
			// backing delegate is read by name.
			var changed = HarmonyLib.Traverse.Create(ScheduleManager.Instance)
				.Field<System.Action<List<Schedule>>>("onSchedulesChanged").Value;
			if (changed == null) {
				Log.Error("Reordering schedules: the schedule manager's change event has no listener; the screen shows the old order");
				return null;
			}
			changed(schedules);
			Press.Sound("HUD_Click");
			return row.Schedule.name + ", " + (direction < 0 ? STRINGS.ONIACCESS.SCHEDULE.MOVED_UP : STRINGS.ONIACCESS.SCHEDULE.MOVED_DOWN);
		}

		private static void AddSchedule(ScheduleScreen view) {
			Press.Click(view.addScheduleButton);
			var schedules = ScheduleManager.Instance.GetSchedules();
			var added = schedules[schedules.Count - 1];
			Tts.Speak(added.name, SpeechKind.KeyAnswer);
			Navigation.FocusRow((added, 0), 0);
		}

		// ---- the duplicants ----

		private static void Duplicants(GraphBuilder b, ScheduleScreen view) {
			b.BeginStop(DupesStop);
			b.PushContext(STRINGS.ONIACCESS.SKILLS.DUPES_TAB, null);
			foreach (var entry in view.scheduleEntries)
				foreach (var widget in entry.minionWidgets) {
					var shown = widget;
					var mi = shown.schedulable.GetComponent<MinionIdentity>();
					if (mi == null) continue; // a duplicant in storage keeps the schedule it had
					var node = GraphNodes.Text(() => ScheduleHelper.BuildDupeLabel(mi));
					node.Target = shown.dropDown.openButton;
					node.OnAdjust = Adjust.OneSize(sign => Reassign(mi, sign));
					node.StateText = () => ScheduleManager.Instance.GetSchedule(mi.GetComponent<Schedulable>()).name;
					b.AddItem(ControlId.Referenced(mi, "dupe:" + mi.GetInstanceID()), node);
				}
			b.PopContext();
		}

		// The previous or next schedule, going round, picked in the duplicant's own drop-down in
		// the game's list. The game rebuilds the widgets after, under the new schedule.
		private static void Reassign(MinionIdentity mi, int sign) {
			var schedules = ScheduleManager.Instance.GetSchedules();
			if (schedules.Count < 2) return;
			var schedulable = mi.GetComponent<Schedulable>();
			var current = ScheduleManager.Instance.GetSchedule(schedulable);
			var target = schedules[(schedules.IndexOf(current) + sign + schedules.Count) % schedules.Count];
			var screen = ScheduleScreen.Instance;
			foreach (var entry in screen.scheduleEntries)
				foreach (var widget in entry.minionWidgets) {
					if (widget.schedulable != schedulable) continue;
					var dropDown = widget.dropDown;
					if (!dropDown.open) Press.Click(dropDown.openButton);
					if (dropDown.rowLookup.TryGetValue(target, out var option))
						Press.Click(option.GetComponent<DropDownEntry>().button);
					else
						Log.Error("Reassigning a schedule: the duplicant's drop-down has no row for " + target.name);
					Press.Sound("HUD_Mouseover");
					return;
				}
		}

		// ---- the options ----

		/// <summary>A schedule's options, each the game's own control: rename (the schedule's
		/// title field), the alarm, duplicate, delete, and the timetable row's add (a copy below)
		/// and delete.</summary>
		private sealed class OptionsScreen: Screen {
			private readonly SchedulesScreen _parent;
			private readonly Schedule _schedule;
			private readonly int _row;

			public OptionsScreen(SchedulesScreen parent, Schedule schedule, int row) {
				_parent = parent;
				_schedule = schedule;
				_row = row;
			}

			public override string Key => "schedule.options";
			public override IReadOnlyList<InputCategory> InputCategories => OptionsCategories;
			public override string ScreenName => _schedule.name;
			public override int Layer => _parent.Layer;
			public override bool IsActive() => _parent.IsActive() && Entry != null;

			// The game makes its entries anew when the list of schedules changes.
			private ScheduleScreenEntry Entry => _parent.View.scheduleEntries.Find(e => e.schedule == _schedule);

			private void Close() => _parent.RemoveChild(this);

			public override IEnumerable<ElementAction> GetActions() {
				yield return new ElementAction(ActionIds.Back, Close);
			}

			public override void Build(GraphBuilder b) {
				var entry = Entry;
				if (entry == null) return;
				b.BeginStop("options");
				Item(b, "rename", GraphNodes.Button(() => STRINGS.ONIACCESS.SCHEDULE.OPTIONS_RENAME, Rename));
				// The game's own title for the alarm's state, as its field shows it.
				System.Func<string> title = () => _schedule.alarmActivated
					? (string)STRINGS.UI.SCHEDULESCREEN.ALARM_TITLE_ENABLED : STRINGS.UI.SCHEDULESCREEN.ALARM_TITLE_DISABLED;
				var alarm = GraphNodes.Button(title, () => Press.Click(Entry.alarmButton));
				alarm.StateText = title;
				Item(b, "alarm", alarm);
				Item(b, "duplicate", GraphNodes.Button(() => STRINGS.ONIACCESS.SCHEDULE.OPTIONS_DUPLICATE, Duplicate));
				Item(b, "delete", GraphNodes.Button(() => STRINGS.ONIACCESS.SCHEDULE.OPTIONS_DELETE_SCHEDULE, Delete));
				Item(b, "add_row", GraphNodes.Button(() => STRINGS.ONIACCESS.SCHEDULE.OPTIONS_ADD_ROW, AddRow));
				if (ScheduleHelper.GetTimetableCount(_schedule) > 1)
					Item(b, "delete_row", GraphNodes.Button(() => STRINGS.ONIACCESS.SCHEDULE.OPTIONS_DELETE_ROW, DeleteRow));
			}

			private static void Item(GraphBuilder b, string key, NodeVtable node) => b.AddItem(ControlId.Structural(key), node);

			private HierarchyReferences RowRefs => Entry.timetableRows[_row].GetComponent<HierarchyReferences>();

			private void Rename() {
				var field = Entry.title.inputField;
				Close();
				TextEdit.Begin(field, null, _schedule.name);
			}

			private void Duplicate() {
				Press.Click(Entry.duplicateScheduleButton);
				Close();
				var schedules = ScheduleManager.Instance.GetSchedules();
				var copy = schedules[schedules.Count - 1];
				Tts.Speak(copy.name, SpeechKind.KeyAnswer);
				Navigation.FocusRow((copy, 0), on: _parent);
			}

			// The game refuses to delete the last schedule without a word.
			private void Delete() {
				if (ScheduleManager.Instance.GetSchedules().Count <= 1) {
					Press.Refused();
					Tts.Speak(STRINGS.ONIACCESS.SCHEDULE.CANNOT_DELETE_LAST, SpeechKind.KeyAnswer);
					return;
				}
				Press.Click(Entry.deleteScheduleButton);
				Close();
				Tts.Speak(STRINGS.ONIACCESS.SCHEDULE.SCHEDULE_DELETED, SpeechKind.KeyAnswer);
				Navigation.FocusRow((ScheduleManager.Instance.GetSchedules()[0], 0), on: _parent);
			}

			// The row's duplicate button inserts a copy of the row below it.
			private void AddRow() {
				Press.Click(RowRefs.GetReference<KButton>("DuplicateButton"));
				Close();
				Tts.Speak(STRINGS.ONIACCESS.SCHEDULE.TIMETABLE_ROW_ADDED, SpeechKind.KeyAnswer);
				Navigation.FocusRow((_schedule, _row + 1), on: _parent);
			}

			// The game refuses to delete the last row without a word.
			private void DeleteRow() {
				if (ScheduleHelper.GetTimetableCount(_schedule) <= 1) {
					Press.Refused();
					Tts.Speak(STRINGS.ONIACCESS.SCHEDULE.CANNOT_DELETE_LAST_ROW, SpeechKind.KeyAnswer);
					return;
				}
				Press.Click(RowRefs.GetReference<KButton>("DeleteButton"));
				Close();
				Tts.Speak(STRINGS.ONIACCESS.SCHEDULE.TIMETABLE_ROW_DELETED, SpeechKind.KeyAnswer);
			}
		}
	}
}
