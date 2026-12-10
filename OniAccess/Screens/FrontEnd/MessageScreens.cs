using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The welcome message at the start of a new colony. The game opens it while
	/// the printing pod plays its birth animation and shows its dialog a few
	/// seconds later; until then the screen has its name and nothing else.
	/// Then: the welcome text and the button.
	/// </summary>
	public sealed class WelcomeMessageScreen: GameScreen<WattsonMessage> {
		public WelcomeMessageScreen(WattsonMessage view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.WELCOME_MESSAGE;

		protected override void Build(GraphBuilder b, WattsonMessage view) {
			if (!view.dialog.activeInHierarchy) return; // the birth animation is still playing
			b.BeginStop("welcome");
			b.Line("welcome.text", WelcomeText);
			b.Button(view.button, () => LabelOrOk(view.button));
		}

		// The text the game puts in the dialog, chosen as WattsonMessage.OnPrefabInit
		// chooses it. The label itself still reads a missing-string key after the
		// game's SetText, so the text is taken from the same source.
		private static string WelcomeText() {
			string welcome = CustomGameSettings.Instance.GetCurrentClusterLayout().welcomeMessage;
			if (welcome != null) return Strings.TryGet(welcome, out var entry) ? entry.String : welcome;
			return DlcManager.IsExpansion1Active() ? STRINGS.UI.WELCOMEMESSAGEBODY_SPACEDOUT : STRINGS.UI.WELCOMEMESSAGEBODY;
		}

		/// <summary>The text the game shows in a dialog's button, or the game's
		/// "OK" where it shows none.</summary>
		internal static string LabelOrOk(KButton button) {
			string text = Spoken.Texts(button);
			return Spoken.IsBlank(text) ? (string)STRINGS.UI.CONFIRMDIALOG.OK : text;
		}
	}

	/// <summary>
	/// The story message of a victory sequence: "title. body" as one line, then
	/// the button. The game fills the title and body in after it has shown the
	/// screen, so nothing is declared until they are there.
	/// </summary>
	public sealed class StoryMessagePopupScreen: GameScreen<StoryMessageScreen> {
		public StoryMessagePopupScreen(StoryMessageScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.STORY_MESSAGE;

		protected override void Build(GraphBuilder b, StoryMessageScreen view) {
			if (Spoken.IsBlank(Message(view))) return;
			b.BeginStop("story");
			b.Line("story.text", () => Message(view));
			b.Button(view.button, () => WelcomeMessageScreen.LabelOrOk(view.button));
		}

		private static string Message(StoryMessageScreen view) {
			string title = Spoken.Text(view.titleLabel);
			string body = Spoken.Text(view.bodyLabel);
			if (Spoken.IsBlank(title)) return body;
			if (Spoken.IsBlank(body)) return title;
			return title + ". " + body;
		}
	}

	/// <summary>
	/// The event popup: story trait discoveries and completions, and the game's
	/// events. Its name is the event's header. One line holds the description,
	/// with the location and the time where the game shows them; then each of
	/// the event's options, a disabled one with the game's reason. The game
	/// fills it in on the frame it opens it; nothing is declared until it has.
	///
	/// The description's codex links are not offered: the popup is modal and
	/// above the codex, so a codex opened from it would be under it, out of
	/// reach until the popup closes.
	/// </summary>
	public sealed class EventPopupScreen: GameScreen<EventInfoScreen> {
		public EventPopupScreen(EventInfoScreen view) : base(view) { }

		public override string ScreenName {
			get {
				string header = Spoken.Text(View.eventHeader);
				return Spoken.IsBlank(header) ? (string)STRINGS.ONIACCESS.HANDLERS.EVENT_INFO : header;
			}
		}

		protected override void Build(GraphBuilder b, EventInfoScreen view) {
			if (Spoken.IsBlank(Spoken.Text(view.eventHeader)) && Spoken.IsBlank(Spoken.Text(view.eventDescriptionLabel))) return;
			b.BeginStop("event");
			b.Line("event.text", () => Description(view));
			var options = view.buttonsGroup.transform;
			for (int i = 0; i < options.childCount; i++) {
				var option = options.GetChild(i).GetComponent<KButton>();
				if (option != null) b.Button(option);
			}
		}

		private static string Description(EventInfoScreen view) {
			string text = Spoken.Text(view.eventDescriptionLabel);
			text = WithShown(text, view.eventLocationLabel);
			return WithShown(text, view.eventTimeLabel);
		}

		private static string WithShown(string text, LocText label) {
			if (!Press.Shown(label)) return text;
			string more = Spoken.Text(label);
			if (Spoken.IsBlank(more)) return text;
			return Spoken.IsBlank(text) ? more : text + ". " + more;
		}
	}
}
