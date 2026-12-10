using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each thing on the cell the deconstruct tool's filters allow and
	/// can take apart: "marked for deconstruct" with its priority when marked,
	/// then its name.</summary>
	public sealed class DeconstructToolSection: CellSection {
		private static readonly ObjectLayer[] Layers = {
			ObjectLayer.Building, ObjectLayer.FoundationTile, ObjectLayer.Backwall, ObjectLayer.Gantry,
			ObjectLayer.Wire, ObjectLayer.WireConnectors,
			ObjectLayer.LiquidConduit, ObjectLayer.LiquidConduitConnection,
			ObjectLayer.GasConduit, ObjectLayer.GasConduitConnection,
			ObjectLayer.SolidConduit, ObjectLayer.SolidConduitConnection,
			ObjectLayer.LogicGate, ObjectLayer.LogicWire,
		};

		public override void Read(int cell, CellContext ctx, List<string> into) {
			var tool = PlayerController.Instance.ActiveTool as FilteredDragTool;
			var seen = new HashSet<GameObject>();
			foreach (var layer in Layers) {
				var go = Grid.Objects[cell, (int)layer];
				if (go == null || !seen.Add(go)) continue;
				if (tool != null && !tool.IsActiveLayer(tool.GetFilterLayerFromGameObject(go))) continue;
				var deconstructable = go.GetComponent<Deconstructable>();
				var demolishable = go.GetComponent<Demolishable>();
				if (deconstructable == null && demolishable == null) continue;
				var sel = go.GetComponent<KSelectable>();
				if (sel == null) continue;
				bool marked = (deconstructable != null && deconstructable.IsMarkedForDeconstruction())
					|| (demolishable != null && demolishable.chore != null);
				if (marked) {
					var pri = go.GetComponent<Prioritizable>();
					into.Add(pri != null
						? string.Format(STRINGS.ONIACCESS.TOOLS.MARKED_DECONSTRUCT_PRIORITY, PriorityFormat.FormatPriority(pri.GetMasterPriority()))
						: (string)STRINGS.ONIACCESS.TOOLS.MARKED_DECONSTRUCT);
				}
				into.Add(sel.GetName());
				if (IsBuildingLayer(layer)) ctx.Claim(go);
			}
		}

		// A building, tile or backwall read here is not read again by the
		// overlay's building section.
		private static bool IsBuildingLayer(ObjectLayer layer) =>
			layer == ObjectLayer.Building || layer == ObjectLayer.FoundationTile || layer == ObjectLayer.Backwall;
	}
}
