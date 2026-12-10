using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.Screens.Common;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Graph;
using KeyCode = UnityEngine.KeyCode;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// The fast travel menu (Shift+V): the active world's named points, by
	/// name, then "Create new". Enter on a point closes the menu and jumps the
	/// cursor there; Right opens its actions: rename, relocate to the cursor,
	/// delete. The points are the mod's own, in <see cref="FastTravelStorage"/>.
	/// </summary>
	internal sealed class FastTravelScreen: Screen {
		private static bool _open;
		// A point just made, to land on once the name prompt has gone and this
		// menu has the keyboard again.
		private static string _landOn;

		internal static void RegisterInput() {
			// Shift+V: no game hotkey (bare V, the Vitals screen, stays the game's).
			InputManager.Register("map.fast_travel", () => STRINGS.ONIACCESS.FAST_TRAVEL.HELP_OPEN, MapInput.Category, Open)
				.AddBinding(KeyCode.V, shift: true);
		}

		private static void Open() {
			_open = true;
			MapInput.PlaySound("HUD_Click_Open");
		}

		private static void Close() {
			_open = false;
			MapInput.PlaySound("HUD_Click_Close");
		}

		public override string Key => "FastTravel";
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.FAST_TRAVEL;
		public override int Layer => Layers.Mod;
		public override bool IsPlayerWindow => true;
		// Type-ahead finds a point by its name, not its actions.
		public override SearchScope SearchScope => SearchScope.Roots;

		public override bool IsActive() => _open && TileCursor.GameReady && TileCursor.Active;

		public override void OnPop() {
			_open = false;
			_landOn = null;
		}

		public override void OnUpdate() {
			if (_landOn == null) return;
			Navigation.FocusNode(PointId(_landOn));
			_landOn = null;
		}

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Close);
		}

		private static ControlId PointId(string id) => ControlId.Structural(("fast_travel", id));

		public override void Build(GraphBuilder b) {
			foreach (var point in FastTravelStorage.ForWorld(ClusterManager.Instance.activeWorldId)) {
				string id = point.Id;
				var header = GraphNodes.Group(() => string.Format(STRINGS.ONIACCESS.FAST_TRAVEL.ENTRY, point.Name, GridCoordinates.Format(point.Cell)));
				header.OnActivate = () => Jump(point.Cell);
				header.SearchText = () => point.Name;
				b.BeginGroup(PointId(id), header);
				b.AddItem(ControlId.Structural(("fast_travel", id, "rename")),
					GraphNodes.Button(() => STRINGS.ONIACCESS.FAST_TRAVEL.RENAME, () => Rename(point)));
				b.AddItem(ControlId.Structural(("fast_travel", id, "relocate")),
					GraphNodes.Button(() => STRINGS.ONIACCESS.FAST_TRAVEL.RELOCATE, () => Relocate(point)));
				b.AddItem(ControlId.Structural(("fast_travel", id, "delete")),
					GraphNodes.Button(() => STRINGS.ONIACCESS.FAST_TRAVEL.DELETE, () => Delete(point)));
				b.EndGroup();
			}
			var create = GraphNodes.Button(() => STRINGS.ONIACCESS.FAST_TRAVEL.CREATE_NEW, Create);
			create.ExcludeFromSearch = true;
			b.AddItem(ControlId.Structural("fast_travel.create"), create);
		}

		// Closes without a word: the cell the cursor lands on is the answer. A
		// point outside the world's bounds goes nowhere and says nothing.
		private static void Jump(int cell) {
			Close();
			int from = TileCursor.Cell;
			TileCursor.JumpTo(cell, MoveCause.Jump);
			ReturnPoint.ArmIfMoved(from);
		}

		// The point goes where the cursor is when Create new is pressed.
		private static void Create() {
			int worldId = ClusterManager.Instance.activeWorldId;
			int cell = TileCursor.Cell;
			TextPrompt.Open(STRINGS.ONIACCESS.FAST_TRAVEL.CREATE_PROMPT, "", name => {
				if (string.IsNullOrWhiteSpace(name)) return;
				var added = FastTravelStorage.Add(name, worldId, cell);
				Tts.Speak(string.Format(STRINGS.ONIACCESS.FAST_TRAVEL.CREATED, added.Name), SpeechKind.KeyAnswer);
				_landOn = added.Id;
			});
		}

		private static void Rename(FastTravelPoint point) {
			TextPrompt.Open(STRINGS.ONIACCESS.FAST_TRAVEL.RENAME_PROMPT, point.Name, name => {
				if (string.IsNullOrWhiteSpace(name)) return;
				FastTravelStorage.Rename(point.Id, name);
				Tts.Speak(string.Format(STRINGS.ONIACCESS.FAST_TRAVEL.RENAMED, name), SpeechKind.KeyAnswer);
			});
		}

		// The world stays the point's: the menu lists only the active world's
		// points, so the cursor is on the same world.
		private static void Relocate(FastTravelPoint point) {
			FastTravelStorage.Relocate(point.Id, TileCursor.Cell);
			Tts.Speak(string.Format(STRINGS.ONIACCESS.FAST_TRAVEL.RELOCATED, point.Name), SpeechKind.KeyAnswer);
		}

		// No confirmation, as today. Focus goes back to the list of points: the
		// point that took the deleted one's place, else the one before it.
		private static void Delete(FastTravelPoint point) {
			var before = FastTravelStorage.ForWorld(point.WorldId);
			int index = before.FindIndex(p => p.Id == point.Id);
			FastTravelStorage.Remove(point.Id);
			Tts.Speak(string.Format(STRINGS.ONIACCESS.FAST_TRAVEL.DELETED, point.Name), SpeechKind.KeyAnswer);
			var next = index + 1 < before.Count ? before[index + 1] : index > 0 ? before[index - 1] : null;
			Navigation.FocusNode(next != null ? PointId(next.Id) : ControlId.Structural("fast_travel.create"));
		}
	}
}
