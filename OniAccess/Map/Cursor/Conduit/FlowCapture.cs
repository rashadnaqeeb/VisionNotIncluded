using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Cursor.ConduitTracking {
	/// <summary>
	/// Conduit flow history: the one place it is switched on and off. The
	/// trackers belong to one <c>Game</c>: they are made when a game starts
	/// (<see cref="Game_OnPrefabInit_Patch"/>) or when the module loads into a
	/// running one (<see cref="Start"/>), and dropped when that game goes away
	/// or the module is unloaded. The patches in this folder feed them.
	/// </summary>
	public static class FlowCapture {
		// The game the trackers belong to, and how to take them off it again.
		private static Game _game;
		private static System.Action _detach;

		/// <summary>After the module has loaded: pick up a game that is already running.</summary>
		internal static void Start() {
			if (Game.Instance != null) Attach(Game.Instance);
		}

		/// <summary>Every frame, in the menus too. Drops the history of a game
		/// that has ended, so nothing of one save is read in the next.</summary>
		internal static void Tick() {
			// As objects: Unity's own comparison would call a destroyed game null.
			var game = Game.Instance;
			if ((object)game == (object)_game) return;
			if (game != null) Attach(game);
			else Detach();
		}

		internal static void Dispose() {
			Detach();
			LineShapes.Reset();
		}

		/// <summary>Make the trackers of a game and clear each when the game
		/// rebuilds its conduits, which renumbers them.</summary>
		internal static void Attach(Game game) {
			if ((object)game == (object)_game) return;
			Detach();
			var gas = new FlowTracker();
			var liquid = new FlowTracker();
			var solid = new FlowTracker();
			var gasFlow = game.gasConduitFlow;
			var liquidFlow = game.liquidConduitFlow;
			var solidFlow = game.solidConduitFlow;
			gasFlow.onConduitsRebuilt += gas.Clear;
			liquidFlow.onConduitsRebuilt += liquid.Clear;
			solidFlow.onConduitsRebuilt += solid.Clear;
			_detach = () => {
				gasFlow.onConduitsRebuilt -= gas.Clear;
				liquidFlow.onConduitsRebuilt -= liquid.Clear;
				solidFlow.onConduitsRebuilt -= solid.Clear;
			};
			FlowTracker.Gas = gas;
			FlowTracker.Liquid = liquid;
			FlowTracker.Solid = solid;
			_game = game;
		}

		private static void Detach() {
			_detach?.Invoke();
			_detach = null;
			_game = null;
			FlowTracker.Gas = null;
			FlowTracker.Liquid = null;
			FlowTracker.Solid = null;
			BridgeFlowCapture.Clear();
		}

		/// <summary>A liquid or gas flow has just stepped.</summary>
		internal static void SampleFluid(ConduitFlow flow) {
			(flow.conduitType == ConduitType.Gas ? FlowTracker.Gas : FlowTracker.Liquid).RecordFluid(flow);
			BridgeFlowCapture.Clear();
		}

		/// <summary>The rail flow has just stepped.</summary>
		internal static void SampleSolid(SolidConduitFlow flow) {
			FlowTracker.Solid.RecordSolid(flow);
		}
	}
}
