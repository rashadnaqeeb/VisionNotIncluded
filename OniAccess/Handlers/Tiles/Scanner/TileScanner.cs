using System.Collections.Generic;
using System.Runtime.CompilerServices;
using OniAccess.Handlers.Tiles.Scanner.Core;
using OniAccess.Handlers.Tiles.Scanner.Sources;
using OniAccess.Speech;
using OniAccess.Util;

namespace OniAccess.Handlers.Tiles.Scanner {
	/// <summary>
	/// The tile map's scanner: the core's navigator on the active world, one
	/// method per key, and what each says. Every key builds its lists again
	/// from the live game, so there is nothing to refresh.
	/// TileCursorHandler.Tick() dispatches the keys.
	/// </summary>
	public static class TileScanner {
		private static ScanNav _nav;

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
		/// Let go of the navigator, its sources and their buffers, so nothing of
		/// the colony is kept alive by them. The next key makes them anew.
		/// </summary>
		internal static void Reset() {
			_nav = null;
			ScannerSources.Reset();
		}

		internal sealed class Host: IScanHost {
			public ScanPos Cursor => TileScan.Pos(TileCursor.Instance.Cell);

			// Another save starts afresh even on the same world id.
			public int MapId => RuntimeHelpers.GetHashCode(Game.Instance) * 31 + ClusterManager.Instance.activeWorldId;

			public bool AutoMove => ConfigManager.Config.AutoMoveCursor;

			public IReadOnlyList<ScanCustomDef> CustomCategories() => CustomCategoryStore.Definitions();

			public void MoveTo(ScanPos position) {
				int cell = TileScan.Cell(position);
				TileCursor.Instance.JumpTo(cell);
				HashedString mode = OverlayScreen.Instance != null
					? OverlayScreen.Instance.GetMode()
					: OverlayModes.None.ID;
				Audio.EarconScheduler.Instance?.ResetTransitionState();
				Audio.EarconScheduler.Instance?.PlayForCell(cell, mode);
				Audio.SonifierController.Instance?.OnCursorMoved(cell, mode);
			}

			public void Landed(ScanPos reference, ScanPos position) {
				Audio.ScannerDirectionEarcon.Instance?.Play(
					TileScan.Cell(reference), TileScan.Cell(position));
			}

			// The player loses the scanner's answer for this key.
			public void Error(string message) => Log.Error("TileScanner: " + message);
		}

		internal static void CycleCategory(int direction) => Speak(Nav.CycleCategory(direction));
		internal static void CycleSubcategory(int direction) => Speak(Nav.CycleSubcategory(direction));
		internal static void CycleItem(int direction) => Speak(Nav.CycleItem(direction));
		internal static void CycleInstance(int direction) => Speak(Nav.CycleInstance(direction));

		/// <summary>End: distance and direction to the entry, without moving.</summary>
		internal static void Orient() => Speak(Nav.Orient());

		internal static void Search(string query) => Speak(Nav.Search(query));

		/// <summary>
		/// Home: the cell of the entry to jump to, nearest the cursor where it
		/// covers several cells. Grid.InvalidCell when there is nowhere to go
		/// (gone, nothing chosen, or already there), which has then been spoken.
		/// </summary>
		internal static int TeleportTarget() {
			var answer = Nav.Teleport();
			if (answer.Entry == null || answer.Here) {
				Speak(answer);
				return Grid.InvalidCell;
			}
			return TileScan.Cell(answer.Entry.Position);
		}

		/// <summary>Shift+End: auto-move on or off, saved at once.</summary>
		internal static void ToggleAutoMove() {
			bool on = !ConfigManager.Config.AutoMoveCursor;
			ConfigManager.Config.AutoMoveCursor = on;
			ConfigManager.Save();
			SpeechPipeline.SpeakInterrupt(on
				? (string)STRINGS.ONIACCESS.SCANNER.AUTO_MOVE_ON
				: (string)STRINGS.ONIACCESS.SCANNER.AUTO_MOVE_OFF);
		}

		/// <summary>
		/// A scanner key's answer: a refusal with the game's refusal sound, a
		/// wrap with its click, then the lines (the category, subcategory or
		/// query, then the entry). The cluster map's scanner speaks through it too.
		/// </summary>
		internal static void Speak(ScanAnswer answer) {
			if (answer.Refused) {
				BaseScreenHandler.PlaySound("Negative");
				SpeechPipeline.SpeakInterrupt(string.Join(", ", answer.Lines));
				return;
			}
			if (answer.Wrapped) BaseScreenHandler.PlaySound("HUD_Click");
			for (int i = 0; i < answer.Lines.Count; i++) {
				if (i == 0) SpeechPipeline.SpeakInterrupt(answer.Lines[i]);
				else SpeechPipeline.SpeakQueued(answer.Lines[i]);
			}
		}
	}
}
