using System;
using System.Collections.Generic;
using OniAccess.Handlers.Tiles.Scanner.Core;

namespace OniAccess.Handlers.Tiles.Scanner.Sources {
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
	///
	/// This reads every cell of the world on every key, so the two passes are
	/// kept tight: a source that has much to read per cell writes the keys
	/// itself (<see cref="Begin"/>, <see cref="Flood"/>), and the flood keeps
	/// its own stack of places and works out no cell's column or row by division.
	///
	/// The order the flood meets a run's cells in decides which of several cells
	/// as near as each other the scanner points at, so it is fixed: from the
	/// run's lowest cell, the last cell found first, neighbours looked at left,
	/// right, below, above.
	/// </summary>
	internal sealed class GridFlood {
		private int[] _keys = new int[0];
		private int[] _cluster = new int[0];
		// Places still to visit, each a row and a column packed into one number.
		private int[] _stack = new int[1024];
		private int _x0, _y0, _x1, _y1;

		/// <summary>The run a cell belonged to on the last scan, or 0.</summary>
		public int ClusterAt(int cell) => cell >= 0 && cell < _cluster.Length ? _cluster[cell] : 0;

		/// <summary>
		/// The runs of a rectangle of the grid (x1 and y1 past its edge) that
		/// belongs to one world, with no game behind it: for the tests.
		/// </summary>
		/// <param name="keyOf">A cell's key, 0 for none. Asked only for seen cells of the world.</param>
		/// <param name="onCell">Called for each cell of a run while it is filled, with the run's id.</param>
		/// <param name="onCluster">Called when a run is complete.</param>
		internal void Run(ScanRequest request, int worldId, int x0, int y0, int x1, int y1,
				Func<int, int> keyOf, Action<int, int> onCell, Action<FloodCluster> onCluster) {
			var keys = Begin(x0, y0, x1, y1);
			for (int y = y0; y < y1; y++) {
				for (int x = x0; x < x1; x++) {
					int cell = Grid.XYToCell(x, y);
					keys[cell] = TileScan.Seen(cell, worldId) ? keyOf(cell) : 0;
				}
			}
			Flood(request, onCell, onCluster);
		}

		/// <summary>
		/// The start of a scan over the active world. The caller writes a key (0
		/// for none, and for a cell not seen) for every cell of the world's
		/// rectangle into the array returned, which is as large as the grid, then
		/// calls <see cref="Flood"/>.
		/// </summary>
		public int[] Begin(out int x0, out int y0, out int x1, out int y1) {
			var world = ClusterManager.Instance.activeWorld;
			x0 = world.WorldOffset.x;
			y0 = world.WorldOffset.y;
			x1 = x0 + world.WorldSize.x;
			y1 = y0 + world.WorldSize.y;
			return Begin(x0, y0, x1, y1);
		}

		private int[] Begin(int x0, int y0, int x1, int y1) {
			int count = Grid.CellCount;
			if (_keys.Length != count) {
				_keys = new int[count];
				_cluster = new int[count];
			} else {
				Array.Clear(_cluster, 0, count);
			}
			_x0 = x0;
			_y0 = y0;
			_x1 = x1;
			_y1 = y1;
			return _keys;
		}

		/// <summary>The runs of the keys written since <see cref="Begin"/>, each
		/// given to <paramref name="onCluster"/> as it is complete, in the order of
		/// their lowest cells.</summary>
		public void Flood(ScanRequest request, Action<FloodCluster> onCluster) => Flood(request, null, onCluster);

		private void Flood(ScanRequest request, Action<int, int> onCell, Action<FloodCluster> onCluster) {
			int[] keys = _keys, cluster = _cluster;
			int x0 = _x0, y0 = _y0, right = _x1 - 1, top = _y1 - 1;
			int width = Grid.WidthInCells;
			int nextId = 0;
			for (int y = y0; y <= top; y++) {
				for (int x = x0; x <= right; x++) {
					int start = y * width + x;
					int key = keys[start];
					if (key == 0 || cluster[start] != 0) continue;
					int id = ++nextId;
					var run = new FloodCluster { Id = id, Key = key, Start = start, Nearest = new NearestCells(request) };
					cluster[start] = id;
					int depth = 0;
					_stack[depth++] = Pack(x, y);
					while (depth > 0) {
						int place = _stack[--depth];
						int cx = place & 0xffff, cy = place >> 16;
						int cell = cy * width + cx;
						run.Count++;
						run.Nearest.Offer(cx, cy);
						onCell?.Invoke(cell, id);
						if (depth + 4 > _stack.Length) Array.Resize(ref _stack, _stack.Length * 2);
						int next;
						if (cx > x0 && cluster[next = cell - 1] == 0 && keys[next] == key) {
							cluster[next] = id;
							_stack[depth++] = place - 1;
						}
						if (cx < right && cluster[next = cell + 1] == 0 && keys[next] == key) {
							cluster[next] = id;
							_stack[depth++] = place + 1;
						}
						if (cy > y0 && cluster[next = cell - width] == 0 && keys[next] == key) {
							cluster[next] = id;
							_stack[depth++] = place - 0x10000;
						}
						if (cy < top && cluster[next = cell + width] == 0 && keys[next] == key) {
							cluster[next] = id;
							_stack[depth++] = place + 0x10000;
						}
					}
					onCluster(run);
				}
			}
		}

		private static int Pack(int x, int y) => (y << 16) | x;

