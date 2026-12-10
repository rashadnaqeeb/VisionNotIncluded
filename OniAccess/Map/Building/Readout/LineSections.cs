using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Building.Readout {
	/// <summary>
	/// A line being laid, once its start is set: "invalid" for a line that is
	/// not straight or crosses a cell the game would refuse, else its length.
	/// The player's own state, so it speaks in the fog too.
	/// </summary>
	public sealed class LineStatusSection: ICellSection {
		public SectionVisibility Visibility => SectionVisibility.Always;

		public void Read(int cell, CellContext ctx, List<string> into) {
			int start = Placement.LineStart;
			if (!Placement.Active || start == Grid.InvalidCell) return;
			var tool = PlayerController.Instance.ActiveTool as BaseUtilityBuildTool;
			var path = Footprint.LinePath(start, cell);
			if (tool == null || path == null || !Placement.LineValid(tool, path))
				into.Add(STRINGS.ONIACCESS.BUILD_MENU.INVALID_LINE);
			else
				into.Add(string.Format(STRINGS.ONIACCESS.BUILD_MENU.LINE_CELLS, path.Count));
		}
	}

	/// <summary>
	/// The lines under the building being placed, so wires, pipes, rails and
	/// automation wire stay in the readout while placing: those of the
	/// utility overlay the game shows (sensors, valves, pumps and powered
	/// machines switch the game to theirs), else those of the network the
	/// building itself goes on. A conduit sensor goes on a pipe or rail while
	/// the game shows the automation overlay, so that line is read first.
	/// </summary>
	public sealed class UtilityLayerSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var def = Placement.Def;
			if (def == null) return;
			var sensor = SensorNetwork(def);
			if (sensor != null) Sections.ForNetwork(sensor).Read(cell, ctx, into);
			var network = Network(def, ctx);
			if (network != null && network != sensor) Sections.ForNetwork(network).Read(cell, ctx, into);
		}

		/// <summary>The network whose lines the section reads for a building:
		/// the overlay's, else the building's own.</summary>
		internal static UtilityType Network(BuildingDef def, CellContext ctx) {
			var network = ctx.Network;
			if (network != null && Sections.ForNetwork(network) != null) return network;
			network = UtilityNetworks.ForLayer((int)def.ObjectLayer);
			return network != null && Sections.ForNetwork(network) != null ? network : null;
		}

		private static UtilityType SensorNetwork(BuildingDef def) {
			var sensor = def.BuildingComplete.GetComponent<ConduitSensor>();
			return sensor == null ? null : UtilityNetworks.ForConduitType(sensor.conduitType);
		}
	}

	/// <summary>
	/// The priority of a construction order here, so the player can check
	/// the orders they have queued: a building or tile, or a line the line
	/// section has already named, so a priority is never heard without its
	/// order.
	/// </summary>
	public sealed class BuildPrioritySection: CellSection {
		private static readonly ObjectLayer[] Layers = {
			ObjectLayer.Building, ObjectLayer.FoundationTile, ObjectLayer.Gantry, ObjectLayer.LogicGate,
			ObjectLayer.WireConnectors, ObjectLayer.LiquidConduitConnection, ObjectLayer.GasConduitConnection,
			ObjectLayer.SolidConduitConnection,
			ObjectLayer.Wire, ObjectLayer.LiquidConduit, ObjectLayer.GasConduit, ObjectLayer.SolidConduit, ObjectLayer.LogicWire,
		};

		public override void Read(int cell, CellContext ctx, List<string> into) {
			foreach (var layer in Layers) {
				var go = Grid.Objects[cell, (int)layer];
				if (go == null) continue;
				// Lines are read only once the line section has named them; buildings,
				// bridges and gates are the building section's and always read.
				bool isLine = UtilityNetworks.ForLayer((int)layer)?.LineLayer == layer;
				if (isLine && !ctx.IsClaimed(go)) continue;
				if (go.GetComponent<Constructable>() == null) continue;
				var prioritizable = go.GetComponent<Prioritizable>();
				if (prioritizable == null) continue;
				into.Add(PriorityFormat.FormatPriority(prioritizable.GetMasterPriority()));
				return;
			}
		}
	}
}
