using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The orders the player has left on a cell, each with its priority:
	/// "dig priority 5, mop". How an order is found is <see cref="Orders"/>' to know.
	/// Build, replace and deconstruct orders are not read here: the building
	/// and line sections say them with the building. An order whose object an
	/// earlier section has claimed is not said again.
	/// </summary>
	public sealed class OrderSection: CellSection {
		private static readonly OrderKind[] _kinds = {
			OrderKind.Dig, OrderKind.Mop, OrderKind.Sweep, OrderKind.Harvest, OrderKind.Uproot,
			OrderKind.Disinfect, OrderKind.Attack, OrderKind.Capture, OrderKind.EmptyPipe,
		};

		// One readout's scratch.
		private static readonly List<OrderHit> _hits = new List<OrderHit>();

		public override void Read(int cell, CellContext ctx, List<string> into) {
			_hits.Clear();
			for (int i = 0; i < _kinds.Length; i++) Orders.Collect(cell, _kinds[i], _hits);
			for (int i = 0; i < _hits.Count; i++) {
				var hit = _hits[i];
				// A tool's own section reads the order under it and claims its object.
				if (ctx.IsClaimed(hit.Target)) continue;
				into.Add(WithPriority(Label(cell, hit), hit.Target));
			}
		}

		// Dig, mop and sweep orders say what holds them up.
		private static string Label(int cell, OrderHit hit) {
			switch (hit.Type.Kind) {
				case OrderKind.Dig:
					return WithBlocker(Orders.DigLabel(cell, hit.Target.GetComponent<Diggable>()),
						hit.Target, Db.Get().BuildingStatusItems.DigUnreachable);
				case OrderKind.Mop:
					return WithBlocker(hit.Type.Label, hit.Target, Db.Get().BuildingStatusItems.MopUnreachable);
				case OrderKind.Sweep:
					return WithBlocker(hit.Type.Label, hit.Target, Db.Get().MiscStatusItems.PickupableUnreachable);
				default:
					return hit.Type.Label;
			}
		}

		// The game shows a blocked errand only as a status item on its object.
		// One blocker is said: a missing skill before a missing store before
		// an unreachable cell.
		private static string WithBlocker(string label, GameObject go, StatusItem unreachable) {
			var selectable = go.GetComponent<KSelectable>();
			var buildingItems = Db.Get().BuildingStatusItems;
			if (selectable.HasStatusItem(buildingItems.ColonyLacksRequiredSkillPerk)
				|| selectable.HasStatusItem(buildingItems.ClusterColonyLacksRequiredSkillPerk))
				return string.Format(STRINGS.ONIACCESS.GLANCE.ORDER_NEEDS_SKILL, label);
			if (selectable.HasStatusItem(Db.Get().MiscStatusItems.PendingClearNoStorage))
				return string.Format(STRINGS.ONIACCESS.GLANCE.ORDER_CANT_STORE, label);
			if (selectable.HasStatusItem(unreachable))
				return string.Format(STRINGS.ONIACCESS.GLANCE.ORDER_UNREACHABLE, label);
			return label;
		}

		// Not every ordered thing has a priority of its own (a critter to attack).
		private static string WithPriority(string label, GameObject go) {
			var prioritizable = go.GetComponent<Prioritizable>();
			if (prioritizable == null) return label;
			return string.Format(STRINGS.ONIACCESS.GLANCE.ORDER_PRIORITY,
				label, PriorityFormat.FormatPriority(prioritizable.GetMasterPriority()));
		}
	}
}
