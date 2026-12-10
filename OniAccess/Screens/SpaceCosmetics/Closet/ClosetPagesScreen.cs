using System;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The supply closet's pages: the game's <c>LockerNavigator</c>, which holds
	/// the inventory, the wardrobe, the outfit designer, the Duplicants browser
	/// and the overjoyed response designer, and shows one at a time, the top of
	/// its history. Four of the five are not the game's screens at all (they are
	/// shown by switching them on), and the inventory is a modal screen of its
	/// own under the navigator in the game's order, so one screen over the
	/// navigator reads whichever page is on top. Its subject is that page: when
	/// the game moves to another page the screen starts afresh with the page's
	/// name.
	///
	/// Escape is the navigator's own: it goes back one page, or asks first where
	/// the page has unsaved changes, with the game's own dialogs.
	/// </summary>
	internal sealed class ClosetPagesScreen: GameScreen<LockerNavigator> {
		public ClosetPagesScreen(LockerNavigator view) : base(view) { }

		private static GameObject Page(LockerNavigator view) {
			var history = view.navigationHistory;
			return history.Count == 0 ? null : history[history.Count - 1].screen;
		}

		protected override bool Shown(LockerNavigator view) => Page(view) != null;

		// The designer's search results stay with their slot.
		public override bool SearchGroupsByRoot => Page(View) == View.outfitDesignerScreen;

		// The list a page's details belong to, on the pages that have both.
		private string ListStop {
			get {
				var page = Page(View);
				if (page == View.kleiInventoryScreen) return "gallery";
				if (page == View.outfitBrowserScreen) return "outfits";
				if (page == View.duplicantCatalogueScreen) return "duplicants";
				return null;
			}
		}

		// Escape on a page's details goes back to its list, on the entry the details are of;
		// anywhere else it is the navigator's own, which leaves the page.
		public override bool BackGoesToGame =>
			base.BackGoesToGame && !(ListStop != null && Equals(Navigation.FocusedStop, "details"));

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => Navigation.FocusStop(ListStop, byKey: true));
		}

		protected override object Subject(LockerNavigator view) => Page(view);

		public override string ScreenName {
			get {
				var page = Page(View);
				if (page == View.kleiInventoryScreen) return STRINGS.ONIACCESS.HANDLERS.INVENTORY;
				if (page == View.outfitBrowserScreen) return STRINGS.ONIACCESS.HANDLERS.WARDROBE;
				if (page == View.outfitDesignerScreen) return STRINGS.ONIACCESS.HANDLERS.OUTFIT_DESIGNER;
				if (page == View.duplicantCatalogueScreen) return STRINGS.ONIACCESS.HANDLERS.DUPLICANT_BROWSER;
				if (page == View.joyResponseDesignerScreen) return STRINGS.ONIACCESS.HANDLERS.JOY_RESPONSE_DESIGNER;
				return null;
			}
		}

		// The page showing when a screen over this one (a dialog of the page) took
		// the focus. A reference to the live object, kept only to notice a change.
		private GameObject _pageWhenCovered;

		public override void OnUnfocus() {
			base.OnUnfocus();
			_pageWhenCovered = Page(View);
		}

		/// <summary>
		/// Every frame, from the area: a dialog of a page can close the page as it
		/// closes itself (the designer's "discard changes"). Then the screen starts
		/// afresh before the focus comes back to it, so it says the new page's name
		/// and line, not the old page's focused line.
		/// </summary>
		internal static void Tick() {
			foreach (var screen in ScreenManager.Stack) {
				if (!(screen is ClosetPagesScreen pages) || pages._pageWhenCovered == null) continue;
				if (ScreenManager.Focused == pages) continue;
				if (ReferenceEquals(Page(pages.View), pages._pageWhenCovered)) continue;
				pages._pageWhenCovered = null;
				ScreenManager.Restart(pages);
			}
		}

		public override void OnFocus() {
			_pageWhenCovered = null;
			base.OnFocus();
			// Typed letters are type-ahead's, not the game's search fields'.
			var page = Page(View);
			if (page == View.kleiInventoryScreen)
				page.GetComponent<KleiInventoryScreen>().searchField.DeactivateInputField();
			else if (page == View.outfitBrowserScreen)
				page.GetComponent<OutfitBrowserScreen>().categoriesAndSearchBar.searchTextField.DeactivateInputField();
		}

		protected override void Build(GraphBuilder b, LockerNavigator view) {
			var page = Page(view);
			if (page == view.kleiInventoryScreen) InventoryPage.Build(b, page.GetComponent<KleiInventoryScreen>());
			else if (page == view.outfitBrowserScreen) WardrobePage.Build(b, page.GetComponent<OutfitBrowserScreen>());
			else if (page == view.outfitDesignerScreen) DesignerPage.Build(b, page.GetComponent<OutfitDesignerScreen>());
			else if (page == view.duplicantCatalogueScreen) DuplicantsPage.Build(b, page.GetComponent<MinionBrowserScreen>());
			else if (page == view.joyResponseDesignerScreen) JoyResponsePage.Build(b, page.GetComponent<JoyResponseDesignerScreen>());
			else throw new InvalidOperationException("The supply closet shows a page the mod does not know: " + page.name);
		}
	}

	/// <summary>
	/// The inventory page is one of the game's modal screens, under the
	/// navigator in the game's order. It is read by <see cref="ClosetPagesScreen"/>;
	/// this screen is never shown, and is registered so the inventory does not
	/// count as a modal screen nothing reads, which would set the screens under
	/// it aside.
	/// </summary>
	internal sealed class InventoryUnderPagesScreen: GameScreen<KleiInventoryScreen> {
		public InventoryUnderPagesScreen(KleiInventoryScreen view) : base(view) { }

		protected override bool Shown(KleiInventoryScreen view) => false;

		protected override void Build(GraphBuilder b, KleiInventoryScreen view) { }
	}
}
