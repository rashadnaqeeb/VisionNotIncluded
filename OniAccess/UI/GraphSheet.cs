using System;
using System.Collections.Generic;
using OniAccess.UI.Graph;

namespace OniAccess.UI {
	/// <summary>
	/// Declares a table on a <see cref="GraphBuilder"/>: one Tab stop of regions stacked one under
	/// the other (each a target of the group jump and a heading, so entering one says its title
	/// once), rows walked with Up and Down with the column kept, cells with Left and Right. The
	/// table's framing uses the graph's own means:
	///  - the column's header on a change of column is the label of the Left and Right edges;
	///  - the row's name, when focus is off in another column, is the label of the Up and Down edges;
	///  - the row itself is its primary cell (column 0), the caller's own node; Enter on any cell
	///    of the row does what it does on the primary, unless the cell has its own;
	///  - an empty cell says "blank".
	/// Declare the rows of one region, then start the next; Finish() closes the last one.
	///
	/// Every cell is stamped with its column (0 is the primary). With the verbose interface on, a
	/// cell also says its row and its column, each only when the move changed it.
	///
	/// A value the player changes with Left and Right does not go in a cell: a node that adjusts
	/// takes those keys for itself and would block the way between columns. Give it a line of its
	/// own. A switch takes Enter, so it may be a cell.
	/// </summary>
	public sealed class GraphSheet {
		private readonly GraphBuilder _b;
		private readonly string _key;
		private int _regionIndex = -1;
		private bool _contextOpen;

		// Current region state. Row cells carry their LOGICAL column (sparse rows skip empty cells --
		// they aren't landable -- but vertical navigation still matches columns by logical number).
		private struct CellRef { public int Col; public ControlId Id; }

		private string[] _columns; // headers for cells 1..N (null = a plain list region)
		// The key is the same in every render, the object is not.
		private sealed class Table { public string Key; public int Rows; public int Columns; }
		private Table _table = new Table { Key = "" }; // the current region's rows so far
		private int _row = -1;
		private List<CellRef> _prevRowIds;
		private List<CellRef> _rowIds;
		private Func<string> _rowName; // the current row's primary label (for vertical edge labels)
		private Func<string> _prevRowName;
		private object _rowRef;        // the current row's domain object (identity keys), or null
		private System.Action _rowActivate;   // the primary's Enter, inherited by the row's cells
		private System.Action _rowSecondary;

		/// <summary>Whether a row's primary cell carries the row's object as its reference, so
		/// focus follows the object when it moves (the default). Turn it off for a table whose
		/// objects can move to another table: focus then stays in this one, on a neighbouring
		/// row, and does not chase the object across.</summary>
		public bool FollowRowRefs = true;

		public GraphSheet(GraphBuilder b, string keyPrefix) {
			_b = b;
			_key = keyPrefix;
		}

		/// <summary>Start a region: a target of the group jump and a heading ("Stored, table" with
		/// the verbose interface on). <paramref name="columns"/> are the headers of the cells after
		/// the primary, which has none; null or empty makes a plain list of one column.</summary>
		public GraphSheet Region(string label, string[] columns = null, string role = null) {
			CloseRegion();
			_regionIndex++;
			_b.SetRegion(_key + "reg:" + _regionIndex);
			if (!string.IsNullOrEmpty(label)) {
				_b.PushContext(label, role ?? (columns != null && columns.Length > 0 ? (string)STRINGS.ONIACCESS.VERBOSE.TABLE : null),
					positions: false);
				_contextOpen = true;
			}
			_columns = columns;
			_table = new Table { Key = _key + _regionIndex, Columns = (columns?.Length ?? 0) + 1 };
			return this;
		}

		/// <summary>One row: the primary cell's node and the values of the cells after it (as many
		/// as the region has columns), which are read-only text.
		/// <paramref name="rowRef"/> is the game object the row stands for (the duplicant, the
		/// resource, the save) and should be passed whenever rows can appear, go or change order:
		/// the cells' ids come from it, so when a row goes focus lands on a row that really is
		/// another one, and the landing is spoken. Ids by position would pass the next row off as
		/// the same control without a word. The primary also carries the object as its reference,
		/// so focus follows the row when it moves.
		///
		/// A class instance is keyed by reference identity, so two distinct objects never share a key
		/// however they compare. A string or a struct has no identity to follow: it is keyed by value,
		/// so two rows with equal strings or equal structs collide (the builder numbers the second,
		/// and its focus does not follow the row). Pass the game object itself, not its name.</summary>
		public GraphSheet Row(NodeVtable primary, object rowRef, params Func<string>[] cells) {
			BeginRow(primary, rowRef);
			if (cells != null)
				for (int i = 0; i < cells.Length; i++) {
					var v = cells[i];
					if (v == null) continue; // sparse: an empty logical column isn't landable
					EmitCell(new NodeVtable {
						ControlType = ControlTypes.Text,
						Announcements = new[] { GraphNodes.LabelPart(() => Blank(v?.Invoke())) },
						SearchText = _rowName, // type-ahead matches the row's name from any cell
					}, i + 1);
				}
			WireVertical();
			return this;
		}

