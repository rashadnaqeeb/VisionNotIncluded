using System;
using System.Collections.Generic;

namespace OniAccess.Handlers.Tiles.Scanner.Core {
	// The scanner's core: the four levels, the snapshot, the navigator and the
	// search. Nothing in this folder knows the tile map, its grid or its cells:
	// a place is a ScanPos, distance and direction come from an IScanGeometry,
	// and the things come from IScanSources. The cluster map's scanner uses the
	// same core with a hex geometry and sources of its own.

	/// <summary>A place on a map as the scanner sees it: two integers. On the tile
	/// map, the cell's column and row; on the cluster map, a hex's axial
	/// coordinates.</summary>
	public readonly struct ScanPos: IEquatable<ScanPos> {
		public readonly int X;
		public readonly int Y;

		public ScanPos(int x, int y) {
			X = x;
			Y = y;
		}

		public bool Equals(ScanPos other) => X == other.X && Y == other.Y;
		public override bool Equals(object obj) => obj is ScanPos other && Equals(other);
		public override int GetHashCode() => unchecked(X * 73856093 ^ Y * 19349663);
		public static bool operator ==(ScanPos a, ScanPos b) => a.Equals(b);
		public static bool operator !=(ScanPos a, ScanPos b) => !a.Equals(b);
		public override string ToString() => "(" + X + ", " + Y + ")";

		/// <summary>A stable order for places at the same distance: by row, then by column.</summary>
		public static int Compare(ScanPos a, ScanPos b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X);
	}

	/// <summary>
	/// A thing's identity across scans: a kind (a constant of the source's), an
	/// optional text the game already holds (a prefab id), and two numbers (a
	/// cell, an object's instance id). Made on every scan for every entry, so it
	/// is a value with no text built for it; a plain string converts to one.
	/// </summary>
	public readonly struct ScanKey: IEquatable<ScanKey> {
		public readonly string Kind;
		public readonly string Detail;
		public readonly long A;
		public readonly long B;

		public ScanKey(string kind, long a = 0, long b = 0, string detail = null) {
			Kind = kind;
			Detail = detail;
			A = a;
			B = b;
		}

		public static implicit operator ScanKey(string key) => new ScanKey(key);

		public bool Equals(ScanKey other) =>
			A == other.A && B == other.B && string.Equals(Kind, other.Kind, StringComparison.Ordinal)
			&& string.Equals(Detail, other.Detail, StringComparison.Ordinal);

		public override bool Equals(object obj) => obj is ScanKey other && Equals(other);
		public override int GetHashCode() => unchecked(((Kind?.GetHashCode() ?? 0) * 31 + A.GetHashCode()) * 31 + B.GetHashCode());
		public static bool operator ==(ScanKey a, ScanKey b) => a.Equals(b);
		public static bool operator !=(ScanKey a, ScanKey b) => !a.Equals(b);
		public override string ToString() => Kind + ":" + Detail + ":" + A + ":" + B;
	}

	/// <summary>
	/// One findable thing, filled in by a source on every scan from the live
	/// game. What an entry says is never kept between scans; the objects are
	/// (<see cref="ScanEntryPool"/>), so an entry is good until its source's
	/// next scan and must not be held past the key that found it.
	/// </summary>
	public sealed class ScanEntry {
		/// <summary>The source that made it: asked for the name as spoken and for a detail.</summary>
		public IScanSource Source;

		/// <summary>The key of a category of the taxonomy.</summary>
		public string Category;

		/// <summary>The key of a subcategory of that category.</summary>
		public string Subcategory;

		/// <summary>What instances are grouped by: entries with the same name in one
		/// subcategory are one item.</summary>
		public string ItemName;

		/// <summary>The same text for the same thing on every scan, different for
		/// different things: how the scanner stays on a thing while the lists are
		/// rebuilt around it.</summary>
		public ScanKey Key;

		/// <summary>Where the scanner points: for a thing that covers several places,
		/// its place nearest the reference (the cursor, or where the scan started).
		/// Distance is spoken to it and the cursor jumps to it.</summary>
		public ScanPos Position;

		/// <summary>Its place nearest the origin the lists are sorted from.</summary>
		public ScanPos SortPosition;

		/// <summary>Its order among the items of its subcategory, lower first; 0 for a
		/// source with no order of its own, which leaves distance to decide.</summary>
		public int Rank;

		/// <summary>How many places or pieces it covers, for "12 Sandstone".</summary>
		public int Count = 1;

		/// <summary>The source's own handle (a game object, a room). The core never reads it.</summary>
		public object Data;

		/// <summary>The source's own number (a cluster's index). The core never reads it.</summary>
		public int Tag;

		/// <summary>One place for both positions.</summary>
		public ScanEntry At(ScanPos position) {
			Position = position;
			SortPosition = position;
			return this;
		}
	}

