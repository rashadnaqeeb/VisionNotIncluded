using OniAccess.UI.Controls;

namespace OniAccess.Screens.Common {
	/// <summary>
	/// Screens every area meets: the confirm and file-name dialogs, options, key bindings.
	/// </summary>
	internal sealed class CommonRegistration: Area {
		public override string Name => "common";

		public override void RegisterInput() {
			TextEdit.RegisterInput();
			KeyBindingsScreen.RegisterInput();
		}

		public override void RegisterScreens() {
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

		public override void Tick() {
			TextEdit.Tick();
			FocusPointer.Tick();
		}

		public override void Dispose() {
			TextEdit.Reset();
			FocusPointer.Reset();
		}
	}
}
