using OniAccess.Screens.Details;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// <c>PrinterceptorSideScreen</c> (the Hijacked Headquarters): while its access code is not
	/// entered, the game's locked line; then its stored charges and data banks, the button that
	/// intercepts a charge and the one that opens the choice of blueprint, each with the game's
	/// tooltip, which says why it is unavailable.
	/// </summary>
	internal sealed class PrinterceptorSection: SideScreenSection<PrinterceptorSideScreen> {
		protected override void Build(GraphBuilder b, PrinterceptorSideScreen screen, GameObject target) {
			b.Line(screen.lockedSection.transform);
			b.Line(screen.interceptStateLabel);
			b.Line(screen.databankCountLabel);
			b.Button(screen.interceptButton);
			b.Button(screen.printButton);
		}
	}
}
