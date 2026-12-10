using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Speech;
using UnityEngine;

namespace OniAccess.Map.Cursor.Tooltip {
	/// <summary>
	/// The I key: what the game's hover card says about the cursor's cell, cut
	/// down to its most relevant block (<see cref="TooltipCapture.GetPrioritySummary"/>),
	/// followed by the settings of the buildings in the cell.
	/// </summary>
	public static class TooltipKey {
		/// <summary>
		/// Text to put before the summary, from a feature that knows something
		/// the game's card never shows (the Auto-Sweeper's arm raises no status
		/// item). Arguments: the cell; the object the chosen block describes, or
		/// null when the block is an overlay's, a line's or a fallback; whether
		/// a summary was captured at all. Result: the text, or null for none.
		/// Most overlays answer with their own block, so the owner leads only a
		/// block that describes its own object, or stands alone when nothing was
		/// captured.
		/// </summary>
		public static System.Func<int, GameObject, bool, string> Lead;

		internal static void RegisterInput() {
			// Bare I is the game's Disinfect tool hotkey, which the mod takes on
			// the map (the tool is in the action menu).
			InputManager.Register("map.tooltip", () => STRINGS.ONIACCESS.HELP.READ_TOOLTIP_SUMMARY, MapInput.Category, Read)
				.AddBinding(KeyCode.I);
		}

		private static void Read() {
			int cell = TileCursor.Cell;
			if (!Fog.IsRevealed(cell)) {
				Tts.Speak(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED, SpeechKind.KeyAnswer);
				return;
			}
			string summary = TooltipCapture.GetPrioritySummary(cell, out var described);

			string lead = Lead?.Invoke(cell, described, summary != null);
			if (lead != null)
				summary = summary == null ? lead : $"{lead}, {summary}";

			// Settings trail the summary: they say how the building was set up,
			// which extends whatever the tooltip answered rather than replacing
			// it. Read for the whole cell, not just the entity the summary
			// describes, so a building's setup is reachable in every overlay.
			string settings = BuildingSettings.DescribeAtCell(cell);
			if (settings != null)
				summary = summary == null ? settings : $"{summary}, {settings}";

			Tts.Speak(summary ?? STRINGS.ONIACCESS.TOOLTIP.NO_TOOLTIP, SpeechKind.KeyAnswer);
		}

		/// <summary>Module unload: drop the hook and the capture.</summary>
		internal static void Reset() {
			Lead = null;
			TooltipCapture.Reset();
		}
	}
}
