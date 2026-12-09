using System;
using System.Collections.Generic;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The registry of secondary side screens: the panels the game opens beside
	/// the details screen with <c>DetailsScreen.SetSecondarySideScreen</c> (the
	/// recipe queue, the ownables list, the crew assignment, the module picker).
	///
	/// The game makes one instance of each per prefab and keeps it, shown and
	/// hidden. A registered class gets one mod screen per live instance, on top
	/// of the details screen while the game shows it (see
	/// <see cref="SecondaryScreen{T}"/>). The area that owns the screen registers
	/// it, as it registers its side screen sections.
	/// </summary>
	public static class SecondaryScreens {
		private static readonly Dictionary<Type, string> _pending = new Dictionary<Type, string>();
		private static readonly HashSet<Type> _registered = new HashSet<Type>();

		/// <summary>Cover a secondary screen class of the game.</summary>
		public static void Register<T>(Func<T, SecondaryScreen<T>> make) where T : KScreen {
			if (_pending.ContainsKey(typeof(T)) || !_registered.Add(typeof(T)))
				throw new ArgumentException("secondary screen class registered twice: " + typeof(T).Name);
			ScreenManager.RegisterGame<T>(view => make(view));
		}

		/// <summary>The class has no screen yet. <paramref name="owner"/> is the thread that owes it.</summary>
		public static void Pending<T>(string owner) where T : KScreen {
			if (_registered.Contains(typeof(T)) || _pending.ContainsKey(typeof(T)))
				throw new ArgumentException("secondary screen class registered twice: " + typeof(T).Name);
			_pending[typeof(T)] = owner;
		}

		public static bool IsRegistered(Type screenType) => _registered.Contains(screenType);

		/// <summary>The thread that owes the class's screen, or null when it is not pending.</summary>
		public static string PendingOwner(Type screenType) => _pending.TryGetValue(screenType, out string owner) ? owner : null;

		/// <summary>Forget every entry (module unload, and between tests).</summary>
		public static void Reset() {
			_pending.Clear();
			_registered.Clear();
		}
	}
}
