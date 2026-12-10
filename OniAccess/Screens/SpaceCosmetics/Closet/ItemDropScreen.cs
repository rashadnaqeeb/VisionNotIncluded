using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// Claim blueprints (<c>KleiItemDropScreen</c>), opened from the hub. The
	/// game's count of unclaimed blueprints and its message, the revealed
	/// blueprint's rarity, category, name and description once the game shows
	/// them, and its error line; then the game's buttons as the presentation
	/// offers them: Accept (Dismiss when there is nothing to claim) until it has
	/// been pressed, the acknowledge button once a blueprint is revealed, and
	/// the close button. The game fades its buttons in and out, and a faded one
	/// is not offered.
	///
	/// The revealed blueprint is spoken when Klei's server confirms it, not when
	/// the animation fills the labels (<see cref="ItemDropReveal"/>).
	/// </summary>
	internal sealed class ItemDropScreen: GameScreen<KleiItemDropScreen> {
		public ItemDropScreen(KleiItemDropScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.ITEM_DROP;

		protected override void Build(GraphBuilder b, KleiItemDropScreen view) {
			b.BeginStop("drop");
			b.Line(view.unopenedItemCountLabel);
			// The message is hidden while the screen opens, and read from the start.
			var message = view.userMessageLabel;
			b.Line("message", () => Spoken.Text(message));
			b.Line(view.itemRarityLabel);
			b.Line(view.itemCategoryLabel);
			b.Line(view.itemNameLabel);
			b.Line(view.itemDescriptionLabel);
			b.Line(view.errorMessage);

			var state = view.serverRequestState;
			// Accept asks the server once; after that the game fades it out but
			// leaves it in place, and a second press would ask again.
			if (!state.revealRequested && !state.revealConfirmedByServer && ClosetControls.Visible(view.acceptButton))
				b.Button(view.acceptButton);
			if (state.revealConfirmedByServer && !view.giftAcknowledged && ClosetControls.Visible(view.acknowledgeButton))
				b.Button(view.acknowledgeButton);
			ClosetControls.CloseButton(b, view.closeButton);
		}
	}
}
