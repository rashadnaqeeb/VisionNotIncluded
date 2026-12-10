using System.Collections.Generic;

namespace OniAccess.Map.Cursor.Skip {
	/// <summary>
	/// The skip rule of each overlay. An overlay has either a line rule, judged
	/// step by step, or a signature rule; an overlay with neither uses the
	/// default signature. The coarse rule is the one the overlay-blind skip
	/// uses in every overlay.
	/// </summary>
	public static class SkipStrategies {
		private static readonly Dictionary<HashedString, ISkipStrategy> _strategies = new Dictionary<HashedString, ISkipStrategy>();
		private static readonly Dictionary<HashedString, ILineSkipStrategy> _lineStrategies = new Dictionary<HashedString, ILineSkipStrategy>();

		/// <summary>The rule of the default view and of every overlay without its own.</summary>
		public static ISkipStrategy Default { get; set; }

		/// <summary>The rule of the skip that ignores the overlay.</summary>
		public static ISkipStrategy Coarse { get; set; }

		public static void Register(HashedString overlay, ISkipStrategy strategy) => _strategies[overlay] = strategy;

		public static void Register(HashedString overlay, ILineSkipStrategy strategy) => _lineStrategies[overlay] = strategy;

		public static ISkipStrategy For(HashedString overlay) =>
			_strategies.TryGetValue(overlay, out var strategy) ? strategy : Default;

		/// <summary>Null when the overlay uses a signature rule.</summary>
		public static ILineSkipStrategy LineFor(HashedString overlay) {
			_lineStrategies.TryGetValue(overlay, out var strategy);
			return strategy;
		}

		internal static void Reset() {
			_strategies.Clear();
			_lineStrategies.Clear();
			Default = null;
			Coarse = null;
		}
	}
}
