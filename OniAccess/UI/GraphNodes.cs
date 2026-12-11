using System;
using System.Collections.Generic;
using OniAccess.UI.Graph;

namespace OniAccess.UI {
	/// <summary>
	/// Node factories that know nothing of the game: they assemble <see cref="NodeVtable"/>s with
	/// the shared spoken conventions (the label first, then the value, "selected", "unavailable"
	/// with the game's reason; the role word comes from the control type and the position from
	/// the builder, both only while the verbose interface is on; the tooltip goes between them).
	/// Every behavior is a closure the caller supplies: a screen passes a closure that presses the live control or sets it, and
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
		/// the game's own reason when <paramref name="reason"/> gives one. Live, so a control greying
		/// out under focus says so. A disabled control is still declared: the player hears that it is
		/// there and why it cannot be used. Where the game's reason is the control's tooltip, the
		/// tooltip part says it and no reason is passed here.</summary>
		public static NodeAnnouncement DisabledPart(Func<bool> enabled, Func<string> reason = null)
			=> new NodeAnnouncement(() => enabled == null || enabled() ? null : Unavailable(reason),
				live: true, kind: AnnouncementKinds.Enabled);

		/// <summary>"unavailable", with the reason after it when there is one.</summary>
		public static string Unavailable(Func<string> reason = null) {
			string why = reason?.Invoke();
			return string.IsNullOrEmpty(why) ? (string)STRINGS.ONIACCESS.FABRICATOR.UNAVAILABLE
				: STRINGS.ONIACCESS.FABRICATOR.UNAVAILABLE + ", " + why;
		}

		/// <summary>The selected-state part: "selected" when selected, silent otherwise. Live, so a
		/// selection moving under focus says so.</summary>
		public static NodeAnnouncement SelectedPart(Func<bool> selected)
			=> new NodeAnnouncement(() => selected != null && selected() ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null,
				live: true, kind: AnnouncementKinds.Selected);

		/// <summary>The control's tooltip, spoken with it, after its value and state. The announcer
		/// leaves it out when it only repeats what the line has already said.</summary>
		public static NodeAnnouncement TooltipPart(Func<string> tooltip)
			=> new NodeAnnouncement(tooltip, kind: AnnouncementKinds.Tooltip);

		/// <summary>Give a node a tooltip, in place of the one it has (a node over a live control
		/// reads that control's own tooltip unless told otherwise).</summary>
		public static NodeVtable WithTooltip(this NodeVtable node, Func<string> tooltip) {
			var parts = new List<NodeAnnouncement>(node.Announcements ?? new NodeAnnouncement[0]);
			parts.RemoveAll(p => p.Kind == AnnouncementKinds.Tooltip);
			if (tooltip != null) parts.Add(TooltipPart(tooltip));
			node.Announcements = parts;
			return node;
		}

		/// <summary>Take a node's tooltip away: for a control whose tooltip only says what its
		/// screen already says elsewhere.</summary>
		public static NodeVtable WithoutTooltip(this NodeVtable node) => node.WithTooltip(null);

		/// <summary>Make a node's label live: a change of it while focused is spoken, as a value's
		/// is. For a line whose name is its state (a button the game relabels by itself, a row
		/// whose text is what it reports). A label is not live by default.</summary>
		public static NodeVtable LiveLabel(this NodeVtable node) {
			var parts = new List<NodeAnnouncement>(node.Announcements ?? new NodeAnnouncement[0]);
			for (int i = 0; i < parts.Count; i++)
				if (parts[i].Kind == AnnouncementKinds.Label && !parts[i].Live)
					parts[i] = new NodeAnnouncement(parts[i].Text, live: true, kind: AnnouncementKinds.Label);
			node.Announcements = parts;
			return node;
		}

		/// <summary>Add a value to a node that has none of its own: a button that shows a count,
		/// a row whose second text is its state. Spoken after the label, and live unless
		/// <paramref name="live"/> is false (a value the screen announces itself when it changes).</summary>
		public static NodeVtable WithValue(this NodeVtable node, Func<string> value, bool live = true) {
			var parts = new List<NodeAnnouncement>(node.Announcements ?? new NodeAnnouncement[0]);
			int at = parts.FindIndex(p => p.Kind != AnnouncementKinds.Label);
			parts.Insert(at < 0 ? parts.Count : at, ValuePart(value, live));
			node.Announcements = parts;
			return node;
		}

