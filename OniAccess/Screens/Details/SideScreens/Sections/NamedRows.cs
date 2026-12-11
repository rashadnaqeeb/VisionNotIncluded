using System.Collections.Generic;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// For a side screen whose rows the game reuses by position and where a row
	/// shows only the name of the thing it stands for.
	/// </summary>
	internal static class NamedRows {
		/// <summary>
		/// Which thing each row stands for: for each row, the index of the first
		/// thing of its name not already taken by an earlier row, or -1 where none
		/// is left. Two things of one name go to their rows in order.
		/// </summary>
		public static int[] Match(IReadOnlyList<string> rowNames, IReadOnlyList<string> thingNames) {
			var taken = new bool[thingNames.Count];
			var match = new int[rowNames.Count];
			for (int i = 0; i < rowNames.Count; i++) {
				match[i] = -1;
				for (int j = 0; j < thingNames.Count; j++) {
					if (taken[j] || thingNames[j] != rowNames[i]) continue;
					taken[j] = true;
					match[i] = j;
					break;
				}
			}
			return match;
		}
	}
}
