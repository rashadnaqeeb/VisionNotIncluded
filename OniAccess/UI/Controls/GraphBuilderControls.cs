using System;
using System.Collections.Generic;
using OniAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// One line per control: <c>b.Button(view.closeButton)</c> adds the node for
	/// a live game control to the screen being built, under the control's own
	/// identity, so focus follows the control.
	///
	/// Every method leaves out a control that is null or that the game is not
	/// showing, so a screen lists all the controls its view has and each appears
	/// only while the game shows it. A disabled control is shown, and so is
	/// declared. Each method returns the node, to be adjusted in the same line:
	/// <c>b.Button(row.button).WithValue(() =&gt; row.count.text)</c>. For a control
	/// that was left out the returned node belongs to nothing, and adjusting it
	/// does no harm.
	///
	/// The nodes themselves are made by <see cref="ControlNodes"/>, which says
	/// what each kind reads and does.
	/// </summary>
	public static class GraphBuilderControls {
		/// <summary>Add a node over a live control, under the control's own
		/// identity, while the game shows the control.</summary>
		public static NodeVtable Add(this GraphBuilder b, Component control, Func<NodeVtable> node) {
			if (!Press.Shown(control)) return Detached();
			var made = node();
			b.AddItem(ControlNodes.Id(control), made);
			return made;
		}

		private static NodeVtable Detached() => new NodeVtable { Announcements = new List<NodeAnnouncement>() };

		/// <summary>See <see cref="ControlNodes.Button(Component, Func{string}, Func{string})"/>.</summary>
		public static NodeVtable Button(this GraphBuilder b, Component control, Func<string> label = null, Func<string> disabledReason = null)
			=> b.Add(control, () => ControlNodes.Button(control, label, disabledReason));

		/// <summary>See <see cref="ControlNodes.Button(Component, Func{bool}, Func{string}, Func{string})"/>.</summary>
		public static NodeVtable Button(this GraphBuilder b, Component control, Func<bool> enabled, Func<string> label = null, Func<string> disabledReason = null)
			=> b.Add(control, () => ControlNodes.Button(control, enabled, label, disabledReason));

		/// <summary>See <see cref="ControlNodes.Toggle(KToggle, Func{string}, bool)"/>.</summary>
		public static NodeVtable Toggle(this GraphBuilder b, KToggle toggle, Func<string> label = null, bool settlesLater = false)
			=> b.Add(toggle, () => ControlNodes.Toggle(toggle, label, settlesLater));

		/// <summary>See <see cref="ControlNodes.Toggle(MultiToggle, Func{string}, bool)"/>.</summary>
		public static NodeVtable Toggle(this GraphBuilder b, MultiToggle toggle, Func<string> label = null, bool settlesLater = false)
			=> b.Add(toggle, () => ControlNodes.Toggle(toggle, label, settlesLater));

		/// <summary>See <see cref="ControlNodes.Toggle(Component, Func{bool}, Func{string}, bool)"/>.</summary>
		public static NodeVtable Toggle(this GraphBuilder b, Component control, Func<bool> isOn, Func<string> label = null, bool settlesLater = false)
			=> b.Add(control, () => ControlNodes.Toggle(control, isOn, label, settlesLater));

		/// <summary>See <see cref="ControlNodes.Tab"/>.</summary>
		public static NodeVtable Tab(this GraphBuilder b, Component control, Func<bool> selected, Func<string> label = null)
			=> b.Add(control, () => ControlNodes.Tab(control, selected, label));

		/// <summary>See <see cref="ControlNodes.Choice"/>.</summary>
		public static NodeVtable Choice(this GraphBuilder b, Component control, Func<bool> selected, Func<string> label = null)
			=> b.Add(control, () => ControlNodes.Choice(control, selected, label));

		/// <summary>See <see cref="ControlNodes.Slider"/>.</summary>
		public static NodeVtable Slider(this GraphBuilder b, Slider slider, Func<string> label, Func<string> value = null, bool appliesOnRelease = false)
			=> b.Add(slider, () => ControlNodes.Slider(slider, label, value, appliesOnRelease));

		/// <summary>See <see cref="ControlNodes.Dropdown(Dropdown, Func{string})"/>.</summary>
		public static NodeVtable Dropdown(this GraphBuilder b, Dropdown dropdown, Func<string> label)
			=> b.Add(dropdown, () => ControlNodes.Dropdown(dropdown, label));

		/// <summary>See <see cref="ControlNodes.Dropdown(TMPro.TMP_Dropdown, Func{string})"/>.</summary>
		public static NodeVtable Dropdown(this GraphBuilder b, TMPro.TMP_Dropdown dropdown, Func<string> label)
			=> b.Add(dropdown, () => ControlNodes.Dropdown(dropdown, label));

		/// <summary>See <see cref="ControlNodes.TextField(KInputTextField, Func{string}, Func{string})"/>.</summary>
		public static NodeVtable TextField(this GraphBuilder b, KInputTextField field, Func<string> label = null, Func<string> currentText = null)
			=> b.Add(field, () => ControlNodes.TextField(field, label, currentText));

		/// <summary>See <see cref="ControlNodes.TextField(KInputField, Func{string})"/>. The identity is the inner field's.</summary>
		public static NodeVtable TextField(this GraphBuilder b, KInputField field, Func<string> label = null)
			=> field == null ? Detached() : b.TextField(field.field, label);

		/// <summary>See <see cref="ControlNodes.NumberField"/>. The identity is the inner field's.</summary>
		public static NodeVtable NumberField(this GraphBuilder b, KNumberInputField field, Func<string> label, Func<string> units = null)
			=> field == null ? Detached() : b.Add(field.field, () => ControlNodes.NumberField(field, label, units));

		/// <summary>See <see cref="ControlNodes.SliderWithField"/>. The identity is the slider's.</summary>
		public static NodeVtable SliderWithField(this GraphBuilder b, Slider slider, KNumberInputField field, Func<string> label,
			Func<string> units = null, Func<string> value = null, bool appliesOnRelease = false)
			=> b.Add(slider, () => ControlNodes.SliderWithField(slider, field, label, units, value, appliesOnRelease));

		/// <summary>See <see cref="ControlNodes.SliderSet"/>. Left out while the game hides the set's slider.</summary>
		public static NodeVtable SliderSet(this GraphBuilder b, SliderSet set, Func<string> fallbackName)
			=> b.Add(set.valueSlider, () => ControlNodes.SliderSet(set, fallbackName));

		/// <summary>See <see cref="ControlNodes.Picker"/>. The identity is the first toggle's;
		/// left out while the game hides it.</summary>
		public static NodeVtable Picker(this GraphBuilder b, Func<string> label, System.Collections.Generic.IReadOnlyList<Component> toggles,
			Func<int> chosen, Func<string> value = null)
			=> b.Add(toggles[0], () => ControlNodes.Picker(label, toggles, chosen, value));

		/// <summary>A line of one of the game's texts, read live. Left out while
		/// the text is hidden or blank.</summary>
		public static NodeVtable Line(this GraphBuilder b, LocText text) {
			if (!Press.Shown(text) || Spoken.IsBlank(Spoken.Text(text))) return Detached();
			var node = ControlNodes.Line(text);
			b.AddItem(ControlNodes.Id(text), node);
			return node;
		}

		/// <summary>A line of every text the game shows under one object that is
		/// not a control (a row, a panel), under that object's identity, with its
		/// tooltip. Left out while the object is hidden or shows no text.</summary>
		public static NodeVtable Line(this GraphBuilder b, Component owner) {
			if (!Press.Shown(owner) || Spoken.IsBlank(Spoken.Texts(owner))) return Detached();
			var node = ControlNodes.Line(owner);
			b.AddItem(ControlNodes.Id(owner), node);
			return node;
		}

		/// <summary>A line of text the screen composes from the game's objects or
		/// the mod's strings, read live. <paramref name="key"/> is its identity on
		/// this screen. Left out while the text is blank.</summary>
		public static NodeVtable Line(this GraphBuilder b, string key, Func<string> text) {
			if (Spoken.IsBlank(text())) return Detached();
			var node = GraphNodes.Text(text);
			b.AddItem(ControlId.Structural(key), node);
			return node;
		}

		/// <summary>
		/// The game's own <c>DropDown</c> (the one on side screens, not Unity's):
		/// a line that says the name and the chosen entry and leads into the list
		/// of entries. Enter or Right clicks the dropdown's button, which makes
		/// the game build and show its rows, each decided by the game as it
		/// opens: a row the game disables says so, with its reason. Enter on a
		/// row clicks it; the game makes the choice, closes the list, and focus
		/// is back on the dropdown's line with the new entry. Left clicks the
		/// button again, which closes the list.
		///
		/// The dropdown shows its chosen entry where a name would be, so
		/// <paramref name="label"/> is needed.
		/// </summary>
		public static NodeVtable DropDown(this GraphBuilder b, DropDown dropdown, Func<string> label) {
			if (dropdown == null || !Press.Shown(dropdown.openButton)) return Detached();
			var id = ControlNodes.Id(dropdown);
			var header = new NodeVtable {
				ControlType = ControlTypes.Group,
				Announcements = new List<NodeAnnouncement> {
					GraphNodes.LabelPart(label),
					GraphNodes.ValuePart(() => Spoken.Text(dropdown.selectedLabel)),
					GraphNodes.DisabledPart(() => Press.Enabled(dropdown.openButton)),
				},
				SearchText = label,
				SpeaksOwnExpansion = true,
				// The open state is the game's. These click the game's button only
				// when that changes it, since the button is one switch for both.
				OnExpand = () => { if (!dropdown.open) Press.Click(dropdown.openButton); },
				OnCollapse = () => { if (dropdown.open) Press.Click(dropdown.openButton); },
			}.WithTooltip(() => Spoken.Tooltip(dropdown.openButton));
			b.BeginGroup(id, header, expanded: dropdown.open);
			if (dropdown.open) {
				// The rows in the order the game shows them, the empty row among them.
				var rows = dropdown.contentContainer;
				for (int i = 0; i < rows.childCount; i++) {
					var entry = rows.GetChild(i).GetComponent<DropDownEntry>();
					if (entry == null || !Press.Shown(entry.button)) continue;
					b.AddItem(ControlNodes.Id(entry), GraphNodes.Button(
						() => Spoken.Text(entry.label),
						() => {
							Press.Click(entry.button);
							// The game closes the list on a choice it accepts.
							if (!dropdown.open) Navigation.FocusNode(id);
						},
						() => Press.Enabled(entry.button)).WithTooltip(() => Spoken.Tooltip(entry)));
				}
			}
			b.EndGroup();
			return header;
		}
	}
}
