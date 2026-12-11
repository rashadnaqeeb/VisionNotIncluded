namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The front end: main menu, colony setup, world generation, duplicant
	/// selection, the Printing Pod, save and load, mods, translations, videos,
	/// the pause menu, story and event messages.
	/// </summary>
	internal sealed class FrontEndRegistration: Area {
		public override string Name => "front end";

		public override void RegisterInput() {
			DestinationScreen.RegisterInput();
		}

		public override void RegisterScreens() {
			ScreenManager.RegisterGame<MainMenu>(view => new MainMenuScreen(view));
			ScreenManager.RegisterGame<PauseScreen>(view => new PauseMenuScreen(view));
			ScreenManager.RegisterGame<LoadScreen>(view => new SaveLoadScreen(view));
			ScreenManager.RegisterGame<SaveScreen>(view => new SaveGameScreen(view));
			ScreenManager.RegisterGame<ModsScreen>(view => new ModsMenuScreen(view));
			ScreenManager.RegisterGame<LanguageOptionsScreen>(view => new TranslationsScreen(view));
			ScreenManager.RegisterGame<VideoScreen>(view => new VideoPlayerScreen(view));
			ScreenManager.RegisterGame<WattsonMessage>(view => new WelcomeMessageScreen(view));
			ScreenManager.RegisterGame<StoryMessageScreen>(view => new StoryMessagePopupScreen(view));
			ScreenManager.RegisterGame<EventInfoScreen>(view => new EventPopupScreen(view));
			ScreenManager.RegisterGame<MessageDialogFrame>(view => new MessageDialogScreen(view));
			// These two are not on the game's screen stack.
			ScreenManager.Register(new DuplicantSelectionScreen());
			ScreenManager.Register(new PrintingPodScreen());
			ScreenManager.RegisterGame<ModeSelectScreen>(view => new GameModeScreen(view));
			ScreenManager.RegisterGame<ClusterCategorySelectionScreen>(view => new ClusterCategoryScreen(view));
			ScreenManager.RegisterGame<ColonyDestinationSelectScreen>(view => new DestinationScreen(view));
			ScreenManager.RegisterGame<WorldGenScreen>(view => new WorldGenProgressScreen(view));
			ScreenManager.RegisterGame<SpriteListDialogScreen>(view => new SpriteListDialogReader(view));
			ScreenManager.RegisterGame<OldVersionMessageScreen>(view => new OldVersionMessageReader(view));
		}

		public override void Start() {
			Util.LoadGate.BeforeSceneLoad += WorldGenProgress.SceneLoading;
		}

		public override void Tick() {
			WorldGenProgress.Tick();
		}

		public override void Dispose() {
			Util.LoadGate.BeforeSceneLoad -= WorldGenProgress.SceneLoading;
		}
	}
}
