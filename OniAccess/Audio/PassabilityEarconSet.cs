namespace OniAccess.Audio {
	/// <summary>A cell duplicants cannot walk through: solid and not passable to
	/// them, or impassable to them. All overlays.</summary>
	internal sealed class PassabilityEarconSet: EarconSet {
		public override EarconSetting Setting => AudioSettings.Passability;
		public override bool IsActive(HashedString overlayMode) => true;

		public override void AddBatches(int cell, EarconBatches into) {
			if ((Grid.Solid[cell] && !Grid.DupePassable[cell]) || Grid.DupeImpassable[cell]) {
				into.Begin();
				into.Clip("impassable");
			}
		}
	}
}
