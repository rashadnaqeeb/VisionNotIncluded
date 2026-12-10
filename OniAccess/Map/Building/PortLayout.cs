using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Building {
	/// <summary>
	/// The ports of a building being placed, where they will be from the
	/// cursor's cell in the current rotation: "liquid input, here, liquid
	/// output, 1 right. power input, 1 up." Ports are grouped by kind (pipes
	/// and rails by type, power, automation, radbolts), groups in the order
	/// first found, the building's own pipe type first. The labels are the
	/// tile readout's own (<see cref="PortLabels"/>).
	/// </summary>
	public static class PortLayout {
		private struct Port {
			public string Label;
			public CellOffset Offset;
			public int Group;
		}

		private const int PowerGroup = 10, LogicGroup = 11, RadboltGroup = 12;

		public static string Describe(BuildingDef def, Orientation orientation) {
			var ports = new List<Port>();
			Conduits(def, ports);
			if (def.RequiresPowerInput)
				ports.Add(new Port { Label = STRINGS.ONIACCESS.GLANCE.POWER_INPUT, Offset = def.PowerInputOffset, Group = PowerGroup });
			if (def.RequiresPowerOutput)
				ports.Add(new Port { Label = STRINGS.ONIACCESS.GLANCE.POWER_OUTPUT, Offset = def.PowerOutputOffset, Group = PowerGroup });
			Logic(def, ports);
			if (def.UseHighEnergyParticleInputPort)
				ports.Add(new Port { Label = STRINGS.ONIACCESS.GLANCE.RADBOLT_INPUT, Offset = def.HighEnergyParticleInputOffset, Group = RadboltGroup });
			if (def.UseHighEnergyParticleOutputPort)
				ports.Add(new Port { Label = STRINGS.ONIACCESS.GLANCE.RADBOLT_OUTPUT, Offset = def.HighEnergyParticleOutputOffset, Group = RadboltGroup });

			if (ports.Count == 0) return STRINGS.ONIACCESS.BUILD_MENU.NO_PORTS;

			var anchor = Footprint.Anchor(def, orientation);
			var groups = new List<int>();
			foreach (var port in ports)
				if (!groups.Contains(port.Group)) groups.Add(port.Group);
			var spoken = new List<string>();
			foreach (int group in groups) {
				var items = new List<string>();
				foreach (var port in ports) {
					if (port.Group != group) continue;
					var rotated = Rotatable.GetRotatedCellOffset(port.Offset, orientation);
					items.Add(string.Format(STRINGS.ONIACCESS.BUILD_MENU.PORT_AT, port.Label, Footprint.OffsetText(rotated, anchor)));
				}
				spoken.Add(string.Join(", ", items));
			}
			return string.Join(". ", spoken) + ".";
		}

		// Pipe and rail ports, one group per type: the building's own input
		// type first, then its output type, then any other type a secondary
		// port carries.
		private static void Conduits(BuildingDef def, List<Port> ports) {
			var types = new List<ConduitType>();
			foreach (var type in new[] { def.InputConduitType, def.OutputConduitType, ConduitType.Gas, ConduitType.Liquid, ConduitType.Solid })
				if (type != ConduitType.None && !types.Contains(type)) types.Add(type);
			var found = new List<PortLabels.ConduitPort>();
			foreach (var type in types) {
				found.Clear();
				PortLabels.ConduitPorts(def.BuildingComplete, def, type, found);
				foreach (var port in found)
					ports.Add(new Port { Label = port.Label, Offset = port.Offset, Group = (int)type });
			}
		}

		private static readonly LogicGateBase.PortId[] GateInputs = {
			LogicGateBase.PortId.InputOne, LogicGateBase.PortId.InputTwo, LogicGateBase.PortId.InputThree, LogicGateBase.PortId.InputFour,
		};

		private static readonly LogicGateBase.PortId[] GateOutputs = {
			LogicGateBase.PortId.OutputOne, LogicGateBase.PortId.OutputTwo, LogicGateBase.PortId.OutputThree, LogicGateBase.PortId.OutputFour,
		};

		private static readonly LogicGateBase.PortId[] GateControls = {
			LogicGateBase.PortId.ControlOne, LogicGateBase.PortId.ControlTwo,
		};

		private static void Logic(BuildingDef def, List<Port> ports) {
			LogicPorts(def.LogicInputPorts, ports);
			LogicPorts(def.LogicOutputPorts, ports);

			var gate = def.BuildingComplete.GetComponent<LogicGateBase>();
			if (gate == null) return;
			GatePorts(gate, gate.inputPortOffsets, GateInputs, ports);
			GatePorts(gate, gate.outputPortOffsets, GateOutputs, ports);
			GatePorts(gate, gate.controlPortOffsets, GateControls, ports);
		}

		private static void LogicPorts(List<LogicPorts.Port> list, List<Port> ports) {
			if (list == null) return;
			var array = list.ToArray();
			for (int i = 0; i < array.Length; i++)
				ports.Add(new Port { Label = PortLabels.LogicPortLabel(array, i), Offset = array[i].cellOffset, Group = LogicGroup });
		}

		private static void GatePorts(LogicGateBase gate, CellOffset[] offsets, LogicGateBase.PortId[] ids, List<Port> ports) {
			if (offsets == null) return;
			for (int i = 0; i < offsets.Length && i < ids.Length; i++)
				ports.Add(new Port { Label = PortLabels.GatePortName(gate, ids[i]), Offset = offsets[i], Group = LogicGroup });
		}
	}
}
