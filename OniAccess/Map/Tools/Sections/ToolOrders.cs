using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>What the tool readouts share: an order's line with its
	/// priority, and the orders of a cell by the object that carries them,
	/// found through <see cref="Orders"/>.</summary>
	internal static class ToolOrders {
		/// <summary>"{order}, {priority}" through the line with a priority, or
		/// the plain line for an object without one.</summary>
		public static string WithPriority(GameObject go, string withPriority, string plain) {
			var pri = go.GetComponent<Prioritizable>();
			return pri != null ? string.Format(withPriority, PriorityFormat.FormatPriority(pri.GetMasterPriority())) : plain;
		}

		// One readout's scratch.
		private static readonly List<OrderHit> _hits = new List<OrderHit>();

		/// <summary>The orders of the given kinds on a cell, by the object that
		/// carries each. The caller clears the map.</summary>
		public static void ByTarget(int cell, Dictionary<GameObject, OrderKind> into, params OrderKind[] kinds) {
			_hits.Clear();
			foreach (var kind in kinds) Orders.Collect(cell, kind, _hits);
			foreach (var hit in _hits)
				if (!into.ContainsKey(hit.Target)) into[hit.Target] = hit.Type.Kind;
			_hits.Clear();
		}

		/// <summary>Whether a tool readout claims what it read: a building, tile
		/// or backwall, which the overlay's building section would read again, or
		/// an order's own object. A pipe or wire is not claimed: its line
		/// sections say what the tool does not.</summary>
		public static bool Claimable(GameObject go) {
			var building = go.GetComponent<global::Building>();
			if (building == null) return true;
			var layer = building.Def.ObjectLayer;
			return layer == ObjectLayer.Building || layer == ObjectLayer.FoundationTile || layer == ObjectLayer.Backwall;
		}

		/// <summary>The game's name for a loose item: "Loose Sandstone", "Bottled Water".</summary>
		public static string ItemName(GameObject go) => DebrisNameHelper.GetDisplayName(go);

		/// <summary>A critter's name, with "ready to shear" when it is, as the
		/// tile readout's creature line says.</summary>
		public static void AddCritter(GameObject go, string name, List<string> into) {
			into.Add(name);
			// Only a critter that grows something to shear has this state machine.
			var shearable = go.GetSMI<IShearable>();
			if (shearable != null && shearable.IsFullyGrown()) into.Add(STRINGS.ONIACCESS.STATES.READY_TO_SHEAR);
		}
	}
}
