using System;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// Something that opens and then closes (a screen the game shows over the
	/// map): the moment it is seen closed after it was seen open. No game
	/// types, so the rule is unit tested.
	/// </summary>
	internal sealed class OpenThenClosed {
		private readonly Func<bool> _open;
		private bool _seenOpen;

		public OpenThenClosed(Func<bool> open) => _open = open;

		/// <summary>Asked once a frame: true the first time it is closed after
		/// having been open. Before it opens, closed means not yet.</summary>
		public bool JustClosed() {
			if (_open()) {
				_seenOpen = true;
				return false;
			}
			return _seenOpen;
		}
	}
}
