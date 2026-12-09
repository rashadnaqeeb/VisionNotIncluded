using System;
using System.Collections.Generic;
using OniAccess.UI.Graph;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// The game's blueprint picker (<c>FacadeSelectionPanel</c>), which the
	/// build menu, the rocket module screen and the details screen's blueprint
	/// tab all host, for a building's skins and for a duplicant's outfits.
	///
	/// <c>b.FacadePanel(panel)</c> declares, from the live panel:
	/// - One line per blueprint toggle the game shows, in the game's order, the
	///   default first: "Pastel Pink Wallpaper, selected", then the rest of the
	///   toggle's tooltip (the description and the collection it is from).
	///   Enter clicks the toggle and the game selects the blueprint.
	/// - The panel's button that opens the supply closet (for outfits, the
	///   outfit editor), while the game shows it. It is only a picture, so it is
	///   named by its tooltip.
	///
	/// The game makes a toggle only for a blueprint the player owns, so no line
	/// says locked or owned. A toggle the panel's search filter hides is left
	/// out. The search field itself, and any title, belong to the screen that
	/// hosts the panel (<c>ProductInfoScreen</c>, <c>CosmeticsPanel</c>).
	///
	/// The method opens no Tab stop and no group: the caller calls
	/// <c>b.BeginStop</c> or <c>b.BeginGroup</c> first.
	/// </summary>
	public static class FacadePanelNodes {
		/// <summary>The whole panel (see the class comment). Nothing while the
		/// game hides the panel.</summary>
		public static void FacadePanel(this GraphBuilder b, FacadeSelectionPanel panel) {
			if (!Press.Shown(panel)) return;

			var toggles = new List<FacadeSelectionPanel.FacadeToggle>();
			foreach (var facade in panel.activeFacadeToggles.Values)
				if (Press.Shown(facade.multiToggle)) toggles.Add(facade);
			// The game orders the toggles by moving them among their siblings.
			toggles.Sort((x, y) => x.gameObject.transform.GetSiblingIndex().CompareTo(y.gameObject.transform.GetSiblingIndex()));
			foreach (var facade in toggles)
				b.AddItem(ControlNodes.Id(facade.multiToggle), Facade(panel, facade.id, facade.multiToggle));

			b.Button(panel.getMoreButton);
		}

		/// <summary>
		/// One blueprint toggle: "name[, selected]", then the toggle's tooltip.
		/// The toggle is only a picture; the game puts the blueprint's name on
		/// the first line of its tooltip, for a skin, an outfit and the default
		/// alike. The selected one is the panel's own selection, which the game
		/// sets the toggles' pictures from. Enter clicks the toggle.
		/// </summary>
		public static NodeVtable Facade(FacadeSelectionPanel panel, string facadeId, MultiToggle toggle) =>
			ControlNodes.Choice(toggle, () => panel.SelectedFacade == facadeId, () => Title(toggle));

		// The first line of the tooltip the game gave the toggle.
		private static string Title(MultiToggle toggle) {
			string text = toggle.GetComponent<ToolTip>().GetMultiString(0);
			int lineEnd = text.IndexOf('\n');
			return lineEnd < 0 ? text : text.Substring(0, lineEnd);
		}
	}
}
