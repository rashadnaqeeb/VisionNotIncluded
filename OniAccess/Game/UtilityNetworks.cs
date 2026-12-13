using System.Collections.Generic;

namespace OniAccess.GameHelpers {
	/// <summary>
	/// What the game knows about one kind of utility line: its overlay, the
	/// object layers its pieces live on, its network manager and its flow.
	/// Every reader of pipes, wires and rails takes these facts from
	/// <see cref="UtilityNetworks"/> and writes none of them down again.
	///
	/// Nothing here is cached: the managers and flows are read from the live
	/// <c>Game</c> each time they are asked for.
	///
	/// (Named UtilityType because the game has a global class UtilityNetwork.)
	/// </summary>
	public sealed class UtilityType {
		/// <summary>A stable name for logs and tests ("power", "liquid").</summary>
		public string Key { get; }

		/// <summary>The overlay that shows this network. <see cref="HashedString.Invalid"/>
		/// for travel tubes, which have none.</summary>
		public HashedString Overlay { get; }

		/// <summary>The layer the line's own pieces are on (wires, pipes, rails, tubes).</summary>
		public ObjectLayer LineLayer { get; }

		/// <summary>The layer bridges are on, at their two ends, and on which the
		/// game also registers every building at its ports of this kind.</summary>
		public ObjectLayer ConnectionLayer { get; }

		/// <summary>The layer a planned replacement of a line piece is on.</summary>
		public ObjectLayer ReplacementLayer { get; }

		/// <summary>The line layer, then the connection layer.</summary>
		public IReadOnlyList<int> Layers { get; }

		/// <summary>The conduit type of the network's ports, or None for power,
		/// automation and tubes.</summary>
		public ConduitType ConduitType { get; }

		/// <summary>The game's name for this network's filter in the tool filter
		/// menu (<c>ToolParameterMenu.FILTERLAYERS</c>), or null for tubes.</summary>
		public string ToolFilter { get; }

		private readonly System.Func<IUtilityNetworkMgr> _manager;

		internal UtilityType(string key, HashedString overlay, ObjectLayer line, ObjectLayer connection,
			ObjectLayer replacement, ConduitType conduitType, string toolFilter, System.Func<IUtilityNetworkMgr> manager) {
			Key = key;
			Overlay = overlay;
			LineLayer = line;
			ConnectionLayer = connection;
			ReplacementLayer = replacement;
			Layers = new[] { (int)line, (int)connection };
			ConduitType = conduitType;
			ToolFilter = toolFilter;
			_manager = manager;
		}

		/// <summary>The game's live network manager.</summary>
		public IUtilityNetworkMgr Manager => _manager();

		/// <summary>The live flow of a liquid or gas network; null for the others.</summary>
		public ConduitFlow FluidFlow =>
			ConduitType == ConduitType.Liquid ? Game.Instance.liquidConduitFlow
			: ConduitType == ConduitType.Gas ? Game.Instance.gasConduitFlow
			: null;

		/// <summary>The live flow of the conveyor network; null for the others.</summary>
		public SolidConduitFlow SolidFlow => ConduitType == ConduitType.Solid ? Game.Instance.solidConduitFlow : null;

		/// <summary>Whether contents move along this network (liquid, gas, conveyor).</summary>
		public bool HasFlow => ConduitType != ConduitType.None;

		/// <summary>Whether a piece of this network's line is on the cell: asked of the flow for
		/// liquid, gas and the conveyor, and of the line layer for the others.</summary>
		public bool HasLine(int cell) =>
			SolidFlow != null ? SolidFlow.HasConduit(cell)
			: FluidFlow != null ? FluidFlow.HasConduit(cell)
			: Grid.Objects[cell, (int)LineLayer] != null;

		/// <summary>Whether the layer is this network's line or connection layer.</summary>
		public bool OnLayer(int layer) => layer == (int)LineLayer || layer == (int)ConnectionLayer;

		public override string ToString() => Key;
	}

	/// <summary>The one table of utility networks.</summary>
	public static class UtilityNetworks {
		public static readonly UtilityType Power = new UtilityType("power", OverlayModes.Power.ID,
			ObjectLayer.Wire, ObjectLayer.WireConnectors, ObjectLayer.ReplacementWire,
			ConduitType.None, ToolParameterMenu.FILTERLAYERS.WIRES, () => Game.Instance.electricalConduitSystem);

