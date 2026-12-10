using System;
using System.Collections.Generic;
using Xunit;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>
	/// Offline guard on the building-settings readout strings. Every one of these is
	/// fed to string.Format at speech time with a fixed argument count from
	/// BuildingSettings. A placeholder the call site does not supply throws
	/// FormatException inside the tile readout, and one placeholder too few silently
	/// drops a value the player is relying on. Neither is visible in game, so the
	/// arity is pinned here instead.
	/// </summary>
	public class BuildingSettingsStringTests {
		// Format strings paired with the argument count BuildingSettings passes.
		private static readonly (string Name, string Format, int Args)[] Formats = {
			("SETTING_THRESHOLD", (string)STRINGS.ONIACCESS.GLANCE.SETTING_THRESHOLD, 3),
			("SETTING_FILTER", (string)STRINGS.ONIACCESS.GLANCE.SETTING_FILTER, 1),
			("SETTING_ACTIVATION_RANGE", (string)STRINGS.ONIACCESS.GLANCE.SETTING_ACTIVATION_RANGE, 4),
			("SETTING_SLIDER", (string)STRINGS.ONIACCESS.GLANCE.SETTING_SLIDER, 2),
			("SETTING_FLOW", (string)STRINGS.ONIACCESS.GLANCE.SETTING_FLOW, 1),
			("SETTING_LIMIT", (string)STRINGS.ONIACCESS.GLANCE.SETTING_LIMIT, 1),
			("SETTING_CAPACITY", (string)STRINGS.ONIACCESS.GLANCE.SETTING_CAPACITY, 1),
			("SETTING_COUNT", (string)STRINGS.ONIACCESS.GLANCE.SETTING_COUNT, 1),
			("SETTING_TIMER", (string)STRINGS.ONIACCESS.GLANCE.SETTING_TIMER, 2),
			("SETTING_TIME_RANGE", (string)STRINGS.ONIACCESS.GLANCE.SETTING_TIME_RANGE, 2),
			("SETTING_BITS", (string)STRINGS.ONIACCESS.GLANCE.SETTING_BITS, 1),
			("SETTING_ALARM", (string)STRINGS.ONIACCESS.GLANCE.SETTING_ALARM, 1),
			("SETTING_CHANNEL", (string)STRINGS.ONIACCESS.GLANCE.SETTING_CHANNEL, 1),
			("SETTING_AIMED", (string)STRINGS.ONIACCESS.GLANCE.SETTING_AIMED, 1),
			("SETTING_SELECTED", (string)STRINGS.ONIACCESS.GLANCE.SETTING_SELECTED, 1),
			("SETTING_BAIT", (string)STRINGS.ONIACCESS.GLANCE.SETTING_BAIT, 1),
		};

		// Strings spoken verbatim. A stray placeholder here reaches the speech engine
		// as a literal "{0}".
		private static readonly (string Name, string Text)[] Literals = {
			("SETTING_FILTER_NONE", (string)STRINGS.ONIACCESS.GLANCE.SETTING_FILTER_NONE),
			("SETTING_COUNT_ADVANCED", (string)STRINGS.ONIACCESS.GLANCE.SETTING_COUNT_ADVANCED),
			("SETTING_CRITTERS", (string)STRINGS.ONIACCESS.GLANCE.SETTING_CRITTERS),
			("SETTING_EGGS", (string)STRINGS.ONIACCESS.GLANCE.SETTING_EGGS),
			("SETTING_CRITTERS_AND_EGGS", (string)STRINGS.ONIACCESS.GLANCE.SETTING_CRITTERS_AND_EGGS),
			("SETTING_BITS_NONE", (string)STRINGS.ONIACCESS.GLANCE.SETTING_BITS_NONE),
			("SETTING_AUTOMATION_ONLY", (string)STRINGS.ONIACCESS.GLANCE.SETTING_AUTOMATION_ONLY),
		};

		/// <summary>
		/// Formats each string with as many distinct markers as its call site supplies
		/// and requires every marker to survive into the result. Too many placeholders
		/// throws, too few drops a marker.
		/// </summary>
		[Fact]
		public void PlaceholderArityMatchesCallSites() {
			var failures = new List<string>();

			foreach (var entry in Formats) {
				var args = new object[entry.Args];
				for (int i = 0; i < entry.Args; i++)
					args[i] = "<arg" + i + ">";

				string result;
				try {
					result = string.Format(entry.Format, args);
				} catch (FormatException ex) {
					failures.Add(entry.Name + " threw " + ex.GetType().Name);
					continue;
				}

				for (int i = 0; i < entry.Args; i++)
					if (result.IndexOf("<arg" + i + ">", StringComparison.Ordinal) < 0)
						failures.Add(entry.Name + " dropped argument " + i);

				if (result.IndexOf('{') >= 0)
					failures.Add(entry.Name + " left an unfilled placeholder: \"" + result + "\"");
			}

			Assert.True(failures.Count == 0, string.Join("; ", failures.ToArray()));
		}

		[Fact]
		public void LiteralsHaveNoPlaceholders() {
			var failures = new List<string>();

			foreach (var entry in Literals) {
				if (string.IsNullOrEmpty(entry.Text)) {
					failures.Add(entry.Name + " is empty");
					continue;
				}
				if (entry.Text.IndexOf('{') >= 0)
					failures.Add(entry.Name + " contains a placeholder: \"" + entry.Text + "\"");
			}

			Assert.True(failures.Count == 0, string.Join("; ", failures.ToArray()));
		}

		// The game's unit strings bring their own space or none: a space added
		// here read "5  s" and "50 %".
		[Fact]
		public void SliderUnitsFollowTheNumberAsTheGameWritesThem() {
			Assert.Equal("5 s", OniAccess.GameHelpers.BuildingSettings.SliderValue(5f, 0, " s"));
			Assert.Equal("50%", OniAccess.GameHelpers.BuildingSettings.SliderValue(50f, 0, "%"));
			Assert.Equal("2.5 kg", OniAccess.GameHelpers.BuildingSettings.SliderValue(2.5f, 1, " kg"));
			Assert.Equal("7", OniAccess.GameHelpers.BuildingSettings.SliderValue(7f, 0, null));
		}

		// The game's cycles format has one decimal and falls back to seconds: a
		// short timer read "0.0 cycles" or in seconds while its side screen
		// showed 0.03 cycles.
		[Fact]
		public void ATimerInCyclesModeReadsCyclesWithTwoDecimals() {
			string Cycles(string number) => ((string)STRINGS.UI.FORMATDAY).Replace("{0}", number);
			Assert.Equal(Cycles("0.03"), OniAccess.GameHelpers.BuildingSettings.TimerDuration(18f, cyclesMode: true));
			Assert.Equal(Cycles("1.50"), OniAccess.GameHelpers.BuildingSettings.TimerDuration(900f, cyclesMode: true));
			Assert.Equal(Cycles("10.00"), OniAccess.GameHelpers.BuildingSettings.TimerDuration(6000f, cyclesMode: true));
		}
	}
}