		/// <summary>
		/// The cells of one run of the last scan, in the order the flood met them:
		/// for what is wanted of one run only (the mass of the run the scanner
		/// landed on), which is then not gathered for every run of the map.
		/// </summary>
		public void CellsOf(int id, int start, List<int> into) {
			int[] cluster = _cluster;
			int x0 = _x0, y0 = _y0, right = _x1 - 1, top = _y1 - 1;
			int width = Grid.WidthInCells;
			int first = into.Count;
			// A cell met is marked by its run's id made negative, and put back after.
			cluster[start] = -id;
			int depth = 0;
			_stack[depth++] = Pack(Grid.CellColumn(start), Grid.CellRow(start));
			while (depth > 0) {
				int place = _stack[--depth];
				int cx = place & 0xffff, cy = place >> 16;
				int cell = cy * width + cx;
				into.Add(cell);
				if (depth + 4 > _stack.Length) Array.Resize(ref _stack, _stack.Length * 2);
				int next;
				if (cx > x0 && cluster[next = cell - 1] == id) {
					cluster[next] = -id;
					_stack[depth++] = place - 1;
				}
				if (cx < right && cluster[next = cell + 1] == id) {
					cluster[next] = -id;
					_stack[depth++] = place + 1;
				}
				if (cy > y0 && cluster[next = cell - width] == id) {
					cluster[next] = -id;
					_stack[depth++] = place - 0x10000;
				}
				if (cy < top && cluster[next = cell + width] == id) {
					cluster[next] = -id;
					_stack[depth++] = place + 0x10000;
				}
			}
			for (int i = first; i < into.Count; i++) cluster[into[i]] = id;
		}
	}

	/// <summary>
	/// Contiguous runs among a set of cells the game lists (a layer's objects, the
	/// orders of one kind), each cell with a key: the same as <see cref="GridFlood"/>
	/// for things that are not on every cell.
	///
	/// The flood itself works on two arrays as large as the grid, which every
	/// flood of this kind shares and leaves empty behind it; what a flood keeps
	/// for <see cref="ClusterAt"/> is its own cells and their runs.
	/// </summary>
	internal sealed class CellSetFlood {
		// By cell, while a flood runs: its key and the run that has taken it. All 0 between floods.
		private static int[] _gridKey = new int[0];
		private static int[] _gridRun = new int[0];

		/// <summary>Let the shared arrays go, when the module is unloaded.</summary>
		internal static void Release() {
			_gridKey = new int[0];
			_gridRun = new int[0];
		}

		// The last scan's cells in rising order, and beside each the run it belonged to.
		private int[] _cells = new int[0];
		private int[] _runs = new int[0];
		private int _count;
		private int[] _stack = new int[64];
		private readonly List<int> _runCells = new List<int>();

		/// <summary>The run a cell belonged to on the last scan, or 0.</summary>
		public int ClusterAt(int cell) {
			int index = Array.BinarySearch(_cells, 0, _count, cell);
			return index >= 0 ? _runs[index] : 0;
		}

		/// <param name="keys">Every cell of the set and its key. The runs are found in
		/// cell order, so a run's start is its lowest cell.</param>
		/// <param name="onCluster">Called with the run and its cells (a list reused
		/// for the next run).</param>
		public void Run(ScanRequest request, Dictionary<int, int> keys, Action<FloodCluster, List<int>> onCluster) {
			int gridCells = Grid.CellCount;
			if (_gridKey.Length != gridCells) {
				_gridKey = new int[gridCells];
				_gridRun = new int[gridCells];
			}
			int[] gridKey = _gridKey, gridRun = _gridRun;
			_count = keys.Count;
			if (_cells.Length < _count) {
				_cells = new int[_count];
				_runs = new int[_count];
			}
			int filled = 0;
			foreach (var pair in keys) {
				_cells[filled++] = pair.Key;
				gridKey[pair.Key] = pair.Value;
			}
			Array.Sort(_cells, 0, _count);

			try {
				Flood(request, onCluster, gridKey, gridRun, gridCells);
			} finally {
				// The shared arrays are left empty for the next flood, also when a run's taker threw.
				for (int i = 0; i < _count; i++) {
					int cell = _cells[i];
					_runs[i] = gridRun[cell];
					gridKey[cell] = 0;
					gridRun[cell] = 0;
				}
			}
		}

		private void Flood(ScanRequest request, Action<FloodCluster, List<int>> onCluster, int[] gridKey, int[] gridRun, int gridCells) {
			int nextId = 0;
			int width = Grid.WidthInCells;
			for (int i = 0; i < _count; i++) {
				int start = _cells[i];
				if (gridRun[start] != 0) continue;
				int key = gridKey[start];
				int id = ++nextId;
				var run = new FloodCluster { Id = id, Key = key, Start = start, Nearest = new NearestCells(request) };
				_runCells.Clear();
				gridRun[start] = id;
				int depth = 0;
				_stack[depth++] = start;
				while (depth > 0) {
					int cell = _stack[--depth];
					run.Count++;
					run.Nearest.Offer(cell);
					_runCells.Add(cell);
					if (depth + 4 > _stack.Length) Array.Resize(ref _stack, _stack.Length * 2);
					int column = cell % width;
					int next;
					if (column > 0 && gridKey[next = cell - 1] == key && gridRun[next] == 0) {
						gridRun[next] = id;
						_stack[depth++] = next;
					}
					if (column < width - 1 && gridKey[next = cell + 1] == key && gridRun[next] == 0) {
						gridRun[next] = id;
						_stack[depth++] = next;
					}
					if ((next = cell - width) >= 0 && gridKey[next] == key && gridRun[next] == 0) {
						gridRun[next] = id;
						_stack[depth++] = next;
					}
					if ((next = cell + width) < gridCells && gridKey[next] == key && gridRun[next] == 0) {
						gridRun[next] = id;
						_stack[depth++] = next;
					}
				}
				onCluster(run, _runCells);
			}
		}
	}
}
