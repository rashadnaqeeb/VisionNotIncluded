using System;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;
using PLANTER = STRINGS.UI.UISIDESCREENS.PLANTERSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// What every receptacle side screen shows (<c>ReceptacleSideScreen</c> and
	/// the planter, incubator and cargo bay screens that extend it): the
	/// subtitle, the picker's categories and their entries, the request button,
	/// the description and the descriptor panels.
	/// </summary>
	internal static class ReceptacleLines {
		/// <summary>The subtitle: "Select a seed", "Awaiting delivery: ...".</summary>
		public static void Subtitle(GraphBuilder b, ReceptacleSideScreen screen) => b.Line(screen.subtitleLabel);

		/// <summary>
		/// One group per category the game shows, "category, 3 items", opened and
		/// closed by clicking the category's own header toggle, so the game's
		/// state and its grid agree. While a category is closed its grid is
		/// inactive and its entries are not declared. The game hides the whole
		/// picker while the receptacle is occupied or awaiting delivery, and a
		/// category with no entry to show.
		/// </summary>
		public static void Categories(GraphBuilder b, ReceptacleSideScreen screen) {
			foreach (var category in screen.contentContainers) {
				var tag = category.Key;
				var container = category.Value;
				if (!Press.Shown(container.transform)) continue;
				var refs = container.GetComponent<HierarchyReferences>();
				var header = refs.GetReference<MultiToggle>("HeaderToggle");
				var grid = refs.GetReference<GridLayoutGroup>("GridLayout");
				var label = refs.GetReference<LocText>("HeaderLabel");
				bool open = screen.categoryExpandedStatus[tag];
				var node = GraphNodes.Group(() => Spoken.Text(label))
					.WithValue(() => Counted.Of(ShownEntries(screen, grid).Count, STRINGS.ONIACCESS.RECEPTACLE.ITEM_COUNT_ONE, STRINGS.ONIACCESS.RECEPTACLE.ITEM_COUNT), live: false);
				node.Target = header;
				node.OnExpand = () => { if (!screen.categoryExpandedStatus[tag]) Press.Click(header); };
				node.OnCollapse = () => { if (screen.categoryExpandedStatus[tag]) Press.Click(header); };
				b.BeginGroup(ControlId.Referenced(container, ("receptacle category", tag)), node, expanded: open);
				if (open)
					foreach (var entry in ShownEntries(screen, grid))
						b.AddItem(ControlId.Referenced(entry.gameObject, ("receptacle entry", screen.depositObjectMap[entry].tag)),
							Entry(screen, entry));
				b.EndGroup();
			}
		}

		// The entries of one category the game shows, in its order. The game
		// hides undiscovered entries where the screen is set to.
		private static List<ReceptacleToggle> ShownEntries(ReceptacleSideScreen screen, GridLayoutGroup grid) {
			var shown = new List<ReceptacleToggle>();
			foreach (var entry in screen.entityToggles)
				if (entry.transform.parent == grid.transform && entry.gameObject.activeSelf) shown.Add(entry);
			return shown;
		}

		/// <summary>
		/// One entry: "name, 3 available, selected", then its description. The
		/// name is the entity's own (the label's mesh can be stale). An entry
		/// the receptacle cannot take (none in the colony where it needs some, or
		/// a plot facing the wrong way) is still there and selectable, as in the
		/// game, and says it is unavailable and why. Enter clicks it.
		/// </summary>
		private static NodeVtable Entry(ReceptacleSideScreen screen, ReceptacleToggle entry) {
			var entity = screen.depositObjectMap[entry];
			Func<bool> selected = () => screen.selectedEntityToggle == entry;
			// The game drops its receptacle when it hides the screen (ClearTarget),
			// and with it everything an entry's amount and state are read from: the
			// line reads as gone until the next render drops it.
			Func<bool> gone = () => screen.targetReceptacle == null;
			return new NodeVtable {
				ControlType = ControlTypes.RadioButton,
				Announcements = new List<NodeAnnouncement> {
					GraphNodes.LabelPart(() => screen.GetEntityName(entity.tag)),
					GraphNodes.ValuePart(() => gone() ? null : string.Format(STRINGS.ONIACCESS.RECEPTACLE.AMOUNT_AVAILABLE, screen.GetAvailableAmount(entity.tag))),
					GraphNodes.SelectedPart(selected),
					GraphNodes.DisabledPart(() => gone() || screen.CanDepositEntity(entity), () => CannotDepositReason(screen, entity)),
					GraphNodes.TooltipPart(() => Description(screen, entity.tag)),
				},
				SearchText = () => screen.GetEntityName(entity.tag),
				StateText = () => selected() ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null,
				OnActivate = () => Press.Click(entry.toggle),
				Target = entry.toggle,
			};
		}

		// The game's reason where it has one: a plot facing the wrong way.
		// With none in the colony the amount already says so.
		private static string CannotDepositReason(ReceptacleSideScreen screen, ReceptacleSideScreen.SelectableEntity entity) {
			if (screen.targetReceptacle.rotatable == null || entity.direction == screen.targetReceptacle.Direction) return null;
			switch (entity.direction) {
				case SingleEntityReceptacle.ReceptacleDirection.Top: return PLANTER.ROTATION_NEED_FLOOR;
				case SingleEntityReceptacle.ReceptacleDirection.Side: return PLANTER.ROTATION_NEED_WALL;
				case SingleEntityReceptacle.ReceptacleDirection.Bottom: return PLANTER.ROTATION_NEED_CEILING;
				default: return null;
			}
		}

		/// <summary>The description the game puts in an entry's tooltip, after the
		/// name the line already says (and, on a planter, before the seeds
		/// available, which the line says too): the seed's description on a
		/// planter, else the entity's own. Null where the entity has none.</summary>
		private static string Description(ReceptacleSideScreen screen, Tag tag) {
			var prefab = Assets.GetPrefab(tag);
			if (screen is PlanterSideScreen) return prefab.GetComponent<PlantableSeed>().domesticatedDescription;
			// The game adds a description only where the entity has one.
			var info = prefab.GetComponent<InfoDescription>();
			return info != null ? info.description : null;
		}

		/// <summary>The button that orders, cancels or removes: its label is the
		/// game's for the state it is in, and the new label is said after a press,
		/// since the game relabels it at once.</summary>
		public static void RequestButton(GraphBuilder b, ReceptacleSideScreen screen) {
			var button = screen.requestSelectedEntityBtn;
			var label = button.GetComponentInChildren<LocText>();
			var node = b.Button(button, () => Spoken.Text(label));
			// The new label, and "unavailable" where the press has left the button
			// with nothing to do (a cancelled order leaves no choice).
			node.StateText = () => Press.Enabled(button) ? Spoken.Text(label) : Spoken.Text(label) + ", " + GraphNodes.Unavailable();
		}

		/// <summary>The description, then each descriptor the game lists
		/// (requirements, harvest, effects) with its tooltip.</summary>
		public static void Description(GraphBuilder b, ReceptacleSideScreen screen, params DescriptorPanel[] more) {
			b.Line(screen.descriptionLabel);
			var seen = new HashSet<DescriptorPanel>();
			foreach (var panel in screen.descriptorPanels) Panel(b, panel, seen);
			foreach (var panel in more) Panel(b, panel, seen);
		}

		private static void Panel(GraphBuilder b, DescriptorPanel panel, HashSet<DescriptorPanel> seen) {
			if (panel == null || !seen.Add(panel) || !Press.Shown(panel)) return;
			foreach (var label in panel.labels) b.Line(label);
		}
	}
}
