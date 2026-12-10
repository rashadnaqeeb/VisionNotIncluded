using System;
using System.Collections.Generic;

namespace OniAccess.UI.Graph {
	/// <summary>The four navigable directions between graph nodes (explicit edges). Tab-stop cycling and
	/// region jumps are OPERATIONS over node metadata (<see cref="GraphNode.StopKey"/> /
	/// <see cref="GraphNode.RegionKey"/>), not edges: they carry per-stop remembered positions, which a
	/// static edge can't express.</summary>
	public enum GraphDir {
		Up,
		Right,
		Down,
		Left,
	}

	/// <summary>The well-known announcement-part kinds. A part's kind is its identity for control-type
	/// ordering, node-over-type overriding, and the user's per-kind announcement settings (each kind
	/// keys a global toggle and the per-type overrides).</summary>
	public static class AnnouncementKinds {
		public const string Label = "label";
		public const string Role = "role";
		public const string Value = "value";
		public const string Selected = "selected";
		public const string Enabled = "enabled";
		public const string Tooltip = "tooltip";
		public const string Position = "position";

		/// <summary>What a section is about, in the game's words. Only on a context
		/// (<see cref="GraphBuilder.PushContext"/>): spoken last when focus enters it.</summary>
		public const string Hint = "hint";
	}

	/// <summary>
	/// One part of a control's spoken focus readout ("Hold position" / "toggle" / "on"), resolved live at
	/// speak time. A LIVE part is additionally watched while its node is focused: when its resolved text
	/// changes (an async toggle settling, a value the game flips), the navigator speaks just that part
	/// immediately: state feedback without re-reading the whole control, and without per-element watcher
	/// machinery.
	/// </summary>
	public sealed class NodeAnnouncement {
		/// <summary>The part's text, resolved live. Null/empty at speak time = the part stays silent.</summary>
		public Func<string> Text;

		/// <summary>Watch this part while the node is focused and speak it when its value changes.</summary>
		public bool Live;

		/// <summary>The part's kind (<see cref="AnnouncementKinds"/>), or null for a custom one-off part.
		/// Kinds drive the control type's speak order, let a node's part override the type's common part
		/// of the same kind, and key the user's per-kind announcement settings.</summary>
		public string Kind;

		public NodeAnnouncement(Func<string> text, bool live = false, string kind = null) {
			Text = text;
			Live = live;
			Kind = kind;
		}

		public static NodeAnnouncement Static(string text) => new NodeAnnouncement(() => text);
	}

	/// <summary>
	/// A CONTROL TYPE, "button", "toggle", "slider", as a registry value rather than a C# class
	/// (the UI layer's ControlTypes lists them). A type owns the speak ORDER
	/// of its announcement kinds and the parts COMMON to every control of the type (the localized role
	/// word); nodes contribute their specific parts, overriding a common part of the same kind. The user's
	/// per-type announcement settings key off <see cref="Key"/>.
	/// </summary>
	public sealed class ControlType {
		/// <summary>Stable settings/registry key ("button", "toggle", "slider").</summary>
		public string Key;

		/// <summary>The announcement kinds in speak order; parts with unknown/absent kinds append after,
		/// in declaration order.</summary>
		public string[] Order;

		/// <summary>The parts every control of this type shares (the role word), resolved per compose.
		/// Null = none.</summary>
		public Func<IReadOnlyList<NodeAnnouncement>> Common;
	}

	/// <summary>How far one press of Left or Right moves a value, smallest to largest. The navigator
	/// maps the held modifiers to a size (none, Shift, Ctrl, Ctrl+Shift); a node decides what each size
	/// means for its value.</summary>
	public enum AdjustStep {
		Small,
		Medium,
		Large,
		Huge,
	}

	/// <summary>Adapters for <see cref="NodeVtable.OnAdjust"/>, for a node that does not tell all four
	/// step sizes apart.</summary>
	public static class Adjust {
		/// <summary>A value with one step size: every size steps the same.</summary>
		public static Action<int, AdjustStep> OneSize(Action<int> step)
			=> (sign, size) => step(sign);

		/// <summary>A value with a fine and a coarse step: <see cref="AdjustStep.Small"/> is the fine
		/// one (large = false), every larger size the coarse one (large = true).</summary>
		public static Action<int, AdjustStep> TwoSizes(Action<int, bool> step)
			=> (sign, size) => step(sign, size != AdjustStep.Small);
	}

