using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Speech;
using UnityEngine;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// The numbered bookmarks and home. The ten bookmarks are the game's own
	/// camera bookmark slots, kept in the save by the game: Ctrl and a digit
	/// stores the cursor cell in a slot, Shift and a digit jumps the cursor
	/// there, Alt and a digit says how far it is. H jumps home, Alt+H says how
	/// far home is.
	/// </summary>
	internal static class NumberedBookmarks {
		private static readonly KeyCode[] Digits = {
			KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5,
			KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0,
		};
		private static readonly KeyCode[] Keypad = {
			KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4, KeyCode.Keypad5,
			KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, KeyCode.Keypad9, KeyCode.Keypad0,
		};

		internal static void RegisterInput() {
			for (int i = 0; i < Digits.Length; i++) {
				int slot = i;
				string number = (i + 1).ToString();
				// Ctrl+digit takes the game's SetUserNav keys on the map: the mod
				// writes the same slot with the cursor cell in place of the camera's.
				InputManager.Register("map.bookmark_set_" + number, () => STRINGS.ONIACCESS.BOOKMARKS.HELP_SET_BOOKMARK, MapInput.Category, () => Set(slot))
					.AddBinding(Digits[i], ctrl: true).AddBinding(Keypad[i], ctrl: true).Grouped("bookmarks")
					.StandsFor(Action.SetUserNav1 + i);
				// Shift+digit takes the game's GotoUserNav keys: the cursor goes, not the camera.
				InputManager.Register("map.bookmark_jump_" + number, () => STRINGS.ONIACCESS.BOOKMARKS.HELP_GOTO_BOOKMARK, MapInput.Category, () => Jump(slot))
					.AddBinding(Digits[i], shift: true).AddBinding(Keypad[i], shift: true).Grouped("bookmarks")
					.StandsFor(Action.GotoUserNav1 + i);
				// Alt+digit: the game's debug actions only.
				InputManager.Register("map.bookmark_distance_" + number, () => STRINGS.ONIACCESS.BOOKMARKS.HELP_ORIENT_BOOKMARK, MapInput.Category, () => Distance(slot))
					.AddBinding(Digits[i], alt: true).AddBinding(Keypad[i], alt: true).Grouped("bookmarks");
			}
			// H takes the game's CameraHome on the map.
			InputManager.Register("map.home", () => STRINGS.ONIACCESS.BOOKMARKS.HELP_HOME, MapInput.Category, JumpHome)
				.AddBinding(KeyCode.H).StandsFor(Action.CameraHome);
			// Not on a Mac, where Alt is Command and Command+H hides the game.
			InputManager.Register("map.home_distance", () => STRINGS.ONIACCESS.BOOKMARKS.HELP_ORIENT_HOME, MapInput.Category, HomeDistance)
				.AddBinding(KeyCode.H, alt: true, onMac: false);
		}

		private static UserNavigation Navigation => SaveGame.Instance.GetComponent<UserNavigation>();

		// A slot the game has never set has no zoom.
		private static bool TryRead(int slot, out int cell) {
			var point = Navigation.hotkeyNavPoints[slot];
			cell = point.IsValid() ? Grid.PosToCell(point.pos) : Grid.InvalidCell;
			return point.IsValid();
		}

		private static void Set(int slot) {
			var position = Grid.CellToPosCCC(TileCursor.Cell, Grid.SceneLayer.Move);
			// UserNavigation.SetHotkeyNavPoint is an allowed direct call: the
			// bookmark slots have no control. It plays the game's bookmark sound.
			Navigation.SetHotkeyNavPoint(Action.SetUserNav1 + slot, position, CameraController.Instance.baseCamera.orthographicSize);
			Tts.Speak(string.Format(STRINGS.ONIACCESS.BOOKMARKS.BOOKMARK_SET, slot + 1), SpeechKind.KeyAnswer);
		}

		private static void Jump(int slot) {
			int from = TileCursor.Cell;
			if (!TryRead(slot, out int cell) || !TileCursor.IsInWorldBounds(cell)) {
				MapInput.Refuse(STRINGS.ONIACCESS.BOOKMARKS.NO_BOOKMARK);
				TileCursor.Stay(MoveCause.Jump);
				return;
			}
			PlaySlotSound("UserNavPoint_recall", slot);
			TileCursor.JumpTo(cell, MoveCause.Jump);
			ReturnPoint.ArmIfMoved(from);
		}

		private static void Distance(int slot) {
			if (!TryRead(slot, out int cell)) {
				MapInput.Refuse(STRINGS.ONIACCESS.BOOKMARKS.NO_BOOKMARK);
				return;
			}
			Tts.Speak(DistanceTo(cell), SpeechKind.KeyAnswer);
		}

		private static void JumpHome() {
			int from = TileCursor.Cell;
			int cell = HomeCell();
			if (cell == Grid.InvalidCell || !TileCursor.IsInWorldBounds(cell)) {
				MapInput.Refuse(STRINGS.ONIACCESS.BOOKMARKS.NO_HOME);
				TileCursor.Stay(MoveCause.Jump);
				return;
			}
			MapInput.PlaySound("Click_Notification");
			TileCursor.JumpTo(cell, MoveCause.Jump);
			ReturnPoint.ArmIfMoved(from);
		}

		private static void HomeDistance() {
			int cell = HomeCell();
			if (cell == Grid.InvalidCell) {
				MapInput.Refuse(STRINGS.ONIACCESS.BOOKMARKS.NO_HOME);
				return;
			}
			Tts.Speak(DistanceTo(cell), SpeechKind.KeyAnswer);
		}

		/// <summary>"here. coordinates", or "3 up 2 left. coordinates".</summary>
		internal static string DistanceTo(int cell) {
			string coordinates = GridCoordinates.Format(cell);
			string distance = GridDistance.FormatDistance(TileCursor.Cell, cell);
			return distance.Length == 0
				? string.Format(STRINGS.ONIACCESS.BOOKMARKS.ORIENT_HERE, coordinates)
				: string.Format(STRINGS.ONIACCESS.BOOKMARKS.ORIENT_DISTANCE, distance, coordinates);
		}

		/// <summary>Home: inside a rocket, its first Rocket Control Station;
		/// elsewhere the active Printing Pod. None: invalid.</summary>
		internal static int HomeCell() {
			var world = ClusterManager.Instance.activeWorld;
			if (world.IsModuleInterior) {
				var stations = Components.RocketControlStations.GetWorldItems(world.id);
				return stations.Count > 0 ? Grid.PosToCell(stations[0]) : Grid.InvalidCell;
			}
			var telepad = GameUtil.GetActiveTelepad();
			return telepad == null ? Grid.InvalidCell : Grid.PosToCell(telepad);
		}

		// The game's bookmark sounds, pitched by the slot.
		private static void PlaySlotSound(string name, int slot) {
			var instance = KFMOD.BeginOneShot(GlobalAssets.GetSound(name), Vector3.zero);
			instance.setParameterByName("userNavPoint_ID", slot);
			KFMOD.EndOneShot(instance);
		}
	}
}
