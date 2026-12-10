using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>The utilities on the cell the disconnect tool's filters allow:
	/// "liquid", "gas", "solid", "wire".</summary>
	public sealed class DisconnectToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var tool = PlayerController.Instance.ActiveTool as FilteredDragTool;
			foreach (var network in UtilityNetworks.Conduits)
				if ((tool == null || tool.IsActiveLayer(network.LineLayer)) && HasConduit(network, cell))
					into.Add(ConduitName(network.ConduitType));
			if ((tool == null || tool.IsActiveLayer(UtilityNetworks.Power.LineLayer)) && Grid.Objects[cell, (int)UtilityNetworks.Power.LineLayer] != null)
				into.Add(STRINGS.ONIACCESS.GLANCE.WIRE);
		}

		internal static bool HasConduit(UtilityType network, int cell) =>
			network.SolidFlow != null ? network.SolidFlow.HasConduit(cell) : network.FluidFlow.HasConduit(cell);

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
