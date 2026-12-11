using System;
using OniAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// Nodes over the game's live controls, one factory per kind of control.
	/// What a node says is read from its control at speaking time: the label is
	/// the text the game shows inside the control (pass <c>label</c> where the
	/// game shows the name elsewhere), the value and state are the control's
	/// own, and the tooltip is the control's own, cleaned for speech and left
	/// out where it only repeats the line. A disabled control is still a node:
	/// it says "unavailable", its tooltip gives the game's reason where the game
	/// has one, and a press on it is sent anyway, so the game's own refusal
	/// sound is heard. Every press and every change goes through
	/// <see cref="Press"/> and <see cref="Set"/>.
	///
	/// A screen usually writes one line per control with the builder's methods
	/// (<see cref="GraphBuilderControls"/>), which add the node under the
	/// control's own identity; the factories here are for a node that needs
	/// another identity, or that goes in a table.
	///
	/// Each factory returns the node, to be adjusted in the same line:
	/// <c>.WithTooltip(...)</c>, <c>.WithoutTooltip()</c>, <c>.WithValue(...)</c>,
	/// <c>.On(key, handler)</c>.
	/// </summary>
	public static class ControlNodes {
		/// <summary>The identity of a node that stands for one control.</summary>
		public static ControlId Id(Component control) => ControlId.ForObject(control.gameObject);

		/// <summary>One text as the game shows it (see <see cref="Spoken.Text"/>).</summary>
		public static string Read(LocText text) => Spoken.Text(text);

		/// <summary>The texts the game shows under one object, joined with commas
		/// (see <see cref="Spoken.Texts"/>).</summary>
		public static string Text(Component root) => Spoken.Texts(root);

		/// <summary>
		/// A control's name as the game shows it: the text inside it; for a
		/// control that is only a picture, its tooltip; else what
		/// <paramref name="fallback"/> reads (a word of the game's for what the
		/// control does, "Close"). Null when none of the three says anything.
		/// </summary>
		public static string NameOf(Component control, Func<string> fallback = null) {
			string text = Spoken.Texts(control);
			if (!Spoken.IsBlank(text)) return text;
			string tip = Spoken.Tooltip(control);
			if (!Spoken.IsBlank(tip)) return tip;
			return fallback?.Invoke();
		}

		/// <summary>The text a control shows, or what <paramref name="fallback"/> reads where it
		/// shows none (a picture). The tooltip is not asked: see <see cref="NameOf"/> for that.</summary>
		public static Func<string> TextOr(Component control, Func<string> fallback) => () => {
			string text = Spoken.Texts(control);
			return Spoken.IsBlank(text) ? fallback() : text;
		};

		// A control's name where the screen gives none.
		private static Func<string> NameFor(Component control, Func<string> label) =>
			label ?? (() => NameOf(control));

		// What every node over a control gets: the control's tooltip, and the
		// control as the place on screen the node stands for.
		private static NodeVtable WithOwnTooltip(this NodeVtable node, Component control) {
			node.Target = control;
			return node.WithTooltip(() => Spoken.Tooltip(control));
		}

		/// <summary>
		/// A button over anything a left click presses: a <c>KButton</c>, a
		/// <c>MultiToggle</c> the game uses as a button, a Unity button, or a
		/// control that only handles pointer clicks (a skill widget, a row).
		/// Enter clicks it. <paramref name="disabledReason"/> is for a reason the
		/// game shows somewhere other than the control's tooltip.
		/// </summary>
		public static NodeVtable Button(Component control, Func<string> label = null, Func<string> disabledReason = null) =>
			GraphNodes.Button(NameFor(control, label), () => Press.Click(control), () => Press.Enabled(control), disabledReason)
				.WithOwnTooltip(control);

		/// <summary>A button for a control whose enabled state the game keeps
		/// somewhere other than on the control (a row the game greys out by
		/// colour alone): <paramref name="enabled"/> reads it.</summary>
		public static NodeVtable Button(Component control, Func<bool> enabled, Func<string> label = null, Func<string> disabledReason = null) =>
			GraphNodes.Button(NameFor(control, label), () => Press.Click(control), enabled, disabledReason)
				.WithOwnTooltip(control);

		/// <summary>
		/// A switch over a <c>KToggle</c>: "label, on" or "label, off", read from
		/// what the game shows (<see cref="Spoken.IsOn"/>). Enter clicks it and the
		/// new state is spoken. Where the game changes the state a frame or more
		/// after the click, pass <paramref name="settlesLater"/>: the state is then
		/// spoken when it changes, not straight after the click, when it would
		/// still be the old one.
		/// </summary>
		public static NodeVtable Toggle(KToggle toggle, Func<string> label = null, bool settlesLater = false) =>
			GraphNodes.Toggle(NameFor(toggle, label), () => Spoken.IsOn(toggle), () => Press.Click(toggle),
				() => Press.Enabled(toggle), announceOnActivate: !settlesLater).WithOwnTooltip(toggle);

		/// <summary>
		/// A switch over a <c>MultiToggle</c> the game uses as a check box, with
		/// up to four states, said in words as the game shows them
		/// (<see cref="Spoken.MultiToggleState"/>): off, on and mixed, or off,
		/// selected and disabled. Enter clicks it.
		/// </summary>
		public static NodeVtable Toggle(MultiToggle toggle, Func<string> label = null, bool settlesLater = false) =>
			GraphNodes.Switch(NameFor(toggle, label), () => Spoken.MultiToggleState(toggle), () => Press.Click(toggle),
				announceOnActivate: !settlesLater).WithOwnTooltip(toggle);

		/// <summary>
		/// A switch over a control whose state the game shows some other way: a
		/// button with a check mark beside it, a <c>MultiToggle</c> whose states
		/// are not on and off. <paramref name="isOn"/> reads the state the game
		/// shows. Enter clicks the control.
		/// </summary>
		public static NodeVtable Toggle(Component control, Func<bool> isOn, Func<string> label = null, bool settlesLater = false) =>
			GraphNodes.Toggle(NameFor(control, label), isOn, () => Press.Click(control),
				() => Press.Enabled(control), announceOnActivate: !settlesLater).WithOwnTooltip(control);

		/// <summary>A tab over a live control ("label[, selected]"). Enter clicks it.</summary>
		public static NodeVtable Tab(Component control, Func<bool> selected, Func<string> label = null) =>
			GraphNodes.Tab(NameFor(control, label), selected, () => Press.Click(control)).WithOwnTooltip(control);

		/// <summary>One of several options of which one is chosen, over the
		/// control that chooses it ("label[, selected]"). Enter clicks it.</summary>
		public static NodeVtable Choice(Component control, Func<bool> selected, Func<string> label = null) {
			var node = GraphNodes.ChoiceOption(NameFor(control, label), selected, () => Press.Click(control));
			node.StateText = () => selected() ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null;
			return node.WithOwnTooltip(control);
		}

		/// <summary>
		/// Make a line one that landing selects, with no Enter (<see cref="NodeVtable.Choose"/>):
		/// landing presses <paramref name="control"/> unless <paramref name="selected"/> says the
		/// game has it selected. For a line whose selection only changes what another part of the
		/// screen shows. Enter on the line goes into that part: <paramref name="enter"/> moves the
		/// focus there. It answers with the line it lands on and not with "selected".
		/// </summary>
		public static NodeVtable SelectsOnLanding(this NodeVtable node, Component control, Func<bool> selected, System.Action enter) {
			node.Chosen = selected;
			node.Choose = () => Press.Shown(control) && Press.Enabled(control) && Press.Click(control);
			node.OnActivate = enter;
			node.StateText = null;
			return node;
		}

		/// <summary>
		/// A slider over a <c>KSlider</c> or a Unity slider: "label, value". Left
		/// and Right move it, with Shift, Ctrl and Ctrl+Shift for the three larger
		/// steps (<see cref="Set.StepSize"/>), and the value is spoken after each
		/// step. <paramref name="value"/> reads the value as the game shows it (the
		/// text beside the slider, or the game's own format for the setting);
		/// without it the slider's number is spoken (<see cref="Spoken.SliderValue"/>).
		/// A slider shows no name of its own, so <paramref name="label"/> is needed.
		/// Pass <paramref name="appliesOnRelease"/> for a slider whose value the
		/// game applies only when the handle is let go (<see cref="Set.SliderRelease"/>).
		/// </summary>
		public static NodeVtable Slider(Slider slider, Func<string> label, Func<string> value = null, bool appliesOnRelease = false) =>
			GraphNodes.Slider(label, value ?? (() => Spoken.SliderValue(slider)),
				(sign, step) => Step(slider, sign, step, appliesOnRelease), () => Press.Enabled(slider)).WithOwnTooltip(slider);

		// One step of a slider; false when it changed nothing (the slider at its end).
		private static bool Step(Slider slider, int sign, AdjustStep step, bool appliesOnRelease) {
			bool moved = Set.SliderStep(slider, sign, step);
			if (moved && appliesOnRelease) Set.SliderRelease(slider);
			return moved;
		}

		/// <summary>
		/// A Unity dropdown as a picker: "label, option". Left and Right pick the
		/// previous and the next option, going round, and the option is spoken.
		/// The dropdown shows its option where a name would be, so
		/// <paramref name="label"/> is needed.
		/// </summary>
		public static NodeVtable Dropdown(Dropdown dropdown, Func<string> label) =>
			GraphNodes.Picker(label, () => dropdown.options.Count > 0 ? dropdown.options[dropdown.value].text : null,
				sign => Set.DropdownStep(dropdown, sign), () => Press.Enabled(dropdown)).WithOwnTooltip(dropdown);

		/// <summary>The same over a TextMeshPro dropdown.</summary>
		public static NodeVtable Dropdown(TMPro.TMP_Dropdown dropdown, Func<string> label) =>
			GraphNodes.Picker(label, () => dropdown.options.Count > 0 ? dropdown.options[dropdown.value].text : null,
				sign => Set.DropdownStep(dropdown, sign), () => Press.Enabled(dropdown)).WithOwnTooltip(dropdown);

		/// <summary>
		/// A text field: "label, text". Enter starts typing in the live field
		/// (<see cref="TextEdit"/>); Enter again confirms and the game's own
		/// end-of-edit runs. <paramref name="currentText"/> is for a field the game
		/// puts into edit mode itself and whose own text is stale until then (see
		/// <see cref="TextEdit.Begin"/>): it gives the text shown and edited.
		/// </summary>
		public static NodeVtable TextField(KInputTextField field, Func<string> label = null, Func<string> currentText = null) =>
			GraphNodes.TextField(label, currentText ?? (() => field.text),
				() => TextEdit.Begin(field, currentText: currentText?.Invoke()), () => Press.Enabled(field)).WithOwnTooltip(field);

		/// <summary>A number field (<c>KNumberInputField</c>) or another
		/// <c>KInputField</c>: "label, number". Typed like any text field; on Enter
		/// the game parses and clamps what was typed.</summary>
		public static NodeVtable TextField(KInputField field, Func<string> label = null) =>
			TextField(field.field, label);

		/// <summary>
		/// A number field with the units the game shows after it: "label, 5 s".
		/// <paramref name="units"/> reads the units text beside the field, for a
		/// field whose own text has none; it carries its own space where it wants
		/// one. Enter starts typing; on Enter the game parses, clamps and applies
		/// what was typed.
		/// </summary>
		public static NodeVtable NumberField(KNumberInputField field, Func<string> label, Func<string> units = null) {
			var input = field.field;
			return GraphNodes.TextField(label, () => units == null ? input.text : input.text + units(),
				() => TextEdit.Begin(input), () => Press.Enabled(input)).WithOwnTooltip(input);
		}

		/// <summary>
		/// One line for a slider and the number field the game puts beside it,
		/// which are two views of one value: "label, 5 s". Left and Right step the
		/// slider with the four step sizes; Enter starts typing in the field. The
		/// value is the field's text as the game shows it, with
		/// <paramref name="units"/> after it (see <see cref="NumberField"/>), or
		/// what <paramref name="value"/> reads where the field's text is not the
		/// setting (a slider whose position is not the value).
		/// </summary>
		public static NodeVtable SliderWithField(Slider slider, KNumberInputField field, Func<string> label,
			Func<string> units = null, Func<string> value = null, bool appliesOnRelease = false) {
			var input = field.field;
			Func<string> shown = value ?? (() => units == null ? input.text : input.text + units());
			bool typed = false; // whether the last key was Enter, which says "Editing" itself
			var node = GraphNodes.Slider(label, shown,
				(sign, step) => {
					typed = false;
					return Step(slider, sign, step, appliesOnRelease);
				}, () => Press.Enabled(slider));
			var afterStep = node.StateText;
			node.StateText = () => typed ? null : afterStep();
			node.OnActivate = () => {
				typed = true;
				TextEdit.Begin(input);
			};
			return node.WithOwnTooltip(slider);
		}

		/// <summary>
		/// One of the game's <c>SliderSet</c>s (the slider side screens) as one
		/// line: the set's slider and number field (<see cref="SliderWithField"/>),
		/// named by the game's title over the slider, else by
		/// <paramref name="fallbackName"/>, with the set's units after the number.
		/// A <c>SliderSet</c> applies a value only from the slider's own events,
		/// which a step sends (<see cref="Set.Slider"/>).
		/// </summary>
		public static NodeVtable SliderSet(SliderSet set, Func<string> fallbackName) =>
			SliderWithField(set.valueSlider, set.numberInput,
				() => set.targetLabel != null && !Spoken.IsBlank(Spoken.Text(set.targetLabel)) ? Spoken.Text(set.targetLabel) : fallbackName(),
				() => Spoken.Text(set.unitsLabel));

		/// <summary>A slider setting as the game writes its own minimum and maximum
		/// labels: the number with the setting's decimal places, then the units
		/// suffix, which carries its own space where it wants one (" s", "%").</summary>
		public static string SliderText(float value, int decimalPlaces, string units) =>
			value.ToString("F" + Math.Max(0, decimalPlaces)) + units;

		/// <summary>
		/// Two or more of the game's toggles of which one is chosen, as one
		/// picker: "label, chosen toggle's text". Left and Right click the
		/// previous and the next toggle, going round; the game makes the choice.
		/// <paramref name="chosen"/> reads from the game which toggle is chosen
		/// now (its place in <paramref name="toggles"/>, or -1 for none: then
		/// Right clicks the first and Left the last). <paramref name="value"/> is
		/// for a choice the game names somewhere other than on the toggle.
		/// </summary>
		public static NodeVtable Picker(Func<string> label, System.Collections.Generic.IReadOnlyList<Component> toggles,
			Func<int> chosen, Func<string> value = null) {
			Func<Component> current = () => {
				int at = chosen();
				return at >= 0 && at < toggles.Count ? toggles[at] : null;
			};
			var node = GraphNodes.Picker(label,
				value ?? (() => current() == null ? null : Spoken.Texts(current())),
				sign => Press.Click(toggles[PickerStep(chosen(), sign, toggles.Count)]),
				() => Press.Enabled(toggles[0]));
			node.Target = toggles[0];
			return node.WithTooltip(() => current() == null ? null : Spoken.Tooltip(current()));
		}

		/// <summary>The option a step lands on from <paramref name="current"/>
		/// among <paramref name="count"/>, going round. With nothing chosen, Right
		/// lands on the first and Left on the last.</summary>
		internal static int PickerStep(int current, int sign, int count) {
			if (current < 0 || current >= count) return sign > 0 ? 0 : count - 1;
			return ((current + sign) % count + count) % count;
		}

		/// <summary>A line of one of the game's texts, read live.</summary>
		public static NodeVtable Line(LocText text) {
			var node = GraphNodes.Text(() => Spoken.Text(text));
			node.Target = text;
			return node;
		}

		/// <summary>A line of every text the game shows under one object (a row
		/// that is not a control), with the object's tooltip.</summary>
		public static NodeVtable Line(Component owner) => GraphNodes.Text(() => Spoken.Texts(owner)).WithOwnTooltip(owner);
	}
}
