using System.Collections.Generic;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>The utilities on the cell the disconnect tool's filters allow:
	/// "liquid", "gas", "solid", "wire".</summary>
	public sealed class DisconnectToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var tool = PlayerController.Instance.ActiveTool as FilteredDragTool;
			ReadConduit(cell, ConduitType.Liquid, ObjectLayer.LiquidConduit, tool, into);
			ReadConduit(cell, ConduitType.Gas, ObjectLayer.GasConduit, tool, into);
			ReadConduit(cell, ConduitType.Solid, ObjectLayer.SolidConduit, tool, into);
			if ((tool == null || tool.IsActiveLayer(ObjectLayer.Wire)) && Grid.Objects[cell, (int)ObjectLayer.Wire] != null)
				into.Add(STRINGS.ONIACCESS.GLANCE.WIRE);
		}

		private static void ReadConduit(int cell, ConduitType type, ObjectLayer layer, FilteredDragTool tool, List<string> into) {
			if (tool != null && !tool.IsActiveLayer(layer)) return;
			// Conduit.GetFlowManager answers the liquid flow for rails.
			bool has = type == ConduitType.Solid
				? Game.Instance.solidConduitFlow.HasConduit(cell)
				: Conduit.GetFlowManager(type).HasConduit(cell);
			if (has) into.Add(ConduitName(type));
		}

		/// <summary>"liquid", "gas" or "solid".</summary>
		internal static string ConduitName(ConduitType type) {
			switch (type) {
				case ConduitType.Liquid: return STRINGS.ONIACCESS.GLANCE.CONDUIT_LIQUID;
				case ConduitType.Gas: return STRINGS.ONIACCESS.GLANCE.CONDUIT_GAS;
				case ConduitType.Solid: return STRINGS.ONIACCESS.GLANCE.CONDUIT_SOLID;
				default: return STRINGS.ONIACCESS.GLANCE.UNKNOWN_ELEMENT;
			}
		}
	}
}
