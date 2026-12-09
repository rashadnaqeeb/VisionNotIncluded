using System.Collections.Generic;

namespace OniAccess.Input {
	/// <summary>
	/// The input layer an action belongs to. Screens declare which categories
	/// they use (<see cref="OniAccess.Screens.Screen.InputCategories"/>, in
	/// priority order). The live set is the union of every active screen's
	/// declaration, walked from the focused screen outward until an exclusive
	/// screen, plus <see cref="Global"/>. An identical chord bound in two live
	/// categories resolves to the higher-priority one (shadowing): a map screen
	/// can list its HUD's keys before or after the cursor's, so the same arrows
	/// move through the HUD or move the cursor. Conflicts are therefore only
	/// prevented between categories that can be live together.
	///
	/// An area defines its own categories beside its keys, in its registration
	/// file; only the ones every screen shares are here.
	/// </summary>
	public sealed class InputCategory {
		/// <summary>Live even while the mod is switched off: the on and off key.</summary>
		public static readonly InputCategory Always = new InputCategory("always");

		/// <summary>Live on every screen while the mod is on.</summary>
		public static readonly InputCategory Global = new InputCategory("global");

		/// <summary>Menu navigation: arrows, Tab, Enter, Escape, Home and End.
		/// Dispatched into the navigator first.</summary>
		public static readonly InputCategory UI = new InputCategory("ui");

		private readonly List<InputCategory> _liveWith = new List<InputCategory>();

		/// <summary>A stable name: it groups the key list and the rebinding rows.</summary>
		public string Id { get; }

		public InputCategory(string id) {
			Id = id;
		}

		/// <summary>Declare that this category is live whenever any of
		/// <paramref name="others"/> is, so their actions cannot share a key with
		/// this one's. Without this, two categories may share keys: the higher
		/// one shadows the lower while both are live.</summary>
		public InputCategory LiveWith(params InputCategory[] others) {
			_liveWith.AddRange(others);
			return this;
		}

		/// <summary>Whether this category is live whenever <paramref name="other"/> is.</summary>
		public bool Covers(InputCategory other) =>
			this == Always || (this == Global && other != Always) || _liveWith.Contains(other);

		public override string ToString() => Id;
	}
}
