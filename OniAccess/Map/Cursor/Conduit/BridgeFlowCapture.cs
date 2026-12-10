using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.ConduitTracking {
	/// <summary>
	/// What the game does not record about a liquid or gas bridge. A bridge
	/// drains its input cell within the flow's step, so the game never notes a
	/// flow direction there. Each bridge's transfer is noted as it happens
	/// (<see cref="ConduitBridge_ConduitUpdate_Patch"/>): the bridges run inside
	/// the flow's step, and <see cref="FlowTracker"/> samples right after it,
	/// then the notes are dropped. Nothing here outlives one step.
	///
	/// Rail bridges are not captured.
	/// </summary>
	public static class BridgeFlowCapture {
		private struct Transfer {
			public SimHashes Element;
			public int Direction;
		}

		// By input cell. Liquid and gas step one after the other and each
		// clears this after its own sample, so the two never meet in it.
		private static readonly Dictionary<int, Transfer> _transfers
			= new Dictionary<int, Transfer>();

		internal static void Record(int inputCell, SimHashes element, int direction) {
			_transfers[inputCell] = new Transfer {
				Element = element,
				Direction = direction
			};
		}

		/// <summary>What a bridge moved out of this input cell in the step
		/// being sampled, and which way (a <see cref="FlowTracker"/> direction).</summary>
		internal static bool TryGet(int cell, out SimHashes element,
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

		internal static void Clear() {
			_transfers.Clear();
		}

		/// <summary>
		/// The cell a liquid or gas bridge whose input is on
		/// <paramref name="inputCell"/> moves its contents to. Read from the
		/// live bridge, which the game registers on the connection layer at its
		/// input cell. False when there is no such bridge, the network has no
		/// bridges of this kind (rails, wires), or the output cell is in the fog.
		///
		/// Public for the flow sound: an input cell is empty right after its
		/// bridge has run, so the sound reads the output cell instead.
		/// </summary>
		public static bool TryGetOutputCell(UtilityType network, int inputCell,
				out int outputCell) {
			outputCell = Grid.InvalidCell;
			if (network.FluidFlow == null) return false;
			var go = Grid.Objects[inputCell, (int)network.ConnectionLayer];
			if (go == null) return false;
			var bridge = go.GetComponent<ConduitBridge>();
			// A building with an ordinary port here has no bridge component.
			if (bridge == null || bridge.inputCell != inputCell) return false;
			if (!Fog.IsRevealed(bridge.outputCell)) return false;
			outputCell = bridge.outputCell;
			return true;
		}
	}
}
