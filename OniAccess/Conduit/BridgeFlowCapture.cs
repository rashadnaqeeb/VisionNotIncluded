using System.Collections.Generic;

namespace OniAccess.ConduitTracking {
	/// <summary>
	/// Captures flow data from ConduitBridge transfers so bridge input
	/// cells can report element and direction in FlowTracker. Bridge
	/// callbacks run inside Sim200ms before our postfix samples, and the
	/// captured transfers are dropped after each sample.
	/// </summary>
	public static class BridgeFlowCapture {
		private struct Transfer {
			public SimHashes Element;
			public int Direction;
		}

		private static readonly Dictionary<int, Transfer> _transfers
			= new Dictionary<int, Transfer>();

		public static void Record(int inputCell, SimHashes element,
				int direction) {
			_transfers[inputCell] = new Transfer {
				Element = element,
				Direction = direction
			};
		}

		public static bool TryGet(int cell, out SimHashes element,
				out int direction) {
			if (_transfers.TryGetValue(cell, out Transfer t)) {
				element = t.Element;
				direction = t.Direction;
				return true;
			}
			element = SimHashes.Vacuum;
			direction = FlowTracker.DirNone;
			return false;
		}

		/// <summary>
		/// The cell a liquid or gas bridge whose input is on
		/// <paramref name="inputCell"/> moves its contents to, read from the
		/// live bridge: the game registers it on the connection layer at its
		/// input cell. False when no such bridge is there, the conduit type
		/// has no bridges of this kind, or the output cell is unrevealed.
		/// An input cell is empty right after its bridge has run, so the
		/// flow sonifier reads the output cell instead.
		/// </summary>
		public static bool TryGetOutputCell(ConduitType type, int inputCell,
				out int outputCell) {
			outputCell = Grid.InvalidCell;
			int layer;
			if (type == ConduitType.Liquid)
				layer = (int)ObjectLayer.LiquidConduitConnection;
			else if (type == ConduitType.Gas)
				layer = (int)ObjectLayer.GasConduitConnection;
			else
				return false;
			var go = Grid.Objects[inputCell, layer];
			if (go == null) return false;
			var bridge = go.GetComponent<ConduitBridge>();
			// A building with an ordinary port here has no bridge component
			if (bridge == null || bridge.inputCell != inputCell) return false;
			if (!GameHelpers.Fog.IsRevealed(bridge.outputCell)) return false;
			outputCell = bridge.outputCell;
			return true;
		}

		public static void Clear() {
			_transfers.Clear();
		}
	}
}
