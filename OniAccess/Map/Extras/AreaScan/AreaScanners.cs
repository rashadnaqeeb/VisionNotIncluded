using System;
using OniAccess.Map.Cursor;
using OniAccess.Util;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Plugs the area scanners into the big cursor: an overlay with a scan of
	/// its own gets it, every other overlay (the default view, the utility
	/// overlays, Exosuit) gets the default scan. The cursor area clears the
	/// registrations when it is disposed.
	/// </summary>
	internal static class AreaScanners {
		internal static void Register() {
			AreaReadout.RegisterDefault(Guard(nameof(DefaultAreaScanner), DefaultAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Light.ID, Guard(nameof(LightAreaScanner), LightAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Radiation.ID, Guard(nameof(RadiationAreaScanner), RadiationAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Decor.ID, Guard(nameof(DecorAreaScanner), DecorAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Disease.ID, Guard(nameof(DiseaseAreaScanner), DiseaseAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Oxygen.ID, Guard(nameof(OxygenAreaScanner), OxygenAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Temperature.ID, Guard(nameof(TemperatureAreaScanner), TemperatureAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Crop.ID, Guard(nameof(CropsAreaScanner), CropsAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Rooms.ID, Guard(nameof(RoomsAreaScanner), RoomsAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.TileMode.ID, Guard(nameof(MaterialsAreaScanner), MaterialsAreaScanner.Scan));
		}

		// A scan that throws costs the player the area's summary: it is an
		// error, and the player hears that the scan failed.
		private static Func<CursorArea, string> Guard(string name, Func<CursorArea, string> scan) {
			return area => {
				try {
					return scan(area);
				} catch (Exception ex) {
					Log.Error($"{name}.Scan: {ex}");
					return STRINGS.ONIACCESS.BIG_CURSOR.SCAN_ERROR;
				}
			};
		}
	}
}
