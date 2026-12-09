using System;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OniAccess.Screens.Common.Options {
	/// <summary>
	/// The one control of the options screens the shared nodes do not serve: a
	/// slider whose positions the game counts in whole units.
	/// </summary>
	internal static class OptionsControls {
		// No modifier, Shift, Ctrl, Ctrl+Shift: the amounts a whole-number slider steps by.
		private static readonly float[] WholeSteps = { 1f, 10f, 100f, 1000f };

		/// <summary>
		/// A slider the game reads in whole units (its listener floors the value,
		/// or shows it as a whole percent), whatever the slider's own
		/// <c>wholeNumbers</c> flag says: every step lands on a whole number, so
		/// no step is swallowed by the rounding. The step starts from the whole
		/// number the slider is on, with the allowance <c>KSlider.OnScroll</c>
		/// makes for a value the game wrote back a hair under it.
		///
		/// <paramref name="appliesOnRelease"/> is for a slider whose value the
		/// game applies only when the mouse lets go of the handle
		/// (<c>KSlider.onReleaseHandle</c>): the release is sent after each step
		/// that changed the value, as the scroll wheel does.
		/// </summary>
		public static NodeVtable WholeSlider(this GraphBuilder b, Slider slider, Func<string> label, Func<string> value, bool appliesOnRelease = false)
			=> b.Add(slider, () => GraphNodes.Slider(label, value,
				(sign, step) => {
					bool changed = Set.Slider(slider, Mathf.Floor(slider.value + 0.001f) + sign * WholeSteps[(int)step]);
					if (changed && appliesOnRelease) Release(slider);
				},
				() => Press.Enabled(slider)).WithTooltip(() => Spoken.Tooltip(slider)));

		// The mouse button coming up over the slider: KSlider.OnPointerUp plays the
		// slider's end sound and raises onReleaseHandle. Neither a value change
		// nor the keyboard's move event does. No pointer down goes before it: that
		// would move the handle to where the pointer is.
		private static void Release(Slider slider) {
			var data = new PointerEventData(UnityEngine.EventSystems.EventSystem.current) {
				button = PointerEventData.InputButton.Left,
				position = Press.ScreenPoint(slider),
			};
			ExecuteEvents.Execute(slider.gameObject, data, ExecuteEvents.pointerUpHandler);
			// On the release the slider shows its handle's tooltip as if the mouse
			// were still over it. The mouse is not: take it off again.
			if (slider.handleRect != null)
				ExecuteEvents.Execute(slider.handleRect.gameObject, data, ExecuteEvents.pointerExitHandler);
		}
	}
}
