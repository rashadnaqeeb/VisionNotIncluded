using System;

namespace OniAccess.Handlers.Screens.Details {
	/// <summary>
	/// The priority breakdown of a duplicant's errand, taken out of the tooltip
	/// the game composed for it (<c>MinionTodoChoreEntry.TooltipForChore</c>).
	///
	/// The tooltip is one of the game's format strings with its placeholders
	/// filled in. In every one of them the breakdown is the line that holds
	/// <c>{TotalPriority}</c> and the lines after it, and nothing the game puts
	/// into those lines (numbers, names) has a line break. So the breakdown is as
	/// many lines at the end of the tooltip as the format has from its
	/// <c>{TotalPriority}</c> line on. The placeholder is the same in every
	/// language; no word of the text is looked for.
	/// </summary>
	internal static class ErrandsBreakdown {
		private const string Total = "{TotalPriority}";

		/// <summary>The breakdown in <paramref name="tooltip"/>, which the game
		/// made from <paramref name="format"/>. Null when the format has no total.</summary>
		public static string From(string tooltip, string format) {
			int total = format.IndexOf(Total, StringComparison.Ordinal);
			if (total < 0) return null;
			int lines = 1;
			for (int i = total; i < format.Length; i++)
				if (format[i] == '\n') lines++;
			// The start of the last line, then of the one before it, and so on.
			int start = tooltip.Length;
			for (int n = 0; n < lines && start > 0; n++)
				start = tooltip.LastIndexOf('\n', start - 1);
			return tooltip.Substring(start + 1);
		}
	}
}
