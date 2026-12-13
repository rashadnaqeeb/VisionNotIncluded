namespace OniAccess.GameHelpers {
	/// <summary>How an element's mass and a natural backwall's name are spoken on the map.</summary>
	public static class ElementFormat {
		public static string FormatBackwallName(Element element) {
			return string.Format((string)STRINGS.ONIACCESS.SCANNER.BACKWALL_NAME,
				element.name,
				(string)STRINGS.UI.TOOLS.GENERIC.NATURAL_BACKWALL_LABEL_TITLECASE);
		}

		/// <summary>
		/// Compact mass for the tile readout. Grid.Mass is in kg.
		/// Under 0.1 kg: whole grams ("52 g").
		/// Up to 10 kg: kg with two decimals ("1.54 kg").
		/// Under 5000 kg: whole kg ("688 kg"). Above: tonnes with one decimal.
		/// </summary>
		public static string FormatGlanceMass(float kg) {
			if (kg < 0.1f) {
				float g = kg * 1000f;
				return $"{g:0}{STRINGS.UI.UNITSUFFIXES.MASS.GRAM}";
			}
			if (kg <= 10f)
				return $"{kg:0.00}{STRINGS.UI.UNITSUFFIXES.MASS.KILOGRAM}";
			if (kg < 5000f)
				return $"{kg:0}{STRINGS.UI.UNITSUFFIXES.MASS.KILOGRAM}";
			float t = kg / 1000f;
			return $"{t:0.#}{STRINGS.UI.UNITSUFFIXES.MASS.TONNE}";
		}
	}
}
