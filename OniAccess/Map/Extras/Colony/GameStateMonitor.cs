using System.Collections.Generic;
using HarmonyLib;
using OniAccess.Events;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.UI.Controls;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// Pause, game speed, a new cycle, and the red and yellow alerts of the
	/// world being looked at, as events. The game raises nothing for them, so
	/// they are compared frame to frame.
	///
	/// A change a key just caused (the game's pause and speed hotkeys, the
	/// mod's speed and red alert keys) is that key's answer and interrupts;
	/// anything else queues. A newly loaded game, and a switch to another
	/// world for the alerts, only records the state.
	///
	/// Also the two keys that change this state: backtick for the speed and
	/// Ctrl+R for red alert, which press the game's own controls.
	/// </summary>
	internal static class GameStateMonitor {
		private static Game _game;
		private static int _worldId = -1;
		private static bool _paused;
		private static int _speed;
		private static int _cycle;
		private static bool _red;
		private static bool _yellow;
		// The frame a key that changes this state was pressed on.
		private static int _keyFrame = -10;

		internal static void RegisterInput() {
			// Backtick: no game hotkey. The game's own CycleSpeed key is Tab, which the mod uses for its menus.
			InputManager.Register("map.cycle_speed", () => STRINGS.ONIACCESS.HELP.CYCLE_GAME_SPEED, MapInput.Category, CycleSpeed)
				.AddBinding(KeyCode.BackQuote).StandsFor(Action.CycleSpeed);
			// Ctrl+R: no game hotkey.
			InputManager.Register("map.red_alert", () => STRINGS.ONIACCESS.GAME_STATE.TOGGLE_RED_ALERT, MapInput.Category, ToggleRedAlert)
				.AddBinding(KeyCode.R, ctrl: true);
		}

		/// <summary>A key that may change pause, speed or the alerts was pressed:
		/// the change it makes answers it.</summary>
		internal static void KeyPressed() => _keyFrame = Time.frameCount;

		private static bool Answering => Time.frameCount - _keyFrame <= 2;

		// Slow, medium, fast, round again. The game's own speed buttons, which
		// play the speed sound and set the speed; a pause stays.
		private static void CycleSpeed() {
			var screen = SpeedControlScreen.Instance;
			KToggle next;
			switch ((screen.GetSpeed() + 1) % 3) {
				case 0: next = screen.slowButton; break;
				case 1: next = screen.mediumButton; break;
				default: next = screen.fastButton; break;
			}
			KeyPressed();
			if (!Press.Click(next)) Log.Error("GameStateMonitor: the game's speed button could not be pressed");
		}

		// The red alert button beside the colony's meters, for the world looked at.
		private static void ToggleRedAlert() {
			KeyPressed();
			if (!Press.Click(MeterScreen.Instance.RedAlertButton)) Log.Error("GameStateMonitor: the red alert button could not be pressed");
		}

		/// <summary>Every frame while a game is loaded.</summary>
		internal static void Tick() {
			var speedScreen = SpeedControlScreen.Instance;
			if (speedScreen == null) return;
			var world = ClusterManager.Instance.activeWorld;
			bool paused = speedScreen.IsPaused;
			int speed = speedScreen.GetSpeed();
			int cycle = GameUtil.GetCurrentCycle();
			bool red = world.IsRedAlert();
			bool yellow = world.IsYellowAlert();

			if (!ReferenceEquals(_game, Game.Instance)) {
				_game = Game.Instance;
				_worldId = world.id;
				_paused = paused;
				_speed = speed;
				_cycle = cycle;
				_red = red;
				_yellow = yellow;
				return;
			}
			// Arriving on another world says its alert, and that the alert of the
			// world left is off where this one has none: after the world's name,
			// which the switch raised before it landed, and after the cell, as
			// 1.8.2 said them (the cell, then the alert, on the frame the world landed).
			if (world.id != _worldId) {
				_worldId = world.id;
				foreach (string line in ArrivalAlerts(_red, _yellow, red, yellow))
					EventDispatcher.Raise(ExtrasEvents.WorldAlert, line);
				_red = red;
				_yellow = yellow;
			}

			if (paused != _paused) {
				_paused = paused;
				if (paused) Announce(ExtrasEvents.Paused, STRINGS.UI.TOOLTIPS.PAUSEBUTTON);
				else Announce(ExtrasEvents.Unpaused, string.Format(STRINGS.ONIACCESS.GAME_STATE.UNPAUSED, SpeedName(speed)));
			} else if (speed != _speed) {
				Announce(ExtrasEvents.SpeedChanged, SpeedName(speed));
			}
			_speed = speed;

			if (cycle != _cycle) {
				_cycle = cycle;
				EventDispatcher.Raise(ExtrasEvents.NewCycle, string.Format(STRINGS.ONIACCESS.GAME_STATE.CYCLE, cycle));
			}

			// Yellow alert is said only when red alert did not change with it.
			if (red != _red)
				Announce(ExtrasEvents.RedAlert, red ? (string)STRINGS.MISC.NOTIFICATIONS.REDALERT.NAME : (string)STRINGS.ONIACCESS.GAME_STATE.RED_ALERT_OFF);
			else if (yellow != _yellow)
				Announce(ExtrasEvents.YellowAlert, yellow ? (string)STRINGS.MISC.NOTIFICATIONS.YELLOWALERT.NAME : (string)STRINGS.ONIACCESS.GAME_STATE.YELLOW_ALERT_OFF);
			_red = red;
			_yellow = yellow;
		}

		/// <summary>
		/// What arriving on a world says of the alerts, from the world left to
		/// the world arrived on: the alert the new world is under (red over
		/// yellow), and an alert of the old world that the new one does not have
		/// as "off", first.
		/// </summary>
		internal static List<string> ArrivalAlerts(bool wasRed, bool wasYellow, bool red, bool yellow) {
			var lines = new List<string>();
			if (wasRed && !red) lines.Add(STRINGS.ONIACCESS.GAME_STATE.RED_ALERT_OFF);
			else if (wasYellow && !yellow && !red) lines.Add(STRINGS.ONIACCESS.GAME_STATE.YELLOW_ALERT_OFF);
			if (red) lines.Add(STRINGS.MISC.NOTIFICATIONS.REDALERT.NAME);
			else if (yellow) lines.Add(STRINGS.MISC.NOTIFICATIONS.YELLOWALERT.NAME);
			return lines;
		}

		private static void Announce(EventDef def, string text) {
			if (Answering) EventDispatcher.RaiseAsAnswer(def, text);
			else EventDispatcher.Raise(def, text);
		}

		internal static string SpeedName(int speed) {
			switch (speed) {
				case 1: return STRINGS.UI.SPEED_MEDIUM;
				case 2: return STRINGS.UI.SPEED_FAST;
				default: return STRINGS.UI.SPEED_SLOW;
			}
		}

		internal static void Reset() {
			_game = null;
			_worldId = -1;
			_keyFrame = -10;
		}
	}

	/// <summary>The game's pause and speed hotkeys: the change they make is their answer.</summary>
	[HarmonyPatch(typeof(SpeedControlScreen), nameof(SpeedControlScreen.OnKeyDown))]
	internal static class SpeedControlScreen_OnKeyDown_Patch {
		private static void Prefix(KButtonEvent e, out bool __state) => __state = e.Consumed;

		private static void Postfix(KButtonEvent e, bool __state) {
			if (!__state && e.Consumed) GameStateMonitor.KeyPressed();
		}
	}
}
