using OniAccess.Screens.Details;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The way back to the side screen. The Hijacked Headquarters' "Choose a
	/// Blueprint" opens the printerceptor and deselects the building, and the
	/// screen closes leaving nothing selected. When it closes, the building is
	/// selected again, so the details screen comes back on the line the player
	/// pressed.
	/// </summary>
	internal static class PrinterceptorReturn {
		// The building whose side screen opened the printerceptor. A reference to
		// the live object, kept only to give the selection back.
		private static KSelectable _returnTo;
		private static bool _opened;

		internal static void Opening() {
			_returnTo = SelectTool.Instance.selected;
			_opened = false;
			if (_returnTo != null)
				DetailsReturn.KeepPlace(() => PrinterceptorScreen.Instance != null && PrinterceptorScreen.Instance.IsScreenActive());
		}

		internal static void Tick() {
			if (_returnTo == null) return;
			var screen = PrinterceptorScreen.Instance;
			if (screen != null && screen.IsScreenActive()) {
				_opened = true;
				return;
			}
			if (!_opened) return;
			var selectable = _returnTo;
			_returnTo = null;
			_opened = false;
			// Unity's null: the building may have gone meanwhile.
			if (selectable == null || !selectable.IsSelectable) return;
			SelectTool.Instance.Select(selectable, skipSound: true);
		}

		internal static void Reset() {
			_returnTo = null;
			_opened = false;
		}
	}

	[HarmonyLib.HarmonyPatch(typeof(HijackedHeadquarters.Instance), nameof(HijackedHeadquarters.Instance.ActivatePrintInterface))]
	internal static class HijackedHeadquarters_Instance_ActivatePrintInterface_Patch {
		private static void Prefix() => PrinterceptorReturn.Opening();
	}
}
