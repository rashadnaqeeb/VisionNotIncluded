using System;
using System.Collections.Generic;
using OniAccess.UI.Graph;

namespace OniAccess.UI {
	/// <summary>
	/// Declares a table on a <see cref="GraphBuilder"/>: one Tab stop of regions stacked one under
	/// the other (each a target of the group jump and a heading, so entering one says its title
	/// once), rows walked with Up and Down with the column kept, cells with Left and Right.
	///
	/// What a cell says: its row's name, its column's name, then its value. The row's name is
	/// said only when the move changed the row, and the column's name only when the move changed
	/// the column, so walking down a column reads "Bubbles, 5", walking along a row reads
	/// "Digging, 5", and arriving from anywhere else (the table opening, a search, focus coming
	/// back from a dialog, line review) reads all three.
	///  - the row itself is its primary cell (column 0), the caller's own node; Enter on any cell
	///    of the row does what it does on the primary, unless the cell has its own;
	///  - an empty cell says "blank".
	/// Declare the rows of one region, then start the next; Finish() closes the last one.
	///
	/// A header row (<see cref="HeaderRow"/>) is a row of the column names the player can land
	/// on; <see cref="SortHeader"/> makes a header that sorts the table on Enter.
	///
	/// Type-ahead finds rows by their names and keeps the column. With
	/// <see cref="SearchColumns"/> it finds the columns of the focused row by their names
	/// instead, for a table of few rows and many columns.
	///
	/// Every cell is stamped with its column (0 is the primary). With the verbose interface on, a
	/// cell also says its row and its column number, each only when the move changed it.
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
		private object _rowRef;        // the current row's domain object (identity keys), or null
		private System.Action _rowActivate;   // the primary's Enter, inherited by the row's cells
		private System.Action _rowSecondary;
		private Func<string> _rowState;       // what the primary says after its Enter, with it

		/// <summary>Whether a row's primary cell carries the row's object as its reference, so
		/// focus follows the object when it moves (the default). Turn it off for a table whose
		/// objects can move to another table: focus then stays in this one, on a neighbouring
		/// row, and does not chase the object across.</summary>
		public bool FollowRowRefs = true;

