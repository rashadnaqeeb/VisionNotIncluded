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

		/// <summary>The orders of the given kinds on a cell, by the object that carries each.</summary>
		public static Dictionary<GameObject, OrderKind> ByTarget(int cell, params OrderKind[] kinds) {
			var hits = new List<OrderHit>();
			foreach (var kind in kinds) Orders.Collect(cell, kind, hits);
			var orders = new Dictionary<GameObject, OrderKind>();
			foreach (var hit in hits)
				if (!orders.ContainsKey(hit.Target)) orders[hit.Target] = hit.Type.Kind;
			return orders;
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
	}
}
