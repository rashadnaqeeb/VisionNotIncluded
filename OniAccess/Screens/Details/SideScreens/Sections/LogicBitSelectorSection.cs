using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using BITS = STRINGS.UI.UISIDESCREENS.LOGICBITSELECTORSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>LogicBitSelectorSideScreen</c> (the Ribbon Reader and Ribbon Writer):
	/// the description of what the building does with the selected bit, with the
	/// signal on its own port, then one line per bit: "Bit 1", "selected" for
	/// the chosen bit, and the bit's signal. Enter on a bit clicks its row.
	///
	/// On this screen the row's MultiToggle state 0 is the selected bit, so the
	/// selection is read from the building. The port's signal is shown only as
	/// the colour of an icon beside the description; it is read from the
	/// building with the same test, and said with the words the rows use.
	/// Signals are not watched while focused: a ribbon can change every tick.
	/// </summary>
	internal sealed class LogicBitSelectorSection: SideScreenSection<LogicBitSelectorSideScreen> {
		protected override void Build(GraphBuilder b, LogicBitSelectorSideScreen screen, GameObject target) {
			// The game shows one of the two, by the building's kind.
			b.Line(screen.readerDescriptionContainer.transform)
				.WithValue(() => Signal(screen.target.GetOutputValue() > 0), live: false);
			b.Line(screen.writerDescriptionContainer.transform)
				.WithValue(() => Signal(screen.target.GetInputValue() > 0), live: false);
			foreach (var entry in screen.toggles_by_int) {
				int bit = entry.Key;
				var refs = entry.Value.GetComponent<HierarchyReferences>();
				var name = refs.GetReference<LocText>("bitName");
				var state = refs.GetReference<LocText>("stateText");
				b.Choice(entry.Value, () => screen.target.GetBitSelection() == bit, () => Spoken.Text(name))
					.WithValue(() => Spoken.Text(state), live: false);
			}
		}

		private static string Signal(bool active) => active ? (string)BITS.STATE_ACTIVE : (string)BITS.STATE_INACTIVE;
	}
}
