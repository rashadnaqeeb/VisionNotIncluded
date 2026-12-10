using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The main menu, in three parts on Tab: the game's buttons, the DLC logos,
	/// and the news boxes. The Resume button comes first while there is a save
	/// to resume; it shows the colony and its cycle beside its name.
	/// </summary>
	public sealed class MainMenuScreen: GameScreen<MainMenu> {
		public MainMenuScreen(MainMenu view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.MAIN_MENU;

		protected override void Build(GraphBuilder b, MainMenu view) {
			b.BeginStop("buttons");
			b.Button(view.Button_ResumeGame);
			var parent = view.buttonParent.transform;
			for (int i = 0; i < parent.childCount; i++) {
				var button = parent.GetChild(i).GetComponent<KButton>();
				if (button == null || button == view.Button_ResumeGame) continue;
				b.Button(button);
			}

			b.BeginStop("dlc");
			b.PushContext(STRINGS.ONIACCESS.PANELS.DLC);
			foreach (var logo in DlcLogos(view))
				Dlc(b, logo.Key, logo.Value);
			b.PopContext();

			b.BeginStop("news");
			b.PushContext(STRINGS.ONIACCESS.PANELS.NEWS);
			int before = b.NodeCount;
			News(b, view.motd.boxA);
			News(b, view.motd.boxB);
			News(b, view.motd.boxC);
			// The boxes come from Klei's server some time after the menu opens, or not at all.
			if (b.NodeCount == before) b.Line("news.none", () => STRINGS.ONIACCESS.PANELS.NO_NEWS);
			b.PopContext();
		}

		/// <summary>
		/// Each DLC with the logo the game shows for it, Spaced Out first, then
		/// the other packs in the game's order. The game keeps only the Spaced Out
		/// logo as a field; it makes the others into <c>logoGroup</c> in
		/// <c>DLC_PACKS</c> order, skipping cosmetic packs, and may then reverse
		/// the group (<c>MainMenu.BuildDlcLogoWidgets</c>).
		/// </summary>
		private static List<KeyValuePair<string, HierarchyReferences>> DlcLogos(MainMenu view) {
			var logos = new List<KeyValuePair<string, HierarchyReferences>> {
				new KeyValuePair<string, HierarchyReferences>(DlcManager.EXPANSION1_ID, view.logoDLC1),
			};
			var made = new List<HierarchyReferences>();
			var group = view.logoGroup.transform;
			for (int i = 0; i < group.childCount; i++) {
				var logo = group.GetChild(i).GetComponent<HierarchyReferences>();
				if (logo != null && logo != view.logoDLC1) made.Add(logo);
			}
			if (view.reverseDlcLogoOrder) made.Reverse();
			int n = 0;
			foreach (var pack in DlcManager.DLC_PACKS.Values) {
				if (pack.isCosmetic) continue;
				if (n < made.Count) logos.Add(new KeyValuePair<string, HierarchyReferences>(pack.id, made[n]));
				n++;
			}
			if (n != made.Count) Log.Warn("MainMenuScreen: " + made.Count + " DLC logos for " + n + " packs; the names may be paired wrongly");
			return logos;
		}

		// "Name, status". Enter clicks the logo: the Spaced Out logo asks to turn
		// the expansion on or off when it is owned, and every other logo opens
		// the pack's store page.
		private static void Dlc(GraphBuilder b, string dlcId, HierarchyReferences logo) {
			var toggle = logo.GetReference<MultiToggle>("multitoggle");
			var tooltip = logo.GetReference<ToolTip>("tooltip");
			if (!Press.Shown(logo)) return;
			b.AddItem(ControlId.Referenced(logo, "dlc:" + dlcId), ControlNodes.Button(toggle, () => DlcManager.GetDlcTitleNoFormatting(dlcId))
				.WithValue(() => Status(dlcId))
				.WithTooltip(() => Spoken.Tooltip(tooltip)));
		}

		// The mod's own three words, as players have always heard them. The
		// game's status label (MainMenu.GetDLCStatusString) speaks of buying and
		// wishlisting instead, and its tooltip, which follows, says the rest.
		private static string Status(string dlcId) {
			if (DlcManager.IsContentSubscribed(dlcId)) return STRINGS.ONIACCESS.DLC.ACTIVE;
			if (DlcManager.IsContentOwned(dlcId)) return STRINGS.ONIACCESS.DLC.OWNED_NOT_ACTIVE;
			return STRINGS.ONIACCESS.DLC.NOT_OWNED;
		}

		// One news box: "header. body". Enter presses the box's own button, which
		// opens the story in the browser.
		private static void News(GraphBuilder b, MotdBox box) {
			if (!Press.Shown(box) || Spoken.IsBlank(Spoken.Text(box.headerLabel))) return;
			// The button covers the box and shows nothing of its own.
			b.AddItem(ControlId.Referenced(box, "news:" + box.name), ControlNodes.Button(box.urlOpener.triggerButton, () => {
				string header = Spoken.Text(box.headerLabel);
				if (!Press.Shown(box.imageLabel)) return header;
				string body = Spoken.Text(box.imageLabel);
				return Spoken.IsBlank(body) ? header : header + ". " + body;
			}));
		}
	}
}
