using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.Skip {
	/// <summary>
	/// The Germ overlay's skip rule: stop where the set of germ types changes.
	/// The types are counted over the same sources as the disease readout
	/// (<see cref="GermSources"/>); the signature is one bit per type present,
	/// so the amounts, which differ on every cell, do not stop a skip.
	/// </summary>
	public sealed class DiseaseSkipStrategy: ISkipStrategy {
		// One cell's scratch.
		private static readonly GermTally _tally = new GermTally();

		public object GetSignature(int cell) {
			_tally.Clear();
			GermSources.Collect(cell, _tally);
			return _tally.TypeMask;
		}
	}
}
