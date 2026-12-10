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

#if DEBUG
		/// <summary>How long the last key took and what it cost, for the tester.</summary>
		public static string LastTiming { get; private set; } = "";
#endif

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
#if DEBUG
			LastTiming = "";
#endif
		}

		internal static void Reset() {
			_nav = null;
			Landed = null;
#if DEBUG
			LastTiming = "";
#endif
		}

		private sealed class Host: IScanHost {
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

		internal static void CycleCategory(int direction) => Run("category", () => Nav.CycleCategory(direction));
		internal static void CycleSubcategory(int direction) => Run("subcategory", () => Nav.CycleSubcategory(direction));
		internal static void CycleItem(int direction) => Run("item", () => Nav.CycleItem(direction));
		internal static void CycleInstance(int direction) => Run("instance", () => Nav.CycleInstance(direction));
		internal static void Orient() => Run("orient", () => Nav.Orient());

		/// <summary>Home: the cursor to the entry, nearest the cursor where it covers
		/// several cells. Backspace comes back to where the cursor was.</summary>
		internal static void Teleport() {
			var answer = Measure("teleport", () => Nav.Teleport());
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
		internal static void OpenSearch() => OpenSearch(query => Run("search", () => Nav.Search(query)));

		/// <summary>The search prompt, for this scanner and the cluster map's: what is
		/// typed, trimmed, goes to <paramref name="search"/>; nothing typed does nothing.</summary>
		internal static void OpenSearch(Action<string> search) {
			TextPrompt.Open(STRINGS.ONIACCESS.SCANNER.SEARCH.PROMPT, "", text => {
				string query = text.Trim();
				if (query.Length == 0) return;
				search(query);
			});
		}

		private static void Run(string key, Func<ScanAnswer> step) => Speak(Measure(key, step));

		// The tester's timing of each key; a release build only runs the key.
		private static ScanAnswer Measure(string key, Func<ScanAnswer> step) {
#if !DEBUG
			return step();
#else
			var answer = step();
			LastTiming = key + ": " + ScanProbe.Report();
			return answer;
#endif
		}

#if DEBUG
		/// <summary>
		/// For the tester: walk every category with the category key, and in each
		/// time <paramref name="steps"/> item keys, an instance key and a
		/// subcategory key; then a search for <paramref name="query"/> and its
		/// item keys. Nothing is spoken and the cursor does not move (with
		/// auto-move off). Per key: its time, what it allocated, and each stage
		/// of it (<see cref="ScanProbe"/>); for the item key, the median of the
		/// steps and the stages of the last.
		/// </summary>
		public static string Profile(int steps, string query = "wire") {
			var lines = new List<string>();
			Nav.Reset();
			var seen = new HashSet<string>();
			for (int c = 0; c < 40; c++) {
				var landed = Nav.CycleCategory(1);
				if (landed.Refused || !seen.Add(Nav.CategoryKey)) break;
				lines.Add(Nav.CategoryKey + " category: " + ScanProbe.Report());
				lines.Add(Nav.CategoryKey + " item: " + Steps(steps));
				Nav.CycleInstance(1);
				lines.Add(Nav.CategoryKey + " instance: " + ScanProbe.Report());
				Nav.CycleSubcategory(1);
				lines.Add(Nav.CategoryKey + " subcategory: " + ScanProbe.Report());
				Nav.CycleItem(1);
				lines.Add(Nav.CategoryKey + " item in subcategory: " + ScanProbe.Report());
			}
			var found = Nav.Search(query);
			lines.Add("search '" + query + "': " + ScanProbe.Report());
			if (!found.Refused) lines.Add("search item: " + Steps(steps));
			Nav.Reset();
			return string.Join("\n", lines);
		}

		private static string Steps(int steps) {
			var times = new List<double>();
			var bytes = new List<long>();
			for (int i = 0; i < steps; i++) {
				Nav.CycleItem(1);
				times.Add(ScanProbe.TotalMilliseconds);
				if (!ScanProbe.Collected) bytes.Add(ScanProbe.TotalBytes);
			}
			string last = ScanProbe.Report();
			times.Sort();
			bytes.Sort();
			return "median " + times[times.Count / 2].ToString("0.00") + " ms, worst " + times[times.Count - 1].ToString("0.00")
				+ " ms, median " + (bytes.Count > 0 ? (bytes[bytes.Count / 2] / 1024) + " KB" : "unknown (collections)")
				+ "; last: " + last;
		}

		/// <summary>
		/// For the tester: what each part of reading one loose thing costs, as the
		/// time of a walk over every pickupable that does that part and those
		/// before it. Each line's gain over the line above is that part's cost.
		/// </summary>
		public static string DebrisCost() {
			var items = Components.Pickupables.Items;
			int worldId = TileScan.WorldId;
			var lines = new List<string> { items.Count + " pickupables" };
			long sink = 0;
			void Time(string what, Action<Pickupable> read) {
				var watch = System.Diagnostics.Stopwatch.StartNew();
				for (int i = 0; i < items.Count; i++) read(items[i]);
				lines.Add(what + ": " + watch.Elapsed.TotalMilliseconds.ToString("0.00") + " ms");
			}
			Time("the pickupable and its prefab id", p => { if (p.storage == null && p.KPrefabID != null) sink++; });
			Time("and its tags", p => { if (DebrisRouter.Route(p.KPrefabID) != null) sink++; });
			Time("and its cell", p => {
				if (DebrisRouter.Route(p.KPrefabID) != null && p.cellChangedHandlerID != -1 && TileScan.Seen(p.cachedCell, worldId)) sink++;
			});
			Time("and its name", p => {
				if (DebrisRouter.Route(p.KPrefabID) != null && p.cellChangedHandlerID != -1 && TileScan.Seen(p.cachedCell, worldId))
					sink += p.Clearable.selectable.GetName().Length;
			});
			Time("and its instance id", p => {
				if (DebrisRouter.Route(p.KPrefabID) != null && p.cellChangedHandlerID != -1 && TileScan.Seen(p.cachedCell, worldId))
					sink += p.Clearable.selectable.GetName().Length + p.GetInstanceID();
			});
			var memo = new DebrisRouter.Memo();
			Time("its tags by the game's hash of them", p => { if (DebrisRouter.Route(memo.Kinds(p.KPrefabID)) != null) sink++; });
			Time("the Garbage tag alone", p => { if (p.KPrefabID.HasTag(GameTags.Garbage)) sink++; });
			lines.Add("(" + sink + ")");
			return string.Join("\n", lines);
		}

		/// <summary>
		/// For the tester: a fixed walk of keys through every category and a
		/// search, and what each would say and where it lands, one line per key.
		/// Run on two builds over the same paused game, the two texts must be
		/// equal. Nothing is spoken; with auto-move on the cursor moves as the
		/// keys would move it.
		/// </summary>
		public static string Transcript(string query = "wire") {
			var lines = new List<string>();
			void Key(string name, Func<ScanAnswer> key) {
				var answer = key();
				lines.Add(name + ": " + (answer.Refused ? "[refused] " : "") + (answer.Wrapped ? "[wrap] " : "")
					+ (answer.Here ? "[here] " : "") + string.Join(" | ", answer.Lines)
					+ (answer.Entry != null ? " @" + answer.Entry.Position : ""));
			}
			Nav.Reset();
			Key("item before any category", () => Nav.CycleItem(1));
			Nav.Reset();
			var seen = new HashSet<string>();
			for (int c = 0; c < 40; c++) {
				Key("category+", () => Nav.CycleCategory(1));
				if (Nav.CategoryKey == null || !seen.Add(Nav.CategoryKey)) break;
				Key("item+", () => Nav.CycleItem(1));
				Key("item+", () => Nav.CycleItem(1));
				Key("instance+", () => Nav.CycleInstance(1));
				Key("instance+", () => Nav.CycleInstance(1));
				Key("instance-", () => Nav.CycleInstance(-1));
				Key("orient", () => Nav.Orient());
				Key("teleport", () => Nav.Teleport());
				Key("subcategory+", () => Nav.CycleSubcategory(1));
				Key("item+", () => Nav.CycleItem(1));
				Key("item-", () => Nav.CycleItem(-1));
				Key("item-", () => Nav.CycleItem(-1));
				Key("instance-", () => Nav.CycleInstance(-1));
				Key("subcategory-", () => Nav.CycleSubcategory(-1));
				Key("subcategory-", () => Nav.CycleSubcategory(-1));
				Key("item-", () => Nav.CycleItem(-1));
			}
			Key("search " + query, () => Nav.Search(query));
			Key("item+", () => Nav.CycleItem(1));
			Key("item+", () => Nav.CycleItem(1));
			Key("instance+", () => Nav.CycleInstance(1));
			Key("subcategory+", () => Nav.CycleSubcategory(1));
			Key("item-", () => Nav.CycleItem(-1));
			Key("orient", () => Nav.Orient());
			Key("search with no match", () => Nav.Search("qqqzzzqqq"));
			Key("item+ still in the search", () => Nav.CycleItem(1));
			Key("category- leaves the search", () => Nav.CycleCategory(-1));
			Key("category-", () => Nav.CycleCategory(-1));
			Key("item-", () => Nav.CycleItem(-1));
			Key("instance-", () => Nav.CycleInstance(-1));
			Key("teleport", () => Nav.Teleport());
			Nav.Reset();
			return string.Join("\n", lines);
		}
#endif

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
