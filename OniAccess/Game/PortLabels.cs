using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.GameHelpers {
	/// <summary>
	/// The words for a building's ports: pipe and rail inputs and outputs, the
	/// filtered, overflow and priority ports, automation ports and gate ports,
	/// and the number a port gets when a building has several of one kind.
	/// Shared by the tile readout and the build tool's port list.
	/// </summary>
	public static class PortLabels {
		/// <summary>One pipe or rail port of a building.</summary>
		public struct ConduitPort {
			/// <summary>What the port is called, numbered where it has to be.</summary>
			public string Label;
			/// <summary>Where it is from the building's origin, before rotation.</summary>
			public CellOffset Offset;
			public bool IsInput;

			public ConduitPort(string label, CellOffset offset, bool isInput) {
				Label = label;
				Offset = offset;
				IsInput = isInput;
			}
		}

		public static string ConduitInputLabel(ConduitType type) {
			switch (type) {
				case ConduitType.Gas: return (string)STRINGS.ONIACCESS.GLANCE.GAS_INPUT;
				case ConduitType.Liquid: return (string)STRINGS.ONIACCESS.GLANCE.LIQUID_INPUT;
				case ConduitType.Solid: return (string)STRINGS.ONIACCESS.GLANCE.SOLID_INPUT;
				default: return (string)STRINGS.ONIACCESS.GLANCE.INPUT_PORT;
			}
		}

		public static string ConduitOutputLabel(ConduitType type) {
			switch (type) {
				case ConduitType.Gas: return (string)STRINGS.ONIACCESS.GLANCE.GAS_OUTPUT;
				case ConduitType.Liquid: return (string)STRINGS.ONIACCESS.GLANCE.LIQUID_OUTPUT;
				case ConduitType.Solid: return (string)STRINGS.ONIACCESS.GLANCE.SOLID_OUTPUT;
				default: return (string)STRINGS.ONIACCESS.GLANCE.OUTPUT_PORT;
			}
		}

		/// <summary>The label of a secondary output that says what it is for
		/// ("filtered gas output", "overflow liquid output"), or null for a
		/// plain output.</summary>
		public static string SemanticOutputLabel(
				ISecondaryOutput port, ConduitType conduitType) {
			if (port is ElementFilter)
				return string.Format(
					(string)STRINGS.ONIACCESS.GLANCE.FILTERED_PORT,
					ConduitOutputLabel(conduitType));
			if (port is ConduitOverflow)
				return string.Format(
					(string)STRINGS.ONIACCESS.GLANCE.OVERFLOW_PORT,
					ConduitOutputLabel(conduitType));
			return null;
		}

		/// <summary>The label of a secondary input that says what it is for
		/// ("priority gas input"), or null for a plain input.</summary>
		public static string SemanticInputLabel(
				ISecondaryInput port, ConduitType conduitType) {
			if (port is ConduitPreferentialFlow)
				return string.Format(
					(string)STRINGS.ONIACCESS.GLANCE.PRIORITY_PORT,
					ConduitInputLabel(conduitType));
			return null;
		}

		/// <summary>
		/// A port's label among the ports of its kind on one building: the
		/// label alone when it is the only one, "{label} {n}" when there are
		/// several. Ports with a semantic label are not of the kind: they
		/// need no number and are not counted.
		/// </summary>
		public static string Numbered(string label, int ordinal, int totalOfKind) {
			if (totalOfKind <= 1) return label;
			return string.Format(
				(string)STRINGS.ONIACCESS.GLANCE.NUMBERED_PORT, label, ordinal);
		}

		/// <summary>
		/// Every port of one conduit type on a building, labelled: the inputs,
		/// then the outputs, the primary port of each before the secondary
		/// ones. <paramref name="go"/> is the building, or the def's prefab
		/// before anything is built; <paramref name="type"/> is never None.
		/// </summary>
		public static void ConduitPorts(
				GameObject go, BuildingDef def, ConduitType type,
				List<ConduitPort> into) {
			var inputs = go.GetComponents<ISecondaryInput>();
			int plainInputs = def.InputConduitType == type ? 1 : 0;
			foreach (var sec in inputs)
				if (sec.HasSecondaryConduitType(type)
					&& SemanticInputLabel(sec, type) == null)
					plainInputs++;

			int ordinal = 0;
			if (def.InputConduitType == type)
				into.Add(new ConduitPort(
					Numbered(ConduitInputLabel(type), ++ordinal, plainInputs),
					def.UtilityInputOffset, true));
			foreach (var sec in inputs) {
				if (!sec.HasSecondaryConduitType(type)) continue;
				string label = SemanticInputLabel(sec, type)
					?? Numbered(ConduitInputLabel(type), ++ordinal, plainInputs);
				into.Add(new ConduitPort(
					label, sec.GetSecondaryConduitOffset(type), true));
			}

			var outputs = go.GetComponents<ISecondaryOutput>();
			int plainOutputs = def.OutputConduitType == type ? 1 : 0;
			foreach (var sec in outputs)
				if (sec.HasSecondaryConduitType(type)
					&& SemanticOutputLabel(sec, type) == null)
					plainOutputs++;

			ordinal = 0;
			if (def.OutputConduitType == type)
				into.Add(new ConduitPort(
					Numbered(ConduitOutputLabel(type), ++ordinal, plainOutputs),
					def.UtilityOutputOffset, false));
			foreach (var sec in outputs) {
				if (!sec.HasSecondaryConduitType(type)) continue;
				string label = SemanticOutputLabel(sec, type)
					?? Numbered(ConduitOutputLabel(type), ++ordinal, plainOutputs);
				into.Add(new ConduitPort(
					label, sec.GetSecondaryConduitOffset(type), false));
			}
		}

		/// <summary>
		/// The label of one automation port among a building's inputs or its
		/// outputs: the game's description, numbered in the array's order
		/// when other ports of the array carry the same description.
		/// </summary>
		public static string LogicPortLabel(LogicPorts.Port[] ports, int index) {
			string description = ports[index].description;
			int total = 0;
			int ordinal = 0;
			for (int i = 0; i < ports.Length; i++) {
				if (ports[i].description != description) continue;
				total++;
				if (i <= index) ordinal++;
			}
			return Numbered(description, ordinal, total);
		}

		/// <summary>
		/// The game's name for a port of a logic gate. A built gate answers
		/// for itself. A gate blueprint carries LogicGateVisualizer, not
		/// LogicGate, and reads the defaults LogicGate.GetPortDescription
		/// falls back to, which is what built gates speak too since no gate
		/// config names its ports.
		/// </summary>
		public static string GatePortName(
				LogicGateBase gate, LogicGateBase.PortId port) {
			if (gate is LogicGate built)
				return built.GetPortDescription(port).name;
			switch (port) {
				case LogicGateBase.PortId.InputOne:
					return gate.RequiresTwoInputs || gate.RequiresFourInputs
						? (string)STRINGS.UI.LOGIC_PORTS.GATE_MULTI_INPUT_ONE_NAME
						: (string)STRINGS.UI.LOGIC_PORTS.GATE_SINGLE_INPUT_ONE_NAME;
				case LogicGateBase.PortId.InputTwo:
					return STRINGS.UI.LOGIC_PORTS.GATE_MULTI_INPUT_TWO_NAME;
				case LogicGateBase.PortId.InputThree:
					return STRINGS.UI.LOGIC_PORTS.GATE_MULTI_INPUT_THREE_NAME;
				case LogicGateBase.PortId.InputFour:
					return STRINGS.UI.LOGIC_PORTS.GATE_MULTI_INPUT_FOUR_NAME;
				case LogicGateBase.PortId.OutputOne:
					return gate.RequiresFourOutputs
						? (string)STRINGS.UI.LOGIC_PORTS.GATE_MULTI_OUTPUT_ONE_NAME
						: (string)STRINGS.UI.LOGIC_PORTS.GATE_SINGLE_OUTPUT_ONE_NAME;
				case LogicGateBase.PortId.OutputTwo:
					return STRINGS.UI.LOGIC_PORTS.GATE_MULTI_OUTPUT_TWO_NAME;
				case LogicGateBase.PortId.OutputThree:
					return STRINGS.UI.LOGIC_PORTS.GATE_MULTI_OUTPUT_THREE_NAME;
				case LogicGateBase.PortId.OutputFour:
					return STRINGS.UI.LOGIC_PORTS.GATE_MULTI_OUTPUT_FOUR_NAME;
				case LogicGateBase.PortId.ControlOne:
					return STRINGS.UI.LOGIC_PORTS.GATE_MULTIPLEXER_CONTROL_ONE_NAME;
				case LogicGateBase.PortId.ControlTwo:
					return STRINGS.UI.LOGIC_PORTS.GATE_MULTIPLEXER_CONTROL_TWO_NAME;
				default:
					return null;
			}
		}
	}
}
