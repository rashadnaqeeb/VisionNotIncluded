using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Scanner.Core;
using UnityEngine;

namespace OniAccess.Map.Scanner.Sources {
	/// <summary>The tile map as the scanner's core sees it: a place is a cell's column and row.</summary>
	internal static class TileScan {
		public static ScanPos Pos(int cell) => new ScanPos(Grid.CellColumn(cell), Grid.CellRow(cell));

		public static int Cell(ScanPos position) => Grid.XYToCell(position.X, position.Y);

		/// <summary>The world the cursor is on: what every source scans.</summary>
		public static int WorldId => ClusterManager.Instance.activeWorldId;

		/// <summary>A cell of the world that the player has seen. The fog test is the
		/// one every reader uses.</summary>
		public static bool Seen(int cell, int worldId) =>
			Grid.IsValidCell(cell) && Grid.WorldIdx[cell] == worldId && Fog.IsRevealed(cell);

		/// <summary>The cell an object stands on.</summary>
		public static int CellOf(GameObject go) => Grid.PosToCell(go.transform.GetPosition());

		/// <summary>A game object's key: the same for the same object on every scan.</summary>
		public static ScanKey KeyOf(GameObject go) => new ScanKey("go", go.GetInstanceID());

		/// <summary>
		/// The objects on a layer at seen cells of the world, from the game's map
		/// of the layer. The map can keep an entry for an object already destroyed
		/// (a placer of an order just done): those are left out.
		/// </summary>
		public static IEnumerable<KeyValuePair<int, GameObject>> Objects(int layer, int worldId) {
			foreach (var pair in Grid.ObjectLayers[layer])
				if (pair.Value != null && Seen(pair.Key, worldId)) yield return pair;
		}

	}

	/// <summary>Distance in cursor steps, and the direction as the cursor says it
	/// ("3 up 5 left"): vertical first, exact tile offsets.</summary>
	internal sealed class TileGeometry: IScanGeometry {
		public int Distance(ScanPos from, ScanPos to) {
			int dx = to.X - from.X;
			int dy = to.Y - from.Y;
			return (dx < 0 ? -dx : dx) + (dy < 0 ? -dy : dy);
		}

		public string Direction(ScanPos from, ScanPos to) =>
			GridDistance.FormatDistance(TileScan.Cell(from), TileScan.Cell(to));
	}

	/// <summary>
	/// The place of a thing that covers several cells, nearest the reference (where
	/// the scanner points and speaks from) and nearest the origin (what the lists
	/// are sorted by).
	/// </summary>
	internal struct NearestCells {
		private readonly int _refX, _refY, _originX, _originY;
		private int _bestRef, _bestRefDistance, _bestOrigin, _bestOriginDistance;

		public NearestCells(ScanRequest request) {
			_refX = request.Reference.X;
			_refY = request.Reference.Y;
			_originX = request.Origin.X;
			_originY = request.Origin.Y;
			_bestRef = _bestOrigin = -1;
			_bestRefDistance = _bestOriginDistance = int.MaxValue;
		}

		public void Offer(int cell) {
			int x = Grid.CellColumn(cell);
			int y = Grid.CellRow(cell);
			int d = Math.Abs(x - _refX) + Math.Abs(y - _refY);
			if (d < _bestRefDistance) {
				_bestRefDistance = d;
				_bestRef = cell;
			}
			d = Math.Abs(x - _originX) + Math.Abs(y - _originY);
			if (d < _bestOriginDistance) {
				_bestOriginDistance = d;
				_bestOrigin = cell;
			}
		}

		public bool Any => _bestRef >= 0;

		public void Apply(ScanEntry entry) {
			entry.Position = TileScan.Pos(_bestRef);
			entry.SortPosition = TileScan.Pos(_bestOrigin);
		}
	}

