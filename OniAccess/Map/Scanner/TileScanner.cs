using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using OniAccess.Map.Cursor;
using OniAccess.Map.Scanner.Core;
using OniAccess.Map.Scanner.Custom;
using OniAccess.Map.Scanner.Sources;
using OniAccess.Screens.Common;
using OniAccess.Speech;
using OniAccess.Util;

namespace OniAccess.Map.Scanner {
	/// <summary>
	/// The tile map's scanner: the core's navigator on the active world, its
	/// keys, and what it says. Each key builds the lists again from the game.
	/// </summary>
	public static class TileScanner {
		private static ScanNav _nav;

		/// <summary>
		/// The scanner landed on an entry by a cycle key: the moment for the
		/// direction earcon, from the cell distance is measured from to the
		/// entry's cell. The sound is the audio area's; it subscribes here.
		/// Not raised by Home, End or a search.
		/// </summary>
		public static event Action<int, int> Landed;

		public static ScanNav Nav {
			get {
				if (_nav == null) {
					_nav = new ScanNav(ScannerSources.Taxonomy, new TileGeometry(), new Host());
					foreach (var source in ScannerSources.Create()) _nav.AddSource(source);
				}
				return _nav;
			}
		}

		/// <summary>
		/// The colony is going (another save, the main menu): the navigator, its
		/// sources and all their buffers are let go, so that nothing of the colony
		/// is kept alive by them. The next key makes them anew.
		/// </summary>
		internal static void ColonyGone() {
			_nav = null;
			CellSetFlood.Release();
		}

		internal static void Reset() {
			_nav = null;
			Landed = null;
		}

		internal sealed class Host: IScanHost {
			public ScanPos Cursor => TileScan.Pos(TileCursor.Cell);

			// A world of this game: another save starts afresh even on the same world id.
			public int MapId => RuntimeHelpers.GetHashCode(Game.Instance) * 31 + ClusterManager.Instance.activeWorldId;

			public bool AutoMove => ScannerSettings.AutoMove;

			public IReadOnlyList<ScanCustomDef> CustomCategories() => CustomCategoryStore.Definitions();

			public void MoveTo(ScanPos position) {
				int cell = TileScan.Cell(position);
				if (cell == TileCursor.Cell) TileCursor.Stay(MoveCause.ScannerAutoMove);
				else TileCursor.JumpTo(cell, MoveCause.ScannerAutoMove, MoveSpeech.Silent);
			}

			public void Landed(ScanPos reference, ScanPos position) {
				var handlers = TileScanner.Landed;
				if (handlers == null) return;
				foreach (Action<int, int> handler in handlers.GetInvocationList()) {
					try {
						handler(TileScan.Cell(reference), TileScan.Cell(position));
					} catch (Exception e) {
						// The player loses the direction sound.
						Log.Error("TileScanner: a Landed subscriber threw: " + e);
					}
				}
			}

			// The player loses the scanner's answer for this key.
			public void Error(string message) => Log.Error("TileScanner: " + message);
		}

		// ---- the keys ----

		internal static void CycleCategory(int direction) => Speak(Nav.CycleCategory(direction));
		internal static void CycleSubcategory(int direction) => Speak(Nav.CycleSubcategory(direction));
		internal static void CycleItem(int direction) => Speak(Nav.CycleItem(direction));
		internal static void CycleInstance(int direction) => Speak(Nav.CycleInstance(direction));
		internal static void Orient() => Speak(Nav.Orient());

		/// <summary>Home: the cursor to the entry, nearest the cursor where it covers
		/// several cells. Backspace comes back to where the cursor was.</summary>
		internal static void Teleport() {
			var answer = Nav.Teleport();
			// Gone, nothing chosen, or already there ("here", and the earlier
			// return point is kept).
			if (answer.Entry == null || answer.Here) {
				Speak(answer);
				TileCursor.Stay(MoveCause.Jump);
				return;
			}
			int from = TileCursor.Cell;
			ReturnPoint.Arm(from);
			TileCursor.JumpTo(TileScan.Cell(answer.Entry.Position), MoveCause.Jump);
		}

		/// <summary>Shift+End: auto-move on or off, saved at once.</summary>
		internal static void ToggleAutoMove() {
			bool on = !ScannerSettings.AutoMove;
			ScannerSettings.SetAutoMove(on);
			Tts.Speak(on ? STRINGS.ONIACCESS.SCANNER.AUTO_MOVE_ON : STRINGS.ONIACCESS.SCANNER.AUTO_MOVE_OFF, SpeechKind.KeyAnswer);
		}

		/// <summary>Ctrl+F: the search prompt. Enter with nothing typed closes it and does nothing.</summary>
		internal static void OpenSearch() => OpenSearch(query => Speak(Nav.Search(query)));

		/// <summary>The search prompt, for this scanner and the cluster map's: what is
		/// typed, trimmed, goes to <paramref name="search"/>; nothing typed does nothing.</summary>
		internal static void OpenSearch(Action<string> search) {
			TextPrompt.Open(STRINGS.ONIACCESS.SCANNER.SEARCH.PROMPT, "", text => {
				string query = text.Trim();
				if (query.Length == 0) return;
				search(query);
			});
		}

		/// <summary>A scanner key's answer: a refusal with the game's refusal sound, a
		/// wrap with its click, then the lines. The cluster map's scanner speaks through it too.</summary>
		internal static void Speak(ScanAnswer answer) {
			if (answer.Refused) {
				MapInput.Refuse(string.Join(", ", answer.Lines));
				return;
			}
			if (answer.Wrapped) MapInput.PlaySound("HUD_Click");
			// The category, subcategory or query, then the entry: one key's answers,
			// which the speech layer joins into one utterance.
			foreach (string line in answer.Lines) Tts.Speak(line, SpeechKind.KeyAnswer);
		}
	}
}