	/// <summary>
	/// A source's entry objects, used again on each of its scans: a scan of a
	/// packed map makes hundreds of thousands of entries, and making them anew
	/// on every key is what made the game's garbage collector run. Nothing an
	/// entry said is kept: <see cref="Take"/> hands each one out blank.
	///
	/// The pool is a buffer, not a memory of the game: it stays as large as the
	/// largest scan so far and is let go with its source, when the navigator is
	/// (the colony going, a module unload, the cluster map closing).
	/// </summary>
	public sealed class ScanEntryPool {
		private readonly List<ScanEntry> _entries = new List<ScanEntry>();
		private int _used;
		// How many entries, from the first, may still say something.
		private int _written;

		/// <summary>The start of a scan: every entry is free again.</summary>
		public void Reset() => _used = 0;

		/// <summary>
		/// The end of a scan: the entries it did not take are made blank, so that
		/// what an earlier, larger scan wrote in them (a game object since
		/// destroyed) is not kept alive by the pool.
		/// </summary>
		public void Trim() {
			for (int i = _used; i < _written; i++) Blank(_entries[i]);
			_written = _used;
		}

		public ScanEntry Take() {
			if (_used == _entries.Count) _entries.Add(new ScanEntry());
			var entry = _entries[_used++];
			if (_used > _written) _written = _used;
			Blank(entry);
			return entry;
		}

		private static void Blank(ScanEntry entry) {
			entry.Source = null;
			entry.Category = null;
			entry.Subcategory = null;
			entry.ItemName = null;
			entry.Key = default;
			entry.Position = default;
			entry.SortPosition = default;
			entry.Rank = 0;
			entry.Count = 1;
			entry.Data = null;
			entry.Tag = 0;
		}
	}

	/// <summary>
	/// A source of findable things: one row of the sources table. It reads the
	/// live game on every scan and keeps nothing between scans.
	/// </summary>
	public interface IScanSource {
		/// <summary>For the log and the timing.</summary>
		string Name { get; }

		/// <summary>Whether any entry of this source can be in the category. A
		/// scan runs only the sources of the categories it is for.</summary>
		bool Produces(string category);

		/// <summary>Add what the request asks for to <paramref name="into"/>.</summary>
		void Scan(ScanRequest request, List<ScanEntry> into);

		/// <summary>The name as spoken now, with its count where it covers several
		/// places. Read when the scanner lands on the entry.</summary>
		string FormatName(ScanEntry entry);

		/// <summary>A detail spoken after the distance (an element's mass), or null.</summary>
		string FormatDetail(ScanEntry entry);

		/// <summary>Whether the entry covers a place: how a cluster whose key
		/// changed with its shape is found again. False where a source has no such
		/// thing.</summary>
		bool Covers(ScanEntry entry, ScanPos position);
	}

	/// <summary>What a scan is for: the places it measures from, and which parts
	/// of the taxonomy it must fill. A source may skip work for parts not asked for.</summary>
	public sealed class ScanRequest {
		/// <summary>The place the lists are sorted from.</summary>
		public ScanPos Origin;

		/// <summary>The place distance is spoken from: the cursor, or with auto-move
		/// the origin.</summary>
		public ScanPos Reference;

		// Null: everything. Otherwise each (category, subcategory) asked for;
		// subcategory "all" asks for the whole category.
		private readonly List<KeyValuePair<string, string>> _parts;

		private ScanRequest(List<KeyValuePair<string, string>> parts) {
			_parts = parts;
		}

		/// <summary>Everything every source can find (a search, a keyword).</summary>
		public static ScanRequest Everything() => new ScanRequest(null);

		/// <summary>The listed parts of the taxonomy.</summary>
		public static ScanRequest For(IEnumerable<KeyValuePair<string, string>> parts) =>
			new ScanRequest(new List<KeyValuePair<string, string>>(parts));

		/// <summary>One part of the taxonomy: a whole category, or one subcategory of it.</summary>
		public static ScanRequest For(string category, string subcategory = ScanTaxonomy.All) =>
			new ScanRequest(new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>(category, subcategory) });

		public bool IsEverything => _parts == null;

		/// <summary>Whether anything of the category is asked for.</summary>
		public bool Wants(string category) {
			if (_parts == null) return true;
			for (int i = 0; i < _parts.Count; i++)
				if (_parts[i].Key == category) return true;
			return false;
		}

		/// <summary>Whether the subcategory is asked for, alone or with its whole category.</summary>
		public bool Wants(string category, string subcategory) {
			if (_parts == null) return true;
			for (int i = 0; i < _parts.Count; i++)
				if (_parts[i].Key == category && (_parts[i].Value == ScanTaxonomy.All || _parts[i].Value == subcategory))
					return true;
			return false;
		}

