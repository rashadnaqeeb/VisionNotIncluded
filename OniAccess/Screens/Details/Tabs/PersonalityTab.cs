using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The Bio tab: the six panels of the game's <c>MinionPersonalityPanel</c>,
	/// in the order the game stacks them, each a section of text rows. The bio
	/// section ends with the mod's description of the duplicant's looks, which
	/// the game shows only as a portrait.
	/// </summary>
	internal sealed class PersonalityTab: MainTab {
		protected override string GameId => "PERSONALITY";

		public override string Name => global::STRINGS.UI.DETAILTABS.PERSONALITY.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) {
			var panel = Panel<MinionPersonalityPanel>(view);
			if (PanelLines.Begin(w, panel.bioPanel)) {
				PanelLines.LabelRows(w, panel.bioPanel);
				Appearance(w, target.GetComponent<MinionIdentity>());
			}
			PanelLines.Labels(w, panel.traitsPanel);
			PanelLines.Labels(w, panel.attributesPanel);
			PanelLines.Labels(w, panel.resumePanel);
			PanelLines.Labels(w, panel.amenitiesPanel);
			PanelLines.Labels(w, panel.equipmentPanel);
		}

		private static void Appearance(TabWriter w, MinionIdentity duplicant) {
			if (AppearanceDescriptions.ForPersonality(duplicant) == null) return;
			w.Text(DetailsIds.For(duplicant, "appearance"), () => string.Format(STRINGS.ONIACCESS.INFO.DUPE_DESCRIPTION,
				AppearanceDescriptions.ForPersonality(duplicant)));
		}
	}
}
