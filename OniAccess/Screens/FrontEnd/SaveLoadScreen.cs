using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The game's load screen. It shows one of three views at a time, and the
	/// screen declares the one the game shows now:
	///
	/// - The migration panel, while the game offers to move old saves that lie
	///   loose in the save folder. It covers everything else and is declared
	///   alone: its texts, then the buttons it shows.
	/// - The colony list (<c>colonyListRoot</c>): the save info and convert-all
	///   buttons, one line per colony, Load More.
	/// - One colony (<c>colonyViewRoot</c>): its saves, newest first, with the
	///   Back button, and as a second Tab stop the details of the save the game
	///   has selected, with its Load and Delete buttons.
	///
	/// Enter on a colony presses its button, which opens the colony with its
	/// newest save selected. Landing on a save presses its row, which is what fills
	/// the detail panel; Enter goes to the details. Escape in the colony view goes
	/// back as the game's Back button does, one level at a time: from the details
	/// to the save they show, from the saves to the colony list. Everywhere else
	/// Escape is the game's, which closes the screen.
	///
	/// The game keeps the parts of these views in <c>HierarchyReferences</c>
	/// that hold <c>RectTransform</c>s, so a reference is read untyped and its
	/// <c>LocText</c> or <c>KButton</c> taken from its object.
	///
	/// The game also activates this screen during <c>MainMenu.OnSpawn</c>, to
	/// look for old saves. With none, it deactivates the screen again within the
	/// same call, so the screen never counts as open. With some, it stays active
	/// with the migration panel up, over the main menu, and takes every key: that
	/// is an open, and the panel is read.
	/// </summary>
	public sealed class SaveLoadScreen: GameScreen<LoadScreen> {
		private const string MigrationStop = "migration";
		private const string ColoniesStop = "colonies";
		private const string SavesStop = "saves";
		private const string DetailsStop = "details";

		public SaveLoadScreen(LoadScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.SAVE_LOAD;

		// In a colony the mod goes back itself, one level at a time (see GetActions).
		// Asked by the input layer every frame, also in the frame the game has
		// destroyed the screen (after the last save of the last colony is deleted).
		public override bool BackGoesToGame => View == null || View.colonyViewRoot == null
			|| MigrationShown(View) || !Press.Shown(View.colonyViewRoot.transform);

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Back);
		}

		protected override void Build(GraphBuilder b, LoadScreen view) {
			if (MigrationShown(view)) {
				Migration(b, view);
				return;
			}
			if (Press.Shown(view.colonyListRoot.transform)) Colonies(b, view);
			if (Press.Shown(view.colonyViewRoot.transform)) {
				Saves(b, view);
				Details(b, view, this);
			}
		}

		// ---- the migration panel ----

		private static bool MigrationShown(LoadScreen view) => Press.Shown(view.migrationPanelRefs);

		private static void Migration(GraphBuilder b, LoadScreen view) {
			var panel = view.migrationPanelRefs;
			var count = Ref<LocText>(panel, "CountText");
			b.BeginStop(MigrationStop);
			b.Line(count);
			b.Line(Ref<LocText>(panel, "InfoText"));
			foreach (string name in new[] { "MigrateSaves", "Continue", "MoreInfo", "OpenSaves" }) {
				var button = Ref<KButton>(panel, name);
				var node = b.Button(button);
				var press = node.OnActivate;
				node.OnActivate = () => {
					press();
					// Continue closes the panel and leaves the colony list. Migrate hides
					// itself and writes its result into the count text.
					if (!Press.Shown(panel)) Navigation.FocusStop(ColoniesStop, byKey: true);
					else if (!Press.Shown(button)) Navigation.FocusNode(ControlNodes.Id(count), byKey: true);
				};
			}
		}

		// ---- the colony list ----

		private static void Colonies(GraphBuilder b, LoadScreen view) {
			b.BeginStop(ColoniesStop);
			b.Button(view.colonyInfoButton, () => Named(view.colonyInfoButton, () => STRINGS.ONIACCESS.SAVE_LOAD.SAVE_INFO));
			b.Button(view.colonyCloudButton, () => Named(view.colonyCloudButton, () => STRINGS.ONIACCESS.SAVE_LOAD.CONVERT_ALL_TO_CLOUD));
			b.Button(view.colonyLocalButton, () => Named(view.colonyLocalButton, () => STRINGS.ONIACCESS.SAVE_LOAD.CONVERT_ALL_TO_LOCAL));

			// The game's colony rows, in the order it shows them. They come from a
			// pool, so one row object stands for different colonies in turn: a
			// colony line is known by the colony's name, not by its row.
			var root = view.saveButtonRoot.transform;
			for (int i = 0; i < root.childCount; i++) {
				var child = root.GetChild(i);
				if (child == view.loadMoreButton.transform || !child.gameObject.activeInHierarchy) continue;
				var entry = child.GetComponent<HierarchyReferences>();
				if (entry == null) continue;
				Colony(b, view, entry);
			}

			b.Button(view.loadMoreButton);
		}

		private static void Colony(GraphBuilder b, LoadScreen view, HierarchyReferences entry) {
			var title = Ref<LocText>(entry, "HeaderTitle");
			string name = Spoken.Text(title);
			var button = Ref<KButton>(entry, "Button");
			var texts = new[] { title, Ref<LocText>(entry, "SaveTitle"), Ref<LocText>(entry, "HeaderDate"), Ref<LocText>(entry, "LocationText") };
			var dlcIcons = entry.transform.Find("Header/DlcIcons");
			var node = ControlNodes.Button(button, () => Join(texts))
				.WithTooltip(() => IconTooltips(dlcIcons));
			node.SearchText = () => Spoken.Text(title);
			node.OnActivate = () => {
				Press.Click(button);
				// The game opens the colony with its newest save selected.
				if (Press.Shown(view.colonyViewRoot.transform) && view.selectedSave != null)
					Navigation.FocusNode(SaveId(view.selectedSave.button), byKey: true);
			};
			b.AddItem(ColonyId(name), node);

			// The colony's own conversion, shown while cloud saves are: one of the
			// two, by where the colony is now. Each is a picture with a tooltip.
			b.Button(Ref<KButton>(entry, "CloudButton"),
				() => Named(Ref<KButton>(entry, "CloudButton"), () => global::STRINGS.UI.FRONTEND.LOADSCREEN.CONVERT_COLONY_TO_LOCAL, tooltip: true),
				id: ControlId.Structural("colony.cloud:" + name));
			b.Button(Ref<KButton>(entry, "LocalButton"),
				() => Named(Ref<KButton>(entry, "LocalButton"), () => global::STRINGS.UI.FRONTEND.LOADSCREEN.CONVERT_COLONY_TO_CLOUD, tooltip: true),
				id: ControlId.Structural("colony.local:" + name));
		}

		private static ControlId ColonyId(string name) => ControlId.Structural("colony:" + name);

		// ---- one colony ----

		private static HierarchyReferences ColonyView(LoadScreen view) => view.colonyViewRoot.GetComponent<HierarchyReferences>();

		private static void Saves(GraphBuilder b, LoadScreen view) {
			var refs = ColonyView(view);
			b.BeginStop(SavesStop);
			b.PushContext(Spoken.Text(Ref<LocText>(refs, "ColonyTitle")));
			foreach (var row in SaveRows(view)) Save(b, view, row);
			var back = Ref<KButton>(refs, "Back");
			b.Button(back).OnActivate = () => GoBack(view);
			b.PopContext();
		}

		// The rows of the colony shown now, in the game's order. When the game
		// shows a colony again (after a delete) it destroys the old rows at the end
		// of the frame and makes the new ones after them, so the rows of the colony
		// shown now are the last as many rows as it has saves.
		private static List<KButton> SaveRows(LoadScreen view) {
			var rows = new List<KButton>();
			var content = ColonyView(view).GetReference("Content").transform;
			for (int i = 0; i < content.childCount; i++) {
				var child = content.GetChild(i);
				if (!child.name.Contains("Clone") || !child.gameObject.activeSelf) continue;
				rows.Add(child.GetComponent<KButton>());
			}
			int count = view.currentColony == null ? 0 : view.currentColony.Count;
			if (rows.Count > count) rows.RemoveRange(0, rows.Count - count);
			return rows;
		}

		private static void Save(GraphBuilder b, LoadScreen view, KButton row) {
			var refs = row.GetComponent<HierarchyReferences>();
			var newest = Ref<Component>(refs, "NewestLabel");
			var auto = Ref<Component>(refs, "AutoLabel");
			var name = Ref<LocText>(refs, "SaveText");
			var date = Ref<LocText>(refs, "DateText");
			var dlcIcons = refs.GetReference("DLCIconPrefab").transform.parent;
			var node = ControlNodes.Button(row, () => {
				var parts = new List<string>();
				if (Press.Shown(newest)) parts.Add(STRINGS.ONIACCESS.SAVE_LOAD.NEWEST);
				if (Press.Shown(auto)) parts.Add(STRINGS.ONIACCESS.SAVE_LOAD.AUTO_SAVE);
				parts.Add(Join(name, date));
				return string.Join(", ", parts);
			}).WithTooltip(() => IconTooltips(dlcIcons));
			node.SearchText = () => Spoken.Text(name);
			// The row's click selects the save and fills the detail panel.
			node.SelectsOnLanding(row, () => view.selectedSave != null && view.selectedSave.button == row,
				() => Navigation.FocusNode(ControlNodes.Id(Ref<LocText>(ColonyView(view), "Title")), byKey: true));
			b.AddItem(SaveId(row), node);
		}

		// A save row is known by its file name and whether it is an auto-save: the
		// game makes every row anew when it shows the colony again.
		private static ControlId SaveId(KButton row) {
			var refs = row.GetComponent<HierarchyReferences>();
			bool auto = Ref<Component>(refs, "AutoLabel").gameObject.activeSelf;
			return ControlId.Referenced(row.gameObject, (auto ? "save.auto:" : "save:") + Spoken.Text(Ref<LocText>(refs, "SaveText")));
		}

		private static void Details(GraphBuilder b, LoadScreen view, Screen screen) {
			var selected = view.selectedSave?.button;
			if (selected == null) return; // the game shows no save's details
			var refs = ColonyView(view);
			b.BeginStop(DetailsStop);
			foreach (string name in new[] { "Title", "Date", "InfoWorld", "InfoCycles", "InfoDupes", "FileSize", "Filename", "AutoInfo" })
				b.Line(Ref<LocText>(refs, name));
			var load = Ref<KButton>(selected.GetComponent<HierarchyReferences>(), "LoadButton");
			b.Button(load, () => Named(load, () => global::STRINGS.UI.FRONTEND.LOADSCREEN.TITLE));
			var delete = Ref<KButton>(refs, "DeleteButton");
			var deleteNode = b.Button(delete, () => Named(delete, () => STRINGS.ONIACCESS.SAVE_LOAD.DELETE));
			deleteNode.OnActivate = () => {
				var row = view.selectedSave.button;
				Press.Click(delete);
				// The game asks first. Focus goes to the save's row, quietly, before
				// the question is read: when the player confirms, the row is gone and
				// focus lands on its neighbour; when they cancel, it is back on the save.
				Navigation.FocusNode(SaveId(row), quiet: true, on: screen);
			};
		}

		// ---- Escape in a colony ----

		private void Back() {
			var view = View;
			if (Equals(Navigation.FocusedStop, DetailsStop) && view.selectedSave != null) {
				Navigation.FocusNode(SaveId(view.selectedSave.button), byKey: true);
				return;
			}
			GoBack(view);
		}

		// Press the colony view's Back button, which shows the colony list again,
		// and land on the colony that was open.
		private static void GoBack(LoadScreen view) {
			string name = view.currentColony != null && view.currentColony.Count > 0 ? view.currentColony[0].BaseName : null;
			Press.Click(Ref<KButton>(ColonyView(view), "Back"));
			if (name != null && !Press.Shown(view.colonyViewRoot.transform))
				Navigation.FocusNode(ColonyId(name), byKey: true);
		}

		// ---- reading the game's views ----

		// A part of a view the game keeps in HierarchyReferences. The reference may
		// be the part itself or the RectTransform of its object.
		private static T Ref<T>(HierarchyReferences refs, string name) where T : Component =>
			refs.GetReference(name).GetComponent<T>();

		// The texts the game shows, joined with commas.
		private static string Join(params LocText[] texts) {
			var parts = new List<string>();
			foreach (var text in texts) {
				if (!Press.Shown(text)) continue;
				string line = Spoken.Text(text);
				if (!Spoken.IsBlank(line)) parts.Add(line);
			}
			return string.Join(", ", parts);
		}

		// The tooltips of the content icons the game shows beside a colony or a
		// save ("Spaced Out save").
		private static string IconTooltips(Transform icons) {
			var parts = new List<string>();
			for (int i = 0; i < icons.childCount; i++) {
				var icon = icons.GetChild(i);
				if (!icon.gameObject.activeInHierarchy) continue;
				var tooltip = icon.GetComponent<ToolTip>();
				if (tooltip == null) continue;
				string text = Spoken.Tooltip(tooltip);
				if (!Spoken.IsBlank(text)) parts.Add(text);
			}
			return parts.Count == 0 ? null : string.Join(", ", parts);
		}

		// The text inside a button, or for a button that is only a picture its
		// tooltip where asked, or the given name.
		private static string Named(KButton button, System.Func<string> fallback, bool tooltip = false) {
			string text = Spoken.Texts(button);
			if (!Spoken.IsBlank(text)) return text;
			if (tooltip) {
				text = Spoken.Tooltip(button);
				if (!Spoken.IsBlank(text)) return text;
			}
			return fallback();
		}
	}
}