		/// <summary>Whether a source is needed for this request.</summary>
		public bool Needs(IScanSource source) {
			if (_parts == null) return true;
			for (int i = 0; i < _parts.Count; i++)
				if (source.Produces(_parts[i].Key)) return true;
			return false;
		}
	}

	/// <summary>A subcategory of the taxonomy.</summary>
	public sealed class ScanSubcategoryDef {
		public string Key { get; }
		public Func<string> Label { get; }

		/// <summary>Left out of browsing; found by the search and by the player's own
		/// categories (duplicants, who move constantly).</summary>
		public bool Hidden { get; }

		public ScanSubcategoryDef(string key, Func<string> label, bool hidden) {
			Key = key;
			Label = label;
			Hidden = hidden;
		}
	}

	/// <summary>A category of the taxonomy.</summary>
	public sealed class ScanCategoryDef {
		public string Key { get; }
		public Func<string> Label { get; }

		/// <summary>The named subcategories in spoken order. "all" is implied and comes first.</summary>
		public List<ScanSubcategoryDef> Subcategories { get; } = new List<ScanSubcategoryDef>();

		public ScanCategoryDef(string key, Func<string> label) {
			Key = key;
			Label = label;
		}

		public ScanCategoryDef Sub(string key, Func<string> label, bool hidden = false) {
			Subcategories.Add(new ScanSubcategoryDef(key, label, hidden));
			return this;
		}

		public ScanSubcategoryDef FindSub(string key) {
			for (int i = 0; i < Subcategories.Count; i++)
				if (Subcategories[i].Key == key) return Subcategories[i];
			return null;
		}

		public int IndexOfSub(string key) {
			for (int i = 0; i < Subcategories.Count; i++)
				if (Subcategories[i].Key == key) return i;
			return -1;
		}
	}

	/// <summary>The categories of one map, in spoken order. Data: its keys are
	/// saved in the player's own categories.</summary>
	public sealed class ScanTaxonomy {
		/// <summary>The key of the implied first subcategory of every category, and of a
		/// selector that takes a whole category.</summary>
		public const string All = "all";

		/// <summary>The name of the "all" subcategory.</summary>
		public Func<string> AllLabel { get; }

		public List<ScanCategoryDef> Categories { get; } = new List<ScanCategoryDef>();

		public ScanTaxonomy(Func<string> allLabel) {
			AllLabel = allLabel;
		}

		public ScanCategoryDef Add(ScanCategoryDef category) {
			Categories.Add(category);
			return category;
		}

		public ScanCategoryDef Find(string key) {
			for (int i = 0; i < Categories.Count; i++)
				if (Categories[i].Key == key) return Categories[i];
			return null;
		}

		public int IndexOf(string key) {
			for (int i = 0; i < Categories.Count; i++)
				if (Categories[i].Key == key) return i;
			return -1;
		}

		/// <summary>The spoken name of a category key; an unknown key is spoken as itself.</summary>
		public string CategoryLabel(string key) {
			var def = Find(key);
			return def != null ? def.Label() : key;
		}

		/// <summary>The spoken name of a subcategory key of a category; an unknown key is spoken as itself.</summary>
		public string SubcategoryLabel(string category, string key) {
			if (key == All) return AllLabel();
			var sub = Find(category)?.FindSub(key);
			return sub != null ? sub.Label() : key;
		}
	}

	/// <summary>One of the player's own categories, as the core takes it.</summary>
	public sealed class ScanCustomDef {
		/// <summary>Its key in the category cycle; never a taxonomy key.</summary>
		public string Key;

		/// <summary>The name the player gave it.</summary>
		public string Name;

		/// <summary>The parts of the taxonomy it collects, each a subcategory of it.</summary>
		public List<ScanSelector> Selectors = new List<ScanSelector>();

		/// <summary>Words matched against names, each a subcategory of it, in the order added.</summary>
		public List<string> Keywords = new List<string>();
	}

	/// <summary>A whole category (<see cref="Subcategory"/> is "all") or one of its subcategories.</summary>
	public sealed class ScanSelector {
		public string Category;
		public string Subcategory;
	}

	/// <summary>Distance and direction on one kind of map.</summary>
	public interface IScanGeometry {
		/// <summary>Cursor steps between two places: the sort order.</summary>
		int Distance(ScanPos from, ScanPos to);

		/// <summary>The way from one place to another as spoken ("3 up 5 left"). Empty for the same place.</summary>
		string Direction(ScanPos from, ScanPos to);
	}

	/// <summary>What the navigator needs from the map it runs on.</summary>
	public interface IScanHost {
		/// <summary>The cursor's place.</summary>
		ScanPos Cursor { get; }

		/// <summary>The map the cursor is on (a world's id). When it changes the
		/// scanner starts afresh.</summary>
		int MapId { get; }

		/// <summary>Setting: every landing moves the cursor.</summary>
		bool AutoMove { get; }

		/// <summary>The player's own categories, in spoken order.</summary>
		IReadOnlyList<ScanCustomDef> CustomCategories();

		/// <summary>Auto-move: put the cursor on the place, saying nothing. Also
		/// called when the cursor is already there.</summary>
		void MoveTo(ScanPos position);

		/// <summary>The scanner landed on an entry by a cycle key: the moment for
		/// the direction earcon, from the reference to the entry.</summary>
		void Landed(ScanPos reference, ScanPos position);

		/// <summary>A source threw: the scan is lost.</summary>
		void Error(string message);
	}
}
