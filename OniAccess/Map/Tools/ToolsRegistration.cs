using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Map.Cursor.Readout;
using OniAccess.Map.Tools.Sections;
using OniAccess.Screens;
using UnityEngine;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// One mode per game tool, rectangle selection, filters, the action menu's
	/// tools, sandbox.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	/// </summary>
	internal static class ToolsRegistration {
		/// <summary>The keys of the tool modes. Each mode's category is live only
		/// while its mode is current, and shadows the map's keys of the same
		/// chord. The game's Escape stays the game's: it turns the tool off, and
		/// the mode follows.</summary>
		public static void RegisterInput() {
			var drag = DragToolMode.Keys;
			// Space: the game's pause, which a tool's mode takes while it is up.
			InputManager.Register("tools.corner", () => STRINGS.ONIACCESS.HELP.TOOLS_HELP.SET_CORNER, drag, () => DragToolMode.Active?.Corner())
				.AddBinding(KeyCode.Space);
			InputManager.Register("tools.clear_cell", () => STRINGS.ONIACCESS.HELP.TOOLS_HELP.CLEAR_CELL, drag, () => DragToolMode.Active?.ClearCell())
				.AddBinding(KeyCode.Space, shift: true);
			InputManager.Register("tools.confirm", () => STRINGS.ONIACCESS.HELP.TOOLS_HELP.CONFIRM_TOOL, drag, () => DragToolMode.Active?.Confirm())
				.AddBinding(KeyCode.Return).AddBinding(KeyCode.KeypadEnter);
			// F: the game's consumables screen, out of reach while a tool is up.
			InputManager.Register("tools.filter", () => STRINGS.ONIACCESS.HELP.TOOLS_HELP.OPEN_FILTER, drag, () => DragToolMode.Active?.OpenFilters())
				.AddBinding(KeyCode.F);
			InputManager.Register("tools.single_mode", () => STRINGS.ONIACCESS.HELP.TOOLS_HELP.TOGGLE_MODE, drag, () => DragToolMode.Active?.ToggleSingleMode())
				.AddBinding(KeyCode.G, ctrl: true);
			InputManager.Register("tools.cancel_all", () => STRINGS.ONIACCESS.HELP.TOOLS_HELP.CANCEL_ALL, drag, () => DragToolMode.Active?.CancelEntireMap())
				.AddBinding(KeyCode.Delete, ctrl: true);
			// The digits: the game's build menu categories, which the mod blocks
			// on the map, and its own priority keys, which the block also stops.
			for (int digit = 0; digit <= 9; digit++) {
				int d = digit;
				InputManager.Register("tools.priority_" + d, () => PriorityLabel(d), drag, () => DragToolMode.Active?.SetPriority(d))
					.AddBinding(KeyCode.Alpha0 + d).AddBinding(KeyCode.Keypad0 + d)
					.Grouped("tools.priority");
			}

			var sandbox = SandboxMode.Keys;
			InputManager.Register("sandbox.corner", () => STRINGS.ONIACCESS.SANDBOX.HELP.SET_CORNER, sandbox, () => SandboxMode.Active?.Corner())
				.AddBinding(KeyCode.Space);
			InputManager.Register("sandbox.clear_rect", () => STRINGS.ONIACCESS.HELP.TOOLS_HELP.CLEAR_RECT, sandbox, () => SandboxMode.Active?.ClearRectangle())
				.AddBinding(KeyCode.Space, shift: true);
			// Ctrl+Space, Option+Space on a Mac.
			InputManager.Register("sandbox.sample", () => STRINGS.ONIACCESS.SANDBOX.HELP.SAMPLE, sandbox, () => SandboxMode.Active?.Sample())
				.AddBinding(KeyCode.Space, ctrl: true);
			InputManager.Register("sandbox.confirm", () => STRINGS.ONIACCESS.SANDBOX.HELP.CONFIRM, sandbox, () => SandboxMode.Active?.Confirm())
				.AddBinding(KeyCode.Return).AddBinding(KeyCode.KeypadEnter);
			InputManager.Register("sandbox.parameters", () => STRINGS.ONIACCESS.SANDBOX.HELP.OPEN_PARAMS, sandbox, () => SandboxMode.Active?.OpenParameters())
				.AddBinding(KeyCode.F);

			var armed = ArmedToolMode.Keys;
			InputManager.Register("armed_tool.apply", () => STRINGS.ONIACCESS.HELP.TOOLS_HELP.APPLY_SETTINGS, armed, () => ArmedToolMode.Active?.Apply())
				.AddBinding(KeyCode.Space);
			InputManager.Register("armed_tool.confirm", () => STRINGS.ONIACCESS.HELP.TOOLS_HELP.CONFIRM_TOOL, armed, () => ArmedToolMode.Active?.Confirm())
				.AddBinding(KeyCode.Return).AddBinding(KeyCode.KeypadEnter);
		}

		private static string PriorityLabel(int digit) => digit == 0
			? (string)STRINGS.ONIACCESS.TOOLS.PRIORITY_EMERGENCY
			: string.Format(STRINGS.ONIACCESS.TOOLS.PRIORITY_BASIC, digit);

		/// <summary>The sandbox on and off line, as an event.</summary>
		public static void RegisterSettings() => SandboxToggle.RegisterEvent();

		/// <summary>The tool mode over the map, its menus, and the tools in the action menu.</summary>
		public static void RegisterScreens() {
			ScreenManager.Register(new ToolModeScreen());
			ScreenManager.Register(new FilterMenuScreen());
			ScreenManager.Register(new SandboxParametersScreen());
			ActionMenuTools.Register();
		}

		/// <summary>The tools' readouts and the pending rectangle.</summary>
		public static void Start() {
			var selection = new SelectionSection();
			Prepend<DigTool>(selection, new DigToolSection());
			Prepend<MopTool>(selection, new MopToolSection());
			Prepend<DisinfectTool>(selection, new DisinfectToolSection());
			Prepend<ClearTool>(selection, new SweepToolSection());
			Prepend<AttackTool>(selection, new AttackToolSection());
			Prepend<CaptureTool>(selection, new CaptureToolSection());
			Prepend<HarvestTool>(selection, new HarvestToolSection());
			Prepend<DeconstructTool>(selection, new DeconstructToolSection());
			Prepend<CancelTool>(selection, new CancelToolSection());
			Prepend<PrioritizeTool>(selection, new PrioritizeToolSection());
			Prepend<EmptyPipeTool>(selection, new EmptyPipeToolSection());
			Prepend<DisconnectTool>(selection, new DisconnectToolSection());
			// The fill's extent ends the readout, as a building's extent does.
			ToolProfiles.Register<SandboxFloodTool>(new ToolProfile(ToolProfileMode.Append, new ICellSection[] { new FloodFillSection() }));
			PendingRectangle.Register(() => ToolModes.Current?.PendingCorner ?? Grid.InvalidCell);
			TileCursor.Moved += ToolModes.CursorMoved;
		}

		private static void Prepend<T>(params ICellSection[] sections) where T : InterfaceTool =>
			ToolProfiles.Register<T>(new ToolProfile(ToolProfileMode.Prepend, sections));

		/// <summary>Every frame: follow the game's active tool.</summary>
		public static void Tick() => ToolModes.Tick();

		/// <summary>Undo what the area hooked. The profiles, the pending rectangle
		/// and the cursor's subscribers are dropped by the map core.</summary>
		public static void Dispose() {
			ToolModes.Reset();
			SandboxToggle.Reset();
			DragToolPatches.SuppressConfirmSound = false;
			CopyBuildingSettings_ApplyCopy_Patch.Recording = false;
			CopyBuildingSettings_ApplyCopy_Patch.Applied.Clear();
		}
	}
}
