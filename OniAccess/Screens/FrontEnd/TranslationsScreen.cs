using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The game's translations screen: one line per language, the preinstalled
	/// ones first, then the Workshop language packs, with the language the game
	/// runs in now marked selected; then Workshop, Uninstall while the game shows
	/// it, and the Back button. Pressing a language asks the game's question
	/// before it restarts the game.
	/// </summary>
	public sealed class TranslationsScreen: GameScreen<LanguageOptionsScreen> {
		private const string ButtonSuffix = "_button";

		public TranslationsScreen(LanguageOptionsScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.TRANSLATIONS;

		protected override void Build(GraphBuilder b, LanguageOptionsScreen view) {
			b.BeginStop("languages");
			// The game names each button after what it stands for ("ko_klei_button",
			// a Workshop pack's title plus the suffix) and makes them all anew when
			// the Workshop subscriptions change: that name is the line's identity.
			foreach (var go in view.buttons) {
				var button = go.GetComponent<KButton>();
				var title = go.GetComponent<HierarchyReferences>().GetReference<LocText>("Title");
				string name = go.name;
				b.Choice(button, () => name == SelectedButtonName(), () => Label(title, name),
					id: ControlId.Referenced(go, "language:" + name));
			}
			b.Button(view.workshopButton);
			b.Button(view.uninstallButton);
			b.Button(view.dismissButton);
		}

		// The language's name as the button shows it. A Workshop pack's label is
		// set in a way that can leave the prefab's "Title" in the label; the
		// button's name then holds the pack's title.
		private static string Label(LocText title, string name) {
			string text = Spoken.Text(title);
			if (!Spoken.IsBlank(text) && text != "Title") return text;
			return name.EndsWith(ButtonSuffix) ? name.Substring(0, name.Length - ButtonSuffix.Length) : name;
		}

		// The name of the button for the language the game runs in now, by the
		// game's own record of it: a preinstalled language by its code (English
		// when none is chosen), a Workshop pack by the saved mod's title.
		private static string SelectedButtonName() {
			if (Localization.GetSelectedLanguageType() == Localization.SelectedLanguageType.UGC) {
				string id = LanguageOptionsScreen.GetSavedLanguageMod();
				var mod = Global.Instance.modManager.mods.Find(m => m.label.id == id);
				return mod == null ? null : mod.title + ButtonSuffix;
			}
			return Localization.GetCurrentLanguageCode() + ButtonSuffix;
		}
	}
}
