using System;
using System.Text;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// A duplicant's Errands tab, over the game's <c>MinionTodoSideScreen</c>:
	/// the current shift, the errand the duplicant is on, and the errands it
	/// could take, under the game's priority groups.
	///
	/// The side screen refills itself ten times a second from a pool of entries,
	/// moved between the groups and switched off when left over, so a group's
	/// errands are the active entries under it. An entry keeps the chore it
	/// shows (<c>targetChore</c>), which is its identity here: focus follows the
	/// errand as the list changes around it.
	///
	/// An errand is a button over the entry's own button (the game moves the
	/// camera to the errand's target). It reads the entry's texts, then the
	/// priority breakdown from the entry's tooltip (<see cref="ErrandsBreakdown"/>).
	/// </summary>
	internal sealed class ErrandsTab: SideTab {
		protected override DetailsScreen.SidescreenTabTypes Type => DetailsScreen.SidescreenTabTypes.Errands;

		public override string Name => global::STRINGS.UI.DETAILTABS.BUILDING_CHORES.NAME;

		public override string EmptyText => STRINGS.ONIACCESS.DETAILS.NO_ERRANDS;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) {
			var screen = TodoScreen(view);
			if (screen == null) return;

			// The game writes the shift only for a duplicant with a schedule.
			var shift = screen.currentShiftLabel;
			if (!Spoken.IsBlank(Spoken.Text(shift))) {
				w.Section(ControlId.Structural("errands:schedule"), () => STRINGS.ONIACCESS.DETAILS.SCHEDULE);
				w.Text(DetailsIds.For(shift), () => Spoken.Text(shift));
			}

			// The current errand's entry is always there; it has no chore until the
			// game first finds the duplicant on one.
			var current = screen.currentTask;
			if (current.gameObject.activeSelf && current.targetChore != null) {
				w.Section(ControlId.Structural("errands:current"), () => STRINGS.ONIACCESS.DETAILS.CURRENT_TASK);
				// Keyed as the slot, not as the errand in it: focus stays on "current
				// task" from one errand to the next, and does not follow an errand
				// that goes back into the list.
				w.Line(ControlId.Structural("errands:current-errand"), Watched(Errand(current)));
			}

			foreach (var group in screen.priorityGroups) {
				var refs = group.third;
				if (!refs.gameObject.activeSelf) continue;
				var title = refs.GetReference<LocText>("Title");
				w.Section(DetailsIds.For(refs, "section"), () => Spoken.Text(title));
				// The container holds entries and nothing else (the game shows a group
				// while its container has a child), in the order they are shown.
				var container = refs.GetReference<RectTransform>("EntriesContainer");
				for (int i = 0; i < container.childCount; i++) {
					var child = container.GetChild(i);
					if (!child.gameObject.activeSelf) continue;
					var entry = child.GetComponent<MinionTodoChoreEntry>();
					var chore = entry.targetChore;
					w.Line(ControlId.Referenced(chore, ("errand", chore.id)), Errand(entry));
				}
			}
		}

		// The game makes the side screen the first time a duplicant is selected:
		// until then there is none.
		private static MinionTodoSideScreen TodoScreen(DetailsScreen view) {
			foreach (var shown in view.sideScreens) {
				if (shown.tab != DetailsScreen.SidescreenTabTypes.Errands) continue;
				if (shown.screenInstance is MinionTodoSideScreen screen && screen.gameObject.activeSelf) return screen;
			}
			return null;
		}

		private static NodeVtable Errand(MinionTodoChoreEntry entry) =>
			// The same button the game takes for its click (MinionTodoChoreEntry.Apply).
			ControlNodes.Button(entry.GetComponentInChildren<KButton>(), label: () => EntryText(entry))
				.WithTooltip(() => Breakdown(entry));

		// The line's text is watched: a new errand in the slot is spoken while focus is on it.
		private static NodeVtable Watched(NodeVtable node) {
			var parts = new System.Collections.Generic.List<NodeAnnouncement>(node.Announcements);
			for (int i = 0; i < parts.Count; i++)
				if (parts[i].Kind == AnnouncementKinds.Label)
					parts[i] = new NodeAnnouncement(parts[i].Text, live: true, kind: AnnouncementKinds.Label);
			node.Announcements = parts;
			return node;
		}

		/// <summary>The entry's texts as the game shows them: the errand, its
		/// target, its priority number and how many errands like it follow. The
		/// target is left out when the errand's name already ends with it.</summary>
		private static string EntryText(MinionTodoChoreEntry entry) {
			string label = Shown(entry.label);
			string target = Shown(entry.subLabel);
			var sb = new StringBuilder();
			Append(sb, label);
			if (!label.EndsWith(target, StringComparison.Ordinal)) Append(sb, target);
			Append(sb, Shown(entry.priorityLabel));
			Append(sb, Shown(entry.moreLabel));
			return sb.ToString();
		}

		// The parsed text of a label can end in null characters, which a screen
		// reader may stop at.
		private static string Shown(LocText text) =>
			text.gameObject.activeSelf ? Spoken.Text(text).Replace("\0", "").Trim() : "";

		private static void Append(StringBuilder sb, string text) {
			if (text.Length == 0) return;
			if (sb.Length > 0) sb.Append(", ");
			sb.Append(text);
		}

		/// <summary>The priority breakdown the entry's tooltip ends with: the total
		/// and what it is made of. The rest of the tooltip says again which errand
		/// this is and which group it is in.</summary>
		private static string Breakdown(MinionTodoChoreEntry entry) {
			string tooltip = entry.GetComponent<ToolTip>().GetMultiString(0);
			// The priority the game composed the tooltip for.
			string format = Format(entry.lastPrioritySetting.priority_class);
			string breakdown = ErrandsBreakdown.From(tooltip, format);
			if (breakdown == null) {
				// A translation that left the total out: nothing marks where the
				// breakdown starts, so the whole tooltip is read.
				if (!_noTotalReported) {
					_noTotalReported = true;
					Log.Warn("The errand tooltip format has no {TotalPriority}: the whole tooltip is read. Format: " + format);
				}
				breakdown = tooltip;
			}
			return Spoken.CleanTooltip(breakdown);
		}

		private static bool _noTotalReported;

		// The format the game fills in for an errand's tooltip, chosen as
		// MinionTodoChoreEntry.TooltipForChore chooses it.
		private static string Format(PriorityScreen.PriorityClass priority) {
			switch (priority) {
				case PriorityScreen.PriorityClass.idle: return global::STRINGS.UI.UISIDESCREENS.MINIONTODOSIDESCREEN.TOOLTIP_IDLE;
				case PriorityScreen.PriorityClass.personalNeeds: return global::STRINGS.UI.UISIDESCREENS.MINIONTODOSIDESCREEN.TOOLTIP_PERSONAL;
				case PriorityScreen.PriorityClass.topPriority: return global::STRINGS.UI.UISIDESCREENS.MINIONTODOSIDESCREEN.TOOLTIP_EMERGENCY;
				case PriorityScreen.PriorityClass.compulsory: return global::STRINGS.UI.UISIDESCREENS.MINIONTODOSIDESCREEN.TOOLTIP_COMPULSORY;
				default: return global::STRINGS.UI.UISIDESCREENS.MINIONTODOSIDESCREEN.TOOLTIP_NORMAL;
			}
		}
	}
}
