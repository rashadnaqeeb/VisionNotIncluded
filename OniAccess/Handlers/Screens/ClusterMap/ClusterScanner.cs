using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using OniAccess.Handlers.Tiles.Scanner;
using OniAccess.Handlers.Tiles.Scanner.Core;
using OniAccess.Util;

namespace OniAccess.Handlers.Screens.ClusterMap {
	/// <summary>
	/// The cluster map's scanner: the tile scanner's core with a hex geometry
	/// and one source that walks the cluster grid. Each key builds the lists
	/// again from the live grid, so there is no rescan key. Its keys are the
	/// tile scanner's; there are no subcategories. Auto-move is the tile
	/// scanner's setting.
	/// </summary>
	public sealed class ClusterScanner {
		private readonly ScanNav _nav;
		private readonly Func<AxialI> _cursor;
		// Where Home last took the cursor from, for Backspace: once.
		private AxialI? _returnTo;

		/// <param name="cursor">The hex cursor's place.</param>
		/// <param name="moveCursor">Auto-move: put the hex cursor on a place, saying nothing.</param>
		public ClusterScanner(Func<AxialI> cursor, Action<AxialI> moveCursor) {
			_cursor = cursor;
			_nav = new ScanNav(ClusterMapTaxonomy.Create(), new HexGeometry(), new Host(cursor, moveCursor));
			_nav.AddSource(new GridSource());
		}

		internal static ScanPos Pos(AxialI location) => new ScanPos(location.q, location.r);
		internal static AxialI Axial(ScanPos position) => new AxialI(position.Y, position.X);

		private sealed class HexGeometry: IScanGeometry {
			public int Distance(ScanPos from, ScanPos to) => AxialUtil.GetDistance(Axial(from), Axial(to));

			public string Direction(ScanPos from, ScanPos to) =>
				from == to ? "" : HexCoordinates.Format(Axial(from), Axial(to));
		}

		private sealed class Host: IScanHost {
			private static readonly List<ScanCustomDef> NoCustom = new List<ScanCustomDef>();
			private readonly Func<AxialI> _cursor;
			private readonly Action<AxialI> _moveCursor;

			public Host(Func<AxialI> cursor, Action<AxialI> moveCursor) {
				_cursor = cursor;
				_moveCursor = moveCursor;
			}

			public ScanPos Cursor => Pos(_cursor());
			// One cluster per game: another save starts afresh.
			public int MapId => RuntimeHelpers.GetHashCode(ClusterGrid.Instance);
			public bool AutoMove => ConfigManager.Config.AutoMoveCursor;
			// The player's own categories are made of the tile scanner's taxonomy.
			public IReadOnlyList<ScanCustomDef> CustomCategories() => NoCustom;
			public void MoveTo(ScanPos position) => _moveCursor(Axial(position));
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
						if (!HasPeekedObject(cell.Value)) continue;
						Emit(this, into, request, ClusterMapTaxonomy.Categories.Unknown, STRINGS.UI.CLUSTERMAP.TOOLTIP_PEEKED_HEX_WITH_OBJECT,
							new ScanKey("peeked", location.r, location.q), Pos(location), null, UnknownRank);
						continue;
					}
					foreach (var entity in cell.Value) {
						if (!IsListed(entity)) continue;
						string category = ClusterMapTaxonomy.LayerToCategory(entity.Layer);
						if (category == null) continue;
						Emit(this, into, request, category, entity.Name, new ScanKey("entity", entity.GetInstanceID()), Pos(location), entity,
							(int)entity.Layer);
					}
				}
			}

			private static bool IsListed(ClusterGridEntity entity) {
				if (!entity.IsVisible) return false;
				var selectable = entity.GetComponent<KSelectable>();
				return selectable == null || selectable.IsSelectable;
			}

			private static bool HasPeekedObject(List<ClusterGridEntity> entities) {
				foreach (var entity in entities)
					if (entity.IsVisible && entity.IsVisibleInFOW == ClusterRevealLevel.Peeked) return true;
				return false;
			}

			public string FormatName(ScanEntry entry) => entry.ItemName;

			public string FormatDetail(ScanEntry entry) => null;

			public bool Covers(ScanEntry entry, ScanPos position) => false;
		}

		/// <summary>
		/// One thing found: an entry under its own category when the request asks
		/// for it, and another under All when the request asks for All. A search
		/// asks for everything at once and gets each thing once, under its own
		/// category. Items come by kind first, then by distance:
		/// <paramref name="rank"/> is the thing's entity layer (asteroids, rockets,
		/// points of interest, meteors), and the peeked unknowns come after them all.
		/// </summary>
		internal static void Emit(IScanSource source, List<ScanEntry> into, ScanRequest request, string category, string name,
				ScanKey key, ScanPos position, object data, int rank) {
			if (request.Wants(category)) into.Add(Entry(source, category, name, key, position, data, rank));
			if (!request.IsEverything && request.Wants(ClusterMapTaxonomy.Categories.All))
				into.Add(Entry(source, ClusterMapTaxonomy.Categories.All, name, key, position, data, rank));
		}

		// After every entity layer.
		internal const int UnknownRank = int.MaxValue;

		private static ScanEntry Entry(IScanSource source, string category, string name, ScanKey key, ScanPos position, object data, int rank) =>
			new ScanEntry {
				Source = source,
				Category = category,
				Subcategory = ScanTaxonomy.All,
				ItemName = name,
				Key = key,
				Data = data,
				Rank = rank,
			}.At(position);

		internal void CycleCategory(int direction) => TileScanner.Speak(_nav.CycleCategory(direction));
		internal void CycleItem(int direction) => TileScanner.Speak(_nav.CycleItem(direction));
		internal void CycleInstance(int direction) => TileScanner.Speak(_nav.CycleInstance(direction));

		/// <summary>End: distance and name, without moving the cursor.</summary>
		internal void Orient() => TileScanner.Speak(_nav.Orient());

		internal void Search(string query) => TileScanner.Speak(_nav.Search(query));

		/// <summary>
		/// Home: the hex of the entry to jump to, or null when there is nowhere to
		/// go (gone, nothing chosen, or already there), which has then been
		/// spoken and keeps the earlier Backspace point.
		/// </summary>
		internal AxialI? TeleportTarget() {
			var answer = _nav.Teleport();
			if (answer.Entry == null || answer.Here) {
				TileScanner.Speak(answer);
				return null;
			}
			_returnTo = _cursor();
			return Axial(answer.Entry.Position);
		}

		/// <summary>Backspace: where Home was pressed, once; null with nowhere to go back to.</summary>
		internal AxialI? TeleportBack() {
			var back = _returnTo;
			_returnTo = null;
			return back;
		}
	}
}
