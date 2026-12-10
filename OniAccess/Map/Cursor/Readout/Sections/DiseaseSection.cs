using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The germs on a cell, summed by germ type over every source
	/// <see cref="GermSources"/> knows: one piece per type, or "clean" when
	/// there are none. Every source counts, also one another section has read
	/// (the disinfect tool's target).
	/// </summary>
	public sealed class DiseaseSection: CellSection {
		// One readout's scratch.
		private static readonly GermTally _tally = new GermTally();

		public override void Read(int cell, CellContext ctx, List<string> into) {
			_tally.Clear();
			GermSources.Collect(cell, _tally);

			if (_tally.TypeCount == 0) {
				into.Add(STRINGS.ONIACCESS.GLANCE.DISEASE_CLEAR);
				return;
			}
			for (int i = 0; i < _tally.TypeCount; i++) {
				into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.DISEASE_ENTRY,
					Db.Get().Diseases[_tally.TypeAt(i)].Name,
					GameUtil.GetFormattedDiseaseAmount(_tally.CountAt(i))));
			}
		}
	}
}