	/// <summary>One contiguous run of cells with the same key, found by <see cref="GridFlood"/>.</summary>
	internal struct FloodCluster {
		/// <summary>1 and up; the value of <see cref="GridFlood.ClusterAt"/> on its cells.</summary>
		public int Id;
		public int Key;
		/// <summary>Its lowest cell: the first found in row order, and stable while
		/// the cluster changes elsewhere.</summary>
		public int Start;
		public int Count;
		public NearestCells Nearest;
	}

	/// <summary>
	/// Contiguous runs (4 neighbours) of the seen cells of the active world that
	/// share a key, for what the game keeps per cell and no list of (elements,
	/// natural backwall, biomes). One pass to read each cell's key, then a flood
	/// from each cell no run has taken yet. The buffers are kept and reused; what
	/// is in them is the last scan's and is read only right after it.
	/// </summary>
	internal sealed class GridFlood {
		private int[] _keys = new int[0];
		private int[] _cluster = new int[0];
		private readonly Stack<int> _stack = new Stack<int>();

		/// <summary>The run a cell belonged to on the last scan, or 0.</summary>
		public int ClusterAt(int cell) => cell >= 0 && cell < _cluster.Length ? _cluster[cell] : 0;

		/// <param name="keyOf">A cell's key, 0 for none. Asked only for seen cells of the world.</param>
		/// <param name="onCell">Called for each cell of a run while it is filled, with the run's id.</param>
		/// <param name="onCluster">Called when a run is complete.</param>
		public void Run(ScanRequest request, Func<int, int> keyOf, Action<int, int> onCell, Action<FloodCluster> onCluster) {
			var world = ClusterManager.Instance.activeWorld;
			int x0 = world.WorldOffset.x, y0 = world.WorldOffset.y;
			Run(request, world.id, x0, y0, x0 + world.WorldSize.x, y0 + world.WorldSize.y, keyOf, onCell, onCluster);
		}

		/// <summary>The same over a rectangle of the grid (x1 and y1 past its edge)
		/// that belongs to one world.</summary>
		internal void Run(ScanRequest request, int worldId, int x0, int y0, int x1, int y1,
				Func<int, int> keyOf, Action<int, int> onCell, Action<FloodCluster> onCluster) {
			int count = Grid.CellCount;
			if (_keys.Length != count) {
				_keys = new int[count];
				_cluster = new int[count];
			} else {
				Array.Clear(_cluster, 0, count);
			}

			for (int y = y0; y < y1; y++) {
				for (int x = x0; x < x1; x++) {
					int cell = Grid.XYToCell(x, y);
					_keys[cell] = TileScan.Seen(cell, worldId) ? keyOf(cell) : 0;
				}
			}

			int nextId = 0;
			for (int y = y0; y < y1; y++) {
				for (int x = x0; x < x1; x++) {
					int start = Grid.XYToCell(x, y);
					int key = _keys[start];
					if (key == 0 || _cluster[start] != 0) continue;
					int id = ++nextId;
					var run = new FloodCluster { Id = id, Key = key, Start = start, Nearest = new NearestCells(request) };
					_cluster[start] = id;
					_stack.Push(start);
					while (_stack.Count > 0) {
						int cell = _stack.Pop();
						run.Count++;
						run.Nearest.Offer(cell);
						onCell?.Invoke(cell, id);
						int cx = Grid.CellColumn(cell), cy = Grid.CellRow(cell);
						if (cx > x0) Visit(cell - 1, key, id);
						if (cx < x1 - 1) Visit(cell + 1, key, id);
						if (cy > y0) Visit(cell - Grid.WidthInCells, key, id);
						if (cy < y1 - 1) Visit(cell + Grid.WidthInCells, key, id);
					}
					onCluster(run);
				}
			}
		}

		private void Visit(int cell, int key, int id) {
			if (_cluster[cell] != 0 || _keys[cell] != key) return;
			_cluster[cell] = id;
			_stack.Push(cell);
		}
	}

	/// <summary>
	/// Contiguous runs among a set of cells the game lists (a layer's objects, the
	/// orders of one kind), each cell with a key: the same as <see cref="GridFlood"/>
	/// for things that are not on every cell.
	/// </summary>
	internal sealed class CellSetFlood {
		private readonly Dictionary<int, int> _cluster = new Dictionary<int, int>();
		private readonly Stack<int> _stack = new Stack<int>();
		private readonly List<int> _cells = new List<int>();

