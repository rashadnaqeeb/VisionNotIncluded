using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor.Readout;
using OniAccess.Map.Cursor.Skip;
using OniAccess.Screens;
using OniAccess.Speech;
using UnityEngine;

namespace OniAccess.Map.Cursor {
	/// <summary>
	/// The tile cursor, its readouts, skips, coordinates, the mouse lock and camera sync.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	/// </summary>
	internal static class CursorRegistration {
		/// <summary>The area's keys. Each is registered once, in the map's input
		/// context; its comment names the game hotkey it takes, where it takes one.</summary>
		public static void RegisterInput() {
			// The arrows. Not repeating: one press is one tile, as it has always been.
			Move("map.move_up", KeyCode.UpArrow, StepDirection.Up);
			Move("map.move_down", KeyCode.DownArrow, StepDirection.Down);
			Move("map.move_left", KeyCode.LeftArrow, StepDirection.Left);
			Move("map.move_right", KeyCode.RightArrow, StepDirection.Right);

			// Ctrl+arrows (Option on a Mac): skip by the overlay's rule.
			SkipKey("map.skip_up", KeyCode.UpArrow, StepDirection.Up);
			SkipKey("map.skip_down", KeyCode.DownArrow, StepDirection.Down);
			SkipKey("map.skip_left", KeyCode.LeftArrow, StepDirection.Left);
			SkipKey("map.skip_right", KeyCode.RightArrow, StepDirection.Right);

			// Alt+arrows (Command on a Mac): the skip that ignores the overlay.
			CoarseSkipKey("map.coarse_skip_up", KeyCode.UpArrow, StepDirection.Up);
			CoarseSkipKey("map.coarse_skip_down", KeyCode.DownArrow, StepDirection.Down);
			CoarseSkipKey("map.coarse_skip_left", KeyCode.LeftArrow, StepDirection.Left);
			CoarseSkipKey("map.coarse_skip_right", KeyCode.RightArrow, StepDirection.Right);

			// The big cursor's size.
			InputManager.Register("map.cursor_grow", () => STRINGS.ONIACCESS.BIG_CURSOR.HELP_CYCLE_SIZE, MapInput.Category, CursorSize.Grow)
				.AddBinding(KeyCode.UpArrow, shift: true);
			InputManager.Register("map.cursor_shrink", () => STRINGS.ONIACCESS.BIG_CURSOR.HELP_CYCLE_SIZE, MapInput.Category, CursorSize.Shrink)
				.AddBinding(KeyCode.DownArrow, shift: true);
			InputManager.Register("map.cursor_reset", () => STRINGS.ONIACCESS.BIG_CURSOR.HELP_RESET_SIZE, MapInput.Category, CursorSize.ResetSize)
				.AddBinding(KeyCode.DownArrow, ctrl: true, shift: true);

			// Shift+K. Bare K stays the game's Sweep tool.
			InputManager.Register("map.read_coordinates", () => STRINGS.ONIACCESS.HELP.READ_COORDS, MapInput.Category, ReadCoordinates)
				.AddBinding(KeyCode.K, shift: true);

			// Backspace: no game hotkey.
			InputManager.Register("map.return", () => STRINGS.ONIACCESS.SCANNER.HELP.TELEPORT_BACK, MapInput.Category, ReturnPoint.Return)
				.AddBinding(KeyCode.Backspace);

			// The readout keys and the world list, registered by their own files.
			TileDetails.RegisterInput();
			Tooltip.TooltipKey.RegisterInput();
			WorldList.RegisterInput();

			// The game's management screen hotkeys, which the mod leaves to the
			// game and the map's help lists so the player can find them.
			MapInput.DocumentGameKey(Action.ManagePriorities, () => STRINGS.ONIACCESS.TILE_CURSOR.MANAGEMENT_HELP.PRIORITIES);
			MapInput.DocumentGameKey(Action.ManageConsumables, () => STRINGS.ONIACCESS.TILE_CURSOR.MANAGEMENT_HELP.CONSUMABLES);
			MapInput.DocumentGameKey(Action.ManageVitals, () => STRINGS.ONIACCESS.TILE_CURSOR.MANAGEMENT_HELP.VITALS);
			MapInput.DocumentGameKey(Action.ManageResearch, () => STRINGS.ONIACCESS.TILE_CURSOR.MANAGEMENT_HELP.RESEARCH);
			MapInput.DocumentGameKey(Action.ManageSchedule, () => STRINGS.ONIACCESS.TILE_CURSOR.MANAGEMENT_HELP.SCHEDULE);
			MapInput.DocumentGameKey(Action.ManageSkills, () => STRINGS.ONIACCESS.TILE_CURSOR.MANAGEMENT_HELP.SKILLS);
			MapInput.DocumentGameKey(Action.ManageReport, () => STRINGS.ONIACCESS.TILE_CURSOR.MANAGEMENT_HELP.COLONY_REPORT);
			MapInput.DocumentGameKey(Action.ManageDatabase, () => STRINGS.ONIACCESS.TILE_CURSOR.MANAGEMENT_HELP.DATABASE);
			MapInput.DocumentGameKey(Action.ManageStarmap, () => STRINGS.ONIACCESS.TILE_CURSOR.MANAGEMENT_HELP.STARMAP);
		}

