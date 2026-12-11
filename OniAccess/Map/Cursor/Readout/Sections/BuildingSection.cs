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
				TubeConnections.ReadJoin(cell, ctx, into);

			// An overlay with its own status list is about its network:
			// what hangs on the wall behind is left out
			if (!StatusFilter.IsOverlayFocused(ctx.Overlay)) {
				if (backwallGo != null && !ctx.IsClaimed(backwallGo)) {
					into.Add(WithBuildState(backwallGo,
						NameOf(backwallGo, ctx)));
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
				BuildingPorts.Read(go, building, cell, ctx, tokens);

			string displayName = NameOf(go, ctx);

			if (isExtension) {
				tokens.Add(ExtensionLabel(go, displayName));
				return;
			}

			tokens.Add(WithBuildState(go, displayName));

			if (Grid.HasTube[cell])
				tokens.Add(TubeConnections.Shape(cell, ctx));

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

			if (building != null && building.PlacementCells.Length > 1)
				ReadCellOfInterest(go, building, cell, tokens);
		}

		// "constructing {0}" for a blueprint, "deconstructing {0}" for a
		// building marked to come down, else the name.
		private static string WithBuildState(GameObject go, string name) {
			if (go.GetComponent<Constructable>() != null)
				return string.Format(
					STRINGS.ONIACCESS.GLANCE.UNDER_CONSTRUCTION, name);
			// Null for a plant and for a building that cannot be taken down
			var deconstructable = go.GetComponent<Deconstructable>();
			if (deconstructable != null && deconstructable.IsMarkedForDeconstruction())
				return string.Format(
					STRINGS.ONIACCESS.GLANCE.MARKED_DECONSTRUCTION, name);
			return name;
		}

		/// <summary>"replacing with" and the name of what is planned on a replacement layer.</summary>
		internal static void ReadReplacement(
				int cell, ObjectLayer layer, CellContext ctx, List<string> tokens) {
			var go = Grid.Objects[cell, (int)layer];
			if (go == null || ctx.IsClaimed(go)) return;
			tokens.Add(string.Format(
				STRINGS.ONIACCESS.GLANCE.REPLACING_WITH,
				go.GetComponent<KSelectable>().GetName()));
		}

		private static string ExtensionLabel(GameObject go, string buildingName) {
			if (go.GetComponent<LiquidPumpingStation>() != null)
				return string.Format(
					STRINGS.ONIACCESS.GLANCE.INTAKE_PIPE, buildingName);
			if (go.GetSMI<WaterTrapTrail.Instance>() != null)
				return string.Format(
					STRINGS.ONIACCESS.GLANCE.LURE, buildingName);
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
			bool scans = ctx.Network == UtilityNetworks.Automation
				|| ctx.Overlay == OverlayModes.Radiation.ID;
			// No network outside the utility overlays, where no port is shown
			if (!scans && ctx.Network == null) return;

			// What the rest of the section reads, with its ports
			var standing = new HashSet<GameObject> { buildingGo, foundationGo, gantryGo };
			if (scans) {
				BuildingPorts.ScanNearby(cell, standing, ctx, tokens);
				return;
			}

			var portGo = Grid.Objects[cell, (int)ctx.Network.ConnectionLayer];
			if (portGo == null) {
				if (ctx.Network == UtilityNetworks.Power)
					BuildingPorts.ScanForWireLinks(cell, standing, ctx, tokens);
				return;
			}
			if (standing.Contains(portGo) || ctx.IsClaimed(portGo)) return;

			// Lives on the connection layer, so this is the only place
			// it is read: ports, name, and state on every cell it covers
			if (Bridges.IsPortedConnectionBuilding(portGo)) {
				ReadBuilding(portGo, cell, ctx, tokens);
				return;
			}

			int before = tokens.Count;
			BuildingPorts.ReadOverlayDetails(portGo, portGo.GetComponent<Building>(), cell, ctx, tokens);
			if (tokens.Count == before) return;
			string name = NameOf(portGo, ctx);
			if (portGo.GetComponent<Constructable>() != null)
				name = string.Format(STRINGS.ONIACCESS.GLANCE.UNDER_CONSTRUCTION, name);
			tokens.Add(name);
		}

		private static void ReadStatusItems(
				KSelectable selectable, bool isPlant, CellContext ctx,
				List<string> tokens) {
			// Every entry the game lists is said, the same text as often as the
			// game lists it (one "Insufficient Resources" per recipe short).
			foreach (var entry in selectable.GetStatusItemGroup()) {
				if (StatusFilter.ShouldSpeak(entry.item, ctx.Overlay, isPlant))
					tokens.Add(entry.GetName());
			}
		}

		private static void ReadCellOfInterest(
				GameObject go, Building building, int cell, List<string> tokens) {
			Vector3 originPos = building.transform.GetPosition();
			int origin = Grid.PosToCell(originPos);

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
				tokens.Add(STRINGS.ONIACCESS.GLANCE.TILE_OF_INTEREST);
			} else {
				if (isAccess)
					tokens.Add(STRINGS.ONIACCESS.GLANCE.ACCESS_POINT);
				if (isOutput)
					tokens.Add(STRINGS.ONIACCESS.GLANCE.OUTPUT_POINT);
			}
		}

		/// <summary>A building's name as the readout says it under the overlay.</summary>
		internal static string NameOf(GameObject go, CellContext ctx) {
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
			// The pixels run left to right across the footprint, whose leftmost
			// cell is left of the origin by half the width, rounded down.
			int leftmost = -(building.Def.WidthInCells - 1) / 2;
			for (int pixelIndex = 0; pixelIndex < pixelPack.colorSettings.Count; pixelIndex++) {
				if (!BuildingPorts.IsAt(building, new CellOffset(leftmost + pixelIndex, 0), cell))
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
				tokens.Add($"{state}, {ColorNameUtil.Name(color)}");
				return;
			}
		}
	}
}
