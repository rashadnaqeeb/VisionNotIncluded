using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Cursor.Readout {
	// OniAccess.Map.Building is a namespace, and would win over the game's type here.
	using Building = global::Building;

	/// <summary>
	/// The ports of buildings on a cell, under the overlay that shows them:
	/// those of a building that stands there, and those of a building nearby
	/// that reach it from outside its footprint.
	/// </summary>
	internal static class BuildingPorts {
		private const int ScanRadius = 5;

		private static readonly ObjectLayer[] RadboltLayers = { ObjectLayer.Building, ObjectLayer.FoundationTile };

		// Gates, and whatever else has an automation port and is built on another layer, too.
		private static readonly ObjectLayer[] AutomationLayers = {
			ObjectLayer.Building, ObjectLayer.FoundationTile, UtilityNetworks.Automation.ConnectionLayer,
			ObjectLayer.AttachableBuilding, ObjectLayer.Gantry, ObjectLayer.Backwall,
		};

		/// <summary>Whether a building's offset, turned as the building is, is this cell.</summary>
		internal static bool IsAt(Building building, CellOffset offset, int cell) =>
			Grid.OffsetCell(Origin(building), Rotatable.GetRotatedCellOffset(offset, building.Orientation)) == cell;

		private static int Origin(Building building) => Grid.PosToCell(building.transform.GetPosition());

		/// <summary>What the overlay shows of a building on a cell it stands on.</summary>
		internal static void Read(GameObject go, Building building, int cell, CellContext ctx, List<string> tokens) {
			ReadOverlayDetails(go, building, cell, ctx, tokens);
			ReadAutomationPorts(building, cell, ctx, tokens);
			ReadRadboltPorts(building, cell, ctx, tokens);
		}

		/// <summary>A building's pipe or rail ports, its power ports, or its material.</summary>
		internal static void ReadOverlayDetails(GameObject go, Building building, int cell, CellContext ctx, List<string> tokens) {
			var def = building.Def;

			if (ctx.Network != null && ctx.Network.HasFlow) {
				var ports = new List<PortLabels.ConduitPort>();
				PortLabels.ConduitPorts(go, def, ctx.Network.ConduitType, ports);
				foreach (var port in ports)
					if (IsAt(building, port.Offset, cell)) tokens.Add(port.Label);
			}

			// Power ports (never have duplicates, no numbering needed)
			if (ctx.Network == UtilityNetworks.Power) {
				if (def.RequiresPowerInput && IsAt(building, def.PowerInputOffset, cell))
					tokens.Add(STRINGS.ONIACCESS.GLANCE.POWER_INPUT);
				if (def.RequiresPowerOutput && IsAt(building, def.PowerOutputOffset, cell))
					tokens.Add(STRINGS.ONIACCESS.GLANCE.POWER_OUTPUT);
				if (WireLinksTo(go, building, cell))
					tokens.Add(STRINGS.ONIACCESS.GLANCE.CONNECTION);
			}

			if (ctx.Overlay == OverlayModes.TileMode.ID)
				tokens.Add(go.GetComponent<PrimaryElement>().Element.name);
		}

		// Whether a wire bridge or joint plate links wires at the cell.
		private static bool WireLinksTo(GameObject go, Building building, int cell) {
			var link = go.GetComponent<WireUtilityNetworkLink>();
			if (link == null) return false;
			link.GetCells(Origin(building), building.Orientation, out int linkCell1, out int linkCell2);
			return cell == linkCell1 || cell == linkCell2;
		}

		private static void ReadAutomationPorts(Building building, int cell, CellContext ctx, List<string> tokens) {
			if (ctx.Network != UtilityNetworks.Automation) return;
			var logicPorts = building.GetComponent<LogicPorts>();
			if (logicPorts != null) {
				ReadAutomationPortArray(logicPorts.inputPortInfo, building, cell, tokens);
				ReadAutomationPortArray(logicPorts.outputPortInfo, building, cell, tokens);
				return;
			}
			// Under-construction gates carry LogicGateVisualizer instead of
			// LogicGate; both extend LogicGateBase, which resolves port cells.
			var gate = building.GetComponent<LogicGateBase>();
			if (gate != null && gate.TryGetPortAtCell(cell, out var portId))
				tokens.Add(PortLabels.GatePortName(gate, portId));
		}

		private static void ReadAutomationPortArray(LogicPorts.Port[] ports, Building building, int cell, List<string> tokens) {
			// A building with only inputs, or only outputs, leaves the other array null
			if (ports == null) return;
			for (int i = 0; i < ports.Length; i++)
				if (IsAt(building, ports[i].cellOffset, cell)) tokens.Add(PortLabels.LogicPortLabel(ports, i));
		}

		private static void ReadRadboltPorts(Building building, int cell, CellContext ctx, List<string> tokens) {
			if (ctx.Overlay != OverlayModes.Radiation.ID) return;
			var def = building.Def;
			if (def.UseHighEnergyParticleInputPort && IsAt(building, def.HighEnergyParticleInputOffset, cell))
				tokens.Add(STRINGS.ONIACCESS.GLANCE.RADBOLT_INPUT);
			if (def.UseHighEnergyParticleOutputPort && IsAt(building, def.HighEnergyParticleOutputOffset, cell)) {
				// Null for a building that emits one way only
				var direction = building.gameObject.GetComponent<IHighEnergyParticleDirection>();
				tokens.Add(direction != null
					? string.Format(STRINGS.ONIACCESS.GLANCE.RADBOLT_OUTPUT_DIRECTION, DirectionNames.EightDirectionToString(direction.Direction))
					: (string)STRINGS.ONIACCESS.GLANCE.RADBOLT_OUTPUT);
			}
		}

		// ---- ports reaching the cell from outside ----

		/// <summary>
		/// Automation and radbolt ports have no layer of their own: the cells
		/// around are searched for buildings with a port on this one.
		/// </summary>
		/// <param name="seen">The objects not to look at: those that stand on the cell.</param>
		internal static void ScanNearby(int cell, HashSet<GameObject> seen, CellContext ctx, List<string> tokens) {
			var layers = ctx.Network == UtilityNetworks.Automation ? AutomationLayers : RadboltLayers;
			int cx = Grid.CellColumn(cell);
			int cy = Grid.CellRow(cell);
			for (int dy = -ScanRadius; dy <= ScanRadius; dy++) {
				for (int dx = -ScanRadius; dx <= ScanRadius; dx++) {
					int near = Grid.XYToCell(cx + dx, cy + dy);
					if (!ctx.IsRevealed(near)) continue;
					foreach (var layer in layers)
						ReadNearby(Grid.Objects[near, (int)layer], seen, cell, ctx, tokens);
				}
			}
		}

		private static void ReadNearby(GameObject go, HashSet<GameObject> seen, int cell, CellContext ctx, List<string> tokens) {
			if (go == null || !seen.Add(go)) return;
			// Plants are on the Building layer and have no ports
			var building = go.GetComponent<Building>();
			if (building == null) return;

			int before = tokens.Count;
			ReadAutomationPorts(building, cell, ctx, tokens);
			ReadRadboltPorts(building, cell, ctx, tokens);
			if (tokens.Count > before && !ctx.IsClaimed(go))
				tokens.Add(BuildingSection.NameOf(go, ctx));
		}

		/// <summary>
		/// High-watt joint plates (1x1, HighWattBridgeTile) have link cells
		/// outside their footprint that aren't registered on any object layer:
		/// the cells beside this one are searched for a plate that links it.
		/// </summary>
		/// <param name="seen">The objects not to look at: those that stand on the cell.</param>
		internal static void ScanForWireLinks(int cell, HashSet<GameObject> seen, CellContext ctx, List<string> tokens) {
			int cx = Grid.CellColumn(cell);
			int cy = Grid.CellRow(cell);
			for (int dy = -1; dy <= 1; dy++) {
				for (int dx = -1; dx <= 1; dx++) {
					if (dx == 0 && dy == 0) continue;
					int near = Grid.XYToCell(cx + dx, cy + dy);
					ReadWireLink(ctx.ObjectAt(near, ObjectLayer.Building), seen, cell, ctx, tokens);
					ReadWireLink(ctx.ObjectAt(near, ObjectLayer.FoundationTile), seen, cell, ctx, tokens);
				}
			}
		}

		private static void ReadWireLink(GameObject go, HashSet<GameObject> seen, int cell, CellContext ctx, List<string> tokens) {
			if (go == null || !seen.Add(go)) return;
			if (!WireLinksTo(go, go.GetComponent<Building>(), cell)) return;
			tokens.Add(STRINGS.ONIACCESS.GLANCE.CONNECTION);
			if (!ctx.IsClaimed(go)) tokens.Add(BuildingSection.NameOf(go, ctx));
		}
	}
}