	/// <summary>
	/// The behaviors of a control, as data. <see cref="Announcements"/> is required (its parts compose the
	/// spoken focus readout; the first part is the control's label for search/dedupe purposes); the rest
	/// are optional: a null slot means the control doesn't have that behavior and the navigator speaks
	/// its "nothing there" feedback instead.
	/// </summary>
	public sealed class NodeVtable {
		// The plain delegate type is written System.Action throughout: the game has a global enum
		// named Action, which wins over the using directive.

		/// <summary>Required, at least one part. The control's spoken focus readout. Parts marked
		/// <see cref="NodeAnnouncement.Live"/> re-speak on change while focused. When
		/// <see cref="ControlType"/> is set, the type's common parts merge in and the type's kind order
		/// applies; otherwise parts speak in declaration order.</summary>
		public IReadOnlyList<NodeAnnouncement> Announcements;

		/// <summary>The control's type (registry value): supplies the role word, the speak order, and the
		/// per-type announcement settings identity. Null = an untyped one-off.</summary>
		public ControlType ControlType;

		/// <summary>Optional. The node's LANDING group, for the general row-vanish rule: when the
		/// focused node disappears on a rebuild, the reconcile fallback lands on the nearest
		/// surviving node of the SAME group (next first, then previous), never on a header, lead
		/// line or another panel. Sheets stamp their data rows with their key automatically; nodes
		/// without a group use the plain nearest-survivor walk.</summary>
		public string LandGroup;

		/// <summary>Optional. Primary activation: the left-click equivalent (Enter).</summary>
		public System.Action OnActivate;

		/// <summary>Optional. Secondary activation: the right-click equivalent. The navigator binds no
		/// key to it in this game; the slot stays so a screen that needs one has it.</summary>
		public System.Action OnSecondary;

		/// <summary>Optional. The line spoken right after a secondary activation, as
		/// <see cref="StateText"/> is after Enter. Null = <see cref="StateText"/> is used, so a
		/// node whose state the secondary action changes says its new state either way.</summary>
		public Func<string> SecondaryText;

		/// <summary>Whether holding the secondary key repeats <see cref="OnSecondary"/>. Off for a
		/// right click, which must never repeat. On for a node where the key deletes typed text (a
		/// line the player types into), so holding it keeps deleting.</summary>
		public bool SecondaryRepeats;

		/// <summary>Optional. Read or open the control's details. The action owns the whole behavior
		/// (speak, or open a drill-in reader), so the core stays game-agnostic. The navigator binds no
		/// key to it in this game.</summary>
		public System.Action OnTooltip;

		/// <summary>Optional. Drag and drop: pick up here, or place the held thing here. The action
		/// owns the whole pick-up and place state; the core only dispatches.</summary>
		public System.Action OnDrag;

		/// <summary>Optional. Remove or clear the focused thing (Delete). The action owns the
		/// behavior; the core only dispatches.</summary>
		public System.Action OnDelete;

		/// <summary>What a screen's own keys do on this control, by the id of the key's
		/// registration ("resources.pin"). The key's one handler asks the navigator to run the
		/// focused control's entry; a control without one leaves the key with nothing to do.
		/// Null for a control with no such keys.</summary>
		public Dictionary<string, System.Action> KeyActions;

		/// <summary>For an entry of <see cref="KeyActions"/> under the same id: the line spoken
		/// right after it ran, or null for none.</summary>
		public Dictionary<string, Func<string>> KeyStates;

		/// <summary>Optional. A stop-entry LANDING hint for multi-select lists: when Tab enters this
		/// node's stop with no remembered position, the first node whose hint is true is where focus
		/// lands (before the generic "selected radio/tab" rule, which such lists don't satisfy:
		/// their items say on/off, not selected). Opt-in per list: a settings page must NOT jump to
		/// its first enabled toggle; a pick-several list with a pick already made should.</summary>
		public Func<bool> LandHere;

		/// <summary>Optional. Value adjust (a slider, a number): sign is -1 (decrease) or +1
		/// (increase), and the step is one of four sizes (<see cref="AdjustStep"/>). Left and Right
		/// call it, with priority over any navigation, so a node that adjusts never sits in a table
		/// row. A node that knows only one or two step sizes wraps its handler with
		/// <see cref="Adjust.OneSize"/> or <see cref="Adjust.TwoSizes"/>.</summary>
		public Action<int, AdjustStep> OnAdjust;

		/// <summary>Optional. Plays this control's hover sound when focus lands on it, replacing the
		/// navigator's default. A plain action so the core stays game-agnostic.</summary>
		public System.Action HoverSound;