		/// <summary>What one of the screen's own keys does on this node. <paramref name="actionKey"/>
		/// is the id the key was registered under; the key's handler calls
		/// <see cref="Navigation.RunKey"/> with the same id, and the focused node's entry runs.
		/// <paramref name="state"/> is spoken at once after it (the new state: "pinned").</summary>
		public static NodeVtable On(this NodeVtable node, string actionKey, System.Action handler, Func<string> state = null) {
			if (node.KeyActions == null) node.KeyActions = new Dictionary<string, KeyAction>();
			node.KeyActions[actionKey] = new KeyAction { Run = handler, State = state };
			return node;
		}

		/// <summary>Speak <paramref name="answer"/> after a press of the node, as the answer to the
		/// key, unless the node has an answer of its own (a control's refusal).</summary>
		public static NodeVtable Answer(this NodeVtable node, Func<string> answer) {
			var own = node.StateText;
			node.StateText = () => own?.Invoke() ?? answer();
			return node;
		}

		/// <summary>Enter runs <paramref name="act"/>, and what it returns is spoken as the key's
		/// answer (null for nothing).</summary>
		public static NodeVtable OnEnter(this NodeVtable node, Func<string> act) {
			string answer = null;
			node.OnActivate = () => answer = act();
			node.StateText = () => answer;
			return node;
		}

		/// <summary>A plain read-only text line (a body paragraph, a status line).</summary>
		public static NodeVtable Text(Func<string> text) => new NodeVtable {
			ControlType = ControlTypes.Text,
			Announcements = new[] { LabelPart(text) },
		};

		/// <summary>A read-only condition line, its state first ("met, Has astronaut"): a state that
		/// changes while focused is spoken, and type-ahead finds the line by its text.</summary>
		public static NodeVtable Condition(Func<string> text, Func<string> state) => new NodeVtable {
			ControlType = ControlTypes.Text,
			Announcements = new[] {
				// A label part, as the control type's order puts every value after the label.
				new NodeAnnouncement(state, live: true, kind: AnnouncementKinds.Label),
				LabelPart(text),
			},
			SearchText = text,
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
		/// button too, so the game's own refusal and its sound come along, and "unavailable" is
		/// said again; pass <paramref name="pressWhenDisabled"/> false for a button whose click
		/// must not be sent while it is disabled.</summary>
		public static NodeVtable Button(Func<string> label, System.Action activate, Func<bool> enabled = null,
			Func<string> disabledReason = null, bool pressWhenDisabled = true) {
			bool refused = false; // whether the last press found the button disabled
			return new NodeVtable {
				ControlType = ControlTypes.Button,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					DisabledPart(enabled, disabledReason),
				},
				SearchText = label,
				StateText = () => refused ? Unavailable(disabledReason) : null,
				OnActivate = () => {
					refused = enabled != null && !enabled();
					if (refused && !pressWhenDisabled) return;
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
			return Switch(label, value, onToggle, enabled, disabledReason, announceOnActivate);
		}

		/// <summary>A switch whose state is words of its own ("label, state[, unavailable][, toggle]"):
		/// a control with more states than on and off. Enter runs <paramref name="onToggle"/> and
		/// the new state is spoken at once, unless <paramref name="announceOnActivate"/> is false.</summary>
		public static NodeVtable Switch(Func<string> label, Func<string> state, System.Action onToggle,
			Func<bool> enabled = null, Func<string> disabledReason = null, bool announceOnActivate = true) {
			bool refused = false;
			return new NodeVtable {
				ControlType = ControlTypes.Toggle,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					// Live as well as spoken after Enter: the navigator rebaselines the live watch
					// after it has spoken the new value, so it is not said twice.
					ValuePart(state),
					DisabledPart(enabled, disabledReason),
				},
				SearchText = label,
				StateText = () => refused ? Unavailable(disabledReason) : announceOnActivate ? state?.Invoke() : null,
				OnActivate = () => {
					refused = enabled != null && !enabled();
					onToggle?.Invoke();
				},
			};
		}

		/// <summary>A number the player changes ("label, value[, unavailable][, slider]"). Right and
		/// Left call <paramref name="adjust"/> with +1 or -1 and one of four step sizes, before any
		/// navigation, so a slider is never a table cell. <paramref name="adjust"/> answers whether
		/// the value moved: the value is spoken after a step that moved it, and a step that did not
		/// (the slider at its end, where the boundary sound has said so) says nothing. A value with
		/// fewer step sizes wraps its handler with <see cref="Adjust.OneSize"/>.</summary>
		public static NodeVtable Slider(Func<string> label, Func<string> value, Func<int, AdjustStep, bool> adjust,
			Func<bool> enabled = null, Func<string> disabledReason = null) {
			bool moved = true; // whether the last step changed the value
			return new NodeVtable {
				ControlType = ControlTypes.Slider,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					ValuePart(value),
					DisabledPart(enabled, disabledReason),
				},
				SearchText = label,
				// Spoken after each step, so a held key reads the value as it goes. A step at the
				// end of the range says nothing: the game's boundary sound is the answer.
				StateText = () => enabled != null && !enabled() ? Unavailable(disabledReason) : moved ? value?.Invoke() : null,
				// A disabled control gets the step too: its handler refuses it with the game's sound.
				OnAdjust = (sign, step) => moved = adjust == null || adjust(sign, step),
				// Enter reads the value again (its state line is the value).
				OnActivate = () => moved = true,
			};
		}

