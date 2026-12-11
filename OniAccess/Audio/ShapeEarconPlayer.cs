using FMOD;
using OniAccess.GameHelpers;

namespace OniAccess.Audio {
	/// <summary>
	/// The pipe shape sound: in the Power, Plumbing, Ventilation, Conveyor and
	/// Automation overlays, a cell with a line on the overlay's line layer
	/// plays its connections as tones (<see cref="DirectionTones.ForShape"/>).
	/// Wires play pure sines; pipes and rails add the second harmonic. The
	/// connections are those the readout would say: the network's own, a
	/// bridge whose end is on this cell, and for wires the joint plates.
	/// While this is on, the readout leaves the shape out.
	/// </summary>
	internal static class ShapeEarconPlayer {
		private static readonly float[] PipeHarmonics = { 1.0f, 0.9f };

		private static readonly Sequencer _sequence = new Sequencer("shape") { Holds = true };
		private static Sound[] _wireTones, _pipeTones;

		public static void Start() {
			_wireTones = ToneGenerator.GenerateSet(DirectionTones.Sine);
			_pipeTones = ToneGenerator.GenerateSet(PipeHarmonics);
		}

		public static void OnCursorMoved(int cell, HashedString overlayMode) {
			_sequence.Cancel();
			if (!AudioSettings.PipeShape.On) return;
			var network = UtilityNetworks.ForOverlay(overlayMode);
			if (network == null || Grid.Objects[cell, (int)network.LineLayer] == null) return;
			var steps = DirectionTones.ForShape(Connections(network, cell));
			if (steps == null) return;
			bool wire = network == UtilityNetworks.Power || network == UtilityNetworks.Automation;
			_sequence.Tones(wire ? _wireTones : _pipeTones, steps, AudioSettings.PipeShape.Volume);
			_sequence.Start();
		}

		// As the readout's line sections work out the shape they would speak.
		private static UtilityConnections Connections(UtilityType network, int cell) {
			var connections = network.Manager.GetConnections(cell, true);
			var layers = network.Layers;
			for (int i = 0; i < layers.Count; i++) {
				var go = Grid.Objects[cell, layers[i]];
				// A blueprint is not part of the network yet.
				if (go != null && Bridges.IsBridgeEndpoint(go) && go.GetComponent<Constructable>() == null)
					connections |= Bridges.GetBridgeDirection(go, cell);
			}
			// Joint plates link wires at cells outside their own footprint.
			if (network == UtilityNetworks.Power) connections |= Bridges.FindJointPlateConnections(cell);
			return connections;
		}

		public static void CancelAll() => _sequence.Cancel();

		public static void Tick() => _sequence.Tick();

		public static void Dispose() {
			_sequence.Cancel();
			ToneGenerator.Release(_wireTones);
			ToneGenerator.Release(_pipeTones);
			_wireTones = _pipeTones = null;
		}
	}
}