		/// <summary>Optional. The control's state line, spoken IMMEDIATELY (interrupting) after an
		/// activation/adjust that changes state: the synchronous feedback path for rapid key repeats.
		/// Asynchronous/game-driven changes ride the Live announcement watch instead.</summary>
		public Func<string> StateText;

		/// <summary>Optional. The text type-ahead matches against; null = the first announcement part
		/// (the label). (A cell whose label is a bare number can search as its row's name, etc.)</summary>
		public Func<string> SearchText;

		/// <summary>Optional. Other text type-ahead finds this control by (a description, what a
		/// research unlocks). A match in <see cref="SearchText"/> always ranks ahead of a match
		/// here.</summary>
		public Func<string> SearchSecondary;

		/// <summary>If true, type-ahead never matches this control.</summary>
		public bool ExcludeFromSearch;

		/// <summary>On a group: type-ahead also finds its children while it is collapsed, and landing on
		/// one expands it. For a tree whose leaves are what the player looks for by name.</summary>
		public bool SearchInside;

		/// <summary>A group found by type-ahead under its own name, as well as the lines inside it:
		/// under the <c>Leaves</c> scope a group with lines is otherwise only a way to them (the
		/// codex's categories, an entry with sub-entries). A hit lands on the group's line.</summary>
		public bool FoundByName;

		/// <summary>Optional (Expandable groups): override HOW expansion state changes. When null the
		/// engine mutates the persistent expansion set (<see cref="GraphState.Expanded"/>); a screen
		/// whose expansion lives elsewhere (the game's own view, the screen's own set) sets these, and
		/// passes the state to <see cref="GraphBuilder.BeginGroup"/>.</summary>
		public System.Action OnExpand;
		public System.Action OnCollapse;

		/// <summary>Set when this group's own announcements already include its expanded/collapsed state,
		/// so the announcer doesn't append it again.</summary>
		public bool SpeaksOwnExpansion;

		/// <summary>Set when this node's announcements already include its list position, so the
		/// announcer doesn't append the auto-stamped one.</summary>
		public bool SpeaksOwnPosition;

		/// <summary>The node's LOGICAL COLUMN in a tabular row (0 = the row's primary), or -1 when not
		/// tabular. Stamped by GraphSheet; the engine uses it to PRESERVE the column when focus jumps
		/// non-directionally (the reconcile fallback after a row vanishes, and type-ahead landings)
		/// by sliding along the destination row's Left/Right edges to the same column.</summary>
		public int Column = -1;

		/// <summary>The cell's place in its table, kept by GraphSheet for what a move says.</summary>
		public object Cell;

		/// <summary>The thing on screen this node stands for, where its identity is something
		/// else (a button made anew from a data entry that is the identity): what shows a sighted
		/// observer where focus is. Null = the identity's reference.</summary>
		public object Target;

		/// <summary>The cells of one table row share this value (set by GraphSheet). Null outside a table.</summary>
		public object RowKey;

		/// <summary>Type-ahead from this cell ranges over the cells of its own row, each found by
		/// its <see cref="SearchText"/> (its column's name), and moves across the row. Without it
		/// a search in a table ranges over the rows and keeps the column.</summary>
		public bool SearchAcross;
	}

	/// <summary>A directed edge to another node, with an optional spoken transition line (a "lane
	/// change": e.g. crossing into a new column band). Kept as plain data; contextual announcements are
	/// composed from node metadata by the announcer, not per-edge closures (GC discipline).</summary>
	public sealed class Transition {
		public ControlId Destination;
		public string Label; // spoken only while crossing this edge; null = silent edge

		public Transition(ControlId destination, string label = null) {
			Destination = destination;
			Label = label;
		}
	}

	/// <summary>A control: identity, behaviors, directional transitions, and structural metadata (its
	/// parent chain, tab-stop and region membership, expandability).</summary>
	public sealed class GraphNode {
		public ControlId Id;
		public NodeVtable Vtable;
		public readonly Dictionary<GraphDir, Transition> Transitions = new Dictionary<GraphDir, Transition>();

		/// <summary>The node's structural parent within THIS render, or null at screen level. The parent
		/// chain IS the presentation hierarchy: the announcer prefix-diffs old/new chains by identity, so
		/// entering a group reads its levels outermost-first and descending from a group onto its own
		/// child re-announces nothing (the group is on the chain and is the from-node). A parent may be
		/// non-focusable pure structure (a labeled panel: <see cref="Focusable"/> false, never in
		/// Nodes/Order) or a real control (a tree group header).</summary>
		public GraphNode Parent;

