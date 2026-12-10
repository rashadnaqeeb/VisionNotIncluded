using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Screens.Details;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The Spaced Out cluster map (the game's <c>ClusterMapScreen</c>, its
	/// "Starmap"). It is a map, not a menu: it has no lines, and its keys are
	/// its own input context (<see cref="Keys"/>): the hex cursor, the readouts,
	/// selection, the pathfinder and the scanner. It owns the keyboard, so the
	/// game's hotkeys do nothing while it is up; Escape is the game's, which
	/// closes the map, or in destination mode cancels the mode.
	///
	/// Where it sits. The game shows the details screen of a thing selected on
	/// the map beside the map, and the player reads it there: in its ordinary
	/// mode the map sits under every game screen, so the details screen has the
	/// focus. In destination mode (a side screen's Change destination, which
	/// calls the game's <c>ShowInSelectDestinationMode</c>) the player picks on
	/// the map, so it sits where the game puts it, over the details screen;
	/// when the mode ends the details screen has the focus again, on the line
	/// that was pressed.
	/// </summary>
	internal sealed class ClusterMapView: GameScreen<ClusterMapScreen> {
		public static readonly InputCategory Keys = new InputCategory("cluster_map", () => STRINGS.ONIACCESS.STARMAP.HANDLER_NAME, inMenus: false);
		private static readonly InputCategory[] Categories = { Keys };

		public ClusterMapView(ClusterMapScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.STARMAP.HANDLER_NAME;
		public override int Layer => InDestinationMode(View) ? base.Layer : Layers.Game - 1;
		public override bool StartUnfocused => true;
		public override bool AllowsTypeahead => false;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;

		protected override void Build(GraphBuilder b, ClusterMapScreen view) { }

		internal static bool InDestinationMode(ClusterMapScreen map) => map.GetMode() == ClusterMapScreen.Mode.SelectDestination;

		// Set when the picker selected something: the map gets the focus back for
		// a moment before the details screen covers it, and says nothing then.
		private static bool _quietReturn;

		public override void OnFocus() {
			bool fresh = !HexCursor.Placed;
			if (fresh) HexCursor.Set(StartLocation());
			if (InDestinationMode(View) && DestinationMode.Announce()) {
				Tts.Speak(STRINGS.ONIACCESS.CLUSTER_MAP.SELECT_DESTINATION, SpeechKind.ScreenChange);
				Tts.Speak(HexAnnouncer.AnnounceHex(HexCursor.Location), SpeechKind.ScreenChange);
				return;
			}
			if (ScreenManager.ReturningFromChild) {
				if (_quietReturn) _quietReturn = false;
				else Tts.Speak(HexAnnouncer.AnnounceHex(HexCursor.Location), SpeechKind.ScreenChange);
				return;
			}
			// Back from a screen over it whose closing key was answered in words.
			if (!fresh && ScreenManager.AnsweredWhileAway) return;
			Tts.Speak(ScreenName, SpeechKind.ScreenChange);
			Tts.Speak(HexAnnouncer.AnnounceHex(HexCursor.Location), SpeechKind.ScreenChange);
		}

		// ---- where things are ----

		/// <summary>The active world's hex: an asteroid's own, or for a rocket's
		/// interior, the rocket's.</summary>
		private static AxialI StartLocation() => ClusterManager.Instance.activeWorld.GetMyWorldLocation();

		/// <summary>The start world's asteroid, which K measures from.</summary>
		private static AxialI HomeLocation() =>
			ClusterManager.Instance.GetStartWorld().GetComponent<AsteroidGridEntity>().Location;

		private static ClusterMapScreen Map => ClusterMapScreen.Instance;

		/// <summary>Put the cursor on a hex and say what is there.</summary>
		internal static void MoveCursor(AxialI location) {
			HexCursor.Set(location);
			Tts.Speak(HexAnnouncer.AnnounceHex(location), SpeechKind.KeyAnswer);
		}

		// ---- the keys ----

		internal static void RegisterInput() {
			Bind("cluster_map.northwest", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.HEX_MOVE, () => Step(AxialI.NORTHWEST), KeyCode.U);
			Bind("cluster_map.northeast", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.HEX_MOVE, () => Step(AxialI.NORTHEAST), KeyCode.O);
			Bind("cluster_map.west", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.HEX_MOVE, () => Step(AxialI.WEST), KeyCode.J);
			Bind("cluster_map.east", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.HEX_MOVE, () => Step(AxialI.EAST), KeyCode.L);
			Bind("cluster_map.southwest", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.HEX_MOVE, () => Step(AxialI.SOUTHWEST), KeyCode.N);
			Bind("cluster_map.southeast", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.HEX_MOVE, () => Step(AxialI.SOUTHEAST), KeyCode.Period);
			Bind("cluster_map.up", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.HEX_MOVE_ARROWS, () => Arrow(HexCursor.Arrow.Up), KeyCode.UpArrow);
			Bind("cluster_map.down", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.HEX_MOVE_ARROWS, () => Arrow(HexCursor.Arrow.Down), KeyCode.DownArrow);
			Bind("cluster_map.left", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.HEX_MOVE_ARROWS, () => Arrow(HexCursor.Arrow.Left), KeyCode.LeftArrow);
			Bind("cluster_map.right", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.HEX_MOVE_ARROWS, () => Arrow(HexCursor.Arrow.Right), KeyCode.RightArrow);
			foreach (var id in new[] { "cluster_map.northwest", "cluster_map.northeast", "cluster_map.west", "cluster_map.east",
					"cluster_map.southwest", "cluster_map.southeast", "cluster_map.up", "cluster_map.down", "cluster_map.left", "cluster_map.right" })
				InputManager.Find(id).Repeating();

			Bind("cluster_map.home", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.JUMP_HOME, JumpHome, KeyCode.H);
			Bind("cluster_map.coordinates", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.READ_COORDS, ReadCoordinates, KeyCode.K);
			Bind("cluster_map.details", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.READ_TOOLTIP, ReadDetails, KeyCode.I);
			Bind("cluster_map.select", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.SELECT_ENTITY, Select, KeyCode.Return)
				.AddBinding(KeyCode.KeypadEnter);
			Bind("cluster_map.switch_world", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.SWITCH_WORLD, SwitchWorld, KeyCode.Return, ctrl: true)
				.AddBinding(KeyCode.KeypadEnter, ctrl: true);
			Bind("cluster_map.path_start", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.PATHFIND_START, SetPathStart, KeyCode.Space);
			Bind("cluster_map.path", () => STRINGS.ONIACCESS.CLUSTER_MAP.HELP.PATHFIND_CALC, CalculatePath, KeyCode.D);

			// The scanner, on the tile scanner's keys. There are no subcategories:
			// Shift with the Page keys steps items, as plain Page does.
			Bind("cluster_map.scanner_category_next", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_CATEGORY, () => ClusterScanner.CycleCategory(1), KeyCode.PageDown, ctrl: true);
			Bind("cluster_map.scanner_category_previous", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_CATEGORY, () => ClusterScanner.CycleCategory(-1), KeyCode.PageUp, ctrl: true);
			Bind("cluster_map.scanner_item_next", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_ITEM, () => ClusterScanner.CycleItem(1), KeyCode.PageDown)
				.AddBinding(KeyCode.PageDown, shift: true);
			Bind("cluster_map.scanner_item_previous", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_ITEM, () => ClusterScanner.CycleItem(-1), KeyCode.PageUp)
				.AddBinding(KeyCode.PageUp, shift: true);
			Bind("cluster_map.scanner_instance_next", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_INSTANCE, () => ClusterScanner.CycleInstance(1), KeyCode.PageDown, alt: true);
			Bind("cluster_map.scanner_instance_previous", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_INSTANCE, () => ClusterScanner.CycleInstance(-1), KeyCode.PageUp, alt: true);
			Bind("cluster_map.scanner_teleport", () => STRINGS.ONIACCESS.SCANNER.HELP.TELEPORT, ClusterScanner.Teleport, KeyCode.Home);
			Bind("cluster_map.scanner_return", () => STRINGS.ONIACCESS.SCANNER.HELP.TELEPORT_BACK, ClusterScanner.TeleportBack, KeyCode.Backspace);
			Bind("cluster_map.scanner_orient", () => STRINGS.ONIACCESS.SCANNER.HELP.ORIENT_ITEM, ClusterScanner.Orient, KeyCode.End);
			Bind("cluster_map.scanner_auto_move", () => STRINGS.ONIACCESS.SCANNER.HELP.TOGGLE_AUTO_MOVE, ClusterScanner.ToggleAutoMove, KeyCode.End, shift: true);
			Bind("cluster_map.scanner_search", () => STRINGS.ONIACCESS.SCANNER.HELP.SEARCH, ClusterScanner.OpenSearch, KeyCode.F, ctrl: true);
		}

		private static InputAction Bind(string id, System.Func<string> label, System.Action handler, KeyCode key,
				bool ctrl = false, bool shift = false, bool alt = false) =>
			InputManager.Register(id, label, Keys, handler).AddBinding(key, ctrl, shift, alt);

		private static void Step(AxialI direction) {
			var next = HexCursor.Location + direction;
			if (!ClusterGrid.Instance.IsValidCell(next)) {
				MapInput.Refuse(STRINGS.ONIACCESS.SKIP.AT_BOUNDARY);
				return;
			}
			MoveCursor(next);
		}

		private static void Arrow(HexCursor.Arrow arrow) => Step(HexCursor.ArrowToHexDirection(HexCursor.Location, arrow));

		private static void JumpHome() => MoveCursor(StartLocation());

		private static void ReadCoordinates() =>
			Tts.Speak(HexCoordinates.Format(HomeLocation(), HexCursor.Location), SpeechKind.KeyAnswer);

		private static void ReadDetails() =>
			Tts.Speak(HexAnnouncer.AnnounceDetails(HexCursor.Location), SpeechKind.KeyAnswer);

		// The pathfinder's start: the mod's own, for this visit to the map.
		private static AxialI? _pathStart;

		private static void SetPathStart() {
			_pathStart = HexCursor.Location;
			Tts.Speak(STRINGS.ONIACCESS.BUILD_MENU.START_SET, SpeechKind.KeyAnswer);
		}

		private static void CalculatePath() {
			if (_pathStart == null) {
				MapInput.Refuse(STRINGS.ONIACCESS.CLUSTER_MAP.SET_START_FIRST);
				return;
			}
			var result = HexPathfinder.FindPath(_pathStart.Value, HexCursor.Location);
			Tts.Speak(HexPathfinder.FormatResult(result), SpeechKind.KeyAnswer);
		}

		/// <summary>
		/// Enter. In destination mode, picks the cursor's hex. Otherwise selects
		/// what is there, which opens its details: one thing by clicking the
		/// game's hex, as the mouse does; several from a list.
		/// </summary>
		private static void Select() {
			var map = Map;
			if (InDestinationMode(map)) {
				DestinationMode.Pick(map, HexCursor.Location);
				return;
			}
			var listed = HexAnnouncer.Listed(HexCursor.Location);
			if (listed.Count == 0) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.NOTHING_TO_SELECT);
				return;
			}
			if (listed.Count > 1) {
				var screen = ScreenManager.Focused as ClusterMapView;
				Press.Sound("HUD_Click_Open");
				screen.PushChild(new EntityPicker(screen, HexCursor.Location));
				return;
			}
			// The game's select tool for the map plays no sound of its own, unlike the map's.
			Press.Sound("Select_empty");
			Press.Click(map.GetClusterMapHexAtLocation(HexCursor.Location));
		}

		/// <summary>
		/// Ctrl+Enter: to the asteroid at the cursor. A double click on the game's
		/// hex, which switches to the world when exactly one asteroid world is
		/// visible there (<c>ClusterMapHex.TryGoTo</c>). The world's name on
		/// arrival is the world switch event's, and the tile cursor follows the
		/// switch by itself.
		/// </summary>
		private static void SwitchWorld() {
			var map = Map;
			// The double click's first click would pick the hex as the destination.
			if (InDestinationMode(map)) {
				MapInput.Refuse(STRINGS.ONIACCESS.CLUSTER_MAP.SELECT_DESTINATION);
				return;
			}
			WorldContainer world = null;
			int worlds = 0;
			foreach (var entity in ClusterGrid.Instance.GetVisibleEntitiesAtCell(HexCursor.Location)) {
				var container = entity.GetComponent<WorldContainer>();
				if (container == null) continue;
				world = container;
				worlds++;
			}
			if (worlds != 1) {
				MapInput.Refuse(STRINGS.ONIACCESS.CLUSTER_MAP.NO_WORLD);
				return;
			}
			// The world's name answers the key at once; the map closes when the
			// game's fade has run, and the colony map must not say its name then.
			_switching = world.id != ClusterManager.Instance.activeWorldId;
			Press.DoubleClick(map.GetClusterMapHexAtLocation(HexCursor.Location));
		}

		// ---- the area's frame and unload ----

		private static bool _wasShowing;
		// Ctrl+Enter asked for another world, and the map has not closed yet.
		private static bool _switching;

		/// <summary>Every frame: forget the cursor, the pathfinder's start and the
		/// scanner when the map closes, and follow destination mode.</summary>
		internal static void Tick() {
			var map = Map;
			bool showing = map != null && map.IsScreenActive();
			DestinationMode.Tick(map, showing);
			if (showing || !_wasShowing) {
				_wasShowing = showing;
				return;
			}
			_wasShowing = false;
			if (_switching) ScreenManager.PromiseAnswer();
			_switching = false;
			HexCursor.Forget();
			_pathStart = null;
			_quietReturn = false;
			ClusterScanner.Reset();
		}

		internal static void Reset() {
			_wasShowing = false;
			_switching = false;
			_pathStart = null;
			_quietReturn = false;
			HexCursor.Forget();
			ClusterScanner.Reset();
			DestinationMode.Reset();
		}

		/// <summary>
		/// The things on one hex, when there are several to choose from. Enter
		/// selects one through the map, which opens its details; Escape goes back
		/// to the map.
		/// </summary>
		private sealed class EntityPicker: Screen {
			private readonly ClusterMapView _map;
			private readonly AxialI _location;

			public EntityPicker(ClusterMapView map, AxialI location) {
				_map = map;
				_location = location;
			}

			public override string Key => "cluster_map.picker";
			public override string ScreenName => STRINGS.ONIACCESS.CLUSTER_MAP.SELECT_OBJECT;
			public override int Layer => _map.Layer;
			public override bool IsActive() => _map.IsActive();

			public override IEnumerable<ElementAction> GetActions() {
				yield return new ElementAction(ActionIds.Back, Close);
			}

			private void Close() {
				Press.Sound("HUD_Click_Close");
				_map.RemoveChild(this);
			}

			public override void Build(GraphBuilder b) {
				foreach (var entity in HexAnnouncer.Listed(_location)) {
					var thing = entity;
					b.AddItem(ControlId.ForObject(thing.gameObject), GraphNodes.Button(() => thing.Name, () => Pick(thing)));
				}
			}

			private void Pick(ClusterGridEntity entity) {
				_quietReturn = true;
				_map.RemoveChild(this);
				Press.Sound("Select_empty");
				// Selecting an entity from a mod list (the rulings): the map's own
				// SelectEntity, which a click on its hex would reach only by cycling
				// through the hex's things one click at a time.
				ClusterMapScreen.Instance.SelectEntity(entity);
			}
		}
	}

	/// <summary>
	/// Destination mode: a side screen's Change destination (Select
	/// Destination, the flight utility's Select Target) calls the game's
	/// <c>ShowInSelectDestinationMode</c>, which opens the map if it is closed
	/// (and then closes it again after the pick) and asks for a hex.
	///
	/// Enter clicks the game's hex, so the pick is the game's own
	/// <c>SelectHex</c>; before that the path is asked of the game, so a pick
	/// the game will refuse says the game's reason. Escape is the game's, which
	/// cancels the mode, or closes the map when it opened it.
	///
	/// When the map was opened for the pick from the colony, opening it
	/// deselected the thing whose side screen was pressed, and closing it
	/// leaves nothing selected. The thing is selected again then, so the
	/// details screen comes back on the line the player pressed.
	/// </summary>
	internal static class DestinationMode {
		// The thing selected in the colony when the mode began with the map
		// closed, to select again when the map closes. A reference to the live
		// object, kept only to give the selection back.
		private static KSelectable _returnTo;
		private static bool _active, _announced, _picked;

		/// <summary>From the patch: the mode is about to begin.</summary>
		internal static void Starting(ClusterMapScreen map) {
			_returnTo = map.IsScreenActive() ? null : SelectTool.Instance.selected;
			// The details screen keeps its place through the craft the game selects
			// for the pick, until the thing is given back.
			if (_returnTo != null)
				DetailsReturn.KeepPlace(() => map != null && map.IsScreenActive() && ClusterMapView.InDestinationMode(map));
			_announced = false;
			_picked = false;
		}

		/// <summary>Whether "select destination" is still to be said for this
		/// mode; answering true says it is now.</summary>
		internal static bool Announce() {
			if (_announced) return false;
			_announced = true;
			return true;
		}

		internal static void Pick(ClusterMapScreen map, AxialI location) {
			var path = ClusterGrid.Instance.GetPath(map.m_selectedHex.location, location, map.m_destinationSelector, out string reason);
			if (path == null) {
				MapInput.Refuse(string.IsNullOrEmpty(reason) ? (string)STRINGS.ONIACCESS.CLUSTER_MAP.NO_PATH : reason);
				return;
			}
			string line = Counted.Of(path.Count, STRINGS.ONIACCESS.CLUSTER_MAP.DESTINATION_SET_ONE, STRINGS.ONIACCESS.CLUSTER_MAP.DESTINATION_SET);
			// The game takes a destination beyond the rocket's range and warns of it.
			var range = map.m_selectedEntity != null ? map.m_selectedEntity.GetComponent<IClusterRange>() : null;
			if (range != null && path.Count > range.GetRangeInTiles())
				line += ", " + GameUtil.SafeStringFormat(STRINGS.UI.CLUSTERMAP.TOOLTIP_INVALID_DESTINATION_OUT_OF_RANGE,
					range.GetRangeInTiles(), range.GetMaxRangeInTiles());
			_picked = true;
			Press.Click(map.GetClusterMapHexAtLocation(location));
			if (map.IsScreenActive() && ClusterMapView.InDestinationMode(map)) {
				_picked = false;
				Log.Error("ClusterMap: the game kept destination mode after a pick it had a path for, at " + location);
				return;
			}
			Tts.Speak(line, SpeechKind.KeyAnswer);
		}

		internal static void Tick(ClusterMapScreen map, bool showing) {
			bool active = showing && ClusterMapView.InDestinationMode(map);
			if (active == _active) {
				if (!showing) GiveBack();
				return;
			}
			_active = active;
			if (active) return;
			// The mode ended without a pick: the game's Escape, or the thing was deselected.
			if (!_picked) Tts.Speak(STRINGS.ONIACCESS.CLUSTER_MAP.DESTINATION_CANCELLED, SpeechKind.KeyAnswer);
			_picked = false;
			_announced = false;
			if (!showing) GiveBack();
			else _returnTo = null;
		}

		// The map has closed: select again what was selected before it opened.
		private static void GiveBack() {
			if (_returnTo == null) return;
			var selectable = _returnTo;
			_returnTo = null;
			// Unity's null: the thing may have been destroyed meanwhile.
			if (selectable == null || !selectable.IsSelectable) return;
			SelectTool.Instance.Select(selectable, skipSound: true);
		}

		internal static void Reset() {
			_returnTo = null;
			_active = _announced = _picked = false;
		}
	}

	[HarmonyLib.HarmonyPatch(typeof(ClusterMapScreen), nameof(ClusterMapScreen.ShowInSelectDestinationMode))]
	internal static class ClusterMapScreen_ShowInSelectDestinationMode_Patch {
		private static void Prefix(ClusterMapScreen __instance) => DestinationMode.Starting(__instance);
	}
}