		private static void Move(string id, KeyCode key, StepDirection direction) =>
			InputManager.Register(id, () => STRINGS.ONIACCESS.HELP.MOVE_CURSOR, MapInput.Category, () => TileCursor.Step(direction))
				.AddBinding(key);

		private static void SkipKey(string id, KeyCode key, StepDirection direction) =>
			InputManager.Register(id, () => STRINGS.ONIACCESS.SKIP.HELP_SKIP, MapInput.Category, () => SkipEngine.Skip(direction))
				.AddBinding(key, ctrl: true);

		private static void CoarseSkipKey(string id, KeyCode key, StepDirection direction) =>
			InputManager.Register(id, () => STRINGS.ONIACCESS.SKIP.HELP_SKIP_DEFAULT, MapInput.Category, () => SkipEngine.SkipCoarse(direction))
				.AddBinding(key, alt: true);

		private static void ReadCoordinates() => Tts.Speak(GridCoordinates.Format(TileCursor.Cell), SpeechKind.KeyAnswer);

		/// <summary>The area's settings and events, before the saved settings load.</summary>
		public static void RegisterSettings() {
			CursorSettings.Register();
			MapOverlay.RegisterEvent();
		}

		/// <summary>The area's screens.</summary>
		public static void RegisterScreens() {
			ScreenManager.Register(new MapScreen());
			WorldList.RegisterScreens();
		}

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() {
			Sections.RegisterProfiles();
			ConduitTracking.FlowCapture.Start();
			SkipSetup.Register();
			SkipStrategies.Register(OverlayModes.Disease.ID, new DiseaseSkipStrategy());
		}

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() {
			ConduitTracking.FlowCapture.Tick();
			if (!TileCursor.GameReady) return;
			MapOverlay.Tick();
			if (MapInput.Live) TileCursor.Tick();
			// Under a menu the cursor stands still but keeps the mouse on its
			// cell whenever no menu control holds it: the frame a menu closes,
			// the map's keys are not live yet and the lock would be down.
			else TileCursor.HoldLock();
		}

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself.</summary>
		public static void Dispose() {
			ConduitTracking.FlowCapture.Dispose();
			Tooltip.TooltipKey.Reset();
			MapOverlay.Reset();
			TileCursor.Reset();
			CursorSize.Reset();
			ReturnPoint.Clear();
			SkipEngine.Reset();
			SkipStrategies.Reset();
			TileReadout.Reset();
			OverlayProfiles.Reset();
			ToolProfiles.Reset();
			PendingRectangle.Reset();
			AreaReadout.Reset();
			StatusFilter.Reset();
			MapInput.Reset();
			CursorSettings.Reset();
		}
	}
}
