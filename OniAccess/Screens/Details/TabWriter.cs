using System;
using OniAccess.UI;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// What a details tab declares into: sections with a header, and lines in
	/// them. It gives every tab the same shape on the graph.
	///
	/// A section is declared lazily: its header appears with its first line, so
	/// a panel the game shows empty leaves nothing behind. In a tab whose
	/// sections are groups the header is a line the player goes into; elsewhere
	/// it is a heading, spoken when focus enters it, and left out when it only
	/// repeats the tab's name.
	///
	/// <see cref="Graph"/> is the builder itself, for rows, tables and anything
	/// else: lines added through it are not counted, so a tab that uses it for
	/// all of its content calls <see cref="Counted"/>.
	/// </summary>
	public sealed class TabWriter {
		private readonly string _tabName;
		private readonly bool _sectionsAreGroups;

		private ControlId _sectionId;
		private Func<string> _sectionHeader;
		private bool _sectionOpen;

		public TabWriter(GraphBuilder graph, string tabName, bool sectionsAreGroups) {
			Graph = graph;
			_tabName = tabName;
			_sectionsAreGroups = sectionsAreGroups;
		}

		public GraphBuilder Graph { get; }

		/// <summary>How many lines the tab has declared through the writer.</summary>
		public int Count { get; private set; }

		/// <summary>Count a line that was added through <see cref="Graph"/>.</summary>
		public void Counted() => Count++;

		/// <summary>Start a section. The one before it ends.</summary>
		public void Section(ControlId id, Func<string> header) {
			EndSection();
			_sectionId = id;
			_sectionHeader = header;
		}

		public void EndSection() {
			if (_sectionOpen) Graph.PopContext();
			_sectionOpen = false;
			_sectionId = null;
			_sectionHeader = null;
		}

		/// <summary>Whether the lines of the section being declared would show.
		/// False for a closed group: a tab whose lines are costly to make skips them.
		/// The first line must still be declared, or the section has no header.</summary>
		public bool SectionIsOpen => !_sectionsAreGroups || _sectionId == null || Graph.IsExpanded(_sectionId);

		/// <summary>Declare the section's header though no line may follow: for a
		/// section that is itself information (an errand nobody is doing). Only
		/// where sections are groups; a heading with nothing under it is nothing.</summary>
		public void ShowSection() {
			if (_sectionsAreGroups) OpenSection();
		}

		/// <summary>The builder, for lines a shared helper declares itself (the
		/// game's material picker), into the section being declared: its header
		/// is opened first, and the tab counts as having content.</summary>
		public GraphBuilder Into() {
			OpenSection();
			Count++;
			return Graph;
		}

		public void Line(ControlId id, NodeVtable node) {
			OpenSection();
			Graph.AddItem(id, node);
			Count++;
		}

		public void Text(ControlId id, Func<string> text) => Line(id, GraphNodes.Text(text));

		/// <summary>A line that leads into lines under it (a storage group's contents).</summary>
		public void BeginGroup(ControlId id, NodeVtable header, bool? expanded = null) {
			OpenSection();
			Graph.BeginGroup(id, header, expanded);
			Count++;
		}

		public void EndGroup() => Graph.EndGroup();

		private void OpenSection() {
			if (_sectionOpen || _sectionId == null) return;
			if (_sectionsAreGroups) {
				Graph.BeginGroup(_sectionId, GraphNodes.Group(_sectionHeader));
				_sectionOpen = true;
				Count++;
				return;
			}
			string header = _sectionHeader();
			_sectionId = null; // a heading is opened, or skipped, once
			if (string.IsNullOrWhiteSpace(header) || SameText(header, _tabName)) return;
			Graph.PushContext(header);
			_sectionOpen = true;
		}

		/// <summary>Whether two texts sound the same.</summary>
		internal static bool SameText(string a, string b) {
			var spoken = GraphAnnouncer.SpokenForm ?? (text => text);
			return string.Equals(spoken(a ?? "")?.Trim(), spoken(b ?? "")?.Trim(), StringComparison.OrdinalIgnoreCase);
		}
	}
}
