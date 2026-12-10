using OniAccess.Screens.Details;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The way back to the side screen. The Hijacked Headquarters' "Choose a
	/// Blueprint" opens the printerceptor and deselects the building, and the
	/// screen closes leaving nothing selected; the building is selected again
	/// then, so the details screen comes back on the line the player pressed.
	/// </summary>
	[HarmonyLib.HarmonyPatch(typeof(HijackedHeadquarters.Instance), nameof(HijackedHeadquarters.Instance.ActivatePrintInterface))]
	internal static class HijackedHeadquarters_Instance_ActivatePrintInterface_Patch {
		private static void Prefix() =>
			DetailsReturn.ReselectWhen(() => PrinterceptorScreen.Instance != null && PrinterceptorScreen.Instance.IsScreenActive());
	}
}
