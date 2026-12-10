using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The germs on a cell, summed by germ type over every source
	/// <see cref="GermSources"/> knows: one piece per type, or "clean" when
	/// there are none.
	///
	/// An object an earlier section has claimed (the disinfect tool reads the
	/// germs of its target itself) is left out of the sum. When that leaves
	/// nothing, nothing is said: "clean" would be untrue of the cell.
	/// </summary>
	public sealed class DiseaseSection: CellSection {
		// One readout's scratch.
		private static readonly GermTally _tally = new GermTally();
		// The context being read, for the one delegate below: a lambda over the
		// argument would be a new object on every readout.
		private static CellContext _reading;
		private static readonly System.Func<GameObject, bool> _claimed = go => _reading.IsClaimed(go);

		public override void Read(int cell, CellContext ctx, List<string> into) {
			_tally.Clear();
			_reading = ctx;
			bool leftOut = GermSources.Collect(cell, _tally, _claimed);
			_reading = null;

			if (_tally.TypeCount == 0) {
				if (SaysClean(leftOut)) into.Add(STRINGS.ONIACCESS.GLANCE.DISEASE_CLEAR);
				return;
			}
			for (int i = 0; i < _tally.TypeCount; i++) {
				into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.DISEASE_ENTRY,
					Db.Get().Diseases[_tally.TypeAt(i)].Name,
					GameUtil.GetFormattedDiseaseAmount(_tally.CountAt(i))));
			}
		}

		/// <summary>Whether a cell with no germs counted reads "clean": only when
		/// every source was counted.</summary>
		internal static bool SaysClean(bool sourceLeftOut) => !sourceLeftOut;
	}
}
