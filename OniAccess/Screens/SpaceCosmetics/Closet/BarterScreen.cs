using HarmonyLib;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The barter dialog (<c>BarterConfirmationScreen</c>), which the inventory's
	/// buy and sell buttons open. Its name is the game's header; then the
	/// blueprint, what the barter does, its cost, and the game's confirm and
	/// cancel buttons. Confirm sends the barter to Klei's server, and the game
	/// shows its waiting line, where focus goes; when the server answers, the
	/// game's result is spoken, header first, and focus goes to it.
	/// </summary>
	internal sealed class BarterScreen: GameScreen<BarterConfirmationScreen> {
		public BarterScreen(BarterConfirmationScreen view) : base(view) { }

		public override string ScreenName => Spoken.Text(View.panelHeaderLabel);

		protected override void Build(GraphBuilder b, BarterConfirmationScreen view) {
			b.BeginStop("barter");
			b.Line(view.itemLabel);
			b.Line(view.transactionDescriptionLabel);
			b.Line(view.largeCostLabel);
			var confirm = view.confirmButton;
			b.Add(confirm, () => {
				var node = ControlNodes.Button(confirm);
				node.OnActivate = () => {
					Press.Click(confirm);
					Navigation.FocusNode(ControlNodes.Id(view.resultLabel), byKey: true);
				};
				return node;
			});
			b.Button(view.cancelButton);
			b.Line(view.resultLabel);
			b.Line(view.mainResultLabel);
			b.Line(view.resultFilamentLabel);
			ClosetControls.CloseButton(b, view.closeButton);
		}

		/// <summary>The game's own result, as it shows it: its header ("Transaction
		/// Complete" or "Incomplete"), the result line with the reason on a failure,
		/// and the filaments a sale brought.</summary>
		internal static string Result(BarterConfirmationScreen view) {
			var parts = new System.Collections.Generic.List<string>();
			foreach (var label in new[] { view.panelHeaderLabel, view.mainResultLabel, view.resultFilamentLabel }) {
				string text = Spoken.Text(label);
				if (!Spoken.IsBlank(text)) parts.Add(text);
			}
			return string.Join(", ", parts);
		}

		/// <summary>Focus goes to the game's result when the server has answered,
		/// if the player is still in this dialog.</summary>
		internal static void FocusResult(BarterConfirmationScreen view) {
			if (ScreenManager.Focused is BarterScreen screen && screen.View == view)
				Navigation.FocusNode(ControlNodes.Id(view.mainResultLabel), quiet: true);
		}
	}

	// The server's answer to a barter arrives a while after the player's
	// confirm; the game shows it here, and nothing else marks the moment.
	[HarmonyPatch(typeof(BarterConfirmationScreen), nameof(BarterConfirmationScreen.ShowResultPanel))]
	internal static class BarterConfirmationScreen_ShowResultPanel_Patch {
		private static void Postfix(BarterConfirmationScreen __instance) =>
			ClosetSpeech.Later(() => BarterScreen.Result(__instance), () => BarterScreen.FocusResult(__instance));
	}
}
