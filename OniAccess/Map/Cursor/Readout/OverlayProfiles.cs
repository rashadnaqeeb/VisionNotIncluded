using System.Collections.Generic;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// What the map says under one overlay: the overlay's spoken name and the
	/// sections of the tile readout, in speech order.
	/// </summary>
	public sealed class OverlayProfile {
		// A function: the game replaces a LocString field's object when a translation loads.
		private readonly System.Func<string> _name;

		/// <summary>The overlay's name as the game shows it on its button.</summary>
		public string Name => _name();

		public IReadOnlyList<ICellSection> Sections { get; }

		public OverlayProfile(System.Func<string> name, IReadOnlyList<ICellSection> sections) {
			_name = name;
			Sections = sections;
		}
	}

	/// <summary>
	/// The readout profile of each overlay. An overlay with no profile of its
	/// own reads as the default view. The profiles are registered by the cursor
	/// area at load; another area may register or replace one from its own
	/// registration file.
	/// </summary>
	public static class OverlayProfiles {
		private static readonly Dictionary<HashedString, OverlayProfile> _profiles = new Dictionary<HashedString, OverlayProfile>();

		/// <summary>The default view: no overlay, and every overlay without a profile.</summary>
		public static OverlayProfile Default { get; private set; }

		public static void SetDefault(OverlayProfile profile) => Default = profile;

		public static void Register(HashedString overlay, OverlayProfile profile) => _profiles[overlay] = profile;

		/// <summary>The profile of an overlay, or the default view's.</summary>
		public static OverlayProfile For(HashedString overlay) =>
			_profiles.TryGetValue(overlay, out var profile) ? profile : Default;

		/// <summary>Whether the overlay has a profile of its own.</summary>
		public static bool Has(HashedString overlay) => _profiles.ContainsKey(overlay);

		internal static void Reset() {
			_profiles.Clear();
			Default = null;
		}
	}
}
