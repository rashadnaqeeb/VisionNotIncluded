using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.UI;
using OniAccess.UI.Graph;
using OniAccess.Util;
using KeyCode = UnityEngine.KeyCode;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Events.History {
	/// <summary>
	/// The event history: Shift+L on the map, and its open state.
	/// </summary>
	internal static class EventHistoryMenu {
		internal static bool IsOpen { get; private set; }

		internal static void RegisterInput() {
			// No game hotkey on Shift+L.
			InputManager.Register("map.event_history", () => STRINGS.ONIACCESS.EVENTS.HISTORY_HELP, MapInput.Category, Open)
				.AddBinding(KeyCode.L, shift: true);
		}

		internal static void RegisterScreens() => ScreenManager.Register(new EventHistoryScreen());

		private static void Open() {
			IsOpen = true;
			MapInput.PlaySound("HUD_Click_Open");
		}

		internal static void Close() {
			IsOpen = false;
			MapInput.PlaySound("HUD_Click_Close");
		}

		internal static void Closed() => IsOpen = false;

		/// <summary>Leave the history for the map, the cursor going to the line's place.</summary>
		internal static void CloseForJump() => IsOpen = false;
	}

	/// <summary>
	/// Every event spoken since the colony was loaded, newest first, as it was
	/// said. A line whose event happened somewhere says where; Enter takes the
	/// cursor there and closes the history, and Backspace on the map comes back.
	/// </summary>
	internal sealed class EventHistoryScreen: Screen {
		public override string Key => "EventHistory";
		public override string ScreenName => STRINGS.ONIACCESS.EVENTS.HISTORY;
		public override int Layer => Layers.Mod;
		public override bool IsPlayerWindow => true;

		public override bool IsActive() => EventHistoryMenu.IsOpen && TileCursor.GameReady;

		public override void OnPop() => EventHistoryMenu.Closed();

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, EventHistoryMenu.Close);
		}

		public override void Build(GraphBuilder b) {
			var lines = EventDispatcher.History.Lines;
			if (lines.Count == 0) {
				b.AddItem(ControlId.Structural("empty"), GraphNodes.Text(() => STRINGS.ONIACCESS.EVENTS.HISTORY_EMPTY));
				return;
			}
			for (int i = lines.Count - 1; i >= 0; i--) {
				var line = lines[i];
				// A line is the same line for as long as it is kept: its time and text.
				var id = ControlId.Structural(line.Time.ToString("R") + "\n" + line.Text);
				var node = GraphNodes.Button(() => line.Text, () => Jump(line.Place));
				if (line.Place.HasValue) {
					var place = line.Place.Value;
					node.WithValue(() => Where(place), live: false);
				}
				b.AddItem(id, node);
			}
		}

		// Coordinates on the active world; another world, or a whole world, by its name.
		private static string Where(EventPlace place) {
			if (place.WorldId == ClusterManager.Instance.activeWorldId && !Worlds.WorldPlace.IsWholeWorld(place))
				return GridCoordinates.Format(place.Cell);
			var world = ClusterManager.Instance.GetWorld(place.WorldId);
			return world != null ? world.GetComponent<ClusterGridEntity>().Name : null;
		}

		private static void Jump(EventPlace? where) {
			if (!where.HasValue) {
				MapInput.Refuse(STRINGS.ONIACCESS.EVENTS.NO_PLACE);
				return;
			}
			var place = where.Value;
			var world = ClusterManager.Instance.GetWorld(place.WorldId);
			bool wholeWorld = Worlds.WorldPlace.IsWholeWorld(place);
			if (world == null || !world.IsDiscovered || (!wholeWorld && !Grid.IsValidCell(place.Cell))) {
				MapInput.Refuse(STRINGS.ONIACCESS.EVENTS.PLACE_UNREACHABLE);
				return;
			}
			bool here = place.WorldId == ClusterManager.Instance.activeWorldId;
			int cell = wholeWorld && here ? GridCoordinates.OriginCell() : place.Cell;
			EventHistoryMenu.CloseForJump();
			if (here) {
				ReturnPoint.Arm(TileCursor.Cell);
				if (!TileCursor.JumpTo(cell, MoveCause.FromScreen))
					MapInput.Refuse(STRINGS.ONIACCESS.EVENTS.PLACE_UNREACHABLE);
				return;
			}
			if (wholeWorld) {
				// The world list's own way: a click on the world's row of the game's
				// world selector, and the cursor lands as it does there. Its readout
				// is the answer, once the game has switched.
				ScreenManager.PromiseAnswer();
				if (!UI.Controls.Press.Click(WorldSelector.Instance.worldRows[place.WorldId]))
					Log.Error("Event history: the game's world selector row for world " + place.WorldId + " could not be clicked");
				return;
			}
			// A cell on another world: the game switches to it, and the cursor lands
			// on the cell when it arrives. There is no control in the game that goes
			// to a cell; GameUtil.FocusCameraOnWorld is the game's own call for it,
			// the one its notifications make.
			TileCursor.SetPendingJump(place.WorldId, place.Cell, MoveCause.FromScreen);
			GameUtil.FocusCameraOnWorld(place.WorldId, Grid.CellToPosCCC(place.Cell, Grid.SceneLayer.Move));
		}
	}
}
