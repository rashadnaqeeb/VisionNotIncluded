using System;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Details {
	/// <summary>A place on the details screen: a tab, and a line in it, or null
	/// for the tab's top.</summary>
	internal sealed class DetailsPlace {
		public readonly DetailsTab Tab;
		public readonly ControlId Line;

		public DetailsPlace(DetailsTab tab, ControlId line = null) {
			Tab = tab;
			Line = line;
		}
	}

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
		public readonly DetailsPlace Place;
		private readonly Func<bool> _held;

		public KeptPlace(object subject, DetailsPlace place, Func<bool> held) {
			Subject = subject;
			Place = place;
			_held = held;
		}

		/// <summary>What a visit of the details screen for <paramref name="subject"/> does to the place.</summary>
		public Visit On(object subject) {
			if (ReferenceEquals(subject, Subject)) return Visit.Restore;
			return _held() ? Visit.Keep : Visit.Drop;
		}

		/// <summary>What a visit for <paramref name="subject"/> restores of
		/// <paramref name="kept"/>, or null. A place restored or dropped is cleared.</summary>
		public static DetailsPlace Take(ref KeptPlace kept, object subject) {
			if (kept == null) return null;
			var visit = kept.On(subject);
			var place = visit == Visit.Restore ? kept.Place : null;
			if (visit != Visit.Keep) kept = null;
			return place;
		}
	}
}
