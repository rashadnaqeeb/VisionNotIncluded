using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.ConduitTracking;

namespace OniAccess.Audio {
	/// <summary>
	/// What the flow tone plays. A landing on a liquid pipe in the Plumbing
	/// overlay, a gas pipe in Ventilation, a rail in Conveyor, or a wire on a
	/// circuit in Power starts it; it is sampled again every frame until the
	/// cursor lands elsewhere, the overlay changes to one without flow, the
	/// setting goes off, or the mod or the game goes.
	///
	/// - Liquid and gas: the cell's mass over the pipe's maximum. An empty
	///   bridge input is read at the bridge's output, because the bridge drains
	///   its input every step.
	/// - Rail: the mass of the one item on the cell over the rail's maximum.
	/// - Power: watts used over the circuit's safe maximum, not clamped, so an
	///   overloaded circuit sounds above the octave.
	/// </summary>
	internal static class SonifierController {
		private static int _cell = Grid.InvalidCell;
		// Null while nothing is sonified.
		private static UtilityType _network;

		public static void OnCursorMoved(int cell, HashedString overlayMode) {
			var network = AudioSettings.Flow ? UtilityNetworks.ForOverlay(overlayMode) : null;
			bool sonified = network == UtilityNetworks.Power
				? Game.Instance.electricalConduitSystem.GetNetworkForCell(cell) != null
				: network != null && network.HasFlow && HasConduit(network, cell);
			if (!sonified) {
				Stop();
				return;
			}
			_cell = cell;
			_network = network;
			AudioTrace.Write($"flow tone: {network} at {cell}");
			Sample();
		}

		/// <summary>Every frame.</summary>
		public static void Tick() {
			if (_network == null) return;
			if (!AudioSettings.Flow || !StillShown(UtilityNetworks.ActiveOverlay)) {
				Stop();
				return;
			}
			Sample();
		}

		public static void Stop() {
			_cell = Grid.InvalidCell;
			_network = null;
			Sonifier.Stop();
		}

		// As in 1.8.2: the tone goes on through a change to another overlay
		// with flow, and stops on a change to one without.
		private static bool StillShown(HashedString overlay) {
			var network = UtilityNetworks.ForOverlay(overlay);
			return network != null && (network == UtilityNetworks.Power || network.HasFlow);
		}

		private static bool HasConduit(UtilityType network, int cell) =>
			network.SolidFlow != null ? network.SolidFlow.HasConduit(cell) : network.FluidFlow.HasConduit(cell);

		private static void Sample() {
			if (_network == UtilityNetworks.Power) SamplePower();
			else if (_network.SolidFlow != null) SampleRail();
			else SampleFluid();
		}

		private static void SampleFluid() {
			var flow = _network.FluidFlow;
			var contents = flow.GetContents(_cell);
			if (contents.mass <= 0f && BridgeFlowCapture.TryGetOutputCell(_network, _cell, out int outputCell))
				contents = flow.GetContents(outputCell);
			float max = _network.ConduitType == ConduitType.Liquid ? ConduitFlow.MAX_LIQUID_MASS : ConduitFlow.MAX_GAS_MASS;
			Sonifier.UpdateTone(UnityEngine.Mathf.Clamp01(contents.mass / max), contents.mass > 0f);
		}

		private static void SamplePower() {
			var circuits = Game.Instance.circuitManager;
			ushort circuit = circuits.GetCircuitID(_cell);
			if (circuit == ushort.MaxValue) {
				Sonifier.UpdateTone(0f, false);
				return;
			}
			float used = circuits.GetWattsUsedByCircuit(circuit);
			float max = circuits.GetMaxSafeWattageForCircuit(circuit);
			Sonifier.UpdateTone(max > 0f ? used / max : 0f, used > 0f);
		}

		// A rail cell holds at most one item.
		private static void SampleRail() {
			var flow = _network.SolidFlow;
			// Null when the cell is empty or its item was destroyed in transit.
			var pickupable = flow.GetPickupable(flow.GetContents(_cell).pickupableHandle);
			if (pickupable == null) {
				Sonifier.UpdateTone(0f, false);
				return;
			}
			Sonifier.UpdateTone(UnityEngine.Mathf.Clamp01(pickupable.PrimaryElement.Mass / SolidConduitFlow.MAX_SOLID_MASS), true);
		}
	}
}
