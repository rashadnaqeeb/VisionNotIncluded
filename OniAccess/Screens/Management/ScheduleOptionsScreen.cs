using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>A schedule's options, each the game's own control: rename (the schedule's
	/// title field), the alarm, duplicate, delete, and the timetable row's add (a copy below)
	/// and delete.</summary>
	internal sealed class ScheduleOptionsScreen: Screen {
		/// <summary>Left closes the list, as Escape does.</summary>
		private static readonly InputCategory Keys = new InputCategory("schedule_options", () => STRINGS.ONIACCESS.SCHEDULE.HANDLER_NAME, inMenus: true);
		private static readonly InputCategory[] Categories = { Keys, InputCategory.UI };

		public static void RegisterInput() {
			InputManager.Register("schedule.options_back", () => STRINGS.ONIACCESS.HELP.GO_BACK, Keys, () => {
				if (ScreenManager.Focused is ScheduleOptionsScreen options) options.InvokeAction(ActionIds.Back);
			}).AddBinding(KeyCode.LeftArrow);
		}

		private readonly SchedulesScreen _parent;
		private readonly Schedule _schedule;
		private readonly int _row;

		public ScheduleOptionsScreen(SchedulesScreen parent, Schedule schedule, int row) {
			_parent = parent;
			_schedule = schedule;
			_row = row;
		}

		public override string Key => "schedule.options";
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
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