		/// <summary>One row whose cells are nodes of their own (a switch, a button), which the
		/// text cells of the other <see cref="Row(NodeVtable, object, Func{string}[])"/> cannot
		/// be. A null cell leaves its column empty. No cell may take Left and Right for itself.</summary>
		public GraphSheet Row(NodeVtable primary, object rowRef, NodeVtable[] cells) {
			BeginRow(primary, rowRef);
			if (cells != null)
				for (int i = 0; i < cells.Length; i++) {
					var cell = cells[i];
					if (cell == null) continue;
					if (cell.SearchText == null) cell.SearchText = _rowName;
					EmitCell(cell, i + 1);
				}
			WireVertical();
			return this;
		}

		/// <summary>A row whose cells sit at stated columns, for a sparse grid (a research tier
		/// with entries in only some categories). Columns count from 1; 0 is the primary.</summary>
		public GraphSheet RowAt(NodeVtable primary, object rowRef, IEnumerable<KeyValuePair<int, NodeVtable>> cells) {
			BeginRow(primary, rowRef);
			if (cells != null)
				foreach (var kv in cells) {
					if (kv.Value == null) continue;
					if (kv.Value.SearchText == null) kv.Value.SearchText = _rowName;
					EmitCell(kv.Value, kv.Key);
				}
			WireVertical();
			return this;
		}

		private void BeginRow(NodeVtable primary, object rowRef) {
			_rowRef = rowRef;
			_row++;
			_table.Rows++;
			_prevRowIds = _rowIds;
			_prevRowName = _rowName;
			_rowIds = new List<CellRef>();

			// The row's name for vertical edge labels = the primary's label (first announcement part).
			_rowName = primary.Announcements != null && primary.Announcements.Count > 0
				? primary.Announcements[0].Text : null;

			// The row is one thing: every cell in it answers Enter as the primary does (see EmitCell).
			_rowActivate = primary.OnActivate;
			_rowSecondary = primary.OnSecondary;

			EmitCell(primary, 0);
		}

		/// <summary>A single full-width line (a lead row such as a total, a section note).</summary>
		public GraphSheet Line(NodeVtable vt) {
			BeginRow(vt, null);
			WireVertical();
			return this;
		}

		/// <summary>Close the final region. Call once after the last row.</summary>
		public void Finish() => CloseRegion();

		private void CloseRegion() {
			if (_contextOpen) { _b.PopContext(); _contextOpen = false; }
			// Rows chain across region boundaries: the last row of a region wires to the first of the
			// next as rows are emitted (the previous-row linkage carries across Region()).
			_columns = null;
		}

		private void EmitCell(NodeVtable vt, int col) {
			// A row is one thing spread over its cells: Enter on any cell does what it does on the
			// primary unless the cell has its own, so acting does not mean walking back to column 0.
			if (col > 0) {
				if (vt.OnActivate == null) vt.OnActivate = _rowActivate;
				if (vt.OnSecondary == null) vt.OnSecondary = _rowSecondary;
			}
			if (_columns != null && _columns.Length > 0) {
				var cell = new Cell { Table = _table, Row = _table.Rows, Column = col + 1 };
				vt.Cell = cell;
				vt.Announcements = new List<NodeAnnouncement>(vt.Announcements ?? new NodeAnnouncement[0]) {
					new NodeAnnouncement(() => Place(cell), kind: AnnouncementKinds.Position),
				};
			}
			vt.Column = col; // the engine keeps the column when a row goes and when a search lands
			// Rows with an object join this table's landing group: when one goes, focus lands on a
			// neighbouring row of the same table, never on a lead line or another part of the
			// screen. Lines with no object (a total, an empty message) stay out.
			if (_rowRef != null) vt.LandGroup = _key;

			// Ids from the row's object where it has one, so they hold when rows change order or
			// go; by position only for lines with no object.
			object skey = _rowRef != null
				? new RowCellKey(_key, _rowRef, col)
				: (object)(_key + "r" + _row + "c" + col);
			var id = _rowRef != null && col == 0 && FollowRowRefs
				? ControlId.Referenced(_rowRef, skey) : ControlId.Structural(skey);
			_b.AddNode(id, vt);

			// Left/right to the nearest EMITTED cell (sparse rows skip empty columns), labeled with the
			// destination column's header (none onto the primary, whose full readout identifies it).
			if (_rowIds.Count > 0) {
				var left = _rowIds[_rowIds.Count - 1];
				_b.Connect(id, GraphDir.Left, left.Id, left.Col == 0 ? null : Header(left.Col));
				_b.Connect(left.Id, GraphDir.Right, id, Header(col));
			}
			_rowIds.Add(new CellRef { Col = col, Id = id });
		}

