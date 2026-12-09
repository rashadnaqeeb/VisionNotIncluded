using System;
using System.Collections.Generic;
using OniAccess.UI.Graph;

namespace OniAccess.UI {
	/// <summary>
	/// Node factories that know nothing of the game: they assemble <see cref="NodeVtable"/>s with
	/// the shared spoken conventions (the label first, then the value, "selected", "unavailable"
	/// with the game's reason; the role word comes from the control type and the position from
	/// the builder, both only while the verbose interface is on; the tooltip goes between them). Every behavior is a closure
	/// the caller supplies: a screen passes a closure that presses the live control or sets it, and
	/// reads labels and values live. The factories for the game's own controls build on these.
	///
	/// Texts are passed through as the game gives them. The speech layer strips rich text.
	/// </summary>
	public static class GraphNodes {
		/// <summary>The label part (always first in the standard order).</summary>
		public static NodeAnnouncement LabelPart(Func<string> label)
			=> new NodeAnnouncement(label, kind: AnnouncementKinds.Label);

		/// <summary>A value part ("on", "12", the current option). Live by default, so a value that
		/// changes while focused is spoken.</summary>
		public static NodeAnnouncement ValuePart(Func<string> value, bool live = true)
			=> new NodeAnnouncement(value, live: live, kind: AnnouncementKinds.Value);

		/// <summary>The disabled-state part: silent while enabled, "unavailable" otherwise, followed by
		/// the game's own reason when <paramref name="reason"/> gives one (the tooltip of a greyed
		/// button). Live, so a control greying out under focus says so. A disabled control is still
		/// declared: the player hears that it is there and why it cannot be used.</summary>
		public static NodeAnnouncement DisabledPart(Func<bool> enabled, Func<string> reason = null)
			=> new NodeAnnouncement(() => {
				if (enabled == null || enabled()) return null;
				string why = reason?.Invoke();
				return string.IsNullOrEmpty(why) ? (string)STRINGS.ONIACCESS.FABRICATOR.UNAVAILABLE
					: STRINGS.ONIACCESS.FABRICATOR.UNAVAILABLE + ", " + why;
			}, live: true, kind: AnnouncementKinds.Enabled);

		/// <summary>The selected-state part: "selected" when selected, silent otherwise. Live, so a
		/// selection moving under focus says so.</summary>
		public static NodeAnnouncement SelectedPart(Func<bool> selected)
			=> new NodeAnnouncement(() => selected != null && selected() ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null,
				live: true, kind: AnnouncementKinds.Selected);

		/// <summary>The control's tooltip, spoken with it, after its value and state. The announcer
		/// leaves it out when it only repeats what the line has already said.</summary>
		public static NodeAnnouncement TooltipPart(Func<string> tooltip)
			=> new NodeAnnouncement(tooltip, kind: AnnouncementKinds.Tooltip);

		/// <summary>Add a tooltip to a node a factory made.</summary>
		public static NodeVtable WithTooltip(this NodeVtable node, Func<string> tooltip) {
			if (tooltip == null) return node;
			node.Announcements = new List<NodeAnnouncement>(node.Announcements) { TooltipPart(tooltip) };
			return node;
		}

		/// <summary>A plain read-only text line (a body paragraph, a status line).</summary>
		public static NodeVtable Text(Func<string> text) => new NodeVtable {
			ControlType = ControlTypes.Text,
			Announcements = new[] { LabelPart(text) },
		};

		/// <summary>A heading line ("text[, heading]").</summary>
		public static NodeVtable Heading(Func<string> text) => new NodeVtable {
			ControlType = ControlTypes.Text,
			Announcements = new List<NodeAnnouncement> {
				LabelPart(text),
				new NodeAnnouncement(() => STRINGS.ONIACCESS.VERBOSE.ROLE_HEADING, kind: AnnouncementKinds.Role),
			},
			SearchText = text,
		};

		/// <summary>A push button: "label[, unavailable, reason][, button]". Enter runs
		/// <paramref name="activate"/>, which presses the live control. It runs for a disabled
		/// button too, so the game's own refusal and its sound come along; pass
		/// <paramref name="pressWhenDisabled"/> false for a button whose click must not be sent
		/// while it is disabled.</summary>
		public static NodeVtable Button(Func<string> label, System.Action activate, Func<bool> enabled = null,
			Func<string> disabledReason = null, bool pressWhenDisabled = true) {
			return new NodeVtable {
				ControlType = ControlTypes.Button,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					DisabledPart(enabled, disabledReason),
				},
				SearchText = label,
				OnActivate = () => {
					if (!pressWhenDisabled && enabled != null && !enabled()) return;
					activate?.Invoke();
				},
			};
		}

