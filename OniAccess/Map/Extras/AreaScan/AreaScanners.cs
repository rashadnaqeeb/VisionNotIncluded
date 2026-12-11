using System;
using System.Collections.Generic;
using OniAccess.Map.Cursor;
using OniAccess.Util;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Plugs the area scanners into the big cursor: an overlay with a scan of
	/// its own gets it, every other overlay (the default view, the utility
	/// overlays, Exosuit) gets the default scan. A scan adds its pieces after
	/// the share of the area that is unexplored. The cursor area clears the
	/// registrations when it is disposed.
	/// </summary>
	internal static class AreaScanners {
		internal static void Register() {
			AreaReadout.RegisterDefault(Reader(DefaultAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Light.ID, Reader(LightAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Radiation.ID, Reader(RadiationAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Decor.ID, Reader(DecorAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Disease.ID, Reader(DiseaseAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Oxygen.ID, Reader(OxygenAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Temperature.ID, Reader(TemperatureAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Crop.ID, Reader(CropsAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.Rooms.ID, Reader(RoomsAreaScanner.Scan));
			AreaReadout.Register(OverlayModes.TileMode.ID, Reader(MaterialsAreaScanner.Scan));
		}

		// A scan that throws costs the player the area's summary: it is an
		// error, and the player hears that the scan failed.
		private static Func<CursorArea, string> Reader(Action<CursorArea, List<string>> scan) {
			return area => {
				try {
					var tokens = new List<string>();
					if (area.UnexploredCount > 0)
						tokens.Add(string.Format(STRINGS.ONIACCESS.BIG_CURSOR.UNEXPLORED_PCT,
							AreaScanUtil.Percent(area.UnexploredCount, area.TotalCells)));
					scan(area, tokens);
					return string.Join(", ", tokens);
				} catch (Exception ex) {
					Log.Error($"{scan.Method.DeclaringType.Name}.Scan: {ex}");
					return STRINGS.ONIACCESS.BIG_CURSOR.SCAN_ERROR;
				}
			};
		}
	}
}
