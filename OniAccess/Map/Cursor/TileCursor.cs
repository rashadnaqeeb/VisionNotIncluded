using System;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using OniAccess.Speech;
using OniAccess.UI.Controls;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Map.Cursor {
	/// <summary>Why the cursor moved. Sound and speech differ by cause.</summary>
	public enum MoveCause {
		/// <summary>An arrow key: one cell, or one cursor width of the big cursor.</summary>
		Step,
		/// <summary>A skip to the next change along a direction.</summary>
		Skip,
		/// <summary>A jump within the map: home, a bookmark, a duplicant, a
		/// scanner teleport, fast travel, Backspace.</summary>
		Jump,
		/// <summary>The scanner moved the cursor to the entry being browsed.</summary>
		ScannerAutoMove,
		/// <summary>A jump asked for from another screen (a row of a table, a notification).</summary>
		FromScreen,
		/// <summary>The camera is following something and took the cursor with it. Not spoken.</summary>
		FollowStep,
		/// <summary>The game is panning the camera and the cursor is going with
		/// it; the pan has not ended. Not spoken.</summary>
		CameraPanStep,
		/// <summary>A pan the game started has ended: the cursor has arrived.</summary>
		CameraPan,
		/// <summary>The player is looking at another world: the cursor is on its
		/// origin, or on the cell a jump asked for.</summary>
		WorldSwitch,
	}

	/// <summary>One move of the cursor.</summary>
	public readonly struct CursorMoved {
		/// <summary>The cell the cursor left. On a world switch, a cell of the world left.</summary>
		public readonly int From;
		/// <summary>The cell the cursor is on.</summary>
		public readonly int Cell;
		public readonly MoveCause Cause;

		public CursorMoved(int from, int cell, MoveCause cause) {
			From = from;
			Cell = cell;
			Cause = cause;
		}

		/// <summary>Whether the cell may be read (it is not in the fog).</summary>
		public bool Revealed => Fog.IsRevealed(Cell);
	}

	/// <summary>How a move is spoken.</summary>
	public enum MoveSpeech {
		/// <summary>The cursor speaks the cell's readout, as for any move of this cause.</summary>
		Readout,
		/// <summary>The caller speaks: it has its own line for where the cursor landed.</summary>
		Silent,
	}

	/// <summary>
	/// The tile cursor: one cell of the active world, standing in for the mouse.
	///
	/// - Every move goes through <see cref="MoveTo"/>, which raises
	///   <see cref="Moved"/> with the cause. Nothing else writes the cell, so no
	///   path can move the cursor without the event. Sound, the ruler and
	///   anything else that follows the cursor subscribe to it.
	/// - The mouse is locked to the cursor cell every frame the map's keys are
	///   live, so the game's tools act on that cell and its hover card
	///   describes it.
	/// - The camera is snapped to the cursor on each move of the player's; when
	///   the game moves the camera itself (a pan, a follow), the cursor goes
	///   with the camera.
	/// - On a world switch the cursor goes to the new world's origin, or to the
	///   cell a jump across worlds asked for.
	///
	/// The cursor reaches every cell inside the world's bounds. The camera gets
	/// as close as the game's own clamping lets it; the cursor never predicts
	/// what the camera can reach.
	///
	/// The cell is the cursor's own state. Everything else is read from the
	/// live game when it is needed.
	/// </summary>
	public static class TileCursor {
		private static int _cell = Grid.InvalidCell;

		/// <summary>What the cursor keeps of one game from frame to frame. Another
		/// game (a save loaded) starts with a new one.</summary>
		private sealed class Session {
			public Game Game;
			public int WorldId = -1;

			// Where a jump across worlds is to land.
			public int PendingWorldId = -1;
			public int PendingCell = Grid.InvalidCell;
			public MoveCause PendingCause;

			public bool WasPanning;
			public bool WasTimelapsing;

			// A world switch has put the cursor on the new world and its cell has not been spoken yet.
			public bool ArrivalDue;

			// The cursor landed on the cell a jump across worlds asked for: it stays
			// there while the game's camera settles, wherever the camera can get to.
			public bool Pinned;

			// How many frames running the camera has not moved while the game says
			// it is still panning, and where it was.
			public int StillFrames;
			public Vector3 LastCameraPos;
		}

		private static Session _session = new Session();
		/// <summary>The cursor's cell, or <c>Grid.InvalidCell</c> outside a game.</summary>
		public static int Cell => _cell;

		/// <summary>Whether the cursor is on a cell of a loaded game.</summary>
		public static bool Active => _cell != Grid.InvalidCell;

		/// <summary>
		/// The cursor has moved, for any reason. Raised after the cell changed,
		/// the mouse was locked to it and the camera followed, and before the
		/// readout is spoken. A subscriber that throws is reported and does not
		/// stop the move or the others. Subscribers are dropped with the module.
		/// </summary>
		public static event Action<CursorMoved> Moved;

		/// <summary>An arrow was pressed at the world's edge: the cursor stayed.</summary>
		public static event Action<StepDirection> Blocked;

		/// <summary>
		/// A key that moves the cursor left it where it is (a skip at the edge,
		/// a bookmark with nothing set, the scanner already there). Carries the
		/// cause the move would have had, with <c>From</c> and <c>Cell</c> both
		/// the cursor's cell. The cell's sounds play again, as for a move.
		/// </summary>
		public static event Action<CursorMoved> Stayed;

		/// <summary>Whether the game is taking a timelapse screenshot, which turns
		/// the overlay off and moves the camera by itself.</summary>
		internal static bool Timelapsing =>
			Game.Instance.timelapser != null && Game.Instance.timelapser.CapturingTimelapseScreenshot;

		// ---- bounds ----

		/// <summary>Whether a cell is inside the active world: on the grid, of
		/// that world, and within its bounds.</summary>
		public static bool IsInWorldBounds(int cell) {
			if (!Grid.IsValidCell(cell)) return false;
			var world = ClusterManager.Instance.activeWorld;
			if (Grid.WorldIdx[cell] != world.id) return false;
			int x = Grid.CellColumn(cell);
			int y = Grid.CellRow(cell);
			return x >= (int)world.minimumBounds.x && x <= (int)world.maximumBounds.x
				&& y >= (int)world.minimumBounds.y && y <= (int)world.maximumBounds.y;
		}

		/// <summary>
		/// Whether a cell is at the active world's edge in a direction. A plain
		/// comparison with the bounds: the grid's own neighbour lookups answer
		/// "invalid" only at the edge of the whole grid, which a world on the
		/// shared Spaced Out grid does not touch.
		/// </summary>
		public static bool IsAtWorldEdge(int cell, StepDirection direction) {
			var world = ClusterManager.Instance.activeWorld;
			int x = Grid.CellColumn(cell);
			int y = Grid.CellRow(cell);
			switch (direction) {
				case StepDirection.Up: return y >= (int)world.maximumBounds.y;
				case StepDirection.Down: return y <= (int)world.minimumBounds.y;
				case StepDirection.Left: return x <= (int)world.minimumBounds.x;
				default: return x >= (int)world.maximumBounds.x;
			}
		}

		// ---- moving ----

		/// <summary>
		/// An arrow key. One cell; with the big cursor, one cursor width, stopped
		/// where the whole area fits inside the world. At the world's edge the
		/// cursor stays and says so.
		/// </summary>
		public static void Step(StepDirection direction) {
			int target;
			if (CursorSize.IsArea) {
				target = CursorSize.StepFrom(_cell, direction);
			} else {
				target = IsAtWorldEdge(_cell, direction) ? _cell : DirectionNames.Neighbor(_cell, direction);
				if (!IsInWorldBounds(target)) target = _cell;
			}
			if (target == _cell) {
				Raise(Blocked, direction);
				MapInput.Refuse(STRINGS.ONIACCESS.SKIP.AT_BOUNDARY);
				return;
			}
			MoveTo(target, MoveCause.Step, MoveSpeech.Readout, null);
		}

		/// <summary>
		/// Move the cursor to a cell of the active world. False, and nothing
		/// happens, when the cell is outside it. With
		/// <see cref="MoveSpeech.Readout"/> the cursor speaks the cell;
		/// <paramref name="prefix"/> is spoken before it in the same line (a
		/// skip's tile count).
		/// </summary>
		public static bool JumpTo(int cell, MoveCause cause, MoveSpeech speech = MoveSpeech.Readout, string prefix = null) {
			if (!Active || !IsInWorldBounds(cell)) return false;
			MoveTo(cell, cause, speech, prefix);
			return true;
		}

		/// <summary>
		/// Park a cell for a world switch that is about to happen: when the game
		/// arrives on <paramref name="worldId"/>, the cursor lands on
		/// <paramref name="cell"/> in place of the world's origin, and the move
		/// carries <paramref name="cause"/>. The caller starts the switch itself,
		/// through the game (a notification's own click, a world's row). Without
		/// this, a jump to a cell of another world would land on the old world.
		/// </summary>
		public static void SetPendingJump(int worldId, int cell, MoveCause cause = MoveCause.WorldSwitch) {
			_session.PendingWorldId = worldId;
			_session.PendingCell = cell;
			_session.PendingCause = cause;
			// The readout comes when the world has arrived. If the caller is
			// closing a screen to get there, the map does not say its name first.
			Screens.ScreenManager.PromiseAnswer();
		}

		// The one writer of the cell.
		private static void MoveTo(int cell, MoveCause cause, MoveSpeech speech, string prefix) {
			int from = _cell;
			_cell = cell;
			bool players = cause == MoveCause.Step || cause == MoveCause.Skip || cause == MoveCause.Jump
				|| cause == MoveCause.ScannerAutoMove || cause == MoveCause.FromScreen;
			// A move of the player's ends a pan the game had under way: the snap
			// below clears it, and its arrival must not be spoken afterwards.
			if (players) {
				SnapCamera();
				_session.WasPanning = false;
				_session.ArrivalDue = false;
				_session.Pinned = false;
			}
			LockMouse();
			Raise(Moved, new CursorMoved(from, cell, cause));

			bool silent = speech == MoveSpeech.Silent || cause == MoveCause.FollowStep || cause == MoveCause.CameraPanStep;
			if (silent) {
				TileReadout.TrackBiome(cell);
				return;
			}
			string readout = TileReadout.OnArrival(cell, announceBiome: cause == MoveCause.Step);
			if (prefix != null) readout = prefix + ", " + readout;
			// What the game started (a pan ending, a world arriving) queues;
			// what answers the player's key interrupts.
			Tts.Speak(readout, players ? SpeechKind.KeyAnswer : SpeechKind.LiveChange);
		}

		/// <summary>A key that would have moved the cursor by <paramref name="cause"/>
		/// left it where it is: raise <see cref="Stayed"/>. The caller speaks.</summary>
		public static void Stay(MoveCause cause) {
			if (Active) Raise(Stayed, new CursorMoved(_cell, _cell, cause));
		}

		/// <summary>Speak the cursor's cell again, as an answer to a key.</summary>
		public static void SpeakCell() => Tts.Speak(TileReadout.OnArrival(_cell, announceBiome: false), SpeechKind.KeyAnswer);

		private static void Raise<T>(Action<T> handlers, T argument) {
			if (handlers == null) return;
			foreach (Action<T> handler in handlers.GetInvocationList()) {
				try {
					handler(argument);
				} catch (Exception e) {
					// Whatever follows the cursor (its sound, the ruler) missed this move.
					Log.Error("TileCursor: a subscriber threw on " + typeof(T).Name + ": " + e);
				}
			}
		}

		// ---- the mouse and the camera ----

		// The game's tools and its hover card read the mouse position: locked
		// to the cursor cell, they act on it and describe it.
		//
		// A menu's focused control holds the same lock for as long as it is
		// focused (FocusPointer), also over the live map: the cursor leaves the
		// lock alone then and takes it back on the first frame after.
		private static void LockMouse() {
			if (FocusPointer.Holding) return;
			var camera = Camera.main;
			if (camera == null) return; // between scenes
			KInputManager.lockedMousePos = camera.WorldToScreenPoint(Grid.CellToPosCCC(_cell, Grid.SceneLayer.Move));
			KInputManager.isMousePosLocked = true;
		}

		private static void SnapCamera() {
			if (Timelapsing) return;
			var position = Grid.CellToPosCCC(_cell, Grid.SceneLayer.Move);
			if (CursorSettings.LockZoom) CameraController.Instance.SnapTo(position, 10f);
			else CameraController.Instance.SnapTo(position);
		}

		// ---- per frame ----

		/// <summary>Whether the game has what the cursor stands on: a loaded world with a camera.</summary>
		internal static bool GameReady =>
			Game.Instance != null && ClusterManager.Instance != null && ClusterManager.Instance.activeWorld != null
			&& CameraController.Instance != null && PlayerController.Instance != null && Grid.WidthInCells > 0;

		/// <summary>The map has come up. A game the cursor has not seen starts it
		/// on the world's origin; the same game finds it where it was.</summary>
		internal static void Enter() {
			if (ReferenceEquals(_session.Game, Game.Instance) && Active) return;
			_session = new Session { Game = Game.Instance, WorldId = ClusterManager.Instance.activeWorldId };
			ReturnPoint.Clear();
			// Each colony starts with the plain cursor.
			CursorSize.ToPlain();
			TileReadout.ForgetRoom();
			TileReadout.ForgetBiome();
			_cell = GridCoordinates.OriginCell();
			SnapCamera();
			LockMouse();
			TileReadout.TrackBiome(_cell);
		}

		/// <summary>The map has gone (a menu scene, a load): give the mouse back.</summary>
		internal static void Leave() {
			if (!FocusPointer.Holding) KInputManager.isMousePosLocked = false;
		}

		/// <summary>Every frame the map is up but its keys are not live (a menu
		/// owns the keyboard): only the mouse lock, left alone while a menu's
		/// focused control holds it.</summary>
		internal static void HoldLock() {
			if (Active && !Timelapsing) LockMouse();
		}

		/// <summary>Every frame the map's keys are live.</summary>
		internal static void Tick() {
			if (!Active) return;
			// A timelapse screenshot moves the camera, shows each world in turn
			// and turns overlays off. None of it is the player's: wait it out,
			// then put the camera back.
			if (Timelapsing) {
				_session.WasTimelapsing = true;
				return;
			}
			if (_session.WasTimelapsing) {
				_session.WasTimelapsing = false;
				SnapCamera();
				LockMouse();
				return;
			}
			CheckWorldSwitch();
			FollowCamera();
			LockMouse();
		}

		private static void CheckWorldSwitch() {
			int worldId = ClusterManager.Instance.activeWorldId;
			if (worldId == _session.WorldId) return;
			_session.WorldId = worldId;
			int target;
			var cause = MoveCause.WorldSwitch;
			_session.Pinned = _session.PendingWorldId == worldId && IsInWorldBounds(_session.PendingCell);
			if (_session.Pinned) {
				target = _session.PendingCell;
				cause = _session.PendingCause;
			} else {
				target = GridCoordinates.OriginCell();
			}
			_session.PendingWorldId = -1;
			_session.WasPanning = false;
			ReturnPoint.Clear();
			TileReadout.ForgetRoom();
			TileReadout.ForgetBiome();
			TileReadout.TrackBiome(target);
			// Not spoken here: the cell is said once, when the camera has settled
			// (FollowCamera). The game puts its camera where it last was on this
			// world, usually by a pan, and the cursor goes with it; but a cell a
			// jump asked for is kept, even where a small world (a rocket interior)
			// clamps the camera short of it.
			int from = _cell;
			_cell = target;
			LockMouse();
			Raise(Moved, new CursorMoved(from, target, cause));
			_session.ArrivalDue = true;
		}

		/// <summary>Whether the cursor goes with the camera this frame: while the
		/// game pans or follows something, unless the cursor is pinned on the cell
		/// a jump across worlds asked for.</summary>
		internal static bool FollowsCamera(bool pinned, bool panning, bool following) => !pinned && (panning || following);

		// A pan aimed past what the game lets the camera show (the edge of a
		// small rocket interior) is never finished by the game: its pan flag
		// stays set. A camera that has stood still for a few frames has arrived.
		private const int StillFramesToArrive = 3;

		// While the game moves the camera itself, the cursor is the camera's
		// centre cell. When a pan ends, the cursor has arrived and says where.
		private static void FollowCamera() {
			var controller = CameraController.Instance;
			var camera = Camera.main;
			bool following = controller.followTarget != null;
			bool panning = controller.isTargetPosSet;
			if (panning && camera != null) {
				var position = camera.transform.position;
				_session.StillFrames = position == _session.LastCameraPos ? _session.StillFrames + 1 : 0;
				_session.LastCameraPos = position;
				if (_session.StillFrames >= StillFramesToArrive) panning = false;
			} else {
				_session.StillFrames = 0;
			}
			if (FollowsCamera(_session.Pinned, panning, following) && camera != null) {
				int centre = Grid.PosToCell(camera.transform.position);
				if (centre != _cell && IsInWorldBounds(centre))
					MoveTo(centre, panning ? MoveCause.CameraPanStep : MoveCause.FollowStep, MoveSpeech.Silent, null);
			}
			if (!panning) _session.Pinned = false;
			if (_session.WasPanning && !panning) {
				_session.ArrivalDue = false;
				MoveTo(_cell, MoveCause.CameraPan, MoveSpeech.Readout, null);
			} else if (_session.ArrivalDue && !panning) {
				// A world switch with no pan after it: the cursor is where it landed.
				_session.ArrivalDue = false;
				Tts.Speak(TileReadout.OnArrival(_cell, announceBiome: false), SpeechKind.LiveChange);
			}
			_session.WasPanning = panning;
		}

		internal static void Reset() {
			if (Active && !FocusPointer.Holding) KInputManager.isMousePosLocked = false;
			_cell = Grid.InvalidCell;
			_session = new Session();
			Moved = null;
			Blocked = null;
			Stayed = null;
		}
	}
}