		/// <summary>A switch over any boolean ("label, on or off[, unavailable][, toggle]"). Enter flips
		/// it through <paramref name="onToggle"/> and the new value is spoken at once; for a switch
		/// whose effect settles later in the game, pass <paramref name="announceOnActivate"/> false
		/// and the live value part speaks the settled state.</summary>
		public static NodeVtable Toggle(Func<string> label, Func<bool> isChecked, System.Action onToggle,
			Func<bool> enabled = null, Func<string> disabledReason = null, bool announceOnActivate = true) {
			Func<string> value = () => isChecked != null && isChecked()
				? (string)STRINGS.ONIACCESS.STATES.ON : (string)STRINGS.ONIACCESS.STATES.OFF;
			return new NodeVtable {
				ControlType = ControlTypes.Toggle,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					// Live as well as spoken after Enter: the navigator rebaselines the live watch
					// after it has spoken the new value, so it is not said twice.
					ValuePart(value),
					DisabledPart(enabled, disabledReason),
				},
				SearchText = label,
				StateText = announceOnActivate ? value : null,
				OnActivate = () => onToggle?.Invoke(),
			};
		}

		/// <summary>A number the player changes ("label, value[, unavailable][, slider]"). Right and
		/// Left call <paramref name="adjust"/> with +1 or -1 and one of four step sizes, before any
		/// navigation, so a slider is never a table cell. The value is spoken after each step. A
		/// value with fewer step sizes wraps its handler with <see cref="Adjust.OneSize"/> or
		/// <see cref="Adjust.TwoSizes"/>.</summary>
		public static NodeVtable Slider(Func<string> label, Func<string> value, Action<int, AdjustStep> adjust,
			Func<bool> enabled = null, Func<string> disabledReason = null) {
			return new NodeVtable {
				ControlType = ControlTypes.Slider,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					ValuePart(value),
					DisabledPart(enabled, disabledReason),
				},
				SearchText = label,
				StateText = value, // spoken after each step, so a held key reads the value as it goes
				OnAdjust = (sign, step) => {
					if (enabled != null && !enabled()) return;
					adjust?.Invoke(sign, step);
				},
			};
		}

		/// <summary>One option of a single-select group ("label[, selected][, radio button]"): a
		/// dropdown's option, a choice in a list. Enter selects it.</summary>
		public static NodeVtable ChoiceOption(Func<string> label, Func<bool> selected, System.Action select) {
			return new NodeVtable {
				ControlType = ControlTypes.RadioButton,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					SelectedPart(selected),
				},
				SearchText = label,
				OnActivate = () => select?.Invoke(),
			};
		}

		/// <summary>A dropdown ("label, current option[, unavailable][, picker]"): Enter opens the list
		/// of options (usually <see cref="Screens.ChoiceSubmenuScreen.Open"/>). The value part is
		/// live, so coming back from the list with a new pick says it.</summary>
		public static NodeVtable Dropdown(Func<string> label, Func<string> value, System.Action openList,
			Func<bool> enabled = null, Func<string> disabledReason = null) {
			return new NodeVtable {
				ControlType = ControlTypes.ComboBox,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					ValuePart(value),
					DisabledPart(enabled, disabledReason),
				},
				SearchText = label,
				OnActivate = () => {
					if (enabled != null && !enabled()) return;
					openList?.Invoke();
				},
			};
		}

		/// <summary>A tab ("label[, selected][, tab]"): Enter selects it and says "selected" at once.</summary>
		public static NodeVtable Tab(Func<string> label, Func<bool> selected, System.Action select) {
			return new NodeVtable {
				ControlType = ControlTypes.Tab,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					SelectedPart(selected),
				},
				SearchText = label,
				StateText = () => selected != null && selected() ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null,
				OnActivate = () => select?.Invoke(),
			};
		}

		/// <summary>A group header: a line that leads into the lines declared between
		/// <see cref="GraphBuilder.BeginGroup"/> and <see cref="GraphBuilder.EndGroup"/>. Enter and
		/// Right go in, Left comes back out. See <see cref="NodeVtable.SearchInside"/> for
		/// <paramref name="searchInside"/>.</summary>
		public static NodeVtable Group(Func<string> label, bool searchInside = false) => new NodeVtable {
			ControlType = ControlTypes.Group,
			Announcements = new[] { LabelPart(label) },
			SearchText = label,
			SearchInside = searchInside,
			// The type's role word says "submenu", in its place before the tooltip; the announcer
			// must not add it again at the end.
			SpeaksOwnExpansion = true,
		};
	}
}