		/// <summary>A choice among a few options, stepped through in place ("label, option[,
		/// unavailable][, picker]"): Right and Left call <paramref name="step"/> with +1 or -1,
		/// which picks the next or the previous option, and the option is spoken. Enter is
		/// Right.</summary>
		public static NodeVtable Picker(Func<string> label, Func<string> value, Action<int> step,
			Func<bool> enabled = null, Func<string> disabledReason = null) {
			return new NodeVtable {
				ControlType = ControlTypes.ComboBox,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					ValuePart(value),
					DisabledPart(enabled, disabledReason),
				},
				SearchText = label,
				StateText = () => enabled != null && !enabled() ? Unavailable(disabledReason) : value?.Invoke(),
				OnAdjust = Adjust.OneSize(sign => step?.Invoke(sign)),
				// Enter goes to the next option.
				OnActivate = () => step?.Invoke(1),
			};
		}

		/// <summary>A text field ("[label, ]text[, unavailable]"): Enter runs
		/// <paramref name="edit"/>, which starts typing in the live field.</summary>
		public static NodeVtable TextField(Func<string> label, Func<string> text, System.Action edit,
			Func<bool> enabled = null, Func<string> disabledReason = null) {
			bool refused = false;
			return new NodeVtable {
				ControlType = ControlTypes.TextField,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					ValuePart(text),
					DisabledPart(enabled, disabledReason),
				},
				SearchText = label,
				StateText = () => refused ? Unavailable(disabledReason) : null,
				OnActivate = () => {
					refused = enabled != null && !enabled();
					edit?.Invoke();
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
		/// of options, or says "unavailable" while the dropdown is disabled. The value part is
		/// live, so coming back from the list with a new pick says it.</summary>
		public static NodeVtable Dropdown(Func<string> label, Func<string> value, System.Action openList,
			Func<bool> enabled = null, Func<string> disabledReason = null) {
			bool refused = false;
			return new NodeVtable {
				ControlType = ControlTypes.ComboBox,
				Announcements = new List<NodeAnnouncement> {
					LabelPart(label),
					ValuePart(value),
					DisabledPart(enabled, disabledReason),
				},
				SearchText = label,
				StateText = () => refused ? Unavailable(disabledReason) : null,
				OnActivate = () => {
					refused = enabled != null && !enabled();
					if (refused) return;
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
		/// <paramref name="searchInside"/> and <see cref="NodeVtable.FoundByName"/> for
		/// <paramref name="foundByName"/>.</summary>
		public static NodeVtable Group(Func<string> label, bool searchInside = false, bool foundByName = false) => new NodeVtable {
			ControlType = ControlTypes.Group,
			Announcements = new[] { LabelPart(label) },
			SearchText = label,
			SearchInside = searchInside,
			FoundByName = foundByName,
			// The type's role word says "submenu", in its place before the tooltip; the announcer
			// must not add it again at the end.
			SpeaksOwnSubmenu = true,
		};
	}
}
