using System;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The Printing Pod's choice (<c>ImmigrantScreen</c>): one part per offer,
	/// duplicants and care packages mixed in the order the game shows them,
	/// each ending with Print and Reject All. Reject All opens the game's
	/// confirmation panel, read as a screen of its own over this one.
	///
	/// The game never puts this screen on its screen stack: its <c>OnSpawn</c>
	/// turns <c>activateOnSpawn</c> off before <c>KScreen</c>'s runs, and it
	/// is shown and hidden with <c>Show</c>. Its offer containers are on the
	/// stack (not modal), and they take the game's Escape: outside the panel
	/// it closes the screen without rejecting anything, inside it cancels the
	/// panel (<c>ImmigrantScreen.OnPressBack</c>). So Escape is left to the
	/// game. The game keeps the one live screen in <c>ImmigrantScreen.instance</c>.
	/// </summary>
	internal sealed class PrintingPodScreen: Screen {
		public override string Key => "ImmigrantScreen";

		public override string ScreenName => Spoken.Text(ImmigrantScreen.instance.title);

		public override bool BackGoesToGame => true;

		public override bool IsActive() {
			var view = ImmigrantScreen.instance;
			return view != null && view.isActiveAndEnabled;
		}

		// Just under the game's screens of its own rank: the game sees nothing
		// of this screen, so any dialog it opens meanwhile is over it.
		public override int Layer {
			get {
				var view = ImmigrantScreen.instance;
				return view == null ? Layers.Game : Layers.Game + (int)view.GetSortKey() - 1;
			}
		}

		// The confirmation panel is a part of the game's screen, shown with SetActive.
		public override void OnUpdate() {
			var view = ImmigrantScreen.instance;
			if (view != null && view.rejectConfirmationScreen.activeSelf && ActiveChild == null)
				PushChild(new RejectConfirmation(view));
		}

		public override void Build(GraphBuilder b) {
			var view = ImmigrantScreen.instance;
			if (view == null || view.containers == null) return;
			foreach (var offer in OfferControls.Ordered(view.containers)) {
				b.BeginStop(offer);
				if (offer is CharacterContainer duplicant) {
					if (!CharacterReader.Ready(duplicant)) continue;
					CharacterReader.DeclareName(b, duplicant);
					CharacterReader.DeclareDetails(b, duplicant);
					Choices(b, view, duplicant, duplicant.selectButton, () => duplicant.stats);
				} else if (offer is CarePackageContainer package) {
					if (!CarePackageReader.Ready(package)) continue;
					CarePackageReader.Declare(b, package);
					Choices(b, view, package, package.selectButton, () => package.carePackageInstanceData);
				} else {
					throw new InvalidOperationException("The Printing Pod offers a " + offer.GetType().Name + ", which this screen cannot read");
				}
			}
		}

		// Print and Reject All, at the end of each offer.
		private static void Choices(GraphBuilder b, ImmigrantScreen view, KScreen offer, KToggle select, Func<ITelepadDeliverable> deliverable) {
			var print = GraphNodes.Button(OfferControls.NameOr(view.proceedButton, () => global::STRINGS.UI.IMMIGRANTSCREEN.PROCEEDBUTTON),
				() => Print(view, select, deliverable()));
			print.Target = select;
			b.AddItem(ControlId.Referenced(offer, "print"), print);
			b.Button(view.rejectButton, OfferControls.NameOr(view.rejectButton, () => global::STRINGS.UI.IMMIGRANTSCREEN.REJECTALL),
				id: ControlId.Referenced(offer, "reject")).WithoutTooltip();
		}

		// As the mouse does it: the offer's own select toggle chooses it (a
		// second click would put it back), which lets the game's Print button
		// work, and that button prints the chosen offer.
		private static void Print(ImmigrantScreen view, KToggle select, ITelepadDeliverable offer) {
			if (!view.IsSelected(offer)) Press.Click(select);
			// The game refuses a second choice with its own sound. Its Print button
			// would then print the offer chosen before.
			if (!view.IsSelected(offer)) return;
			Press.Click(view.proceedButton);
		}

		/// <summary>
		/// The game's "Reject All Printables?" panel. Its buttons show no text of
		/// their own; they are named with the game's words for them. It closes
		/// when the game hides the panel: by either button, or by the game's
		/// Escape, which cancels.
		/// </summary>
		private sealed class RejectConfirmation: Screen {
			private readonly ImmigrantScreen _view;

			public RejectConfirmation(ImmigrantScreen view) {
				_view = view;
			}

			public override string Key => "ImmigrantScreen.reject";

			public override string ScreenName => global::STRINGS.UI.IMMIGRANTSCREEN.CONFIRMATIONTITLE;

			public override bool BackGoesToGame => true;

			public override bool IsActive() => _view != null && _view.rejectConfirmationScreen.activeSelf;

			public override void OnUpdate() {
				if (!IsActive()) ParentScreen.RemoveChild(this);
			}

			public override void Build(GraphBuilder b) {
				b.BeginStop("reject");
				b.Button(_view.confirmRejectionBtn, () => global::STRINGS.UI.IMMIGRANTSCREEN.REJECTALL).WithoutTooltip();
				b.Button(_view.cancelRejectionBtn, () => global::STRINGS.UI.CONFIRMDIALOG.CANCEL).WithoutTooltip();
			}
		}
	}
}
