namespace OniAccess.Screens.Knowledge {
	/// <summary>Research, skills and the codex.</summary>
	internal sealed class KnowledgeRegistration: Area {
		public override string Name => "knowledge";

		public override void RegisterInput() {
			TierGrid.RegisterInput();
			CodexDatabaseScreen.RegisterInput();
		}

		public override void RegisterScreens() {
			ScreenManager.RegisterGame<global::ResearchScreen>(view => new ResearchTreeScreen(view));
			ScreenManager.RegisterGame<SkillsScreen>(view => new SkillsTreeScreen(view));
			ScreenManager.RegisterGame<CodexScreen>(view => new CodexDatabaseScreen(view));
		}
	}
}
