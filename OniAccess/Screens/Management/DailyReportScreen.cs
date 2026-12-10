using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// The daily report (the game's <c>ReportScreen</c>), as a tree read from the report the
	/// game's screen is showing (<c>currentReport</c>):
	///  - the sections (the report's header groups), then the colony summary button;
	///  - in each section, the statistics the game shows that day;
	///  - in each statistic, its entries by duplicant or building, or else its notes.
	///
	/// Tab and Shift+Tab press the game's next and previous day buttons. Type-ahead always
	/// searches the statistics.
	/// </summary>
	public sealed class DailyReportScreen: GameScreen<global::ReportScreen> {
		public static readonly InputCategory Keys = new InputCategory("report");
		private static readonly InputCategory[] Categories = { Keys, InputCategory.UI };
		private const string Stop = "report";
		private const string CycleKey = "report.cycle";

		// Which way the cycle key goes, for the line's entry.
		private static int _direction;

		// The first render after the screen opens shows the first section's statistics.
		private bool _opening;

		public DailyReportScreen(global::ReportScreen view) : base(view) { }

		public static void RegisterInput() {
			InputManager.Register("report.next_cycle", () => STRINGS.ONIACCESS.REPORT.HELP_CYCLE, Keys, () => Cycle(1))
				.AddBinding(KeyCode.Tab).Repeating();
			InputManager.Register("report.prev_cycle", () => STRINGS.ONIACCESS.REPORT.HELP_CYCLE, Keys, () => Cycle(-1))
				.AddBinding(KeyCode.Tab, shift: true).Repeating();
		}

		public override string ScreenName => STRINGS.ONIACCESS.REPORT.HANDLER_NAME;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override int SearchDepth => 1;

		public override void OnPush() {
			base.OnPush();
			_opening = true;
		}

		public override void OnFocus() {
			bool regained = ScreenManager.Regained;
			base.OnFocus();
			// The day, after the screen's name, when the screen opens.
			if (!regained) Tts.Speak(Title(View), SpeechKind.ScreenChange);
		}

		private static string Title(global::ReportScreen view) => Spoken.Text(view.title);

		// Tab presses the game's day button. Where there is no other day the game's button is
		// not interactable; the line then says so.
		private static void Cycle(int direction) {
			if (!(ScreenManager.Focused is DailyReportScreen screen)) return;
			var button = direction > 0 ? screen.View.nextButton : screen.View.prevButton;
			if (!button.isInteractable) {
				Tts.Speak(direction > 0 ? STRINGS.ONIACCESS.REPORT.NO_LATER_CYCLE : STRINGS.ONIACCESS.REPORT.NO_EARLIER_CYCLE, SpeechKind.KeyAnswer);
				return;
			}
			_direction = direction;
			// Every line answers the key with the new day and itself, read after the press.
			if (!Navigation.RunKey(CycleKey)) {
				Press.Click(button);
				Tts.Speak(Title(screen.View), SpeechKind.KeyAnswer);
			}
		}

		// A line of the report: Tab on it changes the day and reads the day and the line again.
		private NodeVtable Line(NodeVtable node, Func<string> text) => node.On(CycleKey,
			() => Press.Click(_direction > 0 ? View.nextButton : View.prevButton),
			() => Title(View) + ", " + text());

		private struct Section {
			public ReportManager.ReportGroup Header;
			public List<ReportManager.ReportType> Types;
		}

		// The report's sections: each header group and the groups after it, in the game's order.
		private static List<Section> Sections() {
			var sections = new List<Section>();
			foreach (var kv in ReportManager.Instance.ReportGroups) {
				if (kv.Value.isHeader) sections.Add(new Section { Header = kv.Value, Types = new List<ReportManager.ReportType>() });
				else if (sections.Count > 0) sections[sections.Count - 1].Types.Add(kv.Key);
			}
			return sections;
		}

		protected override void Build(GraphBuilder b, global::ReportScreen view) {
			var report = view.currentReport;
			if (report == null) return;
			b.BeginStop(Stop);
			foreach (var section in Sections()) {
				var header = section.Header;
				var sectionId = ControlId.Structural("section:" + header.stringKey);
				var shown = new List<ReportManager.ReportType>();
				foreach (var type in section.Types) {
					var entry = report.GetEntry(type);
					if (entry.accumulate != 0f || ReportManager.Instance.ReportGroups[type].reportIfZero) shown.Add(type); // as the game shows the day
				}
				if (_opening && shown.Count > 0) {
					b.Open(sectionId);
					b.SetStart(ControlId.Structural("stat:" + shown[0]));
					_opening = false;
				}
				b.BeginGroup(sectionId, Line(GraphNodes.Group(() => header.stringKey), () => header.stringKey));
				foreach (var type in shown) {
					var group = ReportManager.Instance.ReportGroups[type];
					var statId = ControlId.Structural("stat:" + type);
					Func<string> label = () => StatLabel(view.currentReport.GetEntry(type), group);
					var stat = Line(GraphNodes.Group(label), label);
					stat.SearchText = () => group.stringKey;
					b.BeginGroup(statId, stat);
					if (b.IsExpanded(statId)) Details(b, view, type, group);
					b.EndGroup();
				}
				b.EndGroup();
			}
			// Without the button's tooltip, which the game leaves at "Close".
			var summary = b.Button(view.summaryButton, () => STRINGS.ONIACCESS.REPORT.COLONY_SUMMARY);
			if (summary != null) Line(summary.WithoutTooltip(), () => STRINGS.ONIACCESS.REPORT.COLONY_SUMMARY);
		}

		// A statistic's entries by duplicant or building, or, where it has none, its notes.
		private void Details(GraphBuilder b, global::ReportScreen view, ReportManager.ReportType type, ReportManager.ReportGroup group) {
			var entry = view.currentReport.GetEntry(type);
			if (entry.contextEntries.Count > 0) {
				for (int i = 0; i < entry.contextEntries.Count; i++) {
					var context = entry.contextEntries[i];
					Func<string> text = () => ContextLabel(context, group);
					b.AddItem(ControlId.Structural("context:" + type + ":" + i + ":" + context.context), Line(GraphNodes.Text(text), text));
				}
				return;
			}
			var notes = Notes(entry, group);
			for (int i = 0; i < notes.Count; i++) {
				var note = notes[i];
				Func<string> text = () => NoteLabel(note, group);
				b.AddItem(ControlId.Structural("note:" + type + ":" + i), Line(GraphNodes.Text(text), text));
			}
		}

		private static List<ReportManager.ReportEntry.Note> Notes(ReportManager.ReportEntry entry, ReportManager.ReportGroup group) {
			var notes = new List<ReportManager.ReportEntry.Note>();
			entry.CollectNotes(notes);
			ReportManager.ReportEntry.Sort(notes, group.posNoteOrder);
			return notes;
		}

		// ---- the lines ----

		// A group with no formatter prints the plain number.
		private static string Format(float value, ReportManager.ReportGroup group) =>
			group.formatfn != null ? group.formatfn(value) : value.ToString();

		/// <summary>"name, net, added, removed" for a statistic that went both ways; else its
		/// one value. A group formatter divides by the game's denominators, as
		/// <c>ReportScreenEntryRow.SetLine</c> does.</summary>
		private static string StatLabel(ReportManager.ReportEntry entry, ReportManager.ReportGroup group) {
			var parts = new List<string>();
			bool both = entry.Positive != 0f && entry.Negative != 0f;
			if (group.groupFormatfn != null) {
				float added, removed, net;
				if (entry.contextEntries.Count > 0) {
					added = removed = net = entry.contextEntries.Count;
				} else {
					int positive = 0, negative = 0;
					var notes = new List<ReportManager.ReportEntry.Note>();
					entry.CollectNotes(notes);
					foreach (var note in notes) {
						if (note.value > 0f) positive++;
						else if (note.value < 0f) negative++;
					}
					added = Math.Max(positive, 1f);
					removed = Math.Max(negative, 1f);
					net = Math.Max(positive + negative, 1f);
				}
				if (both) {
					parts.Add(string.Format(STRINGS.ONIACCESS.REPORT.NET, group.groupFormatfn(entry.Net, net)));
					parts.Add(string.Format(STRINGS.ONIACCESS.REPORT.ADDED, group.groupFormatfn(entry.Positive, added)));
					parts.Add(string.Format(STRINGS.ONIACCESS.REPORT.REMOVED, group.groupFormatfn(0f - entry.Negative, removed)));
				} else {
					parts.Add(group.groupFormatfn(entry.Net, net));
				}
			} else if (both) {
				parts.Add(string.Format(STRINGS.ONIACCESS.REPORT.NET, Format(entry.Net, group)));
				parts.Add(string.Format(STRINGS.ONIACCESS.REPORT.ADDED, Format(entry.Positive, group)));
				parts.Add(string.Format(STRINGS.ONIACCESS.REPORT.REMOVED, Format(0f - entry.Negative, group)));
			} else {
				parts.Add(Format(entry.Net, group));
			}
			// The game's names end in a colon ("Calorie Generation:"); no comma after one.
			string name = group.stringKey;
			return name + (name.EndsWith(":") ? " " : ", ") + string.Join(", ", parts.ToArray());
		}

		private static string ContextLabel(ReportManager.ReportEntry context, ReportManager.ReportGroup group) {
			var parts = new List<string> {
				context.context,
				string.Format(STRINGS.ONIACCESS.REPORT.NET, Format(context.Net, group)),
			};
			if (context.Positive != 0f) parts.Add(string.Format(STRINGS.ONIACCESS.REPORT.ADDED, Format(context.Positive, group)));
			if (context.Negative != 0f) parts.Add(string.Format(STRINGS.ONIACCESS.REPORT.REMOVED, Format(0f - context.Negative, group)));
			foreach (var note in Notes(context, group))
				parts.Add(string.Format(STRINGS.ONIACCESS.REPORT.NOTE, note.note, Format(note.value, group)));
			return string.Join(", ", parts.ToArray());
		}

		private static string NoteLabel(ReportManager.ReportEntry.Note note, ReportManager.ReportGroup group) =>
			string.Format(STRINGS.ONIACCESS.REPORT.NOTE, note.note, Format(note.value, group));
	}
}
