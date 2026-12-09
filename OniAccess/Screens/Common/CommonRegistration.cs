using OniAccess.UI.Controls;

namespace OniAccess.Screens.Common {
	/// <summary>
	/// Screens every area meets: the confirm and file-name dialogs, options, key bindings.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	/// </summary>
	internal static class CommonRegistration {
		/// <summary>The area's keys: <c>InputManager.Register(...)</c>, and its own input categories.</summary>
		public static void RegisterInput() {
			TextEdit.RegisterInput();
			KeyBindingsScreen.RegisterInput();
		}

		/// <summary>The area's settings and events, before the saved settings load.</summary>
		public static void RegisterSettings() { }

		/// <summary>The area's screens: <c>ScreenManager.RegisterGame</c> and <c>ScreenManager.Register</c>.</summary>
		public static void RegisterScreens() {
			TextEdit.RegisterScreens();
			ScreenManager.RegisterGame<ConfirmDialogScreen>(view => new ConfirmDialogReader(view));
			ScreenManager.RegisterGame<CustomizableDialogScreen>(view => new CustomizableDialogReader(view));
			ScreenManager.RegisterGame<InfoDialogScreen>(view => new InfoDialogReader(view));
			ScreenManager.RegisterGame<FileNameDialog>(view => new FileNameDialogReader(view));
			ScreenManager.RegisterGame<GameOverScreen>(view => new GameOverReader(view));
			ScreenManager.RegisterGame<VictoryScreen>(view => new VictoryReader(view));
			ScreenManager.RegisterGame<InputBindingsScreen>(view => new KeyBindingsScreen(view));
			Options.OptionsRegistration.RegisterScreens();
		}

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() { }

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() {
			TextEdit.Tick();
			FocusPointer.Tick();
		}

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself.</summary>
		public static void Dispose() {
			TextEdit.Reset();
			FocusPointer.Reset();
		}
	}
}
