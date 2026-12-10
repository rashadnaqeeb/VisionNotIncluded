namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// Starmap, cluster map, outfits, the supply closet, item drops, the printerceptor.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	///
	/// The area is four parts, each in its own folder with the same six entry
	/// points: the cluster map, the base game starmap, the supply closet and
	/// the printerceptor.
	/// </summary>
	internal static class SpaceCosmeticsRegistration {
		/// <summary>The area's keys: <c>InputManager.Register(...)</c>, and its own input categories.</summary>
		public static void RegisterInput() {
			ClusterMapArea.RegisterInput();
			StarmapArea.RegisterInput();
			ClosetArea.RegisterInput();
			PrinterceptorArea.RegisterInput();
		}

		/// <summary>The area's settings and events, before the saved settings load.</summary>
		public static void RegisterSettings() {
			ClusterMapArea.RegisterSettings();
			StarmapArea.RegisterSettings();
			ClosetArea.RegisterSettings();
			PrinterceptorArea.RegisterSettings();
		}

		/// <summary>The area's screens: <c>ScreenManager.RegisterGame</c> and <c>ScreenManager.Register</c>.</summary>
		public static void RegisterScreens() {
			ClusterMapArea.RegisterScreens();
			StarmapArea.RegisterScreens();
			ClosetArea.RegisterScreens();
			PrinterceptorArea.RegisterScreens();
		}

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() {
			ClusterMapArea.Start();
			StarmapArea.Start();
			ClosetArea.Start();
			PrinterceptorArea.Start();
		}

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() {
			ClusterMapArea.Tick();
			StarmapArea.Tick();
			ClosetArea.Tick();
			PrinterceptorArea.Tick();
		}

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself.</summary>
		public static void Dispose() {
			ClusterMapArea.Dispose();
			StarmapArea.Dispose();
			ClosetArea.Dispose();
			PrinterceptorArea.Dispose();
		}
	}
}
