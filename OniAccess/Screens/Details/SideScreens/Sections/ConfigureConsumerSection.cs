using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ConfigureConsumerSideScreen</c> (the Spice Grinder): one picker, "Select
	/// spice", whose value is the spice the game names under the rows (or its "No
	/// recipe selected"); Left and Right click the previous or the next spice's
	/// row, going round. Then the chosen spice's description as the game shows
	/// it.
	///
	/// The game's title is the generic "Configure Building", so the picker has a
	/// name of its own. Each row's label and toggle are separate references, and
	/// a row stands for the setting at the same index. The game fills its
	/// settings from the first grinder it is shown for; every grinder offers the
	/// same static list (<c>SpiceGrinder.SettingOptions</c>), so the rows hold for
	/// all of them.
	/// </summary>
	internal sealed class ConfigureConsumerSection: SideScreenSection<ConfigureConsumerSideScreen> {
		protected override void Build(GraphBuilder b, ConfigureConsumerSideScreen screen, GameObject target) {
			var toggles = new Component[screen.settingToggles.Count];
			for (int i = 0; i < toggles.Length; i++) toggles[i] = screen.settingToggles[i].GetReference<MultiToggle>("Toggle");
			b.Picker(() => STRINGS.ONIACCESS.SIDESCREENS.SELECT_SPICE, toggles, () => Chosen(screen),
				value: () => Spoken.Text(screen.selectedOptionNameLabel));
			b.Line(screen.descriptor);
		}

		// The index of the chosen setting, or -1 when none is.
		private static int Chosen(ConfigureConsumerSideScreen screen) {
			var selected = screen.targetProducer.GetSelectedOption();
			for (int i = 0; i < screen.settingToggles.Count; i++)
				if (screen.settings[i] == selected) return i;
			return -1;
		}
	}
}
