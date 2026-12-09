using System.Text;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Common.Options {
	/// <summary>
	/// The credits: one line per team, "Team: member, member", then Close. The
	/// teams are the game's own (<c>teamContainers</c>, one heading object per
	/// credits file, in the order the game added them), and a team's members are
	/// the entries the game put under its heading, in the order it shuffled them
	/// into.
	/// </summary>
	public sealed class CreditsReader: GameScreen<CreditsScreen> {
		public CreditsReader(CreditsScreen view) : base(view) { }

		// The screen has no title field.
		public override string ScreenName => STRINGS.UI.FRONTEND.OPTIONS_SCREEN.CREDITS;

		protected override void Build(GraphBuilder b, CreditsScreen view) {
			b.BeginStop("credits");
			foreach (var team in view.teamContainers.Values) {
				var heading = team;
				b.AddItem(ControlId.ForObject(heading), GraphNodes.Text(() => TeamLine(heading)));
			}
			// The button may be a picture only: then it is named by the game's word for closing.
			b.Button(view.CloseButton, () => {
				string text = Spoken.Texts(view.CloseButton);
				return Spoken.IsBlank(text) ? (string)STRINGS.UI.TOOLTIPS.CLOSETOOLTIP : text;
			});
		}

		private static string TeamLine(GameObject heading) {
			var line = new StringBuilder(Spoken.Text(heading.GetComponent<LocText>()));
			bool first = true;
			var entries = heading.transform;
			for (int i = 0; i < entries.childCount; i++) {
				var entry = entries.GetChild(i);
				if (!entry.gameObject.activeSelf) continue;
				// Each entry the game adds is a text; anything else under the heading is decoration.
				var name = entry.GetComponent<LocText>();
				if (name == null) continue;
				line.Append(first ? ": " : ", ").Append(Spoken.Text(name));
				first = false;
			}
			return line.ToString();
		}
	}
}
