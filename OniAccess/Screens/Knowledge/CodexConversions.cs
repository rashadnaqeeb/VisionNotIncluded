using System.Collections.Generic;
using Inputs = System.Collections.Generic.List<ElementConverter.ConsumedElement>;
using Outputs = System.Collections.Generic.List<ElementConverter.OutputElement>;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// The conversions of a building's article as the mod speaks them: one line
	/// per converter, each input with its outputs and their temperatures, in
	/// place of the game's rows for the same data.
	/// </summary>
	internal sealed class CodexConversions {
		/// <summary>One line per converter.</summary>
		public readonly List<string> Lines;

		// The exact texts of the game's rows the lines replace, trimmed, without
		// the indent and bullet the game puts before them.
		private readonly HashSet<string> _replaced;

		private CodexConversions(List<string> lines, HashSet<string> replaced) {
			Lines = lines;
			_replaced = replaced;
		}

		// The game's building definitions by their codex entry id, which is the prefab id in
		// upper case. The definitions are made once when the game loads and never change.
		private static Dictionary<string, BuildingDef> s_buildingsByEntryId;

		private static Dictionary<string, BuildingDef> BuildingsByEntryId() {
			if (s_buildingsByEntryId != null) return s_buildingsByEntryId;
			var map = new Dictionary<string, BuildingDef>();
			foreach (var def in Assets.BuildingDefs) map[def.PrefabID.ToUpperInvariant()] = def;
			return s_buildingsByEntryId = map;
		}

		/// <summary>The conversions of an article, or null when it is not a
		/// building's or the building has no element converter.</summary>
		public static CodexConversions Of(string entryId) {
			if (entryId == null || !BuildingsByEntryId().TryGetValue(entryId, out var def)) return null;
			var building = def.BuildingComplete;
			var converters = building.GetComponents<ElementConverter>();
			if (converters.Length == 0) return null;
			var groups = Groups(converters);
			if (groups.Count == 0) return null;

			var byproduct = building.GetDefImplementingInterface<IConverterByproduct>();
			if (byproduct != null && byproduct.ByproductRate <= 0f) byproduct = null;
			bool byproductSpoken = false;
			var lines = new List<string>();
			foreach (var (inputs, outputs) in groups) {
				var made = MadeTexts(outputs);
				// A byproduct (the Gleaner's Caviar) is another output of the conversion
				// its input belongs to; the game only delivers it another way.
				if (byproduct != null && !byproductSpoken && inputs.Exists(i => i.Tag == byproduct.ByproductAssociatedInputTag)) {
					made.Add(ByproductText(byproduct));
					byproductSpoken = true;
				}
				lines.Add(Line(inputs, made));
			}
			return new CodexConversions(lines, ReplacedRows(building, converters, byproduct));
		}

		// A converter with inputs starts a group. One without (the Algae
		// Terrarium's second converter, which only emits Polluted Water) adds its
		// outputs to the group before it.
		private static List<(Inputs inputs, Outputs outputs)> Groups(ElementConverter[] converters) {
			var groups = new List<(Inputs inputs, Outputs outputs)>();
			foreach (var converter in converters) {
				if (!converter.showDescriptors) continue;
				var inputs = new Inputs();
				if (converter.consumedElements != null)
					foreach (var input in converter.consumedElements)
						if (input.IsActive) inputs.Add(input);
				if (inputs.Count > 0 || groups.Count == 0) groups.Add((inputs, new Outputs()));
				if (converter.outputElements != null)
					foreach (var output in converter.outputElements)
						if (output.IsActive) groups[groups.Count - 1].outputs.Add(output);
			}
			return groups;
		}

		private static string Line(Inputs inputs, List<string> made) {
			var taken = new List<string>();
			foreach (var input in inputs) taken.Add(input.Name + ", " + PerSecond(input.MassConsumptionRate));
			string line = string.Format(STRINGS.ONIACCESS.CODEX.TAKES_FMT, string.Join(". ", taken));
			if (made.Count > 0) line += ". " + string.Format(STRINGS.ONIACCESS.CODEX.PRODUCES_FMT, string.Join(". ", made));
			return line;
		}

		private static List<string> MadeTexts(Outputs outputs) {
			var made = new List<string>();
			foreach (var output in outputs) {
				var element = ElementLoader.FindElementByHash(output.elementHash);
				if (element == null) continue;
				string temperature = output.useEntityTemperature ? (string)STRINGS.ONIACCESS.CODEX.BUILDING_TEMPERATURE
					: output.minOutputTemperature > 0f ? string.Format(STRINGS.ONIACCESS.CODEX.MINIMUM_TEMPERATURE,
						GameUtil.GetFormattedTemperature(output.minOutputTemperature))
					: (string)STRINGS.ONIACCESS.CODEX.INPUT_TEMPERATURE;
				made.Add(element.tag.ProperName() + ", " + PerSecond(output.massGenerationRate) + ", " + temperature);
			}
			return made;
		}

		// At input temperature, as the byproduct's own descriptor says.
		private static string ByproductText(IConverterByproduct byproduct) =>
			byproduct.ByproductTag.ProperName() + ", " + PerSecond(byproduct.ByproductRate) + ", "
			+ STRINGS.ONIACCESS.CODEX.INPUT_TEMPERATURE;

		private static string PerSecond(float mass) => GameUtil.GetFormattedMass(mass, GameUtil.TimeSlice.PerSecond);

		// The game's rows for converter data in a building's article: the
		// "Inputs:" heading, each converter's own descriptor rows, the
		// per-converter "input names:" headers in the Effects section, and the
		// byproduct's rows.
		private static HashSet<string> ReplacedRows(UnityEngine.GameObject building, ElementConverter[] converters, IConverterByproduct byproduct) {
			var rows = new HashSet<string> { ((string)STRINGS.UI.BUILDINGEFFECTS.OPERATIONINPUTS).Trim() };
			var descriptors = new List<Descriptor>();
			foreach (var converter in converters) {
				converter.CollectDescriptors(building, descriptors);

				// The Effects group header: the input names joined, with a colon
				// (as GameUtil.BuildPartitionedEffects writes it).
				if (converter.consumedElements != null && converter.consumedElements.Length > 0) {
					var names = new List<string>();
					foreach (var input in converter.consumedElements) names.Add(input.Name);
					rows.Add(string.Join(", ", names) + ":");
				}
			}
			if (byproduct != null) byproduct.GetByproductDescriptors(building, descriptors);
			foreach (var d in descriptors) rows.Add(d.text.Trim());
			return rows;
		}

		/// <summary>Whether a widget is one of the game's rows the lines replace. The
		/// per-cycle conversion panels are not: they give cycle totals the lines do not.</summary>
		public bool Replaces(ICodexWidget widget) {
			string text = widget is CodexText ct ? ct.text : (widget as CodexTextWithTooltip)?.text;
			if (string.IsNullOrEmpty(text)) return false;
			text = text.Trim();
			if (text.StartsWith("•")) text = text.Substring(1).TrimStart();
			return _replaced.Contains(text);
		}
	}
}
