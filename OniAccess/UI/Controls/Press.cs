using UnityEngine;
using UnityEngine.EventSystems;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// Presses the game's live controls. A press is a real left click sent
	/// through Unity's event system to the control's own pointer handlers
	/// (down, up, click), so everything the game hangs on a click comes along:
	/// its listeners, its sounds, and its refusal when the control is disabled.
	/// It works for anything that handles pointer clicks: <c>KButton</c>,
	/// <c>KToggle</c>, <c>MultiToggle</c> and plain Unity controls. A screen
	/// never calls the method a control's click would have called.
	///
	/// The controls thread extends this file: right clicks and modified clicks,
	/// held buttons, and the set helpers for sliders, dropdowns and text fields.
	/// </summary>
	public static class Press {
		/// <summary>Send a left click. False when the control is not there to be
		/// clicked (destroyed, or not active in the hierarchy). A control that is
		/// there but disabled still gets the click and refuses it itself, with the
		/// game's own sound where it has one.</summary>
		public static bool Click(Component control) {
			if (control == null || !control.gameObject.activeInHierarchy) return false;
			var target = control.gameObject;
			var data = new PointerEventData(UnityEngine.EventSystems.EventSystem.current) {
				button = PointerEventData.InputButton.Left,
				clickCount = 1,
				position = RectTransformUtility.WorldToScreenPoint(null, control.transform.position),
			};
			ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler);
			ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
			ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
			return true;
		}

		/// <summary>Whether the game shows this control: it exists and is active in the hierarchy.</summary>
		public static bool Shown(Component control) => control != null && control.gameObject.activeInHierarchy;
	}
}
