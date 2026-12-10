using System;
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
		public static readonly InputCategory Always = new InputCategory("always", () => STRINGS.ONIACCESS.KEY_CATEGORIES.EVERYWHERE, inMenus: true);

		/// <summary>Live on every screen while the mod is on.</summary>
		public static readonly InputCategory Global = new InputCategory("global", () => STRINGS.ONIACCESS.KEY_CATEGORIES.EVERYWHERE, inMenus: true);

		/// <summary>Menu navigation: arrows, Tab, Enter, Escape, Home and End.
		/// Dispatched into the navigator first.</summary>
		public static readonly InputCategory UI = new InputCategory("ui", () => STRINGS.ONIACCESS.KEY_CATEGORIES.MENUS, inMenus: true);

		private readonly List<InputCategory> _liveWith = new List<InputCategory>();

		private readonly Func<string> _name;

		/// <summary>A stable name: it groups the key list and the rebinding rows.</summary>
		public string Id { get; }

		/// <summary>What the key list calls this category, in the current language.</summary>
		public string Name => _name();

		/// <summary>Whether this category's keys act while a menu has the keyboard, so a
		/// bare letter given to one of them would be the type-ahead search's.</summary>
		public bool InMenus { get; }

		/// <param name="name">Read when it is spoken: a translation replaces the game's
		/// string objects when it loads.</param>
		public InputCategory(string id, Func<string> name, bool inMenus) {
			Id = id;
			_name = name ?? throw new ArgumentNullException(nameof(name), "input category " + id + " has no name");
			InMenus = inMenus;
		}

		/// <summary>Register a key of this category: <see cref="InputManager.Register"/>
		/// with the category given.</summary>
		public InputAction Register(string key, Func<string> label, System.Action onPerformed = null) =>
			InputManager.Register(key, label, this, onPerformed);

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
