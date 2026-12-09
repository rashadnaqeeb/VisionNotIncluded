using System;
using System.Text;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// Nodes over the game's live controls: what a control says is read from it
	/// at speaking time, and Enter presses it (<see cref="Press"/>). The identity
	/// is the control's own object, so focus follows the control.
	///
	/// The controls thread extends this file to every control type the game
	/// has (toggles, sliders, dropdowns, text fields) and to their tooltips.
	/// </summary>
	public static class ControlNodes {
		/// <summary>The identity of a node that stands for one control.</summary>
		public static ControlId Id(Component control) => ControlId.ForObject(control.gameObject);

		/// <summary>A button over a live <c>KButton</c>: its label is the text the
		/// game shows inside it unless <paramref name="label"/> says otherwise, it is
		/// unavailable while the game has it disabled, and Enter clicks it.</summary>
		public static NodeVtable Button(KButton button, Func<string> label = null, Func<string> disabledReason = null) =>
			GraphNodes.Button(label ?? (() => Text(button)), () => Press.Click(button),
				() => button.isInteractable, disabledReason);

		/// <summary>A tab over a live <c>MultiToggle</c> or <c>KToggle</c>.</summary>
		public static NodeVtable Tab(Component toggle, Func<bool> selected, Func<string> label = null) =>
			GraphNodes.Tab(label ?? (() => Text(toggle)), selected, () => Press.Click(toggle));

		/// <summary>The texts the game shows under one object, in its own order,
		/// joined with commas. Hidden and empty texts are left out.</summary>
		public static string Text(Component root) {
			var texts = root.GetComponentsInChildren<LocText>(includeInactive: false);
			if (texts.Length == 1) return Read(texts[0]);
			var sb = new StringBuilder();
			foreach (var text in texts) {
				string line = Read(text);
				if (string.IsNullOrWhiteSpace(line)) continue;
				if (sb.Length > 0) sb.Append(", ");
				sb.Append(line);
			}
			return sb.ToString();
		}

		/// <summary>One text as the game shows it. The parsed text is what is on
		/// screen: <c>text</c> can still hold the prefab's placeholder after the
		/// game has set the label. Before the label's first layout the parsed text
		/// is empty, and then <c>text</c> is all there is.</summary>
		public static string Read(LocText text) {
			string parsed = text.GetParsedText();
			return string.IsNullOrWhiteSpace(parsed) ? text.text : parsed;
		}
	}
}
