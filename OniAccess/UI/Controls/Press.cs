using System;
using OniAccess.Util;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// Presses the game's live controls. A press is a real left click sent
	/// through Unity's event system to the control's own pointer handlers
	/// (down, up, click), so everything the game hangs on a click comes along:
	/// its listeners, its sounds, and its refusal when the control is disabled.
	/// A screen never calls the method a control's click would have called.
	///
	/// What each kind of control does with the click:
	/// - <c>KButton</c> plays its own sound on pointer down (its refusal sound
	///   while it is disabled) and runs its listeners on the click only while
	///   it is interactable.
	/// - <c>KToggle</c> flips, plays its sound and runs its listeners on the
	///   click, while it is interactable.
	/// - <c>MultiToggle</c> plays its sound on pointer down and runs
	///   <c>onClick</c> on the click. It has no disabled flag of its own: where
	///   the game refuses, its listener does.
	/// - Anything else that handles a pointer click (the skill widgets, a row
	///   that is not a button) gets the same three events.
	/// </summary>
	public static class Press {
		/// <summary>Send a left click. False when the control is not there to be
		/// clicked (destroyed, or not active in the hierarchy). A control that is
		/// there but disabled still gets the click and refuses it itself, with the
		/// game's own sound.</summary>
		public static bool Click(Component control) => Click(control, PointerEventData.InputButton.Left);

		/// <summary>
		/// Send a click of one mouse button. With <paramref name="keepSelection"/>
		/// the control stays selected afterwards, as it does under the mouse: for
		/// a control that opens a panel which closes itself the moment the control
		/// loses the selection (the priority table's header list). The price is
		/// that Unity sends Enter and the arrow keys to a selected control, so use
		/// it only where the game needs it.
		/// </summary>
		public static bool Click(Component control, PointerEventData.InputButton button, bool keepSelection = false) {
			if (!Shown(control)) return false;
			// A canvas group that takes no input keeps the mouse off everything
			// under it, whatever the control's own flag says: the click is not sent.
			if (!GroupsAllow(control.transform)) {
				Refused();
				return true;
			}
			bool enabled = Enabled(control);
			Send(control, button, 1);
			if (!keepSelection) ClearSelection(UnityEngine.EventSystems.EventSystem.current);
			// A disabled KButton has just played its own refusal. Other controls refuse in silence.
			if (!enabled && control.GetComponent<KButton>() == null) Refused();
			return true;
		}

		/// <summary>A left click that leaves the control selected (see <see cref="Click(Component, PointerEventData.InputButton, bool)"/>).</summary>
		public static bool ClickKeepingSelection(Component control) =>
			Click(control, PointerEventData.InputButton.Left, keepSelection: true);

		/// <summary>
		/// A double click: a first click, then a second that counts as the second
		/// of two, as the mouse sends them. A <c>KButton</c> and a <c>KToggle</c>
		/// run their double-click listeners only on that second click (the vitals
		/// table's select and focus). The first click acts as any single click does.
		/// </summary>
		public static bool DoubleClick(Component control) {
			if (!Click(control)) return false;
			// The first click may have taken the control away.
			if (!Shown(control) || !GroupsAllow(control.transform)) return true;
			Send(control, PointerEventData.InputButton.Left, 2);
			ClearSelection(UnityEngine.EventSystems.EventSystem.current);
			return true;
		}

		// Pointer down, up and click on the control, as one press of the mouse.
		private static void Send(Component control, PointerEventData.InputButton button, int clickCount) {
			var target = control.gameObject;
			var data = Pointer(UnityEngine.EventSystems.EventSystem.current, control, button);
			data.clickCount = clickCount;
			ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler);
			ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
			ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
		}

		/// <summary>Whether the game shows this control: it exists and is active in the hierarchy.</summary>
		public static bool Shown(Component control) => control != null && control.gameObject.activeInHierarchy;

		/// <summary>
		/// Whether a click would do the control's job now: the control's own
		/// flag (a <c>KButton</c>'s <c>isInteractable</c>, a Unity control's
		/// <c>IsInteractable()</c>) and every canvas group above it allow it. A
		/// control with no such flag (a <c>MultiToggle</c>, a clickable row) counts
		/// as enabled.
		/// </summary>
		public static bool Enabled(Component control) {
			if (!GroupsAllow(control.transform)) return false;
			// Unity delivers no pointer event to a switched-off component (the game switches
			// the skills screen's hat button off for a duplicant in storage).
			if (control is Behaviour behaviour && !behaviour.enabled) return false;
			if (control is KButton button) return button.isInteractable;
			if (control is Selectable selectable) return selectable.IsInteractable();
			if (control is KInputField field) return field.field.IsInteractable();
			var onObject = control.GetComponent<KButton>();
			if (onObject != null) return onObject.isInteractable;
			var unity = control.GetComponent<Selectable>();
			return unity == null || unity.IsInteractable();
		}

		// Whether every canvas group above lets input through, as Unity's own
		// controls ask before they act.
		private static bool GroupsAllow(Transform from) {
			for (Transform t = from; t != null; t = t.parent) {
				var group = t.GetComponent<CanvasGroup>();
				if (group == null || !group.enabled) continue;
				if (!group.interactable) return false;
				if (group.ignoreParentGroups) break;
			}
			return true;
		}

		// Pointer down selects a Unity control, and Unity's input module sends
		// Enter and the arrow keys to the selected control later in the same
		// frame: the key that caused this press would flip a toggle back, and the
		// next arrow would move a slider. A text field the click put the caret in
		// keeps its selection.
		private static void ClearSelection(UnityEngine.EventSystems.EventSystem eventSystem) {
			var selected = eventSystem.currentSelectedGameObject;
			if (selected == null) return;
			var field = selected.GetComponent<TMPro.TMP_InputField>();
			if (field != null && field.isFocused) return;
			eventSystem.SetSelectedGameObject(null);
		}

		private static PointerEventData Pointer(UnityEngine.EventSystems.EventSystem eventSystem, Component control, PointerEventData.InputButton button) {
			var target = control.gameObject;
			return new PointerEventData(eventSystem) {
				button = button,
				clickCount = 1,
				position = ScreenPoint(control),
				pointerPress = target,
				rawPointerPress = target,
				pointerClick = target,
				eligibleForClick = true,
				pointerCurrentRaycast = new RaycastResult { gameObject = target },
				pointerPressRaycast = new RaycastResult { gameObject = target },
			};
		}

		/// <summary>The middle of a control on the screen, in pixels: where the
		/// mouse would be to click it.</summary>
		public static Vector2 ScreenPoint(Component control) {
			var rect = control.transform as RectTransform;
			if (rect == null) return RectTransformUtility.WorldToScreenPoint(null, control.transform.position);
			var canvas = control.GetComponentInParent<Canvas>();
			Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
			return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
		}

		/// <summary>
		/// Scroll every list the control is in (a <c>KScrollRect</c> or a plain
		/// Unity one) just far enough that the whole control is inside its window,
		/// as a sighted player would with the wheel before clicking it. A control
		/// taller than its window shows its top.
		/// </summary>
		public static void ScrollIntoView(Component control) {
			var target = control.transform as RectTransform;
			if (target == null) return;
			for (var scroll = control.GetComponentInParent<ScrollRect>(); scroll != null;
				scroll = scroll.transform.parent != null ? scroll.transform.parent.GetComponentInParent<ScrollRect>() : null) {
				if (scroll.content == null || !target.IsChildOf(scroll.content)) continue;
				var window = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
				var item = RectTransformUtility.CalculateRelativeRectTransformBounds(window, target);
				Vector2 shift = Vector2.zero;
				if (scroll.vertical) shift.y = Into(item.min.y, item.max.y, window.rect.yMin, window.rect.yMax, keepMax: true);
				if (scroll.horizontal) shift.x = Into(item.min.x, item.max.x, window.rect.xMin, window.rect.xMax, keepMax: false);
				if (shift == Vector2.zero) continue;
				scroll.StopMovement();
				scroll.content.position += window.TransformVector(shift);
			}
		}

		// How far to move a span so it lies inside a window. One longer than the
		// window shows its start: the top (the larger y), or the left (the smaller x).
		private static float Into(float min, float max, float low, float high, bool keepMax) {
			if (max - min > high - low) return keepMax ? high - max : low - min;
			if (max > high) return high - max;
			return min < low ? low - min : 0f;
		}

		/// <summary>
		/// Take the event system's selection off a text field that is not being
		/// edited, and leave any other selection alone (some of the game's panels
		/// close when theirs is cleared).
		///
		/// Unity's input module sends Enter (submit), Escape (cancel) and the
		/// arrows (move) to the selected object whenever the event system sends
		/// navigation events. A TextMeshPro field that is selected but not being
		/// edited answers submit and cancel by starting an edit on the next frame
		/// (<c>TMP_InputField.OnSubmit</c> and <c>OnCancel</c> set
		/// <c>m_ShouldActivateNextUpdate</c>), and a move by passing the selection
		/// to a neighbour. So a field left selected would take the very Enter that
		/// ended its edit, or the Enter that presses a dialog's OK, and open
		/// itself again. Injected keys do not go through the input module, so no
		/// test with them shows it.
		/// </summary>
		public static void Unselect(TMPro.TMP_InputField field) {
			var system = UnityEngine.EventSystems.EventSystem.current;
			if (system == null || field == null) return;
			if (IsSelected(system.currentSelectedGameObject, field.gameObject)) system.SetSelectedGameObject(null);
		}

		/// <summary>Whether the selection is the field's object, and so is the field's to give up.</summary>
		internal static bool IsSelected(object selected, object field) => selected != null && ReferenceEquals(selected, field);

		/// <summary>The game's sound for a press that is refused.</summary>
		public static void Refused() => Sound("Negative");

		/// <summary>The game's sound for painting a schedule block, pitched by
		/// <paramref name="dragCount"/> as the game pitches it along a drag. The map's ruler
		/// plays it too.</summary>
		internal static void PaintSound(int dragCount) {
			string sound = ScheduleSound("ScheduleMenu_Select");
			if (sound == null) return;
			var instance = SoundEvent.BeginOneShot(sound, SoundListenerController.Instance.transform.GetPosition());
			instance.setParameterByName("Drag_Count", dragCount);
			SoundEvent.EndOneShot(instance);
		}

		// A missing sound is an error: the paint is heard, not seen.
		internal static string ScheduleSound(string name) {
			string sound = GlobalAssets.GetSound(name);
			if (sound == null) Log.Error("The schedule sound " + name + " is missing");
			return sound;
		}

		/// <summary>Play one of the game's interface sounds by its name.</summary>
		internal static void Sound(string name) => PlaySound(name);

		/// <summary>Plays one of the game's interface sounds. Replaced in the offline tests,
		/// where the game's sound lookup would call into Unity's native code.</summary>
		internal static Action<string> PlaySound = name => {
			try {
				KFMOD.PlayUISound(GlobalAssets.GetSound(name));
			} catch (Exception e) {
				// At a slider's or a line review's end and on a refusal the sound is the whole answer.
				Log.Error("The interface sound " + name + " could not be played: " + e);
			}
		};
	}
}
