using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using ALARM = STRINGS.UI.UISIDESCREENS.LOGICALARMSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>AlarmSideScreen</c> (the Automated Notifier): the name and tooltip
	/// fields, the notification type as one option per type, and the pause and
	/// zoom toggles, named by the game's labels beside them.
	///
	/// The type buttons are pictures whose only text is their tooltip; the
	/// chosen type is the notifier's, since on this screen state 0 is the chosen
	/// button. A new notifier's type is none of the three, so none is selected.
	/// The pause and zoom toggles' <c>isOn</c> is never set; the game shows the
	/// state only with check marks, so it is read from the notifier.
	/// </summary>
	internal sealed class AlarmSection: SideScreenSection<AlarmSideScreen> {
		protected override void Build(GraphBuilder b, AlarmSideScreen screen, GameObject target) {
			b.TextField(screen.nameInputField, () => ALARM.NAME);
			b.TextField(screen.tooltipInputField, () => ALARM.TOOLTIP);
			b.PushContext(ALARM.TYPE);
			foreach (var type in screen.validTypes) {
				var shown = type;
				b.Choice(screen.toggles_by_type[shown], () => screen.targetAlarm.notificationType == shown, () => TypeName(shown));
			}
			b.PopContext();
			b.Toggle(screen.pauseToggle, () => screen.targetAlarm.pauseOnNotify, () => ALARM.PAUSE);
			b.Toggle(screen.zoomToggle, () => screen.targetAlarm.zoomOnNotify, () => ALARM.ZOOM);
		}

		// The tooltip the game gives each type button.
		private static string TypeName(NotificationType type) {
			switch (type) {
				case NotificationType.Bad: return ALARM.TOOLTIPS.BAD;
				case NotificationType.Neutral: return ALARM.TOOLTIPS.NEUTRAL;
				case NotificationType.DuplicantThreatening: return ALARM.TOOLTIPS.DUPLICANT_THREATENING;
				default: throw new System.ArgumentException("The notifier screen has no type button for " + type);
			}
		}
	}
}
