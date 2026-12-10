using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Cursor.Readout {
	// OniAccess.Map.Building is a namespace, and would win over the game's type here.
	using Building = global::Building;

	/// <summary>
	/// Reads all buildings at a cell across ObjectLayer.Building,
	/// ObjectLayer.FoundationTile, ObjectLayer.Gantry, ObjectLayer.Backwall,
	/// and ObjectLayer.AttachableBuilding, and the replacements planned for
	/// them. Plants also occupy ObjectLayer.Building.
	///
	/// For each building: utility ports (when overlay active), name,
	/// status items, construction state. Ports come first so the
	/// overlay-specific info is the first thing the player hears.
	/// Door access state comes through status items automatically.
	///
	/// An object an earlier section claimed is not read again. Every cell
	/// other than the one being read is looked at through the context, which
	/// answers nothing for a cell in the fog.
	/// </summary>
	public sealed class BuildingSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var buildingGo = Grid.Objects[cell, (int)ObjectLayer.Building];
			var foundationGo = Grid.Objects[cell, (int)ObjectLayer.FoundationTile];
			var gantryGo = Grid.Objects[cell, (int)ObjectLayer.Gantry];
			var backwallGo = Grid.Objects[cell, (int)ObjectLayer.Backwall];

			ReadPortCell(cell, buildingGo, foundationGo, gantryGo, ctx, into);

			if (buildingGo != null && !ctx.IsClaimed(buildingGo))
				ReadBuilding(buildingGo, cell, ctx, into);
			// Transit tubes are on the Building layer
			ReadReplacement(cell, UtilityNetworks.TravelTube.ReplacementLayer, ctx, into);

			if (foundationGo != null && foundationGo != buildingGo
				&& !ctx.IsClaimed(foundationGo))
				ReadBuilding(foundationGo, cell, ctx, into);
			ReadReplacement(cell, ObjectLayer.ReplacementTile, ctx, into);
			ReadReplacement(cell, ObjectLayer.ReplacementLadder, ctx, into);

			// A gantry's walkway cells also hold it on FoundationTile
			if (gantryGo != null && gantryGo != foundationGo
				&& !ctx.IsClaimed(gantryGo))
				ReadBuilding(gantryGo, cell, ctx, into);

			if (!Grid.HasTube[cell])
				ScanForTubeConnections(cell, ctx, into);

			// An overlay with its own status list is about its network:
			// what hangs on the wall behind is left out
			if (!StatusFilter.IsOverlayFocused(ctx.Overlay)) {
				if (backwallGo != null && !ctx.IsClaimed(backwallGo)) {
					into.Add(WithBuildState(backwallGo,
						GetBuildingName(backwallGo, ctx)));
					ReadPixelPack(backwallGo, cell, into);
				}
				ReadReplacement(cell, ObjectLayer.ReplacementBackwall, ctx, into);
			}

			var attachableGo = Grid.Objects[cell, (int)ObjectLayer.AttachableBuilding];
			if (attachableGo != null && !ctx.IsClaimed(attachableGo))
				ReadBuilding(attachableGo, cell, ctx, into);
		}

		private static void ReadBuilding(
				GameObject go, int cell, CellContext ctx, List<string> tokens) {
			// Buried things (a geyser under its rock) are not there yet
			var uncoverable = go.GetComponent<Uncoverable>();
			if (uncoverable != null && !uncoverable.IsUncovered) return;
			if (Tiles.IsHollowTile(go, cell)) return;

			// Null for a plant and for anything else on the layer that was not built
			var building = go.GetComponent<Building>();
			bool isExtension = building != null
				&& !building.PlacementCellsContainCell(cell);

			if (building != null && !isExtension)
				ReadPorts(go, building, cell, ctx, tokens);

			string displayName = GetBuildingName(go, ctx);

			if (isExtension) {
				tokens.Add(ExtensionLabel(go, displayName));
				return;
			}

			tokens.Add(WithBuildState(go, displayName));

			if (Grid.HasTube[cell])
				AppendTubeShape(cell, ctx, tokens);

			bool isPlant = go.GetComponent<Growing>() != null;
			ReadStatusItems(go.GetComponent<KSelectable>(), isPlant, ctx, tokens);

			if (ctx.Overlay == OverlayModes.Temperature.ID) {
				var pe = go.GetComponent<PrimaryElement>();
				float cellTemp = Grid.Temperature[cell];
				float buildingTemp = pe.Temperature;
				if (cellTemp <= 0f
					|| System.Math.Abs(buildingTemp - cellTemp) >= 1f)
					tokens.Add(GameUtil.GetFormattedTemperature(buildingTemp));
				TemperatureWarnings.AppendPhaseWarnings(pe, tokens);
				TemperatureWarnings.AppendOverheatWarning(go, pe, tokens);
			}

			if (building != null && building.PlacementCells.Length > 1) {
				int origin = Grid.PosToCell(building.transform.GetPosition());
				ReadCellOfInterest(go, building, origin, cell, tokens);
			}
		}

		// "constructing {0}" for a blueprint, "deconstructing {0}" for a
		// building marked to come down, else the name.
		private static string WithBuildState(GameObject go, string name) {
			if (go.GetComponent<Constructable>() != null)
				return string.Format(
					(string)STRINGS.ONIACCESS.GLANCE.UNDER_CONSTRUCTION, name);
			// Null for a plant and for a building that cannot be taken down
			var deconstructable = go.GetComponent<Deconstructable>();
			if (deconstructable != null && deconstructable.IsMarkedForDeconstruction())
				return string.Format(
					(string)STRINGS.ONIACCESS.GLANCE.MARKED_DECONSTRUCTION, name);
			return name;
		}

		private static void ReadReplacement(
				int cell, ObjectLayer layer, CellContext ctx, List<string> tokens) {
			var go = Grid.Objects[cell, (int)layer];
			if (go == null || ctx.IsClaimed(go)) return;
			tokens.Add(string.Format(
				(string)STRINGS.ONIACCESS.GLANCE.REPLACING_WITH,
				go.GetComponent<KSelectable>().GetName()));
		}

		// A tube's shape: what the tube network says, plus the directions of
		// the crossing on this cell. A neighbouring crossing's link is added
		// only when the cell is not a crossing itself: adding both made a
		// false tee junction where two crossings share an end.
		private static void AppendTubeShape(
				int cell, CellContext ctx, List<string> tokens) {
			var ownBridge = FindOwnBridgeConnections(cell);
			var connections = UtilityNetworks.TravelTube.Manager
				.GetConnections(cell, true)
				| ownBridge;
			if (ownBridge == (UtilityConnections)0)
				connections |= FindTubeLinkConnections(cell, ctx, out _);
			tokens.Add(Bridges.FormatConnections(connections));
		}

		private static UtilityConnections FindOwnBridgeConnections(int cell) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Building];
			if (go == null) return (UtilityConnections)0;
			var link = go.GetComponent<TravelTubeUtilityNetworkLink>();
			if (link == null || link.visualizeOnly) return (UtilityConnections)0;
			var building = go.GetComponent<Building>();
			int origin = Grid.PosToCell(building.transform.GetPosition());
			link.GetCells(origin, building.Orientation,
				out int linkCell1, out int linkCell2);
			return DirectionTo(cell, linkCell1) | DirectionTo(cell, linkCell2);
		}

		private static UtilityConnections DirectionTo(int from, int to) {
			int dx = Grid.CellColumn(to) - Grid.CellColumn(from);
			int dy = Grid.CellRow(to) - Grid.CellRow(from);
			if (dx > 0) return UtilityConnections.Right;
			if (dx < 0) return UtilityConnections.Left;
			if (dy > 0) return UtilityConnections.Up;
			return UtilityConnections.Down;
		}

		// A cell with no tube of its own that a tube can join: the cell above
		// a transit tube entrance, or the link cell of a crossing.
		private static void ScanForTubeConnections(
				int cell, CellContext ctx, List<string> tokens) {
			var connections = FindTubeLinkConnections(cell, ctx, out string name);
			if (connections == (UtilityConnections)0) return;
			tokens.Add(name);
			tokens.Add((string)STRINGS.ONIACCESS.GLANCE.TUBE_CONNECTION);
		}

		private static UtilityConnections FindTubeLinkConnections(
				int cell, CellContext ctx, out string buildingName) {
			buildingName = null;
			var connections = (UtilityConnections)0;
			int cx = Grid.CellColumn(cell);
			int cy = Grid.CellRow(cell);

			// Entrance: connection cell is at (tx, ty+2)
			var entrance = ctx.ObjectAt(
				Grid.XYToCell(cx, cy - 2), ObjectLayer.Building);
			if (entrance != null
				&& entrance.GetComponent<TravelTubeEntrance>() != null) {
				int tx = (int)entrance.transform.GetPosition().x;
				int ty = (int)entrance.transform.GetPosition().y;
				if (tx == cx && ty + 2 == cy) {
					connections |= UtilityConnections.Down;
					buildingName = entrance.GetComponent<KSelectable>().GetName();
				}
			}

			// Wall bridge: link cells at rotated offsets
			for (int dy = -1; dy <= 1; dy++) {
				for (int dx = -1; dx <= 1; dx++) {
					if (dx == 0 && dy == 0) continue;
					int nc = Grid.XYToCell(cx + dx, cy + dy);
					CheckTubeBridgeLink(ctx.ObjectAt(nc, ObjectLayer.Building),
						cell, ref connections, ref buildingName);
					CheckTubeBridgeLink(ctx.ObjectAt(nc, ObjectLayer.FoundationTile),
						cell, ref connections, ref buildingName);
				}
			}
			return connections;
		}

		private static void CheckTubeBridgeLink(
				GameObject go, int targetCell,
				ref UtilityConnections connections, ref string buildingName) {
			if (go == null) return;

			var link = go.GetComponent<TravelTubeUtilityNetworkLink>();
			if (link == null || link.visualizeOnly) return;

			var building = go.GetComponent<Building>();
			int origin = Grid.PosToCell(building.transform.GetPosition());
			link.GetCells(origin, building.Orientation,
				out int linkCell1, out int linkCell2);
			if (targetCell != linkCell1 && targetCell != linkCell2) return;

			connections |= Bridges.GetBridgeDirection(go, targetCell);
			if (buildingName == null)
				buildingName = go.GetComponent<KSelectable>().GetName();
		}

		private static string ExtensionLabel(GameObject go, string buildingName) {
			if (go.GetComponent<LiquidPumpingStation>() != null)
				return string.Format(
					(string)STRINGS.ONIACCESS.GLANCE.INTAKE_PIPE, buildingName);
			if (go.GetSMI<WaterTrapTrail.Instance>() != null)
				return string.Format(
					(string)STRINGS.ONIACCESS.GLANCE.LURE, buildingName);
			return buildingName;
		}

		/// <summary>
		/// When the cursor is on a port cell that's outside the building's
		/// footprint, the building won't be found on ObjectLayer.Building.
		///
		/// For power and conduit overlays the game registers the building
		/// on the network's connection layer, so a direct lookup works.
		///
		/// For automation and radbolt overlays there is no port layer.
		/// We scan nearby cells for buildings whose ports resolve to the
		/// cursor cell.
		/// </summary>
		private static void ReadPortCell(
				int cell, GameObject buildingGo, GameObject foundationGo,
				GameObject gantryGo, CellContext ctx, List<string> tokens) {
			if (ctx.Network == UtilityNetworks.Automation
				|| ctx.Overlay == OverlayModes.Radiation.ID) {
				ScanNearbyForPorts(cell, buildingGo, foundationGo, gantryGo,
					ctx, tokens);
				return;
			}

			// Null outside the utility overlays, where no port is shown
			if (ctx.Network == null) return;

			var portGo = Grid.Objects[cell, (int)ctx.Network.ConnectionLayer];
			if (portGo == null) {
				if (ctx.Network == UtilityNetworks.Power)
					ScanNearbyForWireLinks(cell, buildingGo, foundationGo,
						gantryGo, ctx, tokens);
				return;
			}

			// Already processed through building or foundation layers
			if (portGo == buildingGo || portGo == foundationGo
				|| portGo == gantryGo) return;
			if (ctx.IsClaimed(portGo)) return;

			// Lives on the connection layer, so this is the only place
			// it is read: ports, name, and state on every cell it covers
			if (Bridges.IsPortedConnectionBuilding(portGo)) {
				ReadBuilding(portGo, cell, ctx, tokens);
				return;
			}

			var building = portGo.GetComponent<Building>();
			int origin = Grid.PosToCell(building.transform.GetPosition());
			int beforeCount = tokens.Count;
			ReadOverlayDetails(portGo, building, origin, cell, ctx, tokens);

			if (tokens.Count > beforeCount) {
				string name = GetBuildingName(portGo, ctx);
				if (portGo.GetComponent<Constructable>() != null)
					name = string.Format(
						(string)STRINGS.ONIACCESS.GLANCE.UNDER_CONSTRUCTION,
						name);
				tokens.Add(name);
			}
		}

		/// <summary>
		/// High-watt joint plates (1x1, HighWattBridgeTile) have link cells
		/// outside their footprint that aren't registered on any object layer.
		/// Scan adjacent cells on Building and FoundationTile for buildings
		/// with WireUtilityNetworkLink whose link cells match the cursor.
		/// </summary>
		private static void ScanNearbyForWireLinks(
				int cell, GameObject buildingGo, GameObject foundationGo,
				GameObject gantryGo, CellContext ctx, List<string> tokens) {
			int cx = Grid.CellColumn(cell);
			int cy = Grid.CellRow(cell);
			var seen = new HashSet<GameObject>();
			if (buildingGo != null) seen.Add(buildingGo);
			if (foundationGo != null) seen.Add(foundationGo);
			if (gantryGo != null) seen.Add(gantryGo);

			for (int dy = -1; dy <= 1; dy++) {
				for (int dx = -1; dx <= 1; dx++) {
					if (dx == 0 && dy == 0) continue;
					int nc = Grid.XYToCell(cx + dx, cy + dy);
					CheckWireLinkNeighbor(ctx.ObjectAt(nc, ObjectLayer.Building),
						seen, cell, ctx, tokens);
					CheckWireLinkNeighbor(ctx.ObjectAt(nc, ObjectLayer.FoundationTile),
						seen, cell, ctx, tokens);
				}
			}
		}

		private static void CheckWireLinkNeighbor(
				GameObject go, HashSet<GameObject> seen,
				int targetCell, CellContext ctx, List<string> tokens) {
			if (go == null || !seen.Add(go)) return;

			var wireLink = go.GetComponent<WireUtilityNetworkLink>();
			if (wireLink == null) return;

			var building = go.GetComponent<Building>();
			int origin = Grid.PosToCell(building.transform.GetPosition());
			wireLink.GetCells(origin, building.Orientation,
				out int linkCell1, out int linkCell2);
			if (targetCell != linkCell1 && targetCell != linkCell2) return;

			tokens.Add((string)STRINGS.ONIACCESS.GLANCE.CONNECTION);
			if (!ctx.IsClaimed(go))
				tokens.Add(GetBuildingName(go, ctx));
		}

		private const int PortScanRadius = 5;

		private static void ScanNearbyForPorts(
				int cell, GameObject buildingGo, GameObject foundationGo,
				GameObject gantryGo, CellContext ctx, List<string> tokens) {
			int cx = Grid.CellColumn(cell);
			int cy = Grid.CellRow(cell);
			var seen = new HashSet<GameObject>();
			if (buildingGo != null) seen.Add(buildingGo);
			if (foundationGo != null) seen.Add(foundationGo);
			if (gantryGo != null) seen.Add(gantryGo);

			bool automation = ctx.Network == UtilityNetworks.Automation;
			for (int dy = -PortScanRadius; dy <= PortScanRadius; dy++) {
				for (int dx = -PortScanRadius; dx <= PortScanRadius; dx++) {
					int nc = Grid.XYToCell(cx + dx, cy + dy);
					if (!ctx.IsRevealed(nc)) continue;

					CheckScanCell(nc, (int)ObjectLayer.Building,
						seen, cell, ctx, tokens);
					CheckScanCell(nc, (int)ObjectLayer.FoundationTile,
						seen, cell, ctx, tokens);
					if (automation) {
						// Gates, and whatever else has an automation port
						// and is built on another layer
						CheckScanCell(nc, (int)ctx.Network.ConnectionLayer,
							seen, cell, ctx, tokens);
						CheckScanCell(nc, (int)ObjectLayer.AttachableBuilding,
							seen, cell, ctx, tokens);
						CheckScanCell(nc, (int)ObjectLayer.Gantry,
							seen, cell, ctx, tokens);
						CheckScanCell(nc, (int)ObjectLayer.Backwall,
							seen, cell, ctx, tokens);
					}
				}
			}
		}

		// nearbyCell is revealed: the scan skips the cells that are not.
		private static void CheckScanCell(
				int nearbyCell, int layer, HashSet<GameObject> seen,
				int targetCell, CellContext ctx, List<string> tokens) {
			var go = Grid.Objects[nearbyCell, layer];
			if (go == null || !seen.Add(go)) return;

			// Plants are on the Building layer and have no ports
			var building = go.GetComponent<Building>();
			if (building == null) return;

			int origin = Grid.PosToCell(building.transform.GetPosition());
			int beforeCount = tokens.Count;

			ReadAutomationPorts(building, origin, targetCell, ctx, tokens);
			ReadRadboltPorts(building, origin, targetCell, ctx, tokens);

			if (tokens.Count > beforeCount && !ctx.IsClaimed(go))
				tokens.Add(GetBuildingName(go, ctx));
		}

		private static void ReadStatusItems(
				KSelectable selectable, bool isPlant, CellContext ctx,
				List<string> tokens) {
			// A status the game lists several times over (one "Insufficient
			// Resources" per recipe short of the same material) is said once.
			int first = tokens.Count;
			foreach (var entry in selectable.GetStatusItemGroup()) {
				if (!StatusFilter.ShouldSpeak(entry.item, ctx.Overlay, isPlant)) continue;
				string name = entry.GetName();
				if (tokens.IndexOf(name, first) < 0) tokens.Add(name);
			}
		}

		private static void ReadPorts(
				GameObject go, Building building, int cell, CellContext ctx,
				List<string> tokens) {
			int origin = Grid.PosToCell(building.transform.GetPosition());
			ReadOverlayDetails(go, building, origin, cell, ctx, tokens);
			ReadAutomationPorts(building, origin, cell, ctx, tokens);
			ReadRadboltPorts(building, origin, cell, ctx, tokens);
		}

		private static void ReadCellOfInterest(
				GameObject go, Building building, int origin, int cell,
				List<string> tokens) {
			Vector3 originPos = building.transform.GetPosition();

			bool isAccess = (cell == origin);

			int outputCell = origin;
			var fabricator = go.GetComponent<ComplexFabricator>();
			if (fabricator != null && fabricator.outputOffset != Vector3.zero)
				outputCell = Grid.PosToCell(originPos + fabricator.outputOffset);

			var geyser = go.GetComponent<Geyser>();
			if (geyser != null && (geyser.outputOffset.x != 0 || geyser.outputOffset.y != 0))
				outputCell = Grid.OffsetCell(origin,
					new CellOffset(geyser.outputOffset.x, geyser.outputOffset.y));

			var storage = go.GetComponent<Storage>();
			if (storage != null && storage.dropOffset != Vector2.zero)
				outputCell = Grid.PosToCell(
					originPos + new Vector3(storage.dropOffset.x, storage.dropOffset.y, 0f));

			var dispenser = go.GetComponent<ObjectDispenser>();
			if (dispenser != null) {
				var rotatable = go.GetComponent<Rotatable>();
				CellOffset resolved = (rotatable != null)
					? rotatable.GetRotatedCellOffset(dispenser.dropOffset)
					: dispenser.dropOffset;
				outputCell = Grid.OffsetCell(origin, resolved);
			}

			bool isOutput = (cell == outputCell);

			if (!isAccess && !isOutput) return;

			if (isAccess && isOutput) {
				tokens.Add((string)STRINGS.ONIACCESS.GLANCE.TILE_OF_INTEREST);
			} else {
				if (isAccess)
					tokens.Add((string)STRINGS.ONIACCESS.GLANCE.ACCESS_POINT);
				if (isOutput)
					tokens.Add((string)STRINGS.ONIACCESS.GLANCE.OUTPUT_POINT);
			}
		}

		private static bool IsAt(
				CellOffset offset, Orientation orientation, int origin, int cell) {
			return Grid.OffsetCell(origin,
				Rotatable.GetRotatedCellOffset(offset, orientation)) == cell;
		}

		// What the overlay shows of a building on this cell: its pipe or rail
		// ports, its power ports, or its material.
		private static void ReadOverlayDetails(
				GameObject go, Building building, int origin, int cell,
				CellContext ctx, List<string> tokens) {
			var def = building.Def;
			var orientation = building.Orientation;

			if (ctx.Network != null && ctx.Network.HasFlow) {
				var ports = new List<PortLabels.ConduitPort>();
				PortLabels.ConduitPorts(go, def, ctx.Network.ConduitType, ports);
				foreach (var port in ports)
					if (IsAt(port.Offset, orientation, origin, cell))
						tokens.Add(port.Label);
			}

			// Power ports (never have duplicates, no numbering needed)
			if (ctx.Network == UtilityNetworks.Power) {
				if (def.RequiresPowerInput
					&& IsAt(def.PowerInputOffset, orientation, origin, cell))
					tokens.Add((string)STRINGS.ONIACCESS.GLANCE.POWER_INPUT);
				if (def.RequiresPowerOutput
					&& IsAt(def.PowerOutputOffset, orientation, origin, cell))
					tokens.Add((string)STRINGS.ONIACCESS.GLANCE.POWER_OUTPUT);
				// Wire bridges and joint plates
				var wireLink = go.GetComponent<WireUtilityNetworkLink>();
				if (wireLink != null) {
					wireLink.GetCells(origin, orientation,
						out int linkCell1, out int linkCell2);
					if (cell == linkCell1 || cell == linkCell2)
						tokens.Add((string)STRINGS.ONIACCESS.GLANCE.CONNECTION);
				}
			}

			if (ctx.Overlay == OverlayModes.TileMode.ID)
				tokens.Add(go.GetComponent<PrimaryElement>().Element.name);
		}

		private static void ReadAutomationPorts(
				Building building, int origin, int cell, CellContext ctx,
				List<string> tokens) {
			if (ctx.Network != UtilityNetworks.Automation) return;

			var logicPorts = building.GetComponent<LogicPorts>();
			if (logicPorts != null) {
				var orientation = building.Orientation;
				ReadAutomationPortArray(
					logicPorts.inputPortInfo, orientation, origin, cell, tokens);
				ReadAutomationPortArray(
					logicPorts.outputPortInfo, orientation, origin, cell, tokens);
				return;
			}

			// Under-construction gates carry LogicGateVisualizer instead of
			// LogicGate; both extend LogicGateBase, which resolves port cells.
			var gate = building.GetComponent<LogicGateBase>();
			if (gate != null && gate.TryGetPortAtCell(cell, out var portId))
				tokens.Add(PortLabels.GatePortName(gate, portId));
		}

		private static void ReadAutomationPortArray(
				LogicPorts.Port[] ports, Orientation orientation,
				int origin, int cell, List<string> tokens) {
			// A building with only inputs, or only outputs, leaves the other array null
			if (ports == null) return;
			for (int i = 0; i < ports.Length; i++) {
				if (IsAt(ports[i].cellOffset, orientation, origin, cell))
					tokens.Add(PortLabels.LogicPortLabel(ports, i));
			}
		}

		private static void ReadRadboltPorts(
				Building building, int origin, int cell, CellContext ctx,
				List<string> tokens) {
			if (ctx.Overlay != OverlayModes.Radiation.ID) return;

			var def = building.Def;
			var orientation = building.Orientation;

			if (def.UseHighEnergyParticleInputPort
				&& IsAt(def.HighEnergyParticleInputOffset, orientation, origin, cell))
				tokens.Add((string)STRINGS.ONIACCESS.GLANCE.RADBOLT_INPUT);
			if (def.UseHighEnergyParticleOutputPort
				&& IsAt(def.HighEnergyParticleOutputOffset, orientation, origin, cell)) {
				// Null for a building that emits one way only
				var dirComponent = building.gameObject
					.GetComponent<IHighEnergyParticleDirection>();
				if (dirComponent != null) {
					var dirString = DirectionNames.EightDirectionToString(dirComponent.Direction);
					tokens.Add(string.Format(
						(string)STRINGS.ONIACCESS.GLANCE.RADBOLT_OUTPUT_DIRECTION, dirString));
				} else {
					tokens.Add((string)STRINGS.ONIACCESS.GLANCE.RADBOLT_OUTPUT);
				}
			}
		}

		private static string GetBuildingName(GameObject go, CellContext ctx) {
			var selectable = go.GetComponent<KSelectable>();
			if (ctx.Overlay == OverlayModes.Decor.ID)
				return selectable.GetName();
			// A reskinned building reads the building's name, not the skin's
			var facade = go.GetComponent<BuildingFacade>();
			string name = facade != null && !facade.IsOriginal
				? go.GetComponent<Building>().Def.Name
				: selectable.GetName();
			name = DebrisNameHelper.WithBranchSuffix(go, name);
			return Bridges.WithBridgeOrientation(go, name);
		}

		// The pixel of a Pixel Pack under the cursor: lit or not, and the
		// colour it shows.
		private static void ReadPixelPack(
				GameObject go, int cell, List<string> tokens) {
			var pixelPack = go.GetComponent<PixelPack>();
			if (pixelPack == null) return;

			var building = go.GetComponent<Building>();
			int origin = Grid.PosToCell(building.transform.GetPosition());
			// The pixels run left to right across the footprint, whose leftmost
			// cell is left of the origin by half the width, rounded down.
			int leftmost = -(building.Def.WidthInCells - 1) / 2;
			for (int pixelIndex = 0; pixelIndex < pixelPack.colorSettings.Count; pixelIndex++) {
				if (!IsAt(new CellOffset(leftmost + pixelIndex, 0), building.Orientation, origin, cell))
					continue;

				// A one-bit wire lights every pixel from its one bit
				int bit = pixelIndex;
				if (go.GetComponent<LogicPorts>().GetConnectedWireBitDepth(PixelPack.PORT_ID)
						== LogicWire.BitDepth.OneBit)
					bit = 0;

				bool active = LogicCircuitNetwork.IsBitActive(bit, pixelPack.logicValue);
				var colorPair = pixelPack.colorSettings[pixelIndex];
				Color color = active ? colorPair.activeColor : colorPair.standbyColor;

				string state = active
					? (string)STRINGS.ONIACCESS.PIXEL_PACK.ACTIVE
					: (string)STRINGS.ONIACCESS.PIXEL_PACK.STANDBY;
				// Null when the colour has no name
				string colorName = ColorNameUtil.GetColorName(color);
				if (colorName != null)
					tokens.Add($"{state}, {colorName}");
				else
					tokens.Add(state);
				return;
			}
		}
	}
}
