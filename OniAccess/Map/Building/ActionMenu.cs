using System;
using System.Collections.Generic;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.UI;
using OniAccess.UI.Graph;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Building {
	/// <summary>One line of a group another area adds to the action menu (a tool).</summary>
	public readonly struct ActionMenuItem {
		/// <summary>Stable within its group (the tool's name): the line's identity.</summary>
		public readonly string Key;
		public readonly Func<string> Label;
		/// <summary>Run on Enter, after the menu has closed.</summary>
		public readonly System.Action Choose;

		public ActionMenuItem(string key, Func<string> label, System.Action choose) {
			Key = key;
			Label = label;
			Choose = choose;
		}
	}

	/// <summary>
	/// The action menu, opened with Tab on the map: the groups other areas
	/// register (the tools, the sandbox tools), then the game's build
	/// categories with their subcategories and buildings. Type-ahead finds any
	/// tool or building from any level.
	///
	/// Another area adds a group from its <c>RegisterScreens</c>:
	/// <code>
	/// ActionMenu.RegisterGroup("tools", () => STRINGS.ONIACCESS.BUILD_MENU.TOOLS_CATEGORY, ToolItems);
	/// </code>
	/// Groups are listed in registration order, before the build categories. A
	/// group whose items function yields nothing is left out. Enter on an item
	/// closes the menu, then runs its <see cref="ActionMenuItem.Choose"/>.
	/// </summary>
	public static class ActionMenu {
		private sealed class Group {
			public string Key;
			public Func<string> Name;
			public Func<IEnumerable<ActionMenuItem>> Items;
		}

		private static readonly List<Group> _groups = new List<Group>();

		public static void RegisterGroup(string key, Func<string> name, Func<IEnumerable<ActionMenuItem>> items) =>
			_groups.Add(new Group { Key = key, Name = name, Items = items });

		/// <summary>Whether the player has the menu open: the mod's own state.</summary>
		internal static bool IsOpen { get; private set; }

		// Where focus goes when the menu opens: a building (back from placing
		// it) or a category (the game asked for one), until the menu has shown it.
		private static BuildingDef _revealBuilding;
		private static HashedString _revealCategory = HashedString.Invalid;

		/// <summary>Open the menu at its top.</summary>
		public static void Open() => Open(null, HashedString.Invalid);

		/// <summary>Open the menu on a building (Tab while placing it).</summary>
		internal static void OpenOn(BuildingDef def) => Open(def, BuildMenu.CategoryOf(def));

		/// <summary>Open the menu on a category (the game's tutorials ask for one).</summary>
		internal static void OpenOn(HashedString category) => Open(null, category);

		private static void Open(BuildingDef def, HashedString category) {
			_revealBuilding = def;
			_revealCategory = category;
			if (IsOpen) {
				// Already open: only move to what was asked for.
				ActionMenuScreen.Reveal();
				return;
			}
			IsOpen = true;
			MapInput.PlaySound("HUD_Click_Open");
		}

		internal static void Close(bool sound = true) {
			if (!IsOpen) return;
			IsOpen = false;
			if (sound) MapInput.PlaySound("HUD_Click_Close");
		}

		/// <summary>The menu left the screen stack, by <see cref="Close"/> or because the game went away under it.</summary>
		internal static void Closed() {
			IsOpen = false;
			_revealBuilding = null;
			_revealCategory = HashedString.Invalid;
		}

		internal static void Reset() {
			_groups.Clear();
			Closed();
		}

		/// <summary>The items of a registered group now.</summary>
		internal static List<ActionMenuItem> ItemsOf(int index) => new List<ActionMenuItem>(_groups[index].Items());

		internal static int GroupCount => _groups.Count;

		internal static string GroupKey(int index) => _groups[index].Key;

		internal static Func<string> GroupName(int index) => _groups[index].Name;

		internal static BuildingDef TakeRevealBuilding() {
			var def = _revealBuilding;
			_revealBuilding = null;
			return def;
		}

		internal static HashedString TakeRevealCategory() {
			var category = _revealCategory;
			_revealCategory = HashedString.Invalid;
			return category;
		}

		internal static bool HasReveal => _revealBuilding != null || _revealCategory.IsValid;
	}

	/// <summary>The action menu's screen: a tree of groups, categories,
	/// subcategories and buildings, declared from the live game on every render.</summary>
	internal sealed class ActionMenuScreen: Screen {
		private static ActionMenuScreen _instance;

		// The groups to open and the line to focus, set when the menu opens on
		// something and applied in the next build.
		private ControlId[] _open;
		private ControlId _focus;
		// Whether the screen is on the stack and its navigator attached.
		private bool _pushed;

		public ActionMenuScreen() {
			_instance = this;
		}

		public override string Key => "ActionMenu";
		public override string ScreenName => STRINGS.ONIACCESS.BUILD_MENU.ACTION_MENU;
		public override int Layer => Layers.Mod;
		public override bool IsPlayerWindow => true;

		public override bool IsActive() => ActionMenu.IsOpen && TileCursor.GameReady && PlanScreen.Instance != null;

		public override void OnPush() {
			_pushed = false;
			Reveal();
		}

		public override void OnFocus() {
			base.OnFocus();
			_pushed = true;
		}

		public override void OnPop() {
			_pushed = false;
			_open = null;
			_focus = null;
			ActionMenu.Closed();
		}

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => {
				Speech.Tts.Speak(STRINGS.ONIACCESS.TOOLTIP.CLOSED, Speech.SpeechKind.KeyAnswer);
				ActionMenu.Close();
			});
		}

		internal static ControlId GroupId(string key) => ControlId.Structural("group:" + key);

		internal static ControlId ItemId(string group, string key) => ControlId.Structural("item:" + group + ":" + key);

		internal static ControlId CategoryId(HashedString category) => ControlId.Structural("category:" + category.HashValue);

		internal static ControlId SubcategoryId(HashedString category, string key) => ControlId.Structural("sub:" + category.HashValue + ":" + key);

		internal static ControlId BuildingId(BuildingDef def) => ControlId.Referenced(def, "building:" + def.PrefabID);

		/// <summary>Move focus to what the menu was opened on.</summary>
		internal static void Reveal() {
			if (_instance == null || !ActionMenu.HasReveal) return;
			var def = ActionMenu.TakeRevealBuilding();
			var category = ActionMenu.TakeRevealCategory();
			if (def != null) {
				_instance._open = new[] { CategoryId(category), SubcategoryId(category, SubcategoryOf(def, category)) };
				_instance._focus = BuildingId(def);
			} else {
				_instance._open = null;
				_instance._focus = CategoryId(category);
			}
			// A menu opening now lands there from its first build (the graph's
			// start); a menu already open moves there.
			if (_instance._pushed) Navigation.FocusNode(_instance._focus, byKey: true);
		}

		private static string SubcategoryOf(BuildingDef def, HashedString category) {
			foreach (var planInfo in TUNING.BUILDINGS.PLANORDER) {
				if (planInfo.category != category) continue;
				foreach (var pair in planInfo.buildingAndSubcategoryData)
					if (pair.Key == def.PrefabID) return pair.Value;
			}
			return null;
		}

		public override void Build(GraphBuilder b) {
			if (_open != null && !b.OpenAll) {
				foreach (var id in _open) b.Open(id);
				_open = null;
			}
			if (_focus != null) b.SetStart(_focus);
			b.BeginStop("menu");

			for (int i = 0; i < ActionMenu.GroupCount; i++) {
				var items = ActionMenu.ItemsOf(i);
				if (items.Count == 0) continue;
				string groupKey = ActionMenu.GroupKey(i);
				b.BeginGroup(GroupId(groupKey), GraphNodes.Group(ActionMenu.GroupName(i)));
				foreach (var item in items) {
					var chosen = item;
					b.AddItem(ItemId(groupKey, item.Key), GraphNodes.Button(item.Label, () => {
						ActionMenu.Close(sound: false);
						chosen.Choose();
					}));
				}
				b.EndGroup();
			}

			foreach (var category in BuildMenu.Categories()) {
				var categoryId = CategoryId(category.Id);
				var id = category.Id;
				b.BeginGroup(categoryId, GraphNodes.Group(() => BuildMenu.CategoryName(id)));
				if (b.IsExpanded(categoryId)) {
					foreach (var sub in category.Subcategories) {
						string key = sub.Key;
						b.BeginGroup(SubcategoryId(id, key), GraphNodes.Group(() => BuildMenu.SubcategoryName(key)));
						foreach (var def in sub.Buildings) b.AddItem(BuildingId(def), Building(def));
						b.EndGroup();
					}
				}
				b.EndGroup();
			}
		}

		// A building: its live label, found by its name, chosen on Enter.
		private static NodeVtable Building(BuildingDef def) {
			var node = GraphNodes.Button(() => BuildMenu.Label(def), () => Choose(def));
			node.SearchText = () => def.Name;
			return node;
		}

		private static void Choose(BuildingDef def) {
			ActionMenu.Close(sound: false);
			bool placingIt = Placement.Def == def;
			if (!BuildMenu.Choose(def))
				MapInput.Refuse(STRINGS.ONIACCESS.BUILD_MENU.NOT_BUILDABLE);
			// The placement mode speaks a building when the game's tool comes on
			// for it; the one already in hand starts again in silence.
			else if (placingIt)
				Placement.Restart();
		}
	}
}
