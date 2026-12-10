using System.Collections.Generic;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.Screens.Common;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Graph;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Scanner.Custom {
	/// <summary>
	/// The manager of the player's own scanner categories: one line per category,
	/// by name, then "Create new". Enter on a category opens its editor; "Create
	/// new" makes "Custom category N" and opens its editor, and focus is on the
	/// new category when the editor closes. Opened from the settings
	/// (<see cref="Open"/>); Escape closes it.
	/// </summary>
	internal sealed class CustomCategoryManagerScreen: Screen {
		private static bool _open;
		// A category just made: focus goes to it when the editor closes.
		private string _focusOnReturn;

		/// <summary>Open the manager, over whatever is showing (the settings menu).</summary>
		public static void Open() {
			if (_open) return;
			_open = true;
			MapInput.PlaySound("HUD_Click_Open");
		}

		internal static void Reset() => _open = false;

		public override string Key => "scanner.custom_categories";
		public override string ScreenName => STRINGS.ONIACCESS.CUSTOM_CATEGORY.TITLE;
		public override int Layer => Layers.Mod + 10;
		public override bool IsActive() => _open;

		public override void OnPop() => _open = false;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => {
				_open = false;
				MapInput.PlaySound("HUD_Click_Close");
			});
		}

		public override void OnFocus() {
			base.OnFocus();
			if (_focusOnReturn == null) return;
			Navigation.FocusNode(RowId(_focusOnReturn), quiet: false);
			_focusOnReturn = null;
		}

		private static ControlId RowId(string id) => ControlId.Structural("category:" + id);

		public override void Build(GraphBuilder b) {
			foreach (var category in CustomCategoryStore.GetAll()) {
				string id = category.Id;
				string name = category.Name;
				b.AddItem(RowId(id), GraphNodes.Button(() => name, () => OpenEditor(id)));
			}
			var create = GraphNodes.Button(() => STRINGS.ONIACCESS.CUSTOM_CATEGORY.CREATE_NEW, Create);
			create.ExcludeFromSearch = true;
			b.AddItem(ControlId.Structural("create"), create);
		}

		private void Create() {
			var category = CustomCategoryStore.Add(CustomCategoryStore.NextDefaultName());
			_focusOnReturn = category.Id;
			OpenEditor(category.Id);
		}

		private void OpenEditor(string id) {
			MapInput.PlaySound("HUD_Click_Open");
			PushChild(new CustomCategoryEditorScreen(this, id));
		}
	}

	/// <summary>
	/// The editor of one of the player's own categories: its keywords (Enter
	/// removes one), "Add search keyword", one group per category of the
	/// taxonomy with "all" and each subcategory as a switch, "Rename" and
	/// "Delete". Every change is saved at once and counts from the next scanner
	/// key. Type-ahead finds the keywords and the taxonomy, not the commands.
	/// </summary>
	internal sealed class CustomCategoryEditorScreen: Screen {
		private readonly CustomCategoryManagerScreen _manager;
		private readonly string _id;

		public CustomCategoryEditorScreen(CustomCategoryManagerScreen manager, string id) {
			_manager = manager;
			_id = id;
		}

		public override string Key => "scanner.custom_category";
		public override string ScreenName => CustomCategoryStore.Find(_id)?.Name;
		public override int Layer => Layers.Mod + 10;
		public override bool IsActive() => true;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Close);
		}

		private void Close() {
			MapInput.PlaySound("HUD_Click_Close");
			_manager.RemoveChild(this);
		}

		private static string Text(LocString text) => text;

		public override void Build(GraphBuilder b) {
			var category = CustomCategoryStore.Find(_id);
			if (category == null) return;

			foreach (string keyword in category.Keywords) {
				string word = keyword;
				b.AddItem(ControlId.Structural("keyword:" + word), GraphNodes.Button(() => word, () => RemoveKeyword(word)));
			}
			var add = GraphNodes.Button(() => STRINGS.ONIACCESS.CUSTOM_CATEGORY.ADD_KEYWORD, AddKeyword);
			add.ExcludeFromSearch = true;
			b.AddItem(ControlId.Structural("add_keyword"), add);

			foreach (var def in ScannerSources.Taxonomy.Categories) {
				string catKey = def.Key;
				var groupId = ControlId.Structural("taxonomy:" + catKey);
				b.BeginGroup(groupId, GraphNodes.Group(def.Label));
				b.AddItem(ControlId.Structural("taxonomy:" + catKey + ":all"), GraphNodes.Toggle(
					ScannerSources.Taxonomy.AllLabel,
					() => IsAll(catKey),
					() => SetAll(catKey)));
				foreach (var sub in def.Subcategories) {
					string subKey = sub.Key;
					b.AddItem(ControlId.Structural("taxonomy:" + catKey + ":" + subKey), GraphNodes.Toggle(
						sub.Label,
						() => IsSub(catKey, subKey),
						() => SetSub(catKey, subKey)));
				}
				b.EndGroup();
			}

			var rename = GraphNodes.Button(() => STRINGS.ONIACCESS.CUSTOM_CATEGORY.RENAME, Rename);
			rename.ExcludeFromSearch = true;
			b.AddItem(ControlId.Structural("rename"), rename);
			var delete = GraphNodes.Button(() => STRINGS.ONIACCESS.CUSTOM_CATEGORY.DELETE, Delete);
			delete.ExcludeFromSearch = true;
			b.AddItem(ControlId.Structural("delete"), delete);
		}

		private bool IsAll(string category) {
			var c = CustomCategoryStore.Find(_id);
			return c != null && CustomCategoryStore.IsAllSelected(c, category);
		}

		private bool IsSub(string category, string subcategory) {
			var c = CustomCategoryStore.Find(_id);
			return c != null && CustomCategoryStore.IsSubSelected(c, category, subcategory);
		}

		private void SetAll(string category) {
			MapInput.PlaySound("HUD_Click");
			CustomCategoryStore.SetAll(_id, category, !IsAll(category));
		}

		private void SetSub(string category, string subcategory) {
			MapInput.PlaySound("HUD_Click");
			CustomCategoryStore.SetSub(_id, category, subcategory, !IsSub(category, subcategory));
		}

		private void RemoveKeyword(string keyword) {
			CustomCategoryStore.RemoveKeyword(_id, keyword);
			MapInput.PlaySound("HUD_Click_Close");
			Tts.Speak(string.Format(Text(STRINGS.ONIACCESS.CUSTOM_CATEGORY.KEYWORD_REMOVED), keyword), SpeechKind.KeyAnswer);
		}

		private void AddKeyword() {
			TextPrompt.Open(STRINGS.ONIACCESS.CUSTOM_CATEGORY.KEYWORD_PROMPT, "", text => {
				switch (CustomCategoryStore.AddKeyword(_id, text)) {
					case CustomCategoryStore.KeywordResult.Added:
						Tts.Speak(string.Format(Text(STRINGS.ONIACCESS.CUSTOM_CATEGORY.KEYWORD_ADDED), text.Trim()), SpeechKind.KeyAnswer);
						break;
					case CustomCategoryStore.KeywordResult.Duplicate:
						Tts.Speak(string.Format(Text(STRINGS.ONIACCESS.CUSTOM_CATEGORY.KEYWORD_DUPLICATE), text.Trim()), SpeechKind.KeyAnswer);
						break;
					case CustomCategoryStore.KeywordResult.Gone:
						Tts.Speak(STRINGS.ONIACCESS.SCANNER.INVALID, SpeechKind.KeyAnswer);
						break;
					// Blank: nothing was typed; nothing to say.
				}
			});
		}

		private void Rename() {
			var category = CustomCategoryStore.Find(_id);
			if (category == null) {
				MapInput.Refuse(STRINGS.ONIACCESS.SCANNER.INVALID);
				return;
			}
			TextPrompt.Open(STRINGS.ONIACCESS.CUSTOM_CATEGORY.RENAME_PROMPT, category.Name, text => {
				if (text.Trim().Length == 0) return;
				if (CustomCategoryStore.Rename(_id, text))
					Tts.Speak(string.Format(Text(STRINGS.ONIACCESS.CUSTOM_CATEGORY.RENAMED), text), SpeechKind.KeyAnswer);
				else
					Tts.Speak(STRINGS.ONIACCESS.SCANNER.INVALID, SpeechKind.KeyAnswer);
			});
		}

		private void Delete() {
			string name = CustomCategoryStore.Find(_id)?.Name;
			if (name == null || !CustomCategoryStore.Delete(_id)) {
				MapInput.Refuse(STRINGS.ONIACCESS.SCANNER.INVALID);
				return;
			}
			Tts.Speak(string.Format(Text(STRINGS.ONIACCESS.CUSTOM_CATEGORY.DELETED), name), SpeechKind.KeyAnswer);
			Close();
		}
	}
}
