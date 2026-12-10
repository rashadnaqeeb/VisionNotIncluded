using OniAccess.UI;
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
			var node = GraphNodes.Picker(() => STRINGS.ONIACCESS.SIDESCREENS.SELECT_SPICE,
				() => Spoken.Text(screen.selectedOptionNameLabel),
				sign => {
					int next = Step(Chosen(screen), sign, screen.settingToggles.Count);
					Press.Click(screen.settingToggles[next].GetReference<MultiToggle>("Toggle"));
				});
			node.Target = screen.consumptionSettingToggleContainer;
			b.AddItem(ControlNodes.Id(screen.consumptionSettingToggleContainer), node);
			b.Line(screen.descriptor);
		}

		// The index of the chosen setting, or -1 when none is.
		private static int Chosen(ConfigureConsumerSideScreen screen) {
			var selected = screen.targetProducer.GetSelectedOption();
			for (int i = 0; i < screen.settingToggles.Count; i++)
				if (screen.settings[i] == selected) return i;
			return -1;
		}

		/// <summary>The option a step of <paramref name="sign"/> lands on from
		/// <paramref name="current"/> among <paramref name="count"/>, going round.
		/// With nothing chosen, Right lands on the first and Left on the last.</summary>
		internal static int Step(int current, int sign, int count) {
			if (current < 0) return sign > 0 ? 0 : count - 1;
			return ((current + sign) % count + count) % count;
		}
	}
}
