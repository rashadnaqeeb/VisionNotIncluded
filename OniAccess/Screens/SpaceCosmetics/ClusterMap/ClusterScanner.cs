using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using OniAccess.Map.Cursor;
using OniAccess.Map.Scanner;
using OniAccess.Map.Scanner.Core;
using OniAccess.Screens.Common;
using OniAccess.Speech;
using OniAccess.Util;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The cluster map's scanner: the tile scanner's core with a hex geometry
	/// and one source that walks the cluster grid. Each key builds the lists
	/// again from the live grid, so there is no rescan key. Its keys are the
	/// tile scanner's; there are no subcategories, so the subcategory keys step
	/// items. Auto-move is the tile scanner's setting.
	/// </summary>
	public static class ClusterScanner {
		private static ScanNav _nav;
		// Where Home last took the cursor from, for Backspace: once.
		private static AxialI? _returnTo;

		public static ScanNav Nav {
			get {
				if (_nav == null) {
					_nav = new ScanNav(ClusterMapTaxonomy.Create(), new HexGeometry(), new Host());
					_nav.AddSource(new GridSource());
				}
				return _nav;
			}
		}

		/// <summary>The map closed: the next visit starts afresh.</summary>
		internal static void Reset() {
			_nav = null;
			_returnTo = null;
		}

		internal static ScanPos Pos(AxialI location) => new ScanPos(location.q, location.r);
		internal static AxialI Axial(ScanPos position) => new AxialI(position.Y, position.X);

		private sealed class HexGeometry: IScanGeometry {
			public int Distance(ScanPos from, ScanPos to) => AxialUtil.GetDistance(Axial(from), Axial(to));
			public string Direction(ScanPos from, ScanPos to) => HexCoordinates.Direction(Axial(from), Axial(to));
		}

		private sealed class Host: IScanHost {
			private static readonly List<ScanCustomDef> NoCustom = new List<ScanCustomDef>();
			public ScanPos Cursor => Pos(HexCursor.Location);
			// One cluster per game: another save starts afresh.
			public int MapId => RuntimeHelpers.GetHashCode(ClusterGrid.Instance);
			public bool AutoMove => ScannerSettings.AutoMove;
			// The player's own categories are made of the tile scanner's taxonomy.
			public IReadOnlyList<ScanCustomDef> CustomCategories() => NoCustom;
			public void MoveTo(ScanPos position) => HexCursor.Set(Axial(position));
			public void Landed(ScanPos reference, ScanPos position) { }
			// The player loses the scanner's answer for this key.
			public void Error(string message) => Log.Error("ClusterScanner: " + message);
		}

		/// <summary>
		/// Everything the player can find on the cluster map. Hidden hexes are
		/// skipped. A peeked hex that holds a peeked object is one entry under
		/// Unknown, named as the game names it, never by what it is. On a
		/// visible hex every thing the player can select is an entry under its
		/// layer's category, and again under All.
		/// </summary>
		private sealed class GridSource: IScanSource {
			public string Name => "cluster";

			public bool Produces(string category) => true;

			public void Scan(ScanRequest request, List<ScanEntry> into) {
				var grid = ClusterGrid.Instance;
				foreach (var cell in grid.cellContents) {
					var location = cell.Key;
					var level = grid.GetCellRevealLevel(location);
					if (level == ClusterRevealLevel.Hidden) continue;
					if (level == ClusterRevealLevel.Peeked) {
						if (!HexAnnouncer.HasPeekedObject(location)) continue;
						Emit(this, into, request, ClusterMapTaxonomy.Categories.Unknown, STRINGS.UI.CLUSTERMAP.TOOLTIP_PEEKED_HEX_WITH_OBJECT,
							"peeked:" + location.r + "," + location.q, Pos(location), null, UnknownRank);
						continue;
					}
					foreach (var entity in cell.Value) {
						if (!HexAnnouncer.IsListed(entity)) continue;
						string category = ClusterMapTaxonomy.LayerToCategory(entity.Layer);
						if (category == null) continue;
						Emit(this, into, request, category, entity.Name, "entity:" + entity.GetInstanceID(), Pos(location), entity,
							(int)entity.Layer);
					}
				}
			}

			public string FormatName(ScanEntry entry) => entry.ItemName;

			public string FormatDetail(ScanEntry entry) => null;

			public bool Covers(ScanEntry entry, ScanPos position) => false;
		}

		/// <summary>
		/// One thing found: an entry under its own category when the request asks
		/// for it, and another under All when the request asks for All. A search
		/// asks for everything at once and gets each thing once, under its own
		/// category.
		/// </summary>
		/// <remarks>Items come by kind first, then by distance: <paramref name="rank"/> is
		/// the thing's entity layer (asteroids, rockets, points of interest, meteors), and
		/// the peeked unknowns after them all.</remarks>
		internal static void Emit(IScanSource source, List<ScanEntry> into, ScanRequest request, string category, string name,
				string key, ScanPos position, object data, int rank) {
			if (request.Wants(category)) into.Add(Entry(source, category, name, key, position, data, rank));
			if (!request.IsEverything && request.Wants(ClusterMapTaxonomy.Categories.All))
				into.Add(Entry(source, ClusterMapTaxonomy.Categories.All, name, key, position, data, rank));
		}

		// After every entity layer.
		internal const int UnknownRank = int.MaxValue;

		private static ScanEntry Entry(IScanSource source, string category, string name, string key, ScanPos position, object data, int rank) =>
			new ScanEntry {
				Source = source,
				Category = category,
				Subcategory = ScanTaxonomy.All,
				ItemName = name,
				Key = key,
				Data = data,
				Rank = rank,
			}.At(position);

		// ---- the keys ----

		internal static void CycleCategory(int direction) => Speak(Nav.CycleCategory(direction));
		internal static void CycleItem(int direction) => Speak(Nav.CycleItem(direction));
		internal static void CycleInstance(int direction) => Speak(Nav.CycleInstance(direction));
		/// <summary>End: distance and name, without moving the cursor.</summary>
		internal static void Orient() => Speak(Nav.Orient());

		/// <summary>Home: the cursor to the entry, and its readout; "here" when the
		/// cursor is on it already, which moves nothing and keeps the earlier
		/// Backspace point. Backspace comes back to where the cursor was, once.</summary>
		internal static void Teleport() {
			var answer = Nav.Teleport();
			if (answer.Entry == null || answer.Here) {
				Speak(answer);
				return;
			}
			_returnTo = HexCursor.Location;
			ClusterMapView.MoveCursor(Axial(answer.Entry.Position));
		}

		/// <summary>Backspace: back to where Home was pressed.</summary>
		internal static void TeleportBack() {
			if (_returnTo == null) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.NO_RETURN_POINT);
				return;
			}
			var back = _returnTo.Value;
			_returnTo = null;
			ClusterMapView.MoveCursor(back);
		}

		/// <summary>Shift+End: auto-move on or off, the tile scanner's setting.</summary>
		internal static void ToggleAutoMove() {
			bool on = !ScannerSettings.AutoMove;
			ScannerSettings.SetAutoMove(on);
			Tts.Speak(on ? STRINGS.ONIACCESS.SCANNER.AUTO_MOVE_ON : STRINGS.ONIACCESS.SCANNER.AUTO_MOVE_OFF, SpeechKind.KeyAnswer);
		}

		/// <summary>Ctrl+F: the search prompt. Enter with nothing typed does nothing.</summary>
		internal static void OpenSearch() {
			TextPrompt.Open(STRINGS.ONIACCESS.SCANNER.SEARCH.PROMPT, "", text => {
				string query = text.Trim();
				if (query.Length == 0) return;
				Speak(Nav.Search(query));
			});
		}

		private static void Speak(ScanAnswer answer) {
			if (answer.Refused) {
				MapInput.Refuse(string.Join(", ", answer.Lines));
				return;
			}
			if (answer.Wrapped) MapInput.PlaySound("HUD_Click");
			foreach (string line in answer.Lines) Tts.Speak(line, SpeechKind.KeyAnswer);
		}
	}
}