		/// <summary>False for a pure-structure parent node (a labeled panel): it exists only on
		/// <see cref="Parent"/> chains for announcements: never navigable, never in Nodes/Order.</summary>
		public bool Focusable = true;

		/// <summary>This node is a group that can expand/collapse (a tree section header). The engine's
		/// tree operations (expand/collapse/descend/ascend) key off this.</summary>
		public bool Expandable;

		/// <summary>An <see cref="Expandable"/> group's state AT THIS RENDER (stamped by the builder from
		/// the persistent expansion set, or the explicit value the declarer passed).</summary>
		public bool Expanded;

		/// <summary>The Tab-stop this node belongs to. Nodes sharing a StopKey form one stop; Tab cycles
		/// stops in first-appearance order, landing on the stop's remembered position.</summary>
		public object StopKey;

		/// <summary>The region (within a stop) this node belongs to, or null. Ctrl+Up/Down jumps between
		/// regions in first-appearance order.</summary>
		public object RegionKey;

		/// <summary>Auto-stamped sibling position (1-based) and count, from the builder: menu-mode nodes
		/// grouped by (parent, stop): "3 of 10" among the siblings arrows actually reach. 0 = none
		/// (single sibling, raw/grid nodes, or a multi-item row member positioned within its row).</summary>
		public int PositionIndex;
		public int PositionCount;

		/// <summary>On a parent (context/group) node: its direct children get NO auto position: for
		/// log-like streams where "37 of 200" is noise.</summary>
		public bool SuppressChildPositions;
	}

	/// <summary>
	/// One built snapshot of a graph: the nodes (keyed by structural identity), their order of
	/// declaration, and where focus starts when there is no prior position. Rebuilt per operation and
	/// thrown away: live state belongs in the node callbacks, not here.
	/// </summary>
	public sealed class GraphRender {
		public ControlId StartKey;
		public readonly Dictionary<ControlId, GraphNode> Nodes = new Dictionary<ControlId, GraphNode>();

		/// <summary>Declaration order: drives stop/region cycling and type-ahead scan order.</summary>
		public readonly List<GraphNode> Order = new List<GraphNode>();

		public GraphNode NodeAt(ControlId key) {
			if (key == null) return null;
			GraphNode n;
			return Nodes.TryGetValue(key, out n) ? n : null;
		}
	}

	/// <summary>
	/// The persistent cursor for a graph: the only thing that survives between renders. Holds where
	/// focus is, the last computed traversal order (for closest-survivor recovery), per-stop remembered
	/// positions (so Tab returns to where you were in a stop), and a one-shot move request.
	/// </summary>
	public sealed class GraphState {
		/// <summary>The focused control's id (carries its Reference for tier-1 recovery). Null until first render.</summary>
		public ControlId CurKey;

		/// <summary>The down-right total order from the previous render. Null on first render.</summary>
		public List<ControlId> KeyOrder;

		/// <summary>If set, focus jumps here on the next render when present (consumed either way).</summary>
		public ControlId NextSuggestedMove;

		/// <summary>The logical column focus last sat on in a tabular row (see NodeVtable.Column), or
		/// -1. The reconcile fallback slides to this column when the focused row vanished.</summary>
		public int LastColumn = -1;

		/// <summary>The focused node's <see cref="NodeVtable.LandGroup"/> (null when it had none):
		/// the row-vanish fallback prefers survivors of this group.</summary>
		public string LastLandGroup;

		/// <summary>The focused node's Tab stop: when the node vanishes and no landing group
		/// applies, the fallback prefers the nearest survivor of this stop.</summary>
		public object LastStopKey;

		/// <summary>Remembered position per Tab-stop: where Tab lands when cycling back into a stop.</summary>
		public readonly Dictionary<object, ControlId> StopMemory = new Dictionary<object, ControlId>();

		/// <summary>The expanded groups (by id). The builder consults this for groups declared without an
		/// explicit state; the engine's expand/collapse operations mutate it. Screens hold NO expansion
		/// state of their own.</summary>
		public readonly HashSet<ControlId> Expanded = new HashSet<ControlId>();

		/// <summary>Forget where focus was in every stop and close every group: the next way in starts
		/// at the top.</summary>
		public void Forget() {
			StopMemory.Clear();
			Expanded.Clear();
			LastColumn = -1;
			LastLandGroup = null;
			LastStopKey = null;
		}
	}
}
