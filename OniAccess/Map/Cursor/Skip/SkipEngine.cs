using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Speech;
using OniAccess.Util;

namespace OniAccess.Map.Cursor.Skip {
	/// <summary>
	/// The skip keys: walk from the cursor in a direction until the active rule
	/// says stop, jump there, and say how far and what is there.
	///
	/// A line rule judges each step; a signature rule stops where the signature
	/// differs from the starting cell's. Signatures, never the spoken text:
	/// mass and temperature differ on every cell.
	///
	/// Fog: a skip that starts in the fog stops on the first revealed cell; one
	/// that starts revealed stops on the first unrevealed cell. Inside the fog
	/// nothing else is compared, so a skip tells nothing about cells the player
	/// has not seen. The skip stops at the world's edge and ignores the big
	/// cursor's size.
	/// </summary>
	public static class SkipEngine {
		private static readonly List<Func<int, int, bool>> _stops = new List<Func<int, int, bool>>();

		/// <summary>
		/// Add a place every skip stops at, whatever the overlay: the function
		/// gets the cell the skip started on and a cell it is entering, and
		/// answers whether to stop there (the ruler's lines).
		/// </summary>
		public static void AddStop(Func<int, int, bool> entersStop) => _stops.Add(entersStop);

		/// <summary>The skip by the active overlay's rule.</summary>
		public static void Skip(StepDirection direction) {
			Run(direction, () => {
				var overlay = UtilityNetworks.ActiveOverlay;
				var line = SkipStrategies.LineFor(overlay);
				if (line != null) return (from, to) => line.Continues(from, to, direction);
				return BySignature(SkipStrategies.For(overlay));
			});
		}

		/// <summary>The skip that ignores the overlay.</summary>
		public static void SkipCoarse(StepDirection direction) => Run(direction, () => BySignature(SkipStrategies.Coarse));

		private static Func<int, int, bool> BySignature(ISkipStrategy strategy) {
			object start = strategy.GetSignature(TileCursor.Cell);
			return (from, to) => Equals(start, strategy.GetSignature(to));
		}

		private static void Run(StepDirection direction, Func<Func<int, int, bool>> rule) {
			int steps, target;
			try {
				target = Walk(direction, rule(), out steps);
			} catch (Exception e) {
				// The player has lost the skip; the line says the key did nothing useful.
				Log.Error("SkipEngine: " + e);
				Tts.Speak(STRINGS.ONIACCESS.SKIP.NO_CHANGE_BOUNDARY, SpeechKind.KeyAnswer);
				return;
			}
			if (steps == 0) {
				MapInput.Refuse(STRINGS.ONIACCESS.SKIP.AT_BOUNDARY);
				TileCursor.Stay(MoveCause.Skip);
				return;
			}
			TileCursor.JumpTo(target, MoveCause.Skip, MoveSpeech.Readout, FormatTileCount(steps));
		}

		// The cell the skip ends on and how many steps away it is. With no
		// change before the world's edge, the edge cell.
		private static int Walk(StepDirection direction, Func<int, int, bool> continues, out int steps) {
			int start = TileCursor.Cell;
			bool startedInFog = !Fog.IsRevealed(start);
			int current = start;
			steps = 0;
			while (!TileCursor.IsAtWorldEdge(current, direction)) {
				int next = DirectionNames.Neighbor(current, direction);
				if (!TileCursor.IsInWorldBounds(next)) break;
				int previous = current;
				current = next;
				steps++;
				if (EntersStop(start, current)) break;
				bool revealed = Fog.IsRevealed(current);
				if (startedInFog) {
					if (revealed) break;
					continue;
				}
				if (!revealed) break;
				if (!continues(previous, current)) break;
			}
			return current;
		}

		private static bool EntersStop(int start, int cell) {
			for (int i = 0; i < _stops.Count; i++)
				if (_stops[i](start, cell)) return true;
			return false;
		}

		private static string FormatTileCount(int count) {
			string noun = count == 1 ? (string)STRINGS.ONIACCESS.SKIP.TILE_SINGULAR : STRINGS.ONIACCESS.SKIP.TILE_PLURAL;
			return string.Format(STRINGS.ONIACCESS.SKIP.COUNT_FORMAT, count, noun);
		}

		internal static void Reset() => _stops.Clear();
	}
}
