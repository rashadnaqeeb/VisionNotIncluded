using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// The resource browser (the game's <c>AllResourcesScreen</c>): the resources pinned on
	/// the active world first, then the game's categories, each a group of the game's rows
	/// for its resources (the game lists a resource under one category).
	///  - A category says its total and trend; a resource its total, what is reserved and
	///    what is left, and its trend.
	///  - Space presses a resource's pin toggle (pinning clears its "new" mark, as the game
	///    does). Shift+N presses its notify toggle. Shift+C presses the pinned panel's
	///    clear-all button.
	///  - Enter on a resource lists where it is; Enter on a place closes the browser and moves
	///    the tile cursor there.
	/// Type-ahead finds resources from anywhere, never the pinned copies.
	/// </summary>
	public sealed class ResourcesScreen: GameScreen<AllResourcesScreen> {
		public static readonly InputCategory Keys = new InputCategory("resources");
		private static readonly InputCategory[] Categories = { Keys, InputCategory.UI };
		private const string PinKey = "resources.pin";
		private const string NotifyKey = "resources.notify";

		public ResourcesScreen(AllResourcesScreen view) : base(view) { }

		public static void RegisterInput() {
			InputManager.Register(PinKey, () => STRINGS.ONIACCESS.RESOURCES.HELP_PIN, Keys, () => {
				if (!Navigation.RunKey(PinKey)) Press.Refused();
			}).AddBinding(KeyCode.Space);
			InputManager.Register(NotifyKey, () => STRINGS.ONIACCESS.RESOURCES.HELP_NOTIFY, Keys, () => {
				if (!Navigation.RunKey(NotifyKey)) Press.Refused();
			}).AddBinding(KeyCode.N, shift: true);
			InputManager.Register("resources.clear_pins", () => STRINGS.ONIACCESS.RESOURCES.HELP_CLEAR_PINS, Keys, ClearPins)
				.AddBinding(KeyCode.C, shift: true);
		}

		public override string ScreenName => STRINGS.ONIACCESS.RESOURCES.BROWSER_TITLE;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;

		public override void OnFocus() {
			base.OnFocus();
			// Typed letters are type-ahead's, not the game's search field's.
			View.searchInputField.DeactivateInputField();
		}

		private static WorldInventory Inventory => ClusterManager.Instance.activeWorld.worldInventory;

		// The pinned panel's clear-all, which unpins everything and clears the "new" marks.
		// Where the side panel does not show it, each pinned resource's own toggle is pressed.
		private static void ClearPins() {
			if (!(ScreenManager.Focused is ResourcesScreen screen)) return;
			if (Inventory.pinnedResources.Count == 0) return; // silent with nothing pinned, as today
			var panel = PinnedResourcesPanel.Instance;
			if (panel != null && Press.Shown(panel.clearAllButton)) Press.Click(panel.clearAllButton);
			else
				foreach (var tag in new List<Tag>(Inventory.pinnedResources))
					if (screen.View.resourceRows.TryGetValue(tag, out var row)) screen.PressRow(row.pinToggle, row);
			Press.Sound("HUD_Click_Deselect");
			Tts.Speak(STRINGS.ONIACCESS.RESOURCES.ALL_UNPINNED, SpeechKind.KeyAnswer);
		}

		// A resource's toggles take no click while its category is folded away in the game; the
		// category is unfolded first, as a player would.
		private void PressRow(MultiToggle toggle, AllResourcesScreen.ResourceRow row) {
			if (!toggle.gameObject.activeInHierarchy) {
				var fold = row.GameObject.GetComponentInParent<FoldOutPanel>();
				if (fold != null) Press.Click(fold.GetComponentInChildren<MultiToggle>());
			}
			Press.Click(toggle);
		}

		protected override void Build(GraphBuilder b, AllResourcesScreen view) {
			b.BeginStop("resources");
			var pinned = new List<Tag>(Inventory.pinnedResources);
			if (pinned.Count > 0) {
				pinned.Sort((x, y) => x.ProperNameStripLink().CompareTo(y.ProperNameStripLink()));
				var pinnedId = ControlId.Structural("pinned");
				var heading = GraphNodes.Group(() => STRINGS.ONIACCESS.RESOURCES.PINNED);
				heading.ExcludeFromSearch = true;
				b.BeginGroup(pinnedId, heading);
				foreach (var tag in pinned)
					if (view.resourceRows.TryGetValue(tag, out var row)) Resource(b, view, row, "pinned:", inPinned: true);
				b.EndGroup();
			}

			// The game's categories that show, in its order (by name).
			var categories = new List<AllResourcesScreen.CategoryRow>();
			foreach (var row in view.categoryRows.Values)
				if (row.GameObject.activeSelf) categories.Add(row);
			categories.Sort((x, y) => x.GameObject.transform.GetSiblingIndex().CompareTo(y.GameObject.transform.GetSiblingIndex()));
			foreach (var category in categories) {
				var tag = category.Tag;
				var header = GraphNodes.Group(() => ResourceHelper.BuildCategoryLabel(tag));
				header.ExcludeFromSearch = true;
				var id = ControlId.Referenced(category.GameObject, "category:" + tag);
				b.BeginGroup(id, header);
				// The game's resource rows under this category, in its order.
				var container = category.FoldOutPanel.container.transform;
				var rows = new List<AllResourcesScreen.ResourceRow>();
				foreach (var row in view.resourceRows.Values)
					if (row.GameObject.transform.parent == container && row.GameObject.activeSelf) rows.Add(row);
				rows.Sort((x, y) => x.Tag.ProperNameStripLink().CompareTo(y.Tag.ProperNameStripLink()));
				foreach (var row in rows) Resource(b, view, row, "resource:", inPinned: false);
				b.EndGroup();
			}
		}

		private void Resource(GraphBuilder b, AllResourcesScreen view, AllResourcesScreen.ResourceRow row, string key, bool inPinned) {
			var tag = row.Tag;
			var node = GraphNodes.Text(() => Label(view, tag))
				.On(PinKey, () => PressRow(row.pinToggle, row), () => Inventory.pinnedResources.Contains(tag)
					? (string)STRINGS.ONIACCESS.RESOURCES.PINNED : STRINGS.ONIACCESS.RESOURCES.UNPINNED)
				.On(NotifyKey, () => PressRow(row.notificiationToggle, row), () => Inventory.notifyResources.Contains(tag)
					? (string)STRINGS.ONIACCESS.RESOURCES.NOTIFY_ON : STRINGS.ONIACCESS.RESOURCES.NOTIFY_OFF);
			node.SearchText = () => tag.ProperNameStripLink();
			node.ExcludeFromSearch = inPinned;
			node.Target = row.pinToggle;
			node.OnActivate = () => OpenPlaces(view, tag);
			b.AddItem(ControlId.Referenced(row.GameObject, key + tag), node);
		}

		private static string Label(AllResourcesScreen view, Tag tag) {
			var measure = view.units.TryGetValue(tag, out var unit) ? unit : GameUtil.MeasureUnit.mass;
			string label = ResourceHelper.BuildResourceLabel(tag, measure);
			return Inventory.notifyResources.Contains(tag) ? label + ", " + STRINGS.ONIACCESS.RESOURCES.NOTIFY_ON : label;
		}

		private void OpenPlaces(AllResourcesScreen view, Tag tag) {
			if (ResourceHelper.GetInstances(tag).Count == 0) {
				Press.Refused();
				Tts.Speak(STRINGS.ONIACCESS.RESOURCES.NO_INSTANCES, SpeechKind.KeyAnswer);
				return;
			}
			Press.Sound("HUD_Click_Open");
			var measure = view.units.TryGetValue(tag, out var unit) ? unit : GameUtil.MeasureUnit.mass;
			PushChild(new PlacesScreen(this, tag, measure));
		}

		/// <summary>Where a resource is on the active world, by cell, largest first. Enter closes
		/// the browser and moves the tile cursor to the place; Escape goes back.</summary>
		private sealed class PlacesScreen: Screen {
			private readonly ResourcesScreen _parent;
			private readonly Tag _tag;
			private readonly GameUtil.MeasureUnit _measure;

			public PlacesScreen(ResourcesScreen parent, Tag tag, GameUtil.MeasureUnit measure) {
				_parent = parent;
				_tag = tag;
				_measure = measure;
			}

			public override string Key => "resources.places";
			public override string ScreenName => _tag.ProperNameStripLink();
			public override int Layer => _parent.Layer;
			public override bool IsActive() => _parent.IsActive();

			public override IEnumerable<ElementAction> GetActions() {
				yield return new ElementAction(ActionIds.Back, () => _parent.RemoveChild(this));
			}

			public override void Build(GraphBuilder b) {
				b.BeginStop("places");
				foreach (var place in ResourceHelper.GetInstances(_tag)) {
					var entry = place;
					var node = GraphNodes.Button(() => Label(entry), () => Jump(entry.Cell));
					b.AddItem(ControlId.Structural("cell:" + entry.Cell), node);
				}
			}

			private string Label(ResourceHelper.InstanceEntry entry) {
				string amount = ResourceHelper.FormatAmount(entry.Amount, _measure);
				string at = GridCoordinates.Format(entry.Cell);
				return entry.Building != null
					? string.Format(STRINGS.ONIACCESS.RESOURCES.INSTANCE_IN_BUILDING, amount, entry.Building.GetProperName(), at)
					: string.Format(STRINGS.ONIACCESS.RESOURCES.INSTANCE_LOOSE, amount, at);
			}

			// The browser closes first, by its own close button, so the map has the keyboard
			// when the cursor speaks where it landed.
			private void Jump(int cell) {
				Press.Click(_parent.View.closeButton);
				ReturnPoint.Arm(TileCursor.Cell);
				TileCursor.JumpTo(cell, MoveCause.FromScreen);
			}
		}
	}
}
