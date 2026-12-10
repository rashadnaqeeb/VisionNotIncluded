using System;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// A place on the details screen kept for one subject across other
	/// subjects the game shows meanwhile (<see cref="DetailsReturn.KeepPlace"/>).
	/// No game types, so the rule is unit tested.
	/// </summary>
	internal sealed class KeptPlace {
		public enum Visit {
			/// <summary>The kept subject is back: restore the place, and it is used up.</summary>
			Restore,
			/// <summary>Another subject, while the caller still holds the place: keep it.</summary>
			Keep,
			/// <summary>Another subject, and nothing holds the place any more: drop it.</summary>
			Drop,
		}

		public readonly object Subject;
		public readonly object Tab;
		public readonly object Line;
		private readonly Func<bool> _held;

		public KeptPlace(object subject, object tab, object line, Func<bool> held) {
			Subject = subject;
			Tab = tab;
			Line = line;
			_held = held;
		}

		/// <summary>What a visit of the details screen for <paramref name="subject"/> does to the place.</summary>
		public Visit On(object subject) {
			if (ReferenceEquals(subject, Subject)) return Visit.Restore;
			return _held() ? Visit.Keep : Visit.Drop;
		}
	}
}