		public static readonly UtilityType Liquid = new UtilityType("liquid", OverlayModes.LiquidConduits.ID,
			ObjectLayer.LiquidConduit, ObjectLayer.LiquidConduitConnection, ObjectLayer.ReplacementLiquidConduit,
			ConduitType.Liquid, ToolParameterMenu.FILTERLAYERS.LIQUIDCONDUIT, () => Game.Instance.liquidConduitSystem);

		public static readonly UtilityType Gas = new UtilityType("gas", OverlayModes.GasConduits.ID,
			ObjectLayer.GasConduit, ObjectLayer.GasConduitConnection, ObjectLayer.ReplacementGasConduit,
			ConduitType.Gas, ToolParameterMenu.FILTERLAYERS.GASCONDUIT, () => Game.Instance.gasConduitSystem);

		public static readonly UtilityType Conveyor = new UtilityType("conveyor", OverlayModes.SolidConveyor.ID,
			ObjectLayer.SolidConduit, ObjectLayer.SolidConduitConnection, ObjectLayer.ReplacementSolidConduit,
			ConduitType.Solid, ToolParameterMenu.FILTERLAYERS.SOLIDCONDUIT, () => Game.Instance.solidConduitSystem);

		/// <summary>Automation. Its connection layer holds gates, and every other
		/// building that has an automation bridge's build rule.</summary>
		public static readonly UtilityType Automation = new UtilityType("automation", OverlayModes.Logic.ID,
			ObjectLayer.LogicWire, ObjectLayer.LogicGate, ObjectLayer.ReplacementLogicWire,
			ConduitType.None, ToolParameterMenu.FILTERLAYERS.LOGIC, () => Game.Instance.logicCircuitSystem);

		/// <summary>
		/// Transit tubes: a network with no overlay. A tube piece is an ordinary
		/// building (it is on the Building layer) that also sits on its own tile
		/// layer, which is the line layer here: only tube pieces are on it. The
		/// game registers nothing on a connection layer for tubes: crossings and
		/// entrances are found as buildings, through their link components.
		/// </summary>
		public static readonly UtilityType TravelTube = new UtilityType("tube", HashedString.Invalid,
			ObjectLayer.TravelTubeTile, ObjectLayer.TravelTubeConnection, ObjectLayer.ReplacementTravelTube,
			ConduitType.None, null, () => Game.Instance.travelTubeSystem);

		/// <summary>The five networks that have an overlay, in the order the game lists its overlays.</summary>
		public static readonly IReadOnlyList<UtilityType> WithOverlay = new[] { Power, Liquid, Gas, Conveyor, Automation };

		/// <summary>Every network, the overlay ones first.</summary>
		public static readonly IReadOnlyList<UtilityType> All = new[] { Power, Liquid, Gas, Conveyor, Automation, TravelTube };

		/// <summary>The three that carry contents: liquid, gas, conveyor.</summary>
		public static readonly IReadOnlyList<UtilityType> Conduits = new[] { Liquid, Gas, Conveyor };

		/// <summary>The network an overlay shows, or null for any other overlay.</summary>
		public static UtilityType ForOverlay(HashedString overlay) {
			for (int i = 0; i < WithOverlay.Count; i++)
				if (WithOverlay[i].Overlay == overlay) return WithOverlay[i];
			return null;
		}

		/// <summary>The network of a conduit type, or null for None.</summary>
		public static UtilityType ForConduitType(ConduitType type) {
			switch (type) {
				case ConduitType.Liquid: return Liquid;
				case ConduitType.Gas: return Gas;
				case ConduitType.Solid: return Conveyor;
				default: return null;
			}
		}

		/// <summary>The network whose line or connection layer this is, or null.</summary>
		public static UtilityType ForLayer(int layer) {
			for (int i = 0; i < All.Count; i++)
				if (All[i].OnLayer(layer)) return All[i];
			return null;
		}

		/// <summary>The overlay the player is looking at, or None before the
		/// overlay screen exists (early in a load).</summary>
		public static HashedString ActiveOverlay =>
			OverlayScreen.Instance != null ? OverlayScreen.Instance.GetMode() : OverlayModes.None.ID;

		/// <summary>The network of the active overlay, or null.</summary>
		public static UtilityType Active => ForOverlay(ActiveOverlay);
	}
}