		private sealed class Cell {
			public Table Table;
			public int Row, Column;
		}

		/// <summary>The node a move being announced came from (the navigator sets it), or null.</summary>
		internal static GraphNode From;

		// Where the cell is: only what the move changed, the row going down and the column going
		// across; both on arriving from elsewhere. The table's row count is read when spoken,
		// since rows are still being declared when the cell is made.
		private static string Place(Cell cell) {
			var from = From?.Vtable.Cell as Cell;
			bool here = from != null && from.Table.Key == cell.Table.Key;
			string row = here && from.Row == cell.Row ? null
				: string.Format(STRINGS.ONIACCESS.VERBOSE.ROW_OF, cell.Row, cell.Table.Rows);
			string column = here && from.Column == cell.Column ? null
				: string.Format(STRINGS.ONIACCESS.VERBOSE.COLUMN_OF, cell.Column, cell.Table.Columns);
			return row == null ? column : column == null ? row : row + ", " + column;
		}

		// Vertical edges between the completed row and the previous one: the same LOGICAL column where
		// both rows have it, else the other row's primary (sparse/ragged rows never dead-end). Labels
		// name the destination ROW when landing off-primary (so you know which row you're in without
		// the full readout); landings on column 0 stay unlabeled -- the primary's parts read the row.
		private void WireVertical() {
			if (_prevRowIds == null || _prevRowIds.Count == 0) return;

			foreach (var cell in _rowIds) {
				bool matched = HasCol(_prevRowIds, cell.Col);
				_b.Connect(cell.Id, GraphDir.Up, FindAt(_prevRowIds, cell.Col),
					matched && cell.Col > 0 ? Text(_prevRowName) : null);
			}
			foreach (var cell in _prevRowIds) {
				bool matched = HasCol(_rowIds, cell.Col);
				_b.Connect(cell.Id, GraphDir.Down, FindAt(_rowIds, cell.Col),
					matched && cell.Col > 0 ? Text(_rowName) : null);
			}
		}

		private static ControlId FindAt(List<CellRef> row, int col) {
			foreach (var c in row) if (c.Col == col) return c.Id;
			return row[0].Id; // fall to the row's primary
		}

		private static bool HasCol(List<CellRef> row, int col) {
			foreach (var c in row) if (c.Col == col) return true;
			return false;
		}

		private string Header(int col)
			=> _columns != null && col - 1 >= 0 && col - 1 < _columns.Length ? _columns[col - 1] : null;

		private static string Text(Func<string> f) => f?.Invoke();

		// A cell of a row keyed by its object: the sheet's prefix, the object, and the column.
		// The object compares by reference (see Row), except strings and structs, which compare by value.
		private sealed class RowCellKey: IEquatable<RowCellKey> {
			private readonly string _prefix;
			private readonly object _row;
			private readonly int _col;
			private readonly bool _byValue;

			public RowCellKey(string prefix, object row, int col) {
				_prefix = prefix;
				_row = row;
				_col = col;
				_byValue = row is string || row is ValueType;
			}

			public bool Equals(RowCellKey other) {
				if (other == null || _col != other._col || _prefix != other._prefix) return false;
				return _byValue ? Equals(_row, other._row) : ReferenceEquals(_row, other._row);
			}

			public override bool Equals(object obj) => Equals(obj as RowCellKey);

			public override int GetHashCode() {
				int h = _byValue ? _row.GetHashCode() : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(_row);
				return (h * 31 + _col) * 31 + (_prefix?.GetHashCode() ?? 0);
			}

			public override string ToString() => _prefix + "row(" + _row + ")c" + _col;
		}

		private static string Blank(string v) => string.IsNullOrWhiteSpace(v) ? (string)STRINGS.ONIACCESS.TEXT_EDIT.BLANK : v;
	}
}