		/// <summary>The run a cell belonged to on the last scan, or 0.</summary>
		public int ClusterAt(int cell) => _cluster.TryGetValue(cell, out int id) ? id : 0;

		/// <param name="keys">Every cell of the set and its key. The runs are found in
		/// cell order, so a run's start is its lowest cell.</param>
		/// <param name="onCluster">Called with the run and its cells (a list reused
		/// for the next run).</param>
		public void Run(ScanRequest request, Dictionary<int, int> keys, Action<FloodCluster, List<int>> onCluster) {
			_cluster.Clear();
			var order = new List<int>(keys.Keys);
			order.Sort();
			int nextId = 0;
			int width = Grid.WidthInCells;
			foreach (int start in order) {
				if (_cluster.ContainsKey(start)) continue;
				int key = keys[start];
				int id = ++nextId;
				var run = new FloodCluster { Id = id, Key = key, Start = start, Nearest = new NearestCells(request) };
				_cells.Clear();
				_cluster[start] = id;
				_stack.Push(start);
				while (_stack.Count > 0) {
					int cell = _stack.Pop();
					run.Count++;
					run.Nearest.Offer(cell);
					_cells.Add(cell);
					int column = Grid.CellColumn(cell);
					if (column > 0) Visit(keys, cell - 1, key, id);
					if (column < width - 1) Visit(keys, cell + 1, key, id);
					Visit(keys, cell - width, key, id);
					Visit(keys, cell + width, key, id);
				}
				onCluster(run, _cells);
			}
		}

		private void Visit(Dictionary<int, int> keys, int cell, int key, int id) {
			if (_cluster.ContainsKey(cell)) return;
			if (!keys.TryGetValue(cell, out int k) || k != key) return;
			_cluster[cell] = id;
			_stack.Push(cell);
		}
	}

	/// <summary>What every source shares: its entries, taken from a pool it
	/// empties at the start of each scan, names with their count, no detail, and
	/// nothing covered unless it says otherwise.</summary>
	internal abstract class SourceBase: IScanSource {
		private readonly ScanEntryPool _pool = new ScanEntryPool();

		public abstract string Name { get; }
		public abstract bool Produces(string category);

		public void Scan(ScanRequest request, List<ScanEntry> into) {
			_pool.Reset();
			Find(request, into);
		}

		/// <summary>Add what the request asks for to <paramref name="into"/>.</summary>
		protected abstract void Find(ScanRequest request, List<ScanEntry> into);

		public virtual string FormatName(ScanEntry entry) => AnnouncementFormatter.WithCount(entry.Count, entry.ItemName);
		public virtual string FormatDetail(ScanEntry entry) => null;
		public virtual bool Covers(ScanEntry entry, ScanPos position) => false;

		protected ScanEntry Entry(string category, string subcategory, string itemName, ScanKey key) {
			var entry = _pool.Take();
			entry.Source = this;
			entry.Category = category;
			entry.Subcategory = subcategory;
			entry.ItemName = itemName;
			entry.Key = key;
			return entry;
		}

		/// <summary>One game object, at the cell it stands on.</summary>
		protected ScanEntry ObjectEntry(GameObject go, int cell, string category, string subcategory, string itemName) {
			var entry = Entry(category, subcategory, itemName, TileScan.KeyOf(go)).At(TileScan.Pos(cell));
			entry.Data = go;
			return entry;
		}

		/// <summary>A run of cells, at its cells nearest the reference and the origin.</summary>
		protected ScanEntry RunEntry(FloodCluster run, string category, string subcategory, string itemName, ScanKey key) {
			var entry = Entry(category, subcategory, itemName, key);
			entry.Count = run.Count;
			entry.Tag = run.Id;
			run.Nearest.Apply(entry);
			return entry;
		}
	}
}
