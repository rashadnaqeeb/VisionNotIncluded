using System;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// What the slider side screens share: the number field the game puts beside
	/// a slider, and the way a slider setting's value is written.
	/// </summary>
	internal static class SliderLines {
		/// <summary>
		/// The number field beside a slider: "label, text". Enter starts typing in
		/// the live field; on Enter the game parses, clamps and applies what was
		/// typed. <paramref name="units"/> is the units text the game shows after
		/// a field whose own text has none.
		/// </summary>
		public static NodeVtable NumberField(GraphBuilder b, KNumberInputField field, Func<string> label, Func<string> units = null) {
			var input = field.field;
			return b.Add(input, () => {
				var node = GraphNodes.TextField(label, () => units == null ? input.text : input.text + units(),
					() => TextEdit.Begin(input), () => Press.Enabled(input)).WithTooltip(() => Spoken.Tooltip(input));
				node.Target = input;
				return node;
			});
		}

		/// <summary>
		/// One of the game's <c>SliderSet</c>s: the slider and its number field,
		/// named by the game's title over the slider, else by
		/// <paramref name="fallbackName"/>. The value is the set's own slider control's
		/// setting with its units. <c>SliderSet</c> applies a value only from the
		/// slider's <c>onMove</c>, <c>onDrag</c>, <c>onPointerDown</c> and
		/// <c>onReleaseHandle</c>; a step sends the move (<see cref="Set.Slider"/>).
		/// A set the game has hidden is left out.
		/// </summary>
		public static void ForSet(GraphBuilder b, SliderSet set, Func<string> fallbackName) {
			Func<string> name = () => set.targetLabel != null ? Spoken.Text(set.targetLabel) : fallbackName();
			b.Slider(set.valueSlider, name, () => {
				var control = set.target;
				return SliderLines.Format(control.GetSliderValue(set.index), control.SliderDecimalPlaces(set.index), control.SliderUnits);
			});
			SliderLines.NumberField(b, set.numberInput, name, () => Spoken.Text(set.unitsLabel));
		}

		/// <summary>A slider setting as the game writes its own minimum and maximum
		/// labels: the number with the setting's decimal places, then the units
		/// suffix, which carries its own space where it wants one (" s", "%").</summary>
		public static string Format(float value, int decimalPlaces, string units) =>
			value.ToString("F" + Math.Max(0, decimalPlaces)) + units;
	}
}
