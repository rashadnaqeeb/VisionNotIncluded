namespace OniAccess.Audio {
	/// <summary>
	/// Wires, pipes and rail on a cell, in the default view only. The wires
	/// first, then 50 ms later the pipes with the rail beside them. Only the
	/// line layers are read, so a bridge or a joint plate alone is silent.
	/// </summary>
	internal sealed class UtilityPresenceEarconSet: EarconSet {
		public override bool IsEnabled => AudioSettings.UtilityPresence;
		public override float Volume => AudioSettings.UtilityPresenceVolume;
		public override bool IsActive(HashedString overlayMode) => overlayMode == OverlayModes.None.ID;

		public override void AddBatches(int cell, EarconBatches into) {
			bool power = Grid.Objects[cell, (int)ObjectLayer.Wire] != null;
			bool logic = Grid.Objects[cell, (int)ObjectLayer.LogicWire] != null;
			if (power || logic) {
				into.Begin();
				into.Clip(power && logic ? "wire both" : power ? "wire power" : "wire automation");
			}

			bool liquid = Grid.Objects[cell, (int)ObjectLayer.LiquidConduit] != null;
			bool gas = Grid.Objects[cell, (int)ObjectLayer.GasConduit] != null;
			bool rail = Grid.Objects[cell, (int)ObjectLayer.SolidConduit] != null;
			if (liquid || gas || rail) {
				into.Begin();
				if (liquid || gas) into.Clip(liquid && gas ? "pipe both" : liquid ? "pipe liquid" : "pipe gas");
				if (rail) into.Clip("rail");
			}
		}
	}
}
