using OniAccess.Input;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Input {
	/// <summary>Which of the game's keys a mod key claims.</summary>
	public class GameChordTests {
		// On a Mac the scanner's Ctrl+F is Command+F. The game cannot see Command, so
		// claiming the bare F for it took the game's Consumables key on the map.
		[Fact]
		public void ACommandComboNeverClaimsTheGamesBareKey() {
			InputUtil.IsMacOverride = true;
			try {
				var search = KeyboardBinding.ForPlatform(KeyCode.F, ctrl: true, shift: false, alt: false, isMac: true);
				Assert.True(search.Cmd);
				Assert.False(search.IsGameChord(KeyCode.F, false, false, false));
				Assert.False(search.IsGameChord(KeyCode.F, true, false, false));
			} finally {
				InputUtil.IsMacOverride = null;
			}
			// Elsewhere Ctrl+F is the game's Ctrl+F, and a bare F a bare F.
			Assert.True(new KeyboardBinding(KeyCode.F, ctrl: true).IsGameChord(KeyCode.F, true, false, false));
			Assert.True(new KeyboardBinding(KeyCode.F).IsGameChord(KeyCode.F, false, false, false));
		}
	}
}
