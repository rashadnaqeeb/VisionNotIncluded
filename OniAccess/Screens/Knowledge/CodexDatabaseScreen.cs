using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// The codex (the game's Database, <c>CodexScreen</c>), in two parts.
	///  - Categories: the top-level categories in the game's order, their
	///    entries, and under an entry with two or more sub-entries those
	///    sub-entries (Right). Enter on an entry or a sub-entry presses its
	///    button in the game's navigator.
	///  - Content: the article the game shows, a line per widget line, its
	///    titles and subtitles headings (Ctrl+Up and Ctrl+Down). Enter follows a
	///    line's link, or lists its links when it has several; on a video it
	///    presses the video's button.
	/// When an article opens, by the player or by the game (a database button,
	/// a message, history), focus goes to the top of it, or to the sub-entry
	/// opened. The game's refresh of the same article on an unlock keeps the
	/// player's place. Tab between the parts lands on the article being read in
	/// Categories. History: the game's back and forward buttons.
	/// </summary>
	public sealed class CodexDatabaseScreen: GameScreen<CodexScreen> {
		public static readonly InputCategory Keys = new InputCategory("codex", () => STRINGS.UI.CODEX.TITLE, inMenus: true);
		private static readonly InputCategory[] Categories = { Keys, InputCategory.UI };

		private const string CategoriesStop = "codex.categories";
		private const string ContentStop = "codex.content";
		private static readonly ControlId NoArticleId = ControlId.Structural("codex.no_article");

		// The game's history entry for the article last laid out: a reference to the game's
		// object, kept only to notice that the codex turned to another article. The game makes
		// a new one for every article it opens, a refresh of the same article included, and
		// moves between them on back and forward. Static, so that an article the game opened
		// while the codex was closed (a details screen's database button) is noticed on opening.
		private static CodexScreen.HistoryEntry s_laidOut;
		private static string s_laidOutId;

		// The groups of the categories list to open on the next build, so focus can land on
		// the article's line (Tab from the content).
		private List<ControlId> _reveal;

		public CodexDatabaseScreen(CodexScreen view) : base(view) { }

		public static void RegisterInput() {
			// Tab and Shift+Tab move between the two parts as on any screen, and from the
			// content land on the article being read.
			InputManager.Register("codex.switch_part", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, Keys, SwitchPart)
				.AddBinding(KeyCode.Tab)
				.AddBinding(KeyCode.Tab, shift: true);
			// Backspace acts only while no type-ahead search is under way: during one it is the search's.
			InputManager.Register("codex.history_back", () => STRINGS.ONIACCESS.HELP.GO_BACK, Keys, () => History(back: true))
				.AddBinding(KeyCode.LeftArrow, alt: true)
				.AddBinding(KeyCode.Backspace);
			InputManager.Register("codex.history_forward", () => STRINGS.ONIACCESS.CODEX.HISTORY_FORWARD_HELP, Keys, () => History(back: false))
				.AddBinding(KeyCode.RightArrow, alt: true);
		}

		public override string ScreenName => STRINGS.UI.CODEX.TITLE;

		// Escape on the article goes back to it in Categories, as Tab does; on Categories it is
		// the game's, which closes the database.
		public override bool BackGoesToGame => !Equals(Navigation.FocusedStop, ContentStop);

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, RevealArticle);
		}

		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override object InitialFocusStop => CategoriesStop;

		// The codex's layout for this opening of the screen (see CodexTree).
		private CodexTree _tree;

		// The layout, with what shows read afresh. Kept only once the game has made its
		// navigator, which it does the first time the codex shows an article.
		private CodexTree Tree() {
			if (_tree == null) {
				var tree = new CodexTree(View);
				if (View.entryButtons.Count == 0) return tree;
				_tree = tree;
			}
			_tree.Refresh();
			return _tree;
		}

		public override void OnPush() {
			_tree = null;
			base.OnPush();
			// Opened to an article (the game opens the codex and then the article in one
			// frame): start on it. Opened by its hotkey: start on the categories. The game
			// opens HOME the first time the codex is shown.
			var current = CurrentHistoryEntry(View);
			if (current != null && !ReferenceEquals(current, s_laidOut) && View.activeEntryID != "HOME") {
				Opened(null, byKey: false);
				return;
			}
			s_laidOut = current;
			s_laidOutId = View.activeEntryID;
		}

		public override void OnFocus() {
			base.OnFocus();
			// Typed letters are type-ahead's, not the game's search field's.
			View.searchInputField.DeactivateInputField();
		}

		public override void OnUpdate() {
			base.OnUpdate();
			var current = CurrentHistoryEntry(View);
			if (ReferenceEquals(current, s_laidOut)) return;
			// The game opened an article. Its refresh of the article being read, on every
			// unlock while the codex is open, keeps the player's place.
			if (View.activeEntryID == s_laidOutId) {
				s_laidOut = current;
				return;
			}
			Opened(null, byKey: false);
		}

		private static CodexScreen.HistoryEntry CurrentHistoryEntry(CodexScreen view) {
			int at = view.currentHistoryIdx;
			return at >= 0 && at < view.history.Count ? view.history[at] : null;
		}

		private static CodexEntry ActiveEntry(CodexScreen view) {
			string id = view.activeEntryID;
			return id != null && CodexCache.entries.TryGetValue(id, out var entry) ? entry : null;
		}

		/// <summary>
		/// An article has just opened: focus goes to its top, or to the opened
		/// sub-entry's section. The game names a history entry after the sub-entry
		/// it was opened on, which is how a sub-entry opened by the game or by
		/// history is found.
		/// </summary>
		private void Opened(SubEntry sub, bool byKey) {
			s_laidOut = CurrentHistoryEntry(View);
			s_laidOutId = View.activeEntryID;
			var entry = ActiveEntry(View);
			var lines = CodexArticle.Lines(entry);
			if (sub == null && entry != null && s_laidOut != null) sub = SubEntryNamed(entry, s_laidOut.name);
			CodexLine target = sub != null ? CodexArticle.SubEntryStart(lines, entry, sub) : null;
			if (target == null && lines.Count > 0) target = lines[0];
			Navigation.FocusNode(target != null ? target.Id : NoArticleId, byKey: byKey, on: this);
		}

		private static SubEntry SubEntryNamed(CodexEntry entry, string name) {
			if (entry.subEntries == null || string.IsNullOrEmpty(name)) return null;
			if (name == STRINGS.UI.StripLinkFormatting(entry.name)) return null;
			foreach (var sub in entry.subEntries)
				if (STRINGS.UI.StripLinkFormatting(sub.name) == name) return sub;
			return null;
		}

		// ---- keys ----

		private static CodexDatabaseScreen FocusedCodex => ScreenManager.Focused as CodexDatabaseScreen;

		private static void SwitchPart() {
			var screen = FocusedCodex;
			if (screen == null) return;
			if (Equals(Navigation.FocusedStop, ContentStop)) screen.RevealArticle();
			else Navigation.FocusStop(ContentStop, byKey: true);
		}

		// The game's back and forward buttons. At either end the game refuses the click with
		// its own sound, and the key says why.
		private static void History(bool back) {
			var screen = FocusedCodex;
			if (screen == null) return;
			var view = screen.View;
			bool can = back ? view.currentHistoryIdx > 0 : view.currentHistoryIdx < view.history.Count - 1;
			var button = back ? view.backButtonButton : view.fwdButtonButton;
			if (!Press.Click(button)) {
				Log.Error("Codex: the game's " + (back ? "back" : "forward") + " button is not shown");
				return;
			}
			if (!can) {
				Tts.Speak(back ? STRINGS.ONIACCESS.CODEX.NO_BACK : STRINGS.ONIACCESS.CODEX.NO_FORWARD, SpeechKind.KeyAnswer);
				return;
			}
			screen.Opened(null, byKey: true);
		}

		// ---- the categories ----

		private static ControlId CategoryId(CodexEntry category) =>
			ControlId.Referenced(category, "codex.cat:" + category.id);

		private static string EntryKey(string parentKey, CodexEntry entry) => parentKey + "/" + entry.id;

		private static string SubKey(string entryKey, SubEntry sub) => entryKey + "//" + sub.id;

		// Categories nest as deep as the game's data makes them, with no limit. A category
		// that lists itself, directly or through others, would nest without end: that is a
		// fault in the data, reported once, and the repeat is not listed again inside itself.
		private static readonly HashSet<string> s_loopsReported = new HashSet<string>();

		private static bool Loops(CodexEntry entry, HashSet<CodexEntry> ancestors) {
			if (!ancestors.Contains(entry)) return false;
			if (s_loopsReported.Add(entry.id))
				Log.Error("Codex: the category '" + entry.id + "' lists itself among its own entries");
			return true;
		}

		protected override void Build(GraphBuilder b, CodexScreen view) {
			if (_reveal != null) {
				foreach (var id in _reveal) b.Open(id);
				_reveal = null;
			}
			BuildCategories(b);
			BuildContent(b, view);
		}

		private void BuildCategories(GraphBuilder b) {
			b.BeginStop(CategoriesStop);
			b.PushContext(STRINGS.ONIACCESS.CODEX.CATEGORIES_TAB);
			var tree = Tree();
			foreach (var category in tree.TopCategories()) {
				var id = CategoryId(category);
				b.BeginGroup(id, GraphNodes.Group(() => CodexTree.CategoryName(category), foundByName: true));
				if (b.IsExpanded(id)) {
					var ancestors = new HashSet<CodexEntry> { category };
					foreach (var entry in tree.EntriesIn(category))
						DeclareEntry(b, tree, entry, (string)id.StructuralKey, ancestors);
				}
				b.EndGroup();
			}
			b.PopContext();
		}

		private void DeclareEntry(GraphBuilder b, CodexTree tree, CodexEntry entry, string parentKey, HashSet<CodexEntry> ancestors) {
			string key = EntryKey(parentKey, entry);
			var id = ControlId.Referenced(entry, key);
			if (tree.IsCategory(entry)) {
				if (Loops(entry, ancestors)) return;
				b.BeginGroup(id, GraphNodes.Group(() => CodexHelper.EntryName(entry), foundByName: true));
				if (b.IsExpanded(id)) {
					ancestors.Add(entry);
					// A category's own entry among its entries is the category itself, its group line.
					foreach (var child in tree.EntriesIn(entry))
						if (child != entry) DeclareEntry(b, tree, child, key, ancestors);
					ancestors.Remove(entry);
				}
				b.EndGroup();
				return;
			}

			var subs = tree.SubEntriesOf(entry);
			if (subs.Count < 2) {
				var node = GraphNodes.Text(() => CodexHelper.EntryName(entry));
				node.OnActivate = () => OpenEntry(entry, null);
				b.AddItem(id, node);
				return;
			}
			var header = GraphNodes.Group(() => CodexHelper.EntryName(entry), foundByName: true);
			header.OnActivate = () => OpenEntry(entry, null);
			b.BeginGroup(id, header);
			if (b.IsExpanded(id))
				foreach (var sub in subs) {
					var node = GraphNodes.Text(() => CodexHelper.SubEntryName(sub));
					node.OnActivate = () => OpenEntry(entry, sub);
					b.AddItem(ControlId.Referenced(sub, SubKey(key, sub)), node);
				}
			b.EndGroup();
		}

		/// <summary>
		/// Open an entry, or one of its sub-entries, by pressing its button in the
		/// game's navigator. A sub-entry's button shows only while the game's
		/// search finds it, so a sub-entry is otherwise opened by its entry's
		/// button and focus goes to its section. A closed category of the
		/// navigator is opened first by its own toggle, as a player would.
		/// </summary>
		private void OpenEntry(CodexEntry entry, SubEntry sub) {
			if (sub != null && View.subEntryButtons.TryGetValue(sub, out var subGo) && subGo.activeInHierarchy) {
				Press.Click(subGo.GetComponent<KButton>());
			} else if (!PressEntryButton(entry)) {
				// The game's navigator has no button for this entry: it lists entries two
				// categories deep (a building under its build category) only in a search, and a
				// player reaches them by the links on their category's page. So this follows
				// that link: CodexScreen.ChangeArticle, as the game's link handler calls it (an
				// allowed direct call, see docs/decisions.md).
				View.ChangeArticle(entry.id, playClickSound: true);
			}
			Opened(sub, byKey: true);
		}

		private bool PressEntryButton(CodexEntry entry) {
			if (!View.entryButtons.TryGetValue(entry, out var go) || !go.activeSelf) return false;
			if (!go.activeInHierarchy) OpenNavigatorCategory(go.transform.parent.gameObject);
			var button = go.GetComponent<KButton>();
			if (!Press.Shown(button)) return false;
			Press.Click(button);
			return true;
		}

		// Press the expand toggle of the navigator category whose list holds the button.
		private void OpenNavigatorCategory(GameObject content) {
			foreach (var header in View.categoryHeaders) {
				var refs = header.GetComponent<HierarchyReferences>();
				if (refs.GetReference("Content").gameObject != content) continue;
				Press.Click(refs.GetReference<MultiToggle>("ExpandToggle"));
				return;
			}
		}

		/// <summary>Focus the article being read in the categories list, opening the
		/// groups it is in; the top of the list when the article is not in it (HOME).</summary>
		private void RevealArticle() {
			string target = View.activeEntryID;
			var tree = Tree();
			var path = new List<ControlId>();
			foreach (var top in tree.TopCategories()) {
				var id = CategoryId(top);
				if (top.id == target) {
					Navigation.FocusNode(id, byKey: true, on: this);
					return;
				}
				path.Add(id);
				var found = FindEntry(tree, top, (string)id.StructuralKey, target, path, new HashSet<CodexEntry>());
				if (found != null) {
					_reveal = path;
					Navigation.FocusNode(found, byKey: true, on: this);
					return;
				}
				path.RemoveAt(path.Count - 1);
			}
			Navigation.FocusStop(CategoriesStop, byKey: true);
		}

		// The line of an entry with this id under a category, with the groups on the way added
		// to path; null when it is not there. The ids are the ones DeclareEntry gives.
		private static ControlId FindEntry(CodexTree tree, CodexEntry category, string categoryKey, string target, List<ControlId> path, HashSet<CodexEntry> ancestors) {
			ancestors.Add(category);
			try {
				foreach (var entry in tree.EntriesIn(category)) {
					if (entry == category) continue;
					string key = EntryKey(categoryKey, entry);
					var id = ControlId.Referenced(entry, key);
					bool isCategory = tree.IsCategory(entry);
					if (isCategory && Loops(entry, ancestors)) continue;
					if (entry.id == target) return id;
					if (!isCategory) continue;
					path.Add(id);
					var found = FindEntry(tree, entry, key, target, path, ancestors);
					if (found != null) return found;
					path.RemoveAt(path.Count - 1);
				}
				return null;
			} finally {
				ancestors.Remove(category);
			}
		}

		// ---- the content ----

		private void BuildContent(GraphBuilder b, CodexScreen view) {
			b.BeginStop(ContentStop);
			b.PushContext(STRINGS.ONIACCESS.CODEX.CONTENT_TAB);
			var lines = CodexArticle.Lines(ActiveEntry(view));
			if (lines.Count == 0) {
				b.AddLabel(NoArticleId, () => STRINGS.ONIACCESS.CODEX.NO_ARTICLE);
			} else {
				// A heading starts a region: Ctrl+Up and Ctrl+Down jump between headings.
				b.SetRegion("codex.region:top");
				foreach (var line in lines) {
					if (line.Heading) b.SetRegion(line.Id.StructuralKey);
					var node = line.Heading ? GraphNodes.Heading(() => line.Text) : GraphNodes.Text(() => line.Text);
					if (line.Tooltip != null) node.WithTooltip(() => line.Tooltip);
					if (line.Links != null || line.Video != null) node.OnActivate = () => Activate(line);
					if (line.Shown != null) node.Target = line.Shown;
					b.AddItem(line.Id, node);
				}
			}
			b.PopContext();
		}

		private void Activate(CodexLine line) {
			if (line.Video != null) {
				PlayVideo(line);
				return;
			}
			var links = CodexArticle.FollowableLinks(line);
			if (links.Count == 0) {
				Press.Refused();
				return;
			}
			if (links.Count == 1) {
				Follow(links[0].Id);
				return;
			}
			Press.Sound("HUD_Click_Open");
			// Each link of the line, also two to the same article, as the line shows them.
			var numbered = new List<(int at, TextLink link)>();
			for (int i = 0; i < links.Count; i++) numbered.Add((i, links[i]));
			LinkList.Open(this, () => string.Format(STRINGS.ONIACCESS.CODEX.LINK_MENU, links.Count), numbered,
				x => string.IsNullOrEmpty(x.link.Text) ? x.link.Id : x.link.Text, x => "codex.link:" + x.at + ":" + x.link.Id, x => Follow(x.link.Id));
		}

		/// <summary>
		/// Follow a link to an entry or a sub-entry. The game's link handler needs
		/// the mouse over the text, so this calls what it calls:
		/// <c>CodexScreen.ChangeArticle(id, playClickSound: true)</c> (an allowed
		/// direct call, see docs/decisions.md). A link to a sub-entry lands on its section.
		/// </summary>
		private void Follow(string id) {
			var sub = CodexCache.entries.ContainsKey(id) ? null : CodexCache.FindSubEntry(id);
			View.ChangeArticle(id, playClickSound: true);
			Opened(sub, byKey: true);
		}

		// The video's own button in the content pane, which plays it.
		private void PlayVideo(CodexLine line) {
			var clip = Assets.GetVideo(line.Video.name);
			if (line.Shown != null)
				foreach (var widget in line.Shown.GetComponentsInChildren<VideoWidget>())
					if (widget.clip == clip) {
						Press.Click(widget.button);
						return;
					}
			Press.Refused();
			Log.Error("Codex: no video button for " + line.Video.name + " in the article " + View.activeEntryID);
		}
	}
}
