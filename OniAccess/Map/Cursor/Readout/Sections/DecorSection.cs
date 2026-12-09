using System;
using System.Collections.Generic;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The decor on a cell, as a whole number with its sign. Always speaks.
	/// The value is the game's own (<c>GameUtil.GetDecorAtCell</c>, which adds
	/// light's decor bonus), capped at the most that counts for a duplicant
	/// (<c>DecorMonitor.MAXIMUM_DECOR_VALUE</c>).
	/// </summary>
	public sealed class DecorSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			into.Add(Format(Math.Min(GameUtil.GetDecorAtCell(cell), DecorMonitor.MAXIMUM_DECOR_VALUE)));
		}

		/// <summary>"+12 decor", "0 decor", "-7 decor": the fraction is dropped,
		/// and the plus sign is for a whole number above zero.</summary>
		internal static string Format(float decor) {
			int whole = (int)decor;
			return string.Format(STRINGS.ONIACCESS.GLANCE.OVERLAY_DECOR, whole > 0 ? "+" : "", whole);
		}
	}
}
