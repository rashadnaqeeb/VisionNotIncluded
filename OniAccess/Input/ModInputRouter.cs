using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.Input {
	/// <summary>
	/// The mod's one handler in the game's input tree, at priority 50: it sees
	/// every KButtonEvent before PlayerController (20), KScreenManager (10),
	/// CameraController (1) and DebugHandler (-1).
	///
	/// The game keeps its own hotkeys. The router only keeps away from the game
	/// the keys that are the mod's right now, and it does not decide that
	/// itself: it asks <see cref="InputManager"/>, whose registrations are the
	/// single source of every mod key. For each event it works out which
	/// physical key the game is acting on, in a way that survives the player
	/// rebinding the game's hotkeys (it reads the game's live binding table),
	/// and consumes the event when
	/// - the key is one of the mod's live keys, or
	/// - a menu that owns the keyboard is up (no hotkey may act under it), or
	/// - Command is held on a Mac (the game cannot see Command, so the combo
	///   would reach it as the bare key), or
	/// - the action is one the mod blocks everywhere.
	/// The release of a consumed key is consumed too. The mouse, zoom, and an
	/// Escape the mod does not want always pass.
	///
	/// With the mod switched off, every event passes untouched.
	/// </summary>
	public class ModInputRouter: IInputHandler {
		public static ModInputRouter Instance { get; private set; }

		/// <summary>
		/// The build menu's category hotkeys. The build menu is reached through
		/// the action tab instead. Plan16 is not contiguous with the rest of the enum.
		/// </summary>
		internal static readonly Action[] PlanCategoryActions = {
			Action.Plan1, Action.Plan2, Action.Plan3, Action.Plan4,
			Action.Plan5, Action.Plan6, Action.Plan7, Action.Plan8,
			Action.Plan9, Action.Plan10, Action.Plan11, Action.Plan12,
			Action.Plan13, Action.Plan14, Action.Plan15, Action.Plan16,
		};

		private static readonly HashSet<Action> _globalBlockedActions = new HashSet<Action>(PlanCategoryActions) {
			// Camera pan: not usable without sight
			Action.PanUp, Action.PanDown, Action.PanLeft, Action.PanRight,
			// Building search: PlanScreen.OnKeyUp crashes on a null BuildingGroupScreen
			Action.Find,
			// Move To / Relocate To: its default key is the tile cursor's key for the
			// cycle status, and the action menu still offers Move To
			Action.MoveRelocateTo,
		};

		// Keys whose press was consumed; their release is consumed too, whatever
		// the modifiers are by then.
		private readonly HashSet<KKeyCode> _consumedDown = new HashSet<KKeyCode>();
		// Actions consumed without a known key (an event the dev server dispatched by action).
		private readonly HashSet<Action> _consumedActions = new HashSet<Action>();

		public string handlerName => "OniAccess";
		public KInputHandler inputHandler { get; set; }

		private KInputController _controller;

		private ModInputRouter() {
			Instance = this;
		}

		/// <summary>
		/// Register the router in the game's input handler tree at priority 50, on
		/// the current controller (the same pattern InputInit.Awake uses for
		/// KScreenManager). Does nothing when it is registered already.
		/// </summary>
		public static void Register() {
			if (Instance != null) return;
			var router = new ModInputRouter();
			router._controller = KInputManager.currentController
				?? Global.GetInputManager().GetDefaultController();
			KInputHandler.Add(router._controller, router, 50);
			Util.Log.Info("ModInputRouter registered at priority 50");
		}

		/// <summary>Take the router back out of the game's input tree (module reload).</summary>
		public static void Unregister() {
			if (Instance == null) return;
			KInputHandler.Remove(Instance._controller, Instance);
			Instance = null;
		}

		public void OnKeyDown(KButtonEvent e) {
			if (e.Consumed || !ModToggle.IsEnabled) return;
			if (IsMouseOrZoom(e)) return;
			if (!ShouldConsume(e)) return;
			Remember(e);
			e.Consumed = true;
		}

		public void OnKeyUp(KButtonEvent e) {
			if (e.Consumed || !ModToggle.IsEnabled) return;
			if (IsMouseOrZoom(e)) return;
			if (Forget(e) || IsGloballyBlocked(e)) e.Consumed = true;
		}

		private bool ShouldConsume(KButtonEvent e) {
			if (IsGloballyBlocked(e)) return true;
			bool escape = e.IsAction(Action.Escape);
			// Command on a Mac: every such combo belongs to the mod or to macOS.
			if (KeyboardBinding.CmdHeld && !escape) return true;
			if (ClaimedByMod(e)) return true;
			// A menu owns the keyboard. Escape still passes when the mod does not
			// claim it: the game's own screens close themselves on it.
			return InputManager.Exclusive && !escape;
		}

		/// <summary>
		/// Whether the physical key behind this event is one of the mod's live
		/// keys. The event only names game actions, so the key is looked up in the
		/// game's live binding table: every entry whose action the event carries
		/// and whose modifiers are the ones held now names a candidate key. This
		/// follows a rebind: if the player moves an action to another key, that
		/// key is what is checked.
		/// </summary>
		private bool ClaimedByMod(KButtonEvent e) {
			Modifier held = _controller.mActiveModifiers;
			bool ctrl = (held & Modifier.Ctrl) != 0;
			bool shift = (held & Modifier.Shift) != 0;
			bool alt = (held & Modifier.Alt) != 0;
			var bindings = GameInputMapping.KeyBindings;
			for (int i = 0; i < bindings.Length; i++) {
				if (bindings[i].mModifier != held || bindings[i].mKeyCode >= KKeyCode.KleiKeys) continue;
				if (!e.IsAction(bindings[i].mAction)) continue;
				if (InputManager.Claims((KeyCode)bindings[i].mKeyCode, ctrl, shift, alt)) return true;
			}
			return false;
		}

		private void Remember(KButtonEvent e) {
			Modifier held = _controller.mActiveModifiers;
			var bindings = GameInputMapping.KeyBindings;
			bool found = false;
			for (int i = 0; i < bindings.Length; i++) {
				if (bindings[i].mModifier != held || !e.IsAction(bindings[i].mAction)) continue;
				_consumedDown.Add(bindings[i].mKeyCode);
				found = true;
			}
			if (!found) _consumedActions.Add(e.GetAction());
		}

		private bool Forget(KButtonEvent e) {
			bool was = _consumedActions.Remove(e.GetAction());
			var bindings = GameInputMapping.KeyBindings;
			for (int i = 0; i < bindings.Length; i++) {
				if (!e.IsAction(bindings[i].mAction)) continue;
				if (_consumedDown.Remove(bindings[i].mKeyCode)) was = true;
			}
			return was;
		}

		/// <summary>The game's live binding table. Injectable for offline testing.</summary>
		internal static System.Func<BindingEntry[]> GameBindings = () => GameInputMapping.KeyBindings;

		/// <summary>
		/// Whether this key, with these modifiers, still works for the game under
		/// the mod: the game binds it to something, the router does not block that
		/// action, and no live mod key has it. A mod menu that owns the keyboard
		/// for the moment does not count: the game's key is the one that works
		/// once the player is back in the game. Answered from the live
		/// registrations and the game's live binding table.
		/// </summary>
		internal static bool GameReceives(KKeyCode key, Modifier modifier) {
			var bindings = GameBindings();
			bool bound = false;
			for (int i = 0; i < bindings.Length; i++) {
				if (bindings[i].mKeyCode != key || bindings[i].mModifier != modifier) continue;
				if (_globalBlockedActions.Contains(bindings[i].mAction)) return false;
				bound = true;
			}
			if (!bound) return false;
			if (key < KKeyCode.KleiKeys && InputManager.ClaimsOutsideMenus((KeyCode)key,
					(modifier & Modifier.Ctrl) != 0, (modifier & Modifier.Shift) != 0, (modifier & Modifier.Alt) != 0))
				return false;
			return true;
		}

		private static bool IsGloballyBlocked(KButtonEvent e) {
			foreach (var action in _globalBlockedActions) {
				if (e.IsAction(action)) return true;
			}
			return false;
		}

		// The mouse and the zoom wheel are never the mod's.
		private static bool IsMouseOrZoom(KButtonEvent e) {
			return e.IsAction(Action.MouseLeft) || e.IsAction(Action.MouseRight)
				|| e.IsAction(Action.MouseMiddle) || e.IsAction(Action.ShiftMouseLeft)
				|| e.IsAction(Action.ZoomIn) || e.IsAction(Action.ZoomOut);
		}
	}
}
