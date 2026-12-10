namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The front end: main menu, colony setup, world generation, duplicant selection, the printing pod, save and load, mods, translations, videos, story, the pause menu, event and error messages.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	/// </summary>
	internal static class FrontEndRegistration {
		/// <summary>The area's keys: <c>InputManager.Register(...)</c>, and its own input categories.</summary>
		public static void RegisterInput() {
			DestinationScreen.RegisterInput();
		}

		/// <summary>The area's settings and events, before the saved settings load.</summary>
		public static void RegisterSettings() {
			WorldGenProgress.RegisterEvent();
		}

		/// <summary>The area's screens: <c>ScreenManager.RegisterGame</c> and <c>ScreenManager.Register</c>.</summary>
		public static void RegisterScreens() {
			ScreenManager.RegisterGame<MainMenu>(view => new MainMenuScreen(view));
			ScreenManager.RegisterGame<PauseScreen>(view => new PauseMenuScreen(view));
			// Group C: save and load, mods, translations.
			ScreenManager.RegisterGame<LoadScreen>(view => new SaveLoadScreen(view));
			ScreenManager.RegisterGame<SaveScreen>(view => new SaveGameScreen(view));
			ScreenManager.RegisterGame<ModsScreen>(view => new ModsMenuScreen(view));
			ScreenManager.RegisterGame<LanguageOptionsScreen>(view => new TranslationsScreen(view));
			// Group D: videos and messages. The crash dialog is the host's.
			ScreenManager.RegisterGame<VideoScreen>(view => new VideoPlayerScreen(view));
			ScreenManager.RegisterGame<WattsonMessage>(view => new WelcomeMessageScreen(view));
			ScreenManager.RegisterGame<StoryMessageScreen>(view => new StoryMessagePopupScreen(view));
			ScreenManager.RegisterGame<EventInfoScreen>(view => new EventPopupScreen(view));
			ScreenManager.RegisterGame<MessageDialogFrame>(view => new MessageDialogScreen(view));
			// Duplicant selection and the Printing Pod: not on the game's screen stack.
			ScreenManager.Register(new DuplicantSelectionScreen());
			ScreenManager.Register(new PrintingPodScreen());
			// Group A: colony setup and world generation.
			ScreenManager.RegisterGame<ModeSelectScreen>(view => new GameModeScreen(view));
			ScreenManager.RegisterGame<ClusterCategorySelectionScreen>(view => new ClusterCategoryScreen(view));
			ScreenManager.RegisterGame<ColonyDestinationSelectScreen>(view => new DestinationScreen(view));
			ScreenManager.RegisterGame<WorldGenScreen>(view => new WorldGenProgressScreen(view));
			// Notices: save upgrade warnings, the previous-update branch, the loading overlay.
			ScreenManager.RegisterGame<SpriteListDialogScreen>(view => new SpriteListDialogReader(view));
			ScreenManager.RegisterGame<OldVersionMessageScreen>(view => new OldVersionMessageReader(view));
			ScreenManager.RegisterGame<LoadingOverlay>(view => new LoadingOverlayScreen(view));
		}

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() {
			Util.LoadGate.BeforeSceneLoad += WorldGenProgress.SceneLoading;
		}

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() {
			WorldGenProgress.Tick();
		}

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself.</summary>
		public static void Dispose() {
			Util.LoadGate.BeforeSceneLoad -= WorldGenProgress.SceneLoading;
			WorldGenProgress.Reset();
		}
	}
}
