using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.Speech;
using OniAccess.Util;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// What the mod does while one of the game's tools is active: its keys, its
	/// line on arrival, its selection. One mode per game tool, made when the
	/// game's tool turns on, however it was turned on (the game's hotkey, the
	/// action menu, a details screen button), and dropped when the tool ends.
	/// </summary>
	internal abstract class ToolMode {
		protected ToolMode(InterfaceTool tool) {
			Tool = tool;
		}

		/// <summary>The game's tool, a reference to the live component.</summary>
		public InterfaceTool Tool { get; }

		/// <summary>The mode's keys.</summary>
		public abstract IReadOnlyList<InputCategory> Categories { get; }

		/// <summary>What is said when the tool turns on, read from the live tool.</summary>
		public abstract string Announcement();

		/// <summary>The first corner of a rectangle being dragged out, or <c>Grid.InvalidCell</c>.</summary>
		public virtual int PendingCorner => Grid.InvalidCell;

		/// <summary>Whether the cell is in the mode's selection.</summary>
		public virtual bool IsCellSelected(int cell) => false;

		/// <summary>Whether the tool was chosen on the game's toolbar (its
		/// button, its hotkey or the action menu), read when the mode began.</summary>
		public bool FromToolbar { get; set; }

		/// <summary>The mode's screen has had the focus since the mode began.</summary>
		public bool HadFocus { get; set; }

		/// <summary>Whether the game plays its own sound when the player cancels
		/// this tool with the game's Escape: it does for a tool of the toolbar
		/// (<c>ToolMenu.OnKeyDown</c>), and leaves a tool armed from a selected
		/// object silent.</summary>
		public virtual bool GameSoundsOnCancel => FromToolbar;

		/// <summary>The mode has just begun, before its line is spoken.</summary>
		public virtual void Started() { }

		/// <summary>The mode has ended, by the tool ending or the mode's own exit.</summary>
		public virtual void Stopped() { }

		/// <summary>The cursor moved to a cell.</summary>
		public virtual void CursorMoved(int cell) { }

		/// <summary>Every frame while the mode is current.</summary>
		public virtual void Tick() { }
	}

	/// <summary>
	/// Follows the game's active tool and keeps the mode for it. The active
	/// tool is read from <c>PlayerController.ActiveTool</c> every frame, so no
	/// way of turning a tool on or off is missed, and again the moment the game
	/// switches tools (<see cref="PlayerController_ActivateTool_Patch"/>), so the
	/// mode's lines come in the order the player's key caused them: "canceled"
	/// before the menu that Tab opens as it turns the tool off.
	/// </summary>
	internal static class ToolModes {
		/// <summary>The mode of the tool that is active now, or null.</summary>
		public static ToolMode Current { get; private set; }

		// The action menu chose a tool whose mode is picked first (harvest): the
		// mode opens its filter menu in place of saying its line.
		private static System.Type _pickModeFirst;

		// True while the mode clicks the game's tool itself (move to), which
		// may turn the tool off: the mode says what happened, not "canceled".
		private static bool _acting;

		/// <summary>Every frame of a loaded game.</summary>
		public static void Tick() {
			Sync();
			Current?.Tick();
		}

		/// <summary>The game has switched tools, or a frame has passed: end the
		/// mode of a tool that is gone and start the mode of a new one.</summary>
		internal static void Sync() {
			if (_acting) return;
			var tool = TileCursor.GameReady ? PlayerController.Instance.ActiveTool : null;
			if (Current != null && !ReferenceEquals(Current.Tool, tool))
				End(cancelled: tool is SelectTool);
			if (Current == null && tool != null) {
				var mode = Make(tool);
				if (mode != null) Start(mode);
			}
		}

		/// <summary>Run the mode's own click on the game's tool; a tool change it
		/// causes is the mode's to say.</summary>
		public static void Acting(System.Action click) {
			_acting = true;
			try {
				click();
			} finally {
				_acting = false;
			}
		}

		// The mode for a tool, or null for a tool that is not this area's: the
		// select tool, and the building tools, which are placement's.
		private static ToolMode Make(InterfaceTool tool) {
			if (tool is SelectTool) return null;
			if (SandboxMode.Handles(tool)) return new SandboxMode(tool);
			// The place tool turns itself off after placing and stays the active
			// tool until the game's callback moves on (PlaceTool.OnDragTool).
			if (tool is PlaceTool place && !place.active) return null;
			if (tool is CopySettingsTool || tool is MoveToLocationTool || tool is PlaceTool) return new ArmedToolMode(tool);
			if (tool is BuildTool || tool is BaseUtilityBuildTool) return null;
			if (tool is DragTool drag) return new DragToolMode(drag);
			return null;
		}

		private static void Start(ToolMode mode) {
			Current = mode;
			// The tool menu can keep a selection after its tool has gone, so the
			// selection must be this tool.
			var chosen = ToolMenu.Instance.currentlySelectedTool;
			mode.FromToolbar = chosen != null && chosen.toolName == mode.Tool.name;
			// A tool that follows another keeps the mode screen focused: the
			// screen gets no new focus for it.
			mode.HadFocus = ScreenManager.Focused is ToolModeScreen;
			mode.Started();
			if (_pickModeFirst != null && _pickModeFirst == mode.Tool.GetType()) {
				_pickModeFirst = null;
				FilterMenu.OpenToPickMode();
				return;
			}
			_pickModeFirst = null;
			Tts.Speak(mode.Announcement(), SpeechKind.KeyAnswer);
		}

		// The tool has ended under the mode. When the game went back to the
		// select tool (its Escape, a right click, Tab to the action menu), the
		// player cancelled the tool.
		private static void End(bool cancelled) {
			var mode = Current;
			Current = null;
			mode.Stopped();
			if (cancelled) {
				// The game's own cancel clears its tool menu's choice
				// (ToolMenu.OnKeyDown); a switch to the select tool from elsewhere
				// (Tab to the action menu) can leave it, and the tool menu then
				// ignores the tool's hotkey (ToolMenu.ChooseTool returns early).
				if (ToolMenu.Instance.currentlySelectedTool != null) ToolMenu.Instance.ClearSelection();
				if (!mode.GameSoundsOnCancel) MapInput.PlaySound("Tile_Cancel");
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.CANCELED, SpeechKind.KeyAnswer);
			}
			MapOverlay.QueueNext();
		}

		/// <summary>
		/// The mode's own exit, after it has said its last line: the tool is
		/// turned off as the game's Escape turns it off (<c>ToolMenu.OnKeyDown</c>:
		/// the tool menu's selection is cleared, then the select tool comes on),
		/// without the cancel sound and without "canceled". The game's tool menu
		/// ignores a choice of the tool it has selected, so its selection must be
		/// cleared for the same tool to be chosen again.
		/// </summary>
		public static void Leave() {
			var mode = Current;
			if (mode == null) return;
			Current = null;
			mode.Stopped();
			MapOverlay.QueueNext();
			ToolMenu.Instance.ClearSelection();
			if (!(PlayerController.Instance.ActiveTool is SelectTool)) SelectTool.Instance.Activate();
		}

		/// <summary>The tool has finished by itself after the mode's last line
		/// (the place tool after placing): the mode ends and the game is left as it is.</summary>
		public static void Finished() {
			var mode = Current;
			if (mode == null) return;
			Current = null;
			mode.Stopped();
			MapOverlay.QueueNext();
		}

		/// <summary>The next time this tool turns on, its mode is picked before
		/// anything is said (harvest from the action menu).</summary>
		public static void PickModeFirst(System.Type toolType) => _pickModeFirst = toolType;

		internal static void CursorMoved(CursorMoved move) => Current?.CursorMoved(move.Cell);

		/// <summary>The module is going: forget the mode without touching the game.</summary>
		internal static void Reset() {
			Current = null;
			_acting = false;
			_pickModeFirst = null;
		}
	}

	/// <summary>
	/// The tool's mode as a screen over the map. It has no lines: it shares the
	/// keyboard with the map, its keys come first, and every other map key and
	/// the cursor stay live. When it gets the focus back (a filter menu
	/// closed), the tool's line is said again with what changed.
	/// </summary>
	internal sealed class ToolModeScreen: Screen {
		private static readonly InputCategory[] None = new InputCategory[0];

		public override string Key => "ToolMode";
		public override int Layer => Layers.Base + 1;
		public override bool Exclusive => false;
		public override bool StartUnfocused => true;
		public override bool AllowsTypeahead => false;
		public override IReadOnlyList<InputCategory> InputCategories => ToolModes.Current?.Categories ?? None;

		public override bool IsActive() => ToolModes.Current != null;

		public override void OnFocus() {
			// On arrival the mode has spoken already, as the answer to the key
			// that turned the tool on.
			// The screen manager can count the screen as regained when an earlier
			// mode had the focus, so it is asked of the mode itself.
			var mode = ToolModes.Current;
			if (mode == null) return;
			if (mode.HadFocus) Tts.Speak(mode.Announcement(), SpeechKind.ScreenChange);
			mode.HadFocus = true;
		}
	}

	/// <summary>The game has switched tools: the mode follows at once, so
	/// what it says comes before what the same key goes on to open.</summary>
	[HarmonyLib.HarmonyPatch(typeof(PlayerController), nameof(PlayerController.ActivateTool))]
	internal static class PlayerController_ActivateTool_Patch {
		private static void Postfix() {
			// With the mod off or the crash dialog up, nothing of the mod acts.
			if (ModToggle.StandsAside) return;
			ToolModes.Sync();
		}
	}

	/// <summary>The sounds the tool modes play that the game plays for a mouse.</summary>
	internal static class ToolSounds {
		/// <summary>The drag sound of a tool that has none of its own.</summary>
		public static void TileDrag(int tileCount) => Drag("Tile_Drag", tileCount);

		/// <summary>A tool's drag sound at the cursor, with the game's
		/// <c>tileCount</c> parameter.</summary>
		public static void Drag(string sound, int tileCount) {
			string path = GlobalAssets.GetSound(sound);
			if (path == null) {
				Log.Error("ToolSounds: no sound named " + sound);
				return;
			}
			var ev = KFMOD.BeginOneShot(path, Grid.CellToPosCCC(TileCursor.Cell, Grid.SceneLayer.Move));
			ev.setParameterByName("tileCount", tileCount);
			KFMOD.EndOneShot(ev);
		}
	}
}
