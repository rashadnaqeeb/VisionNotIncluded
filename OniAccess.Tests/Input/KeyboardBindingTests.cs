using OniAccess.Input;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Input {
	/// <summary>A default combo is written the Windows way; these are the Mac's rules for it, and
	/// the form a combo is saved in.</summary>
	public class KeyboardBindingTests {
		private static string Mac(KeyCode key, bool ctrl = false, bool shift = false, bool alt = false)
			=> KeyboardBinding.ForPlatform(key, ctrl, shift, alt, isMac: true).Serialize();

		[Fact]
		public void OffTheMacAComboIsWhatWasWritten() {
			Assert.Equal("UpArrow|ctrl,shift", KeyboardBinding.ForPlatform(KeyCode.UpArrow, true, true, false, isMac: false).Serialize());
			Assert.Equal("H|alt", KeyboardBinding.ForPlatform(KeyCode.H, false, false, true, isMac: false).Serialize());
		}

		[Fact]
		public void OnTheMacCtrlWithAnArrowOrSpaceIsOption() {
			// Control with the arrows switches Spaces, and with Space the input source. Alt in a
			// saved combo is the physical Option key.
			Assert.Equal("UpArrow|alt", Mac(KeyCode.UpArrow, ctrl: true));
			Assert.Equal("LeftArrow|shift,alt", Mac(KeyCode.LeftArrow, ctrl: true, shift: true));
			Assert.Equal("Space|alt", Mac(KeyCode.Space, ctrl: true));
		}

		[Fact]
		public void OnTheMacOtherCtrlCombosStayControlExceptFind() {
			Assert.Equal("R|ctrl", Mac(KeyCode.R, ctrl: true));
			Assert.Equal("F12|ctrl,shift", Mac(KeyCode.F12, ctrl: true, shift: true));
			Assert.Equal("F|cmd", Mac(KeyCode.F, ctrl: true));
		}

		[Fact]
		public void OnTheMacAltIsCommand() {
			Assert.Equal("UpArrow|cmd", Mac(KeyCode.UpArrow, alt: true));
			Assert.Equal("H|shift,cmd", Mac(KeyCode.H, shift: true, alt: true));
		}

		[Fact]
		public void ASavedComboComesBackTheSame() {
			foreach (var binding in new[] {
				new KeyboardBinding(KeyCode.Return),
				new KeyboardBinding(KeyCode.F12, ctrl: true, shift: true),
				new KeyboardBinding(KeyCode.LeftArrow, shift: true, alt: true),
				new KeyboardBinding(KeyCode.F, cmd: true),
			}) {
				var back = (KeyboardBinding)InputBinding.Deserialize(binding.Type, binding.Serialize());
				Assert.Equal(binding.Key, back.Key);
				Assert.True(binding.Ctrl == back.Ctrl && binding.Shift == back.Shift && binding.Alt == back.Alt && binding.Cmd == back.Cmd,
					binding.Serialize());
				Assert.Equal(binding.Chord, back.Chord);
			}
		}

		[Fact]
		public void ASavedComboThatCannotBeReadIsRefusedWhole() {
			// A combo read with a modifier missing would fire on another key than the player set.
			Assert.Null(KeyboardBinding.Deserialize("NoSuchKey"));
			Assert.Null(KeyboardBinding.Deserialize("A|hyper"));
			Assert.Null(KeyboardBinding.Deserialize(""));
			Assert.Null(InputBinding.Deserialize("gamepad", "A"));
		}
	}
}
