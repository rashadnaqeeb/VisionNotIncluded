using System.Collections.Generic;
using System.Linq;
using OniAccess.Input;
using OniAccess.UI;
using OniAccess.UI.Graph;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Input {
	/// <summary>The shared keys as registered. The tests read <see cref="CoreInput.Defaults"/>,
	/// the table <see cref="CoreInput.Register"/> itself registers from, so they need no game.</summary>
	public class CoreInputTests {
		private static List<KeyClashes.ActionKeys> Registered(bool isMac) => CoreInput.Defaults.Select(d => new KeyClashes.ActionKeys {
			Action = d.Key,
			Category = d.Category,
			Chords = d.Combos.Select(c => KeyboardBinding.ForPlatform(c.Key, c.Ctrl, c.Shift, c.Alt, isMac).Chord).ToList(),
		}).ToList();

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void NoTwoSharedKeysThatCanBeLiveTogetherShareACombo(bool isMac) {
			var clashes = KeyClashes.Defaults(Registered(isMac));
			Assert.True(clashes.Count == 0, string.Join("; ", clashes.Select(c => c.first + " and " + c.second + " on " + c.chord.Replace("\n", " "))));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void EveryActionsOwnCombosDiffer(bool isMac) {
			// Left's four step sizes must stay four keys after the Mac's renaming.
			foreach (var action in Registered(isMac))
				Assert.True(action.Chords.Distinct().Count() == action.Chords.Count, action.Action);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void LeftAndRightCarryTheFourStepSizesSmallestFirst(bool isMac) {
			foreach (string key in new[] { "ui.left", "ui.right" }) {
				var combos = CoreInput.Defaults.Single(d => d.Key == key).Combos;
				var sizes = combos.Select(c => Navigation.StepFor(KeyboardBinding.ForPlatform(c.Key, c.Ctrl, c.Shift, c.Alt, isMac))).ToArray();
				Assert.Equal(new[] { AdjustStep.Small, AdjustStep.Medium, AdjustStep.Large, AdjustStep.Huge }, sizes);
			}
		}

		[Fact]
		public void TheOnAndOffKeyIsLiveWhileTheModIsOff() {
			var toggle = CoreInput.Defaults.Single(d => d.Key == "mod.toggle");
			Assert.True(ReferenceEquals(toggle.Category, InputCategory.Always));
			Assert.Equal("F12|ctrl,shift", KeyboardBinding.ForPlatform(toggle.Combos[0].Key, toggle.Combos[0].Ctrl, toggle.Combos[0].Shift, toggle.Combos[0].Alt, isMac: true).Serialize());
		}
	}
}
