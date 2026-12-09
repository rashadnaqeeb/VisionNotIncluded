namespace OniAccess.Screens {
	/// <summary>
	/// A screen over one live instance of a game screen class. Register the class
	/// once, from an area's registration file:
	/// <c>ScreenManager.RegisterGame&lt;PauseScreen&gt;(view =&gt; new PauseMenuScreen(view));</c>
	/// The manager reads the game's own screen stack every frame and makes one of
	/// these for each live instance it finds there, so two dialogs of one class
	/// are two screens, each reading its own. The screen is active while the
	/// game's screen is (<see cref="KScreen.IsScreenActive"/>) and
	/// <see cref="Shown"/> agrees, and it sits where the game puts its screen.
	///
	/// The only state is <see cref="View"/>, a reference to the live component:
	/// everything else is read from it at the moment of speaking.
	/// </summary>
	public abstract class GameScreen<T>: Screen, IGameScreen where T : KScreen {
		/// <summary>The game's live screen.</summary>
		public T View { get; }

		KScreen IGameScreen.View => View;

		protected GameScreen(T view) {
			View = view;
		}

		public override string Key => typeof(T).Name;

		// View is null once Unity has destroyed it (a scene change).
		public override bool IsActive() => View != null && View.IsScreenActive() && Shown(View);

		/// <summary>More than "the game's screen is active", where the class needs
		/// it: a screen that stays active while it shows nothing.</summary>
		protected virtual bool Shown(T view) => true;

		public override int Layer => Layers.Game + (int)View.GetSortKey();

		// The game's own screens close themselves on the game's Escape.
		public override bool BackGoesToGame => true;

		public sealed override void Build(UI.Graph.GraphBuilder b) => Build(b, View);

		/// <summary>Declare the screen's content from the live view.</summary>
		protected abstract void Build(UI.Graph.GraphBuilder b, T view);
	}

	/// <summary>What ScreenManager needs of a <see cref="GameScreen{T}"/> without its type.</summary>
	public interface IGameScreen {
		KScreen View { get; }
	}
}
