namespace OniAccess.Screens.Knowledge {
	/// <summary>Research, skills and the codex.</summary>
	internal static class KnowledgeRegistration {
		public static void RegisterInput() {
			TierGrid.RegisterInput();
			CodexDatabaseScreen.RegisterInput();
		}

		public static void RegisterSettings() { }

		public static void RegisterScreens() {
			ScreenManager.RegisterGame<global::ResearchScreen>(view => new ResearchTreeScreen(view));
			ScreenManager.RegisterGame<SkillsScreen>(view => new SkillsTreeScreen(view));
			ScreenManager.RegisterGame<CodexScreen>(view => new CodexDatabaseScreen(view));
		}

		public static void Start() { }

		public static void Tick() { }

		public static void Dispose() { }
	}
}
