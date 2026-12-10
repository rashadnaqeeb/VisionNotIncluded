using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The supply closet's hub (<c>LockerMenuScreen</c>), opened from the main
	/// menu. The game's four buttons, each with the description the game shows
	/// while the mouse is over it, and its close button. Above them, while the
	/// game shows its no-connection icon, the icon's own words.
	///
	/// The hub stays active under the pages it opens (<c>LockerNavigator</c>),
	/// which sit above it.
	/// </summary>
	internal sealed class ClosetHubScreen: GameScreen<LockerMenuScreen> {
		public ClosetHubScreen(LockerMenuScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.SUPPLY_CLOSET;

		protected override void Build(GraphBuilder b, LockerMenuScreen view) {
			b.BeginStop("hub");
			var offline = view.noConnectionIcon;
			if (offline.activeInHierarchy)
				b.Line("offline", () => {
					string tip = Spoken.Tooltip(offline.transform);
					return Spoken.IsBlank(tip) ? (string)STRINGS.ONIACCESS.SUPPLY_CLOSET.OFFLINE : tip;
				});
			b.Button(view.buttonInventory).WithTooltip(() => STRINGS.UI.LOCKER_MENU.BUTTON_INVENTORY_DESCRIPTION);
			b.Button(view.buttonDuplicants).WithTooltip(() => STRINGS.UI.LOCKER_MENU.BUTTON_DUPLICANTS_DESCRIPTION);
			// sic: the game's field is named "Broswer".
			b.Button(view.buttonOutfitBroswer).WithTooltip(() => STRINGS.UI.LOCKER_MENU.BUTTON_OUTFITS_DESCRIPTION);
			// The game's claim button does nothing while there is nothing to claim
			// (its state 1), and shows that only by its colour and its description.
			var claim = view.buttonClaimItems;
			b.Button(claim, () => claim.CurrentState == 0)
				.WithTooltip(() => claim.CurrentState == 0
					? (string)STRINGS.UI.LOCKER_MENU.BUTTON_CLAIM_DESCRIPTION
					: (string)STRINGS.UI.LOCKER_MENU.BUTTON_CLAIM_NONE_DESCRIPTION);
			ClosetControls.CloseButton(b, view.closeButton);
		}
	}
}
