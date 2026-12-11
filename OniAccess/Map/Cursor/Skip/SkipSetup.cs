using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.Skip {
	/// <summary>
	/// Gives every overlay its skip rule: a line rule for the five utility
	/// overlays, a signature rule for the overlays that colour cells by a
	/// value, and the default rule for the rest.
	/// </summary>
	internal static class SkipSetup {
		internal static void Register() {
			SkipStrategies.Default = new DefaultSkipStrategy();
			SkipStrategies.Coarse = new CoarseSkipStrategy();

			SkipStrategies.Register(OverlayModes.Oxygen.ID, new GasSkipStrategy());
			var networks = UtilityNetworks.WithOverlay;
			for (int i = 0; i < networks.Count; i++)
				SkipStrategies.Register(networks[i].Overlay, new UtilitySkipStrategy(networks[i]));
			SkipStrategies.Register(OverlayModes.Rooms.ID, new RoomSkipStrategy());
			SkipStrategies.Register(OverlayModes.Light.ID, new LightSkipStrategy());
			SkipStrategies.Register(OverlayModes.Temperature.ID, new TemperatureSkipStrategy());
			SkipStrategies.Register(OverlayModes.Radiation.ID, new RadiationSkipStrategy());
			SkipStrategies.Register(OverlayModes.Decor.ID, new DecorSkipStrategy());
			SkipStrategies.Register(OverlayModes.Disease.ID, new DiseaseSkipStrategy());
		}
	}
}
