using System.Runtime.CompilerServices;
using OniAccess.Input;
using UnityEngine;

// The offline tests reach the speech layer's internal pieces. The same
// declaration elsewhere in the module is harmless.
[assembly: InternalsVisibleTo("OniAccess.Tests")]

namespace OniAccess.Speech {
	/// <summary>
	/// The speech area's entry points, called from <see cref="OniAccess.Areas"/>.
	/// <see cref="ModuleMain"/> itself opens speech after the settings have
	/// loaded (<see cref="SpeechManager.Initialize"/>), flushes it last in every
	/// frame and shuts it down.
	/// </summary>
	internal static class SpeechRegistration {
		public const string ReviewNextKey = "speech.review_next";
		public const string ReviewPreviousKey = "speech.review_previous";

		/// <summary>Line review: Alt+Down and Alt+Up in every menu (Command on the
		/// Mac). Not on the map, where the arrows move the cursor.</summary>
		public static void RegisterInput() {
			InputManager.Register(ReviewNextKey, () => STRINGS.ONIACCESS.HELP.REVIEW_LINES, InputCategory.UI, LineReview.Next)
				.AddBinding(KeyCode.DownArrow, alt: true);
			InputManager.Register(ReviewPreviousKey, () => STRINGS.ONIACCESS.HELP.REVIEW_LINES, InputCategory.UI, LineReview.Previous)
				.AddBinding(KeyCode.UpArrow, alt: true);
		}

		/// <summary>The Speech settings, before the saved settings load.</summary>
		public static void RegisterSettings() => SpeechManager.RegisterSettings();

		public static void Tick() => SpeechManager.Tick();

		public static void Dispose() => LineReview.Reset();
	}
}
