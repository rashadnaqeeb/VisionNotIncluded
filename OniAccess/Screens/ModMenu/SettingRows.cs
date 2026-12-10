using System;
using System.Collections.Generic;
using OniAccess.Events;
using OniAccess.Screens.Common;
using OniAccess.Settings;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// Declares any part of the settings tree as the areas registered it: a
	/// category is a group, a leaf is the line of its kind. Nothing here knows a
	/// particular setting, so a setting another area adds shows up by itself, in
	/// the place its area gave it. The tree is read on every render, so a row
	/// that shows only while another setting allows it (the voice rows) comes and
	/// goes as that setting changes.
	///
	/// The kinds:
	/// - On and off: Enter flips it.
	/// - A choice: Left and Right step through the options and go round; Enter
	///   steps forward.
	/// - A number: Left and Right step it, the modifiers choosing the size
	///   (<see cref="StepOf"/>); Enter steps up by the smallest step.
	/// - An action: Enter runs it; it may say where things stand after its name.
	/// - A text: Enter opens a prompt.
	///
	/// Every change is saved at once (the settings layer writes the file).
	/// </summary>
	internal static class SettingRows {
		/// <summary>A value said after a setting's own, by the setting's saved path:
		/// what is really speaking, after the speech output.</summary>
		public static readonly Dictionary<string, Func<string>> Extras = new Dictionary<string, Func<string>>();

		/// <summary>Declare <paramref name="setting"/>, and for a category everything
		/// in it. Ids are the saved path under <paramref name="prefix"/>, which is
		/// stable across sessions and translations.</summary>
		public static void Declare(GraphBuilder b, Setting setting, string prefix) {
			if (!setting.Visible) return;
			string id = prefix + setting.FullPath + "/" + setting.Key;
			if (!(setting is CategorySetting category)) {
				var leaf = Leaf(setting, () => setting.Label);
				if (leaf != null) b.AddItem(ControlId.Structural(id), leaf);
				return;
			}
			if (!HasVisibleLeaf(category)) return;
			var only = OnlySwitch(category);
			if (only != null) {
				b.AddItem(ControlId.Structural(id), Leaf(only, () => category.Label));
				return;
			}
			if (!category.Inline) b.BeginGroup(ControlId.Structural(id), GraphNodes.Group(() => category.Label, searchInside: true));
			foreach (var child in category.Children) Declare(b, child, prefix);
			if (!category.Inline) b.EndGroup();
		}

		/// <summary>Whether a category would show anything.</summary>
		public static bool HasVisibleLeaf(CategorySetting category) {
			foreach (var child in category.Children) {
				if (!child.Visible) continue;
				if (!(child is CategorySetting sub) || HasVisibleLeaf(sub)) return true;
			}
			return false;
		}

		/// <summary>Whether the menu has a line for this kind of setting.</summary>
		public static bool Supported(Setting setting) =>
			setting is BoolSetting || setting is IntSetting || setting is ChoiceSetting
			|| setting is ActionSetting || setting is StringSetting;

		// A category that shows nothing but its switch named "enabled" (an event)
		// reads as that switch, under the category's name: "Research complete, on",
		// not a group "Research complete" holding "Announce, on".
		private static Setting OnlySwitch(CategorySetting category) {
			Setting found = null;
			foreach (var child in category.Children) {
				if (!child.Visible) continue;
				if (found != null || child.Key != EventRegistry.SwitchKey || !(child is BoolSetting)) return null;
				found = child;
			}
			return found;
		}

		private static NodeVtable Leaf(Setting setting, Func<string> label) {
			NodeVtable node;
			switch (setting) {
				case BoolSetting s:
					node = GraphNodes.Toggle(label, () => s.Value, () => {
						s.Set(!s.Value);
						Press.Sound("HUD_Click");
					});
					break;
				case IntSetting s:
					node = GraphNodes.Slider(label, () => Value(s, Number(s)), (sign, size) => StepNumber(s, sign, size));
					node.OnActivate = () => StepNumber(s, 1, AdjustStep.Small);
					// Enter steps the value too, and the value is spoken after it.
					break;
				case ChoiceSetting s:
					node = GraphNodes.Picker(label, () => Value(s, s.Current?.Label), sign => StepChoice(s, sign));
					node.OnActivate = () => StepChoice(s, 1);
					break;
				case ActionSetting s:
					node = GraphNodes.Button(label, () => s.Run());
					if (s.Value != null) node.WithValue(s.Value);
					break;
				case StringSetting s:
					node = GraphNodes.TextField(label, () => s.Value, () => TextPrompt.Open(label(), s.Value, s.Set));
					break;
				default:
					// A kind the menu has no line for: a test keeps every visible
					// setting of every area to the supported kinds.
					return null;
			}
			if (setting.Description != null) node.WithTooltip(() => setting.DescriptionText);
			return node;
		}

		// The setting's value, then what is registered to be said after it.
		private static string Value(Setting setting, string value) {
			if (!Extras.TryGetValue(setting.FullPath, out var extra)) return value;
			string more = extra();
			return string.IsNullOrEmpty(more) ? value : value + ", " + more;
		}

		// A whole percent (the earcon volumes, 0 to 200) as the game writes a
		// percent; any other number bare.
		private static string Number(IntSetting setting) =>
			IsPercent(setting.Min, setting.Max, setting.Step) ? GameUtil.GetFormattedPercent(setting.Value) : setting.Value.ToString();

		private static void StepChoice(ChoiceSetting setting, int sign) {
			var choices = setting.Choices;
			if (choices.Count == 0) return;
			int at = 0;
			for (int i = 0; i < choices.Count; i++)
				if (choices[i].Id == setting.ValueId) at = i;
			setting.Set(choices[(at + sign + choices.Count) % choices.Count].Id);
			Press.Sound("HUD_Click");
		}

		private static void StepNumber(IntSetting setting, int sign, AdjustStep size) {
			int target = setting.Value + sign * StepOf(setting.Min, setting.Max, setting.Step, size);
			setting.Set(target);
			Press.Sound(Set.SliderSound(setting.Value, setting.Min, setting.Max, sign));
		}

		// 1.8.2's two kinds of number: whole numbers from 0 to 100 (the voice's rate
		// and volume), stepped 1, 10, 100 and 1000, and volumes in hundredths from 0
		// to 2 (the earcons), stepped 0.01, 0.1, 0.25 and 0.5. The earcon volumes are
		// now whole percents from 0 to 200, the only settings with more than 100
		// steps, and step 1, 10, 25 and 50 percent.
		private static readonly int[] WholeSteps = { 1, 10, 100, 1000 };
		private static readonly int[] PercentSteps = { 1, 10, 25, 50 };

		/// <summary>Whether a number is a whole percent of a range wider than 100:
		/// the earcon volumes, 0 to 200 percent. The voice's rate and volume, 0 to
		/// 100, are numbers as 1.8.2 said them.</summary>
		internal static bool IsPercent(int min, int max, int step) => (max - min) / step > 100;

		/// <summary>How far one step of <paramref name="size"/> moves a number.</summary>
		internal static int StepOf(int min, int max, int step, AdjustStep size) {
			var steps = IsPercent(min, max, step) ? PercentSteps : WholeSteps;
			return step * steps[(int)size];
		}
	}
}
