using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using COUNTER = STRINGS.UI.UISIDESCREENS.COUNTER_SIDE_SCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>CounterSideScreen</c> (the Signal Counter): the current count with the
	/// maximum after it, as the screen shows them side by side; the maximum,
	/// stepped with the game's up and down buttons; its number field; Advanced
	/// Mode; the reset button.
	///
	/// The up and down buttons wrap: up from 10 is 1, down from 1 is 10. The
	/// advanced mode toggle's <c>isOn</c> is never set; the game shows the state
	/// only with a check mark, so it is read from the counter.
	/// </summary>
	internal sealed class CounterSection: SideScreenSection<CounterSideScreen> {
		protected override void Build(GraphBuilder b, CounterSideScreen screen, GameObject target) {
			// "3 of " (or "3 % " in advanced mode), then the maximum's field.
			b.Add(screen.currentCount, () => {
				var node = GraphNodes.Text(() => Spoken.Text(screen.currentCount).TrimEnd() + " " + screen.maxCountInput.field.text);
				node.Target = screen.currentCount;
				return node;
			});
			b.Add(screen.incrementMaxButton, () => MaxCount(screen));
			b.NumberField(screen.maxCountInput, () => COUNTER.DESCRIPTION);
			// The toggle is a check box with no text; the game's name for it is beside it.
			b.Toggle(screen.advancedModeToggle, () => screen.targetLogicCounter.advancedMode, () => COUNTER.ADVANCED_MODE);
			b.Button(screen.resetButton);
			// Its handler in the game is empty. Declared only while the game shows it.
			b.Button(screen.incrementModeButton);
		}

		// The game's up and down buttons as one value: Right clicks up, Left clicks
		// down. The label is the game's text before the maximum.
		private static NodeVtable MaxCount(CounterSideScreen screen) {
			var node = GraphNodes.Slider(() => COUNTER.DESCRIPTION,
				() => screen.targetLogicCounter.maxCount.ToString(),
				Adjust.OneSize(sign => Press.Click(sign > 0 ? screen.incrementMaxButton : screen.decrementMaxButton)),
				() => Press.Enabled(screen.incrementMaxButton));
			node.Target = screen.incrementMaxButton;
			return node;
		}
	}
}