		/// <summary>Type-ahead finds the columns of the focused row by their names and moves
		/// across the row, where by default it finds rows by their names and keeps the column.
		/// Set it before the first row.</summary>
		public bool SearchColumns;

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
					EmitCell(kv.Value, kv.Key);
				}
			WireVertical();
			return this;
		}

		/// <summary>
		/// A row of column names the player can land on, above the rows of the region:
		/// <paramref name="primary"/> stands over the rows' own names and <paramref name="cells"/>
		/// over the columns after it (a null leaves its column without a header cell). A header
		/// cell says its own text and nothing of row or column, and is not counted among the rows.
		/// Make a header that sorts with <see cref="SortHeader"/>.
		/// </summary>
		public GraphSheet HeaderRow(NodeVtable primary, params NodeVtable[] cells) {
			_headerRow = true;
			BeginRow(primary, null);
			if (cells != null)
				for (int i = 0; i < cells.Length; i++)
					if (cells[i] != null) EmitCell(cells[i], i + 1);
			WireVertical();
			_headerRow = false;
			return this;
		}

		/// <summary>
		/// A column header that sorts its table: "column[, sort button]". Enter runs
		/// <paramref name="press"/>, which presses the game's own sort control for the column (or,
		/// where the game has none, changes the order the screen declares its rows in), and what
		/// the sort now is, read from <paramref name="sort"/>, is spoken: "column, sorted high to
		/// low", "sorted low to high" or "sort cleared".
		/// </summary>
		/// <param name="alphabetical">The column holds names, not amounts: the order is said as
		/// "A to Z" and "Z to A".</param>
		public static NodeVtable SortHeader(Func<string> column, Func<SheetSort> sort, System.Action press, bool alphabetical = false) => new NodeVtable {
			ControlType = ControlTypes.SortHeader,
			Announcements = new[] { GraphNodes.LabelPart(column) },
			SearchText = column,
			OnActivate = press,
			StateText = () => {
				switch (sort()) {
					case SheetSort.Descending:
						return string.Format(alphabetical ? STRINGS.ONIACCESS.TABLE.SORT_ZA_FMT : STRINGS.ONIACCESS.TABLE.SORT_DESC_FMT, column());
					case SheetSort.Ascending:
						return string.Format(alphabetical ? STRINGS.ONIACCESS.TABLE.SORT_AZ_FMT : STRINGS.ONIACCESS.TABLE.SORT_ASC_FMT, column());
					default: return string.Format(STRINGS.ONIACCESS.TABLE.SORT_CLEARED_FMT, column());
				}
			},
		};

		/// <summary>The sort after one more press, for a table the screen sorts itself: high to
		/// low first, as the game's own tables do, then low to high, then none.</summary>
		public static SheetSort NextSort(SheetSort sort) =>
			sort == SheetSort.None ? SheetSort.Descending : sort == SheetSort.Descending ? SheetSort.Ascending : SheetSort.None;

		private bool _headerRow;

		private void BeginRow(NodeVtable primary, object rowRef) {
			_rowRef = rowRef;
			_row++;
			if (!_headerRow) _table.Rows++;
			_prevRowIds = _rowIds;
			_rowIds = new List<CellRef>();

			// The row's name for vertical edge labels = the primary's label (first announcement part).
			_rowName = primary.Announcements != null && primary.Announcements.Count > 0
				? primary.Announcements[0].Text : null;

			// The row is one thing: every cell in it answers Enter as the primary does (see EmitCell).
			_rowActivate = primary.OnActivate;
			_rowSecondary = primary.OnSecondary;
			_rowState = primary.StateText;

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
			// The answer the primary gives to Enter comes with its Enter.
			if (col > 0) {
				if (vt.OnActivate == null) {
					vt.OnActivate = _rowActivate;
					if (vt.StateText == null) vt.StateText = _rowState;
				}
				if (vt.OnSecondary == null) vt.OnSecondary = _rowSecondary;
			}
			string header = Header(col);
			// What a search finds the cell by: its column's name where the table is searched
			// across, else its row's name, so a row is found from any of its cells.
			if (SearchColumns) {
				vt.SearchAcross = true;
				if (col > 0 && !_headerRow && header != null) vt.SearchText = () => header;
				// The row's own name is not a column to be found.
				if (col == 0 && !_headerRow) vt.ExcludeFromSearch = true;
			} else if (col > 0 && vt.SearchText == null) vt.SearchText = _rowName;
			if (_columns != null && _columns.Length > 0) {
				var cell = new Cell {
					Table = _table, Row = _table.Rows, Column = col + 1, RowRef = _rowRef, RowIndex = _row, Header = _headerRow,
				};
				vt.Cell = cell;
				var parts = new List<NodeAnnouncement>();
				if (col > 0 && !_headerRow) {
					// The row's name and the column's, each only when the move changed it.
					var rowName = _rowName;
					parts.Add(new NodeAnnouncement(() => SameRow(cell) ? null : rowName?.Invoke(), kind: AnnouncementKinds.Label));
					parts.Add(new NodeAnnouncement(() => SameColumn(cell) ? null : header, kind: AnnouncementKinds.Label));
				}
				if (vt.Announcements != null) parts.AddRange(vt.Announcements);
				parts.Add(new NodeAnnouncement(() => Place(cell), kind: AnnouncementKinds.Position));
				vt.Announcements = parts;
			}
			vt.Column = col; // the engine keeps the column when a row goes and when a search lands
			vt.RowKey = _rowRef != null ? (object)new RowCellKey(_key, _rowRef, -1) : _key + "r" + _row;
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

			// Left and right to the nearest cell the row has (a sparse row has no cell in an empty column).
			if (_rowIds.Count > 0) {
				var left = _rowIds[_rowIds.Count - 1];
				_b.Connect(id, GraphDir.Left, left.Id);
				_b.Connect(left.Id, GraphDir.Right, id);
			}
			_rowIds.Add(new CellRef { Col = col, Id = id });
		}

		private sealed class Cell {
			public Table Table;
			public int Row, Column;
			public object RowRef; // the row's object, or null
			public int RowIndex;  // the row's place among everything declared, for a row with no object
			public bool Header;
		}

		// The cell the move being announced came from, when it is in the same table.
		private static Cell CameFrom(Cell cell) {
			var from = From?.Vtable.Cell as Cell;
			return from != null && from.Table.Key == cell.Table.Key ? from : null;
		}

		// Whether the move stayed in the row. A row is its object where it has one: rows may
		// have come and gone since the cell the move came from was declared.
		private static bool SameRow(Cell cell) {
			var from = CameFrom(cell);
			if (from == null) return false;
			if (cell.RowRef == null || from.RowRef == null) return cell.RowRef == null && from.RowRef == null && from.RowIndex == cell.RowIndex;
			return cell.RowRef is string || cell.RowRef is ValueType ? Equals(cell.RowRef, from.RowRef) : ReferenceEquals(cell.RowRef, from.RowRef);
		}

		private static bool SameColumn(Cell cell) {
			var from = CameFrom(cell);
			return from != null && from.Column == cell.Column;
		}

		/// <summary>The node a move being announced came from (the navigator sets it), or null.</summary>
		internal static GraphNode From;

		// Where the cell is: only what the move changed, the row going down and the column going
		// across; both on arriving from elsewhere. The table's row count is read when spoken,
		// since rows are still being declared when the cell is made.
		private static string Place(Cell cell) {
			// A header is not one of the rows: it says its column alone.
			string row = cell.Header || SameRow(cell) ? null
				: string.Format(STRINGS.ONIACCESS.VERBOSE.ROW_OF, cell.Row, cell.Table.Rows);
			string column = SameColumn(cell) ? null
				: string.Format(STRINGS.ONIACCESS.VERBOSE.COLUMN_OF, cell.Column, cell.Table.Columns);
			return row == null ? column : column == null ? row : row + ", " + column;
		}

		// Vertical edges between the completed row and the previous one: the same column where
		// both rows have it, else the other row's primary, so a sparse or ragged row never
		// dead-ends.
		private void WireVertical() {
			if (_prevRowIds == null || _prevRowIds.Count == 0) return;
			foreach (var cell in _rowIds) _b.Connect(cell.Id, GraphDir.Up, FindAt(_prevRowIds, cell.Col));
			foreach (var cell in _prevRowIds) _b.Connect(cell.Id, GraphDir.Down, FindAt(_rowIds, cell.Col));
		}

		private static ControlId FindAt(List<CellRef> row, int col) {
			foreach (var c in row) if (c.Col == col) return c.Id;
			return row[0].Id; // fall to the row's primary
		}

		private string Header(int col)
			=> _columns != null && col - 1 >= 0 && col - 1 < _columns.Length ? _columns[col - 1] : null;

		/// <summary>
		/// The identity of a cell of a row declared with an object: for
		/// <see cref="GraphBuilder.SetStart"/> and <see cref="Navigation.FocusNode"/>, where a
		/// screen wants focus on one row's cell. <paramref name="keyPrefix"/> is the sheet's own
		/// (its constructor's), <paramref name="column"/> 0 for the row's primary cell. To follow
		/// a row without knowing the sheet or the column, use <see cref="Navigation.FocusRow"/>.
		/// </summary>
		public static ControlId CellId(string keyPrefix, object rowRef, int column) =>
			ControlId.Structural(new RowCellKey(keyPrefix, rowRef, column));

		/// <summary>The object of the row a node is a cell of, or null for a node that is no
		/// cell of a row declared with one.</summary>
		public static object RowObject(GraphNode node) => (node?.Vtable.RowKey as RowCellKey)?.Row;

		// A cell of a row keyed by its object: the sheet's prefix, the object, and the column.
		// The object compares by reference (see Row), except strings and structs, which compare by value.
		private sealed class RowCellKey: IEquatable<RowCellKey> {
			private readonly string _prefix;
			private readonly object _row;
			private readonly int _col;
			private readonly bool _byValue;

			public object Row => _row;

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

	/// <summary>How a table is sorted on one column.</summary>
	public enum SheetSort {
		None,
		/// <summary>High to low: the first press, as in the game's own tables.</summary>
		Descending,
		Ascending,
	}
}
