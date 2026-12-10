using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The spoken name of one of the Pixel Pack's colours: the shared colour
	/// names, then the last three swatches of the game's pastel row, which the
	/// shared table does not name.
	/// </summary>
	internal static class PixelPackColors {
		private static readonly Dictionary<Color, Func<string>> Pastels = new Dictionary<Color, Func<string>> {
			{ new Color(184f / 255f, 248f / 255f, 216f / 255f), () => (string)STRINGS.ONIACCESS.COLORS.MINT },
			{ new Color(0f, 252f / 255f, 252f / 255f), () => (string)STRINGS.ONIACCESS.COLORS.AQUA },
			{ new Color(216f / 255f, 216f / 255f, 216f / 255f), () => (string)STRINGS.ONIACCESS.COLORS.LIGHT_GRAY },
		};

		// Colours already reported as having no name, so each is reported once.
		private static readonly HashSet<Color> Reported = new HashSet<Color>();

		public static string Name(Color color) {
			string name = ColorNameUtil.GetColorName(color);
			if (name != null) return name;
			if (Pastels.TryGetValue(color, out var pastel)) return pastel();
			// A colour a game update added: the player hears its code, and the log says so.
			if (Reported.Add(color)) Log.Error("PixelPackColors: no name for the colour " + ColorUtility.ToHtmlStringRGB(color));
			return "#" + ColorUtility.ToHtmlStringRGB(color);
		}
	}
}
