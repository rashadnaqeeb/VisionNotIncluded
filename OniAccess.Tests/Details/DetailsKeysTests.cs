using System.Linq;
using OniAccess.Input;
using OniAccess.Screens.Details;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The details screen's own keys.</summary>
	public class DetailsKeysTests: System.IDisposable {
		public void Dispose() {
			InputManager.Reset();
			InputUtil.IsMacOverride = null;
		}

		// The tests have no Unity to ask for the platform: both are registered in turn.
		private static void Register(bool isMac) {
			InputManager.Reset();
			InputUtil.IsMacOverride = isMac;
			new DetailsRegistration().RegisterInput();
		}

		[Fact]
		public void NoKeyOfTheScreenIsABareLetter() {
			// Letters are the screen's type-ahead search: while it takes typed
			// text the input manager fires no key bound to a bare letter, so such
			// a key would be dead without a word.
			foreach (bool isMac in new[] { false, true }) {
				Register(isMac);
				foreach (var action in InputManager.Actions.Where(a => a.Category == DetailsRegistration.Keys)) {
					foreach (var binding in action.Bindings.OfType<KeyboardBinding>()) {
						bool letter = binding.Key >= KeyCode.A && binding.Key <= KeyCode.Z;
						Assert.False(letter && !binding.Ctrl && !binding.Shift && !binding.Alt && !binding.Cmd,
							action.Key + " is not bound to a bare letter");
					}
				}
			}
		}

		[Fact]
		public void CopyBuildingAndCopySettingsHaveAKeyOnBothPlatforms() {
			foreach (bool isMac in new[] { false, true }) {
				Register(isMac);
				Assert.Equal(1, InputManager.Find("details.copy_building").Bindings.Count);
				Assert.Equal(1, InputManager.Find("details.copy_settings").Bindings.Count);
			}
		}
	}
}
