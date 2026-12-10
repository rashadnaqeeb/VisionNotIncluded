using OniAccess.UI.Graph;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// Sets the game's live value controls through the control itself, so the
	/// game's own listeners fire as they do for the mouse and the keyboard. A
	/// screen never writes the setting behind the control. Each method answers
	/// whether the value changed, so the caller can say when it did not.
	/// </summary>
	public static class Set {
		// The four step sizes, smallest first: no modifier, Shift, Ctrl,
		// Ctrl+Shift. A whole-number slider steps by these amounts; any other
		// slider by these parts of its range.
		private static readonly float[] WholeSteps = { 1f, 10f, 100f, 1000f };
		private static readonly float[] RangeParts = { 0.01f, 0.1f, 0.25f, 0.5f };

		/// <summary>How far one step of this size moves a slider.</summary>
		public static float StepSize(Slider slider, AdjustStep step) =>
			StepSize(slider.wholeNumbers, slider.maxValue - slider.minValue, step);

		/// <summary>How far one step of this size moves a value counted in whole units: 1, 10,
		/// 100, 1000.</summary>
		public static float WholeStep(AdjustStep step) => WholeSteps[(int)step];

		internal static float StepSize(bool wholeNumbers, float range, AdjustStep step) =>
			wholeNumbers ? WholeSteps[(int)step] : range * RangeParts[(int)step];

		/// <summary>Move a slider one step up (<paramref name="sign"/> 1) or down (-1).</summary>
		public static bool SliderStep(Slider slider, int sign, AdjustStep step) =>
			Slider(slider, slider.value + sign * StepSize(slider, step));

		/// <summary>
		/// Set a slider's value, clamped to its range. The slider tells its value
		/// listeners itself. The slider is then sent the move event the keyboard
		/// would send, with no direction: a <c>KSlider</c> answers it with
		/// <c>onMove</c>, which is the only thing many of the game's screens apply
		/// a value from. Setting the value alone does not. This stands in for
		/// <c>KSlider.OnMove</c> as the arrow keys reach it.
		///
		/// The sound is the game's slider sound for where the step ended
		/// (<see cref="SliderSound"/>): its low or high boundary sound at an end,
		/// on the step that arrives there and on every step that pushes against
		/// it, and its move sound otherwise. The slider's own sound for the move
		/// event is kept quiet for that one event: it marks an end only on the
		/// second push.
		///
		/// A slider the game has disabled is left alone, with the refusal sound.
		/// </summary>
		public static bool Slider(Slider slider, float value) {
			if (!Press.Enabled(slider)) {
				Press.Refused();
				return false;
			}
			float before = slider.value;
			slider.value = Mathf.Clamp(value, slider.minValue, slider.maxValue);
			var moved = new AxisEventData(UnityEngine.EventSystems.EventSystem.current) { moveDir = MoveDirection.None };
			var own = slider as KSlider;
			bool ownSounds = own != null && own.playSounds;
			if (own != null) own.playSounds = false;
			try {
				ExecuteEvents.Execute(slider.gameObject, moved, ExecuteEvents.moveHandler);
			} finally {
				if (own != null) own.playSounds = ownSounds;
			}
			Press.Sound(SliderSound(slider.value, slider.minValue, slider.maxValue, value > before ? 1 : value < before ? -1 : 0));
			return slider.value != before;
		}

		/// <summary>The game's sound for a slider step that ended at
		/// <paramref name="value"/>: the low boundary at the minimum going down,
		/// the high boundary at the maximum going up, else the move sound.</summary>
		internal static string SliderSound(float value, float min, float max, int sign) =>
			value <= min && sign < 0 ? "Slider_Boundary_Low"
			: value >= max && sign > 0 ? "Slider_Boundary_High"
			: "Slider_Move";

		/// <summary>
		/// Let go of a slider's handle, for a slider whose value the game applies
		/// only then (<c>KSlider.onReleaseHandle</c> and nothing else: the
		/// interface scale). The slider is sent the mouse button coming up over
		/// it: <c>KSlider.OnPointerUp</c> plays the slider's end sound and raises
		/// <c>onReleaseHandle</c>, as the game's own scroll wheel step does after
		/// <c>onMove</c>. No pointer down goes before it, which would move the
		/// handle to where the pointer is.
		/// </summary>
		public static void SliderRelease(Slider slider) {
			var data = new PointerEventData(UnityEngine.EventSystems.EventSystem.current) {
				button = PointerEventData.InputButton.Left,
				position = Press.ScreenPoint(slider),
			};
			ExecuteEvents.Execute(slider.gameObject, data, ExecuteEvents.pointerUpHandler);
			// On the release the slider shows its handle's tooltip as if the mouse
			// were still over it. It is not: take it off again.
			if (slider.handleRect != null)
				ExecuteEvents.Execute(slider.handleRect.gameObject, data, ExecuteEvents.pointerExitHandler);
		}

		/// <summary>Pick the next (<paramref name="sign"/> 1) or the previous (-1)
		/// option of a Unity dropdown, going round at the ends. The dropdown tells
		/// its listeners itself; a listener that refuses the pick puts the old
		/// value back, which the live value then shows.</summary>
		public static bool DropdownStep(Dropdown dropdown, int sign) {
			int count = dropdown.options.Count;
			return count > 0 && Dropdown(dropdown, ((dropdown.value + sign) % count + count) % count);
		}

		/// <summary>Pick a Unity dropdown's option by its place in the list.</summary>
		public static bool Dropdown(Dropdown dropdown, int index) {
			if (!Press.Enabled(dropdown)) {
				Press.Refused();
				return false;
			}
			int before = dropdown.value;
			dropdown.value = index;
			dropdown.RefreshShownValue();
			return dropdown.value != before;
		}

		/// <summary>The same for a TextMeshPro dropdown.</summary>
		public static bool DropdownStep(TMPro.TMP_Dropdown dropdown, int sign) {
			int count = dropdown.options.Count;
			return count > 0 && Dropdown(dropdown, ((dropdown.value + sign) % count + count) % count);
		}

		/// <summary>Pick a TextMeshPro dropdown's option by its place in the list.</summary>
		public static bool Dropdown(TMPro.TMP_Dropdown dropdown, int index) {
			if (!Press.Enabled(dropdown)) {
				Press.Refused();
				return false;
			}
			int before = dropdown.value;
			dropdown.value = index;
			dropdown.RefreshShownValue();
			return dropdown.value != before;
		}

		/// <summary>
		/// Write a text field's text and end the edit, as typing it and pressing
		/// Enter does: the field tells its value listeners and then its end-of-edit
		/// listeners, which is what the game's screens act on. For typing by the
		/// player use <see cref="TextEdit"/>.
		/// </summary>
		public static bool Text(KInputTextField field, string text) {
			if (!Press.Enabled(field)) {
				Press.Refused();
				return false;
			}
			field.text = text ?? "";
			field.onEndEdit.Invoke(field.text);
			return true;
		}
	}
}
