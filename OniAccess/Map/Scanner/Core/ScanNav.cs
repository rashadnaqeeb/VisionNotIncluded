using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace OniAccess.Map.Scanner.Core {
	/// <summary>What a scanner key answers: the lines to speak, in order, and what came with them.</summary>
	public sealed class ScanAnswer {
		public readonly List<string> Lines = new List<string>();

		/// <summary>There was nothing to land on, or the scan failed: the lines say
		/// why, and the key is refused.</summary>
		public bool Refused;

		/// <summary>The step went round from one end of its list to the other.</summary>
		public bool Wrapped;

		/// <summary>The entry landed on, or asked for by Home.</summary>
		public ScanEntry Entry;

		/// <summary>Home with the cursor already on the entry: "here", and nothing moves.</summary>
		public bool Here;

		internal ScanAnswer Say(string line) {
			if (!string.IsNullOrEmpty(line)) Lines.Add(line);
			return this;
		}

		internal ScanAnswer Refuse(string line) {
			Refused = true;
			return Say(line);
		}
	}

	/// <summary>
	/// The scanner's navigator: where the player is among category, subcategory,
	/// item and instance, and one method per key. Every key builds the lists
	/// again from the live game, for the category being browsed only, and finds
	/// the thing the player was on by its key.
	///
	/// The order of the lists:
	/// - Changing category or subcategory, and a search, sort from the cursor
	///   and land at the front. With auto-move on, a cursor that the scanner put
	///   on an entry is in the middle of a walk, and the walk's start stays the
	///   origin.
	/// - Stepping items and instances keeps the origin, so the order holds
	///   while the cursor moves and the scanner never jumps off the thing it is on.
	/// - Distance is spoken from the cursor, or with auto-move from the origin.
	/// - A list built from everything (a search, a category of the player's with
	///   keywords) is built in full when it is entered; its item, instance and
	///   Home keys rebuild only the parts of the taxonomy its things came from.
	///   Those stay current; something new elsewhere is found by the next search
	///   or category key.
	///
	/// When the thing the player was on is gone, its place in the list is kept:
	/// the next step goes on from there, and Home says "gone".
	/// </summary>
	public sealed class ScanNav {
		private readonly ScanTaxonomy _taxonomy;
		private readonly IScanGeometry _geometry;
		private readonly IScanHost _host;
		private readonly List<IScanSource> _sources = new List<IScanSource>();

		// Where the player is. The keys find it again in a rebuilt list; the
		// indexes keep its place when it is gone.
		private string _category;
		private string _sub = ScanTaxonomy.All;
		private string _itemKey;
		private ScanKey? _instanceKey;
		private ScanPos _instancePos;
		private int _itemIndex = -1;
		private int _instanceIndex = -1;
		private ScanPos _origin;
		private bool _hasOrigin;
		private ScanPos? _autoMovedTo;
		private string _query;
		// For a list built from everything (a search, a category of the player's
		// with keywords): the parts of the taxonomy its things came from when it
		// was last built in full. The steps through it rebuild only those, so they
		// do not read the whole map each time.
		private readonly List<KeyValuePair<string, string>> _narrowParts = new List<KeyValuePair<string, string>>();
		private string _narrowFor;
		private string _preSearchCategory;
		private int _mapId = int.MinValue;

		public ScanNav(ScanTaxonomy taxonomy, IScanGeometry geometry, IScanHost host) {
			_taxonomy = taxonomy;
			_geometry = geometry;
			_host = host;
		}

		public ScanTaxonomy Taxonomy => _taxonomy;

		/// <summary>Add a source. Sources are scanned in the order they were added.</summary>
		public void AddSource(IScanSource source) => _sources.Add(source);

		// ---- for the host, the dev tools and the tests ----

		/// <summary>The list built by the last key.</summary>
		public SnapCategory View { get; private set; }

		/// <summary>The category being browsed, or null before the first key.</summary>
		public string CategoryKey => _category;
		public string SubcategoryKey => _sub;
		public string ItemKey => _itemKey;
		public ScanKey? InstanceKey => _instanceKey;
		public bool InSearch => _query != null;
		public ScanPos Origin => _origin;

		/// <summary>The time each source took on the last key, and how many entries it
		/// gave; a source scanned more than once (a category key that passed empty
		/// categories) is listed each time.</summary>
		public readonly List<SourceTiming> Timings = new List<SourceTiming>();

		public struct SourceTiming {
			public string Source;
			public double Milliseconds;
			public int Entries;
		}

		/// <summary>Forget where the player is: the next key starts afresh.</summary>
		public void Reset() {
			_category = null;
			_sub = ScanTaxonomy.All;
			ForgetPlace();
			_hasOrigin = false;
			_autoMovedTo = null;
			_query = null;
			_preSearchCategory = null;
			View = null;
		}

		private void ForgetPlace() {
			_itemKey = null;
			_instanceKey = null;
			_itemIndex = -1;
			_instanceIndex = -1;
		}

		// The start of every key. Another world: what the player was on is not here.
		private void Begin() {
			Timings.Clear();
			int map = _host.MapId;
			if (map == _mapId) return;
			_mapId = map;
			Reset();
		}

		// ---- building ----

		private ScanPos Reference(bool fromCursor) => !fromCursor && _host.AutoMove ? _origin : _host.Cursor;

		private void ResortFromCursor() {
			var cursor = _host.Cursor;
			if (_host.AutoMove && _hasOrigin && _autoMovedTo.HasValue && _autoMovedTo.Value == cursor) return;
			_origin = cursor;
			_hasOrigin = true;
			_autoMovedTo = null;
		}

		private void EnsureOrigin() {
			if (_hasOrigin) return;
			_origin = _host.Cursor;
			_hasOrigin = true;
		}

		private List<string> CategoryKeys(Dictionary<string, ScanCustomDef> custom) {
			var keys = new List<string>();
			foreach (var def in _host.CustomCategories()) {
				custom[def.Key] = def;
				keys.Add(def.Key);
			}
			foreach (var def in _taxonomy.Categories) keys.Add(def.Key);
			return keys;
		}

		private ScanCustomDef FindCustom(string key) {
			foreach (var def in _host.CustomCategories())
				if (def.Key == key) return def;
			return null;
		}

		// What a list needs scanned. A step (narrow) through a list built from
		// everything scans only the parts its things came from.
		private ScanRequest RequestFor(string category, string sub, bool narrow) {
			if (category == ScanSnap.SearchKey) {
				var found = new List<KeyValuePair<string, string>>();
				foreach (var part in _narrowParts)
					if (sub == ScanTaxonomy.All || sub == part.Key) found.Add(part);
				return ScanRequest.For(found);
			}
			var custom = FindCustom(category);
			if (custom == null) return ScanRequest.For(category, sub);
			var parts = new List<KeyValuePair<string, string>>();
			foreach (var selector in custom.Selectors) {
				if (sub == ScanTaxonomy.All || sub == ScanSnap.SelectorKey(selector.Category, selector.Subcategory))
					parts.Add(new KeyValuePair<string, string>(selector.Category, selector.Subcategory));
			}
			// A keyword can match anything anywhere.
			if (custom.Keywords.Count > 0 && (sub == ScanTaxonomy.All || parts.Count == 0)) {
				if (narrow && _narrowFor == category) return ScanRequest.For(_narrowParts);
				return ScanRequest.Everything();
			}
			return ScanRequest.For(parts);
		}

		// The parts of the taxonomy a list's things came from.
		private void RememberParts(SnapCategory view) {
			_narrowParts.Clear();
			foreach (var item in view.Subcategories[0].Items) {
				foreach (var instance in item.Instances) {
					var part = new KeyValuePair<string, string>(instance.Entry.Category, instance.Entry.Subcategory);
					if (!_narrowParts.Contains(part)) _narrowParts.Add(part);
				}
			}
			_narrowFor = view.Key;
		}

		// Every needed source's entries; null when one threw.
		private List<ScanEntry> Gather(ScanRequest request) {
			var entries = new List<ScanEntry>();
			var watch = new Stopwatch();
			foreach (var source in _sources) {
				if (!request.Needs(source)) continue;
				int before = entries.Count;
				watch.Restart();
				try {
					source.Scan(request, entries);
				} catch (Exception e) {
					_host.Error("scanner source " + source.Name + " threw: " + e);
					return null;
				}
				Timings.Add(new SourceTiming { Source = source.Name, Milliseconds = watch.Elapsed.TotalMilliseconds, Entries = entries.Count - before });
			}
			return entries;
		}

		// The category's lists, or null when the scan failed. A category that is
		// no more (a deleted custom one, a search that now finds nothing) is empty.
		private SnapCategory Build(string category, string sub, bool fromCursor, bool narrow) {
			var request = RequestFor(category, sub, narrow);
			request.Origin = _origin;
			request.Reference = Reference(fromCursor);
			var entries = Gather(request);
			if (entries == null) return null;
			SnapCategory view;
			if (category == ScanSnap.SearchKey) {
				view = ScanSnap.Search(_taxonomy, _query, entries, _origin, _geometry);
			} else {
				var custom = FindCustom(category);
				if (custom != null) {
					view = ScanSnap.Custom(_taxonomy, custom, entries, _origin, _geometry);
				} else {
					var def = _taxonomy.Find(category);
					view = def != null ? ScanSnap.Category(_taxonomy, def, entries, _origin, _geometry) : null;
				}
			}
			View = view ?? Empty(category);
			if (request.IsEverything) RememberParts(View);
			return View;
		}

		private SnapCategory Empty(string category) {
			var view = new SnapCategory { Key = category, Label = () => category, Origin = _origin };
			view.Subcategories.Add(new SnapSubcategory { Key = ScanTaxonomy.All, Label = _taxonomy.AllLabel });
			return view;
		}

		private SnapSubcategory CurrentSub(SnapCategory view) {
			int index = view.IndexOfSub(_sub);
			return index >= 0 ? view.Subcategories[index] : null;
		}

		private static int IndexOfItem(SnapSubcategory sub, string key) {
			if (key == null) return -1;
			for (int i = 0; i < sub.Items.Count; i++)
				if (sub.Items[i].Key == key) return i;
			return -1;
		}

		// The instance the player was on: by its key, or for a cluster whose key
		// changed with its shape, the one that covers the place it was at.
		private int IndexOfInstance(SnapItem item) {
			if (_instanceKey == null) return -1;
			var key = _instanceKey.Value;
			for (int i = 0; i < item.Instances.Count; i++)
				if (item.Instances[i].Entry.Key == key) return i;
			for (int i = 0; i < item.Instances.Count; i++) {
				var entry = item.Instances[i].Entry;
				if (entry.Source != null && entry.Source.Covers(entry, _instancePos)) return i;
			}
			return -1;
		}

		// ---- speech ----

		private string EntryLine(SnapItem item, int index, ScanPos reference) {
			var entry = item.Instances[index].Entry;
			string distance = reference == entry.Position ? "" : _geometry.Direction(reference, entry.Position);
			return AnnouncementFormatter.FormatInstance(NameOf(entry), distance, entry.Source?.FormatDetail(entry),
				index + 1, item.Instances.Count);
		}

		private static string NameOf(ScanEntry entry) {
			string name = entry.Source?.FormatName(entry);
			return string.IsNullOrEmpty(name) ? entry.ItemName : name;
		}

		private string SubLabel(SnapSubcategory sub) => sub.Label != null ? sub.Label() : sub.Key;

		// Land on an instance: remember it, and for a cycle key, move the cursor
		// there with auto-move and give the moment for the direction earcon.
		private ScanAnswer Land(ScanAnswer answer, SnapItem item, int itemIndex, int instanceIndex, bool cycle) {
			var entry = item.Instances[instanceIndex].Entry;
			_itemKey = item.Key;
			_itemIndex = itemIndex;
			_instanceKey = entry.Key;
			_instanceIndex = instanceIndex;
			_instancePos = entry.Position;
			var reference = Reference(fromCursor: false);
			answer.Entry = entry;
			answer.Say(EntryLine(item, instanceIndex, reference));
			if (cycle) {
				if (_host.AutoMove) {
					_autoMovedTo = entry.Position;
					if (_host.Cursor != entry.Position) _host.MoveTo(entry.Position);
				}
				_host.Landed(reference, entry.Position);
			}
			return answer;
		}

		private static string Text(LocString text) => text;

		private ScanAnswer Failed(ScanAnswer answer) => answer.Refuse(Text(STRINGS.ONIACCESS.SCANNER.SCAN_FAILED));
		private ScanAnswer NoResults(ScanAnswer answer) => answer.Refuse(Text(STRINGS.ONIACCESS.SCANNER.EMPTY));
		private ScanAnswer Gone(ScanAnswer answer) => answer.Refuse(Text(STRINGS.ONIACCESS.SCANNER.INVALID));

		// ---- stepping ----

		private static int Wrap(int index, int count, int direction, ref bool wrapped) {
			index += direction;
			if (index < 0) {
				index = count - 1;
				if (count > 1) wrapped = true;
			} else if (index >= count) {
				index = 0;
				if (count > 1) wrapped = true;
			}
			return index;
		}

		/// <summary>
		/// The next index from <paramref name="start"/> in a direction, going round,
		/// whose element passes; -1 when none does. From -1 the first step is no
		/// wrap. Going round to land on the element it started from is no wrap
		/// either: there was nothing else to go to. A null from
		/// <paramref name="passes"/> is a failure and stops the walk.
		/// </summary>
		internal static int NextMatching(int count, int start, int direction, Func<int, bool?> passes,
				out bool wrapped, out bool failed) {
			wrapped = false;
			failed = false;
			if (count <= 0) return -1;
			int index = start;
			bool round = false;
			for (int step = 0; step < count; step++) {
				index += direction;
				if (index < 0) {
					index = count - 1;
					round = start >= 0;
				} else if (index >= count) {
					index = 0;
					round = start >= 0;
				}
				bool? result = passes(index);
				if (result == null) {
					failed = true;
					return -1;
				}
				if (result.Value) {
					wrapped = round && index != start;
					return index;
				}
			}
			return -1;
		}

		// The first category with anything, for a key that needs one before the
		// player has chosen any. Its name is said first, since the player did not.
		private SnapCategory EnsureCategory(ScanAnswer answer) {
			if (_category != null) return null;
			var custom = new Dictionary<string, ScanCustomDef>();
			var keys = CategoryKeys(custom);
			SnapCategory found = null;
			int index = NextMatching(keys.Count, -1, 1, i => {
				var view = Build(keys[i], ScanTaxonomy.All, fromCursor: false, narrow: false);
				if (view == null) return null;
				if (!view.HasItems) return false;
				found = view;
				return true;
			}, out _, out bool failed);
			if (failed) {
				Failed(answer);
				return null;
			}
			if (index < 0) {
				NoResults(answer);
				return null;
			}
			_category = keys[index];
			_sub = ScanTaxonomy.All;
			ForgetPlace();
			answer.Say(found.Label());
			return found;
		}

		/// <summary>Ctrl+PageDown and Ctrl+PageUp: the next or previous category
		/// that has anything, sorted from the cursor, at the front of its "all".
		/// From a search this leaves the search, going on from the category it began in.</summary>
		public ScanAnswer CycleCategory(int direction) {
			var answer = new ScanAnswer();
			Begin();
			if (_query != null) {
				_category = _preSearchCategory;
				_query = null;
				_preSearchCategory = null;
			}
			ResortFromCursor();
			var custom = new Dictionary<string, ScanCustomDef>();
			var keys = CategoryKeys(custom);
			int start = _category != null ? keys.IndexOf(_category) : -1;
			SnapCategory found = null;
			int index = NextMatching(keys.Count, start, direction, i => {
				var view = Build(keys[i], ScanTaxonomy.All, fromCursor: false, narrow: false);
				if (view == null) return null;
				if (!view.HasItems) return false;
				found = view;
				return true;
			}, out bool wrapped, out bool failed);
			if (failed) return Failed(answer);
			if (index < 0) return NoResults(answer);
			answer.Wrapped = wrapped;
			_category = keys[index];
			_sub = ScanTaxonomy.All;
			View = found;
			answer.Say(found.Label());
			return Land(answer, found.Subcategories[0].Items[0], 0, 0, cycle: true);
		}

		/// <summary>Shift+PageDown and Shift+PageUp: the next or previous
		/// subcategory that has anything, sorted from the cursor.</summary>
		public ScanAnswer CycleSubcategory(int direction) {
			var answer = new ScanAnswer();
			Begin();
			ResortFromCursor();
			if (_category == null) {
				if (EnsureCategory(answer) == null) return answer;
			}
			var view = Build(_category, ScanTaxonomy.All, fromCursor: false, narrow: false);
			if (view == null) return Failed(answer);
			if (!view.HasItems) return NoResults(answer);
			int start = Math.Max(0, view.IndexOfSub(_sub));
			int index = NextMatching(view.Subcategories.Count, start, direction,
				i => view.Subcategories[i].Items.Count > 0, out bool wrapped, out _);
			answer.Wrapped = wrapped;
			var sub = view.Subcategories[index];
			_sub = sub.Key;
			answer.Say(SubLabel(sub));
			return Land(answer, sub.Items[0], 0, 0, cycle: true);
		}

		/// <summary>PageDown and PageUp: the next or previous item, on its nearest instance.</summary>
		public ScanAnswer CycleItem(int direction) {
			var answer = new ScanAnswer();
			Begin();
			if (_category == null) {
				ResortFromCursor();
				if (EnsureCategory(answer) == null) return answer;
			}
			EnsureOrigin();
			var view = Build(_category, _sub, fromCursor: false, narrow: true);
			if (view == null) return Failed(answer);
			var sub = CurrentSub(view);
			if (sub == null || sub.Items.Count == 0) return NoResults(answer);
			int count = sub.Items.Count;
			int index = IndexOfItem(sub, _itemKey);
			bool wrapped = false;
			if (index >= 0) {
				index = Wrap(index, count, direction, ref wrapped);
			} else if (_itemKey != null) {
				// Gone: step from its place, to its neighbour in that direction.
				index = Wrap(Math.Min(_itemIndex, count) - (direction > 0 ? 1 : 0), count, direction, ref wrapped);
			} else {
				index = direction > 0 ? 0 : count - 1;
			}
			answer.Wrapped = wrapped;
			return Land(answer, sub.Items[index], index, 0, cycle: true);
		}

		/// <summary>Alt+PageDown and Alt+PageUp: the next or previous instance of the item.</summary>
		public ScanAnswer CycleInstance(int direction) {
			var answer = new ScanAnswer();
			Begin();
			if (_category == null) {
				ResortFromCursor();
				if (EnsureCategory(answer) == null) return answer;
			}
			EnsureOrigin();
			var view = Build(_category, _sub, fromCursor: false, narrow: true);
			if (view == null) return Failed(answer);
			var sub = CurrentSub(view);
			if (sub == null || sub.Items.Count == 0) return NoResults(answer);
			if (_itemKey == null) {
				int first = direction > 0 ? 0 : sub.Items.Count - 1;
				var firstItem = sub.Items[first];
				return Land(answer, firstItem, first, direction > 0 ? 0 : firstItem.Instances.Count - 1, cycle: true);
			}
			int itemIndex = IndexOfItem(sub, _itemKey);
			bool wrapped = false;
			if (itemIndex < 0) {
				// The item is gone: on to its neighbour's nearest, as the item key would.
				int next = Wrap(Math.Min(_itemIndex, sub.Items.Count) - (direction > 0 ? 1 : 0), sub.Items.Count, direction, ref wrapped);
				answer.Wrapped = wrapped;
				return Land(answer, sub.Items[next], next, 0, cycle: true);
			}
			var item = sub.Items[itemIndex];
			int count = item.Instances.Count;
			int index = IndexOfInstance(item);
			if (index >= 0)
				index = Wrap(index, count, direction, ref wrapped);
			else
				index = Wrap(Math.Min(_instanceIndex, count) - (direction > 0 ? 1 : 0), count, direction, ref wrapped);
			answer.Wrapped = wrapped;
			return Land(answer, item, itemIndex, index, cycle: true);
		}

		/// <summary>
		/// The entry the player is on, found again in the live game, at its place
		/// nearest the cursor: for Home and End. Refused with "gone" when it
		/// is no more, "no results" when the player is on nothing.
		/// </summary>
		public ScanAnswer Current() {
			var answer = new ScanAnswer();
			Begin();
			if (_category == null || _itemKey == null) return NoResults(answer);
			EnsureOrigin();
			var view = Build(_category, _sub, fromCursor: true, narrow: true);
			if (view == null) return Failed(answer);
			var sub = CurrentSub(view);
			int itemIndex = sub != null ? IndexOfItem(sub, _itemKey) : -1;
			if (itemIndex < 0) return Gone(answer);
			var item = sub.Items[itemIndex];
			int index = IndexOfInstance(item);
			if (index < 0) return Gone(answer);
			var entry = item.Instances[index].Entry;
			_itemIndex = itemIndex;
			_instanceIndex = index;
			_instanceKey = entry.Key;
			_instancePos = entry.Position;
			answer.Entry = entry;
			return answer;
		}

		/// <summary>Home: the entry to move the cursor to, at its place nearest the
		/// cursor. With the cursor already there, "here" and nothing to move.</summary>
		public ScanAnswer Teleport() {
			var answer = Current();
			if (answer.Entry == null || _host.Cursor != answer.Entry.Position) return answer;
			answer.Here = true;
			return answer.Say(Text(STRINGS.ONIACCESS.SCANNER.HERE));
		}

		/// <summary>End: distance and direction from the cursor, then the name,
		/// without moving the cursor. "here" on the entry's own place.</summary>
		public ScanAnswer Orient() {
			var answer = Current();
			if (answer.Entry == null) return answer;
			var cursor = _host.Cursor;
			string distance = cursor == answer.Entry.Position ? "" : _geometry.Direction(cursor, answer.Entry.Position);
			if (distance.Length == 0) distance = Text(STRINGS.ONIACCESS.SCANNER.HERE);
			return answer.Say(string.Format(Text(STRINGS.ONIACCESS.SCANNER.ORIENT), distance, answer.Entry.ItemName));
		}

		/// <summary>
		/// A search: every name that matches, from every category, as one category
		/// whose subcategories are the categories the matches came from. The query
		/// is said, then the first result. Nothing found leaves the player where
		/// they were. The search holds until a category key or another search.
		/// </summary>
		public ScanAnswer Search(string query) {
			var answer = new ScanAnswer();
			Begin();
			var savedOrigin = _origin;
			bool savedHas = _hasOrigin;
			_origin = _host.Cursor;
			_hasOrigin = true;
			var request = ScanRequest.Everything();
			request.Origin = _origin;
			request.Reference = Reference(fromCursor: false);
			var entries = Gather(request);
			if (entries == null) {
				_origin = savedOrigin;
				_hasOrigin = savedHas;
				return Failed(answer);
			}
			var view = ScanSnap.Search(_taxonomy, query, entries, _origin, _geometry);
			if (view == null) {
				_origin = savedOrigin;
				_hasOrigin = savedHas;
				return answer.Refuse(string.Format(Text(STRINGS.ONIACCESS.SEARCH.NO_MATCH), query));
			}
			if (_query == null) _preSearchCategory = _category;
			_query = query;
			RememberParts(view);
			_narrowFor = ScanSnap.SearchKey;
			_category = ScanSnap.SearchKey;
			_sub = ScanTaxonomy.All;
			_autoMovedTo = null;
			View = view;
			answer.Say(query);
			return Land(answer, view.Subcategories[0].Items[0], 0, 0, cycle: false);
		}
	}
}
