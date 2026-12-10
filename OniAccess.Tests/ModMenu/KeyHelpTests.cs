using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.Input;
using OniAccess.Screens.ModMenu;
using OniAccess.Settings;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.ModMenu {
	/// <summary>
	/// The help list's lines from the live keys: keys of one help line share a
	/// line, the keys that work everywhere close the list, and Left and Right
	/// list their step sizes only on a value.
	/// </summary>
	public class KeyHelpTests: IDisposable {
		private readonly List<InputAction> _live = new List<InputAction>();

		public KeyHelpTests() {
			ModSettings.Reset();
			InputManager.Reset();
			_live.Add(InputManager.Register("mod.toggle", () => "toggle", InputCategory.Always)
				.AddBinding(new KeyboardBinding(KeyCode.F12, ctrl: true, shift: true)));
			_live.Add(InputManager.Register("ui.up", () => "Navigate items", InputCategory.UI).AddBinding(new KeyboardBinding(KeyCode.UpArrow)));
			_live.Add(InputManager.Register("ui.down", () => "Navigate items", InputCategory.UI).AddBinding(new KeyboardBinding(KeyCode.DownArrow)));
			_live.Add(InputManager.Register("ui.left", () => "Leave", InputCategory.UI)
				.AddBinding(new KeyboardBinding(KeyCode.LeftArrow))
				.AddBinding(new KeyboardBinding(KeyCode.LeftArrow, shift: true))
				.AddBinding(new KeyboardBinding(KeyCode.LeftArrow, ctrl: true))
				.AddBinding(new KeyboardBinding(KeyCode.LeftArrow, ctrl: true, shift: true)));
			_live.Add(InputManager.Register("ui.right", () => "Enter", InputCategory.UI)
				.AddBinding(new KeyboardBinding(KeyCode.RightArrow))
				.AddBinding(new KeyboardBinding(KeyCode.RightArrow, shift: true))
				.AddBinding(new KeyboardBinding(KeyCode.RightArrow, ctrl: true))
				.AddBinding(new KeyboardBinding(KeyCode.RightArrow, ctrl: true, shift: true)));
			_live.Add(InputManager.Register("mod.settings", () => "Open settings", InputCategory.Global).AddBinding(new KeyboardBinding(KeyCode.F12)));
			KeyRebinding.NoteDefaults();
		}

		public void Dispose() {
			KeyRebinding.Clear();
			ModSettings.Reset();
			InputManager.Reset();
		}

		private List<string> Lines(bool adjusts) {
			var lines = KeyHelp.Compose(_live, b => true, adjusts, out var everywhere);
			lines.AddAll(everywhere);
			return lines.Spoken();
		}

		[Fact]
		public void KeysOfOneHelpLineShareItAndTheKeysThatWorkEverywhereCloseTheList() {
			var lines = Lines(adjusts: false);
			Assert.Equal(new[] { "Up, Down: Navigate items", "Left: Leave", "Right: Enter", "F12: Open settings", "Ctrl+Shift+F12: toggle" }, lines.ToArray());
		}

		[Fact]
		public void OnAValueLeftAndRightListTheirStepSizes() {
			var lines = Lines(adjusts: true);
			Assert.Equal(new[] {
				"Up, Down: Navigate items", "Left: Leave", "Right: Enter",
				"Left, Right: " + STRINGS.ONIACCESS.HELP.ADJUST_VALUE,
				"Shift+Left, Shift+Right: " + STRINGS.ONIACCESS.HELP.ADJUST_VALUE_LARGE,
				"Ctrl+Left, Ctrl+Right: " + STRINGS.ONIACCESS.HELP.ADJUST_VALUE_LARGER,
				"Ctrl+Shift+Left, Ctrl+Shift+Right: " + STRINGS.ONIACCESS.HELP.ADJUST_VALUE_LARGEST,
				"F12: Open settings", "Ctrl+Shift+F12: toggle",
			}, lines.ToArray());
		}

		[Fact]
		public void AKeyThatIsNotLiveIsNotListed() {
			var lines = KeyHelp.Compose(_live, b => ((KeyboardBinding)b).Key != KeyCode.DownArrow, false, out _).Spoken();
			Assert.Contains("Up: Navigate items", lines);
		}
	}
}
