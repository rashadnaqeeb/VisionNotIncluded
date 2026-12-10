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

		/// <summary>A slider setting as the game writes its own minimum and maximum
		/// labels: the number with the setting's decimal places, then the units
		/// suffix, which carries its own space where it wants one (" s", "%").</summary>
		public static string Format(float value, int decimalPlaces, string units) =>
			value.ToString("F" + Math.Max(0, decimalPlaces)) + units;
	}
}
