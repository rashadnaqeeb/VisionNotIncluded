using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The pause menu: the game's buttons, with the button that copies the
	/// world's coordinates right after Resume, then the coordinates themselves
	/// and the save's DLC badges. The coordinates are also said with the
	/// screen's name, as the player has always heard them on opening.
	///
	/// The game keeps its buttons as data (<c>buttons</c>, each with its text,
	/// its tooltip and the live button made from it) and makes both the entries
	/// and the button objects anew each time it shows the menu, so a line's
	/// identity is the entry's text, with the entry as its reference.
	/// </summary>
	public sealed class PauseMenuScreen: GameScreen<PauseScreen> {
		public PauseMenuScreen(PauseScreen view) : base(view) { }

		public override string ScreenName => Spoken.Text(View.title) + ", " + Spoken.Text(View.worldSeed);

		protected override void Build(GraphBuilder b, PauseScreen view) {
			b.BeginStop("buttons");
			bool copyDeclared = false;
			foreach (var info in view.buttons) {
				var entry = info;
				if (!Press.Shown(entry.uibutton)) continue; // not made yet, or hidden
				b.AddItem(ControlId.Referenced(entry, "button:" + entry.text),
					ControlNodes.Button(entry.uibutton, () => entry.text).WithTooltip(() => entry.toolTip));
				if (!copyDeclared) {
					CopyButton(b, view);
					copyDeclared = true;
				}
			}
			if (!copyDeclared) CopyButton(b, view);
			// "Coordinates: ...", with the game's tooltip on what each part of them means.
			b.Line(view.worldSeed).WithTooltip(() => Spoken.Tooltip(view.worldSeed));
			DlcBadges(b, view);
		}

		// The button beside the coordinates that copies them. It shows only a
		// picture; its name is the first line of the game's tooltip for it ("Copy
		// Coordinates to clipboard"), and the rest of the tooltip follows. The
		// game says nothing when it has copied, so the line answers Enter with
		// "Copied".
		private static void CopyButton(GraphBuilder b, PauseScreen view) {
			b.Button(view.clipboard.button, () => ((string)global::STRINGS.UI.FRONTEND.PAUSE_SCREEN.WORLD_SEED_COPY_TOOLTIP).Split('\n')[0])
				.StateText = () => STRINGS.ONIACCESS.TEXT_EDIT.COPIED;
		}

		// The DLC badges beside the coordinates: one per pack, saying whether this
		// save has its content. A pack the player owns but this save lacks can be
		// added from here; the game asks first.
		private static void DlcBadges(GraphBuilder b, PauseScreen view) {
			Badge(b, DlcManager.EXPANSION1_ID, view.dlc1ActivationButton);
			foreach (KeyValuePair<string, UnityEngine.GameObject> badge in view.dlcActivationButtons)
				Badge(b, badge.Key, badge.Value.GetComponent<MultiToggle>());
		}

		private static void Badge(GraphBuilder b, string dlcId, MultiToggle toggle) {
			b.Button(toggle, () => DlcManager.GetDlcTitleNoFormatting(dlcId),
				id: ControlId.Referenced(toggle, "dlc:" + dlcId));
		}
	}
}
