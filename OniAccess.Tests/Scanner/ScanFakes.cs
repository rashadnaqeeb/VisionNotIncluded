using System;
using System.Collections.Generic;
using OniAccess.Handlers.Tiles.Scanner;
using OniAccess.Handlers.Tiles.Scanner.Core;

namespace OniAccess.Tests.Scanner {
	/// <summary>A map with no game: places are points, distance is in steps, and
	/// a direction is spoken as "dx dy".</summary>
	internal sealed class FakeGeometry: IScanGeometry {
		public int Distance(ScanPos from, ScanPos to) => Math.Abs(to.X - from.X) + Math.Abs(to.Y - from.Y);
		public string Direction(ScanPos from, ScanPos to) => (to.X - from.X) + " " + (to.Y - from.Y);
	}

	/// <summary>A cursor, a setting and a record of what the navigator asked for.</summary>
	internal sealed class FakeHost: IScanHost {
		public ScanPos Cursor { get; set; }
		public int MapId { get; set; }
		public bool AutoMove { get; set; }
		public readonly List<ScanCustomDef> Custom = new List<ScanCustomDef>();
		public readonly List<ScanPos> Moves = new List<ScanPos>();
		public readonly List<(ScanPos From, ScanPos To)> Landings = new List<(ScanPos, ScanPos)>();
		public readonly List<string> Errors = new List<string>();

		public IReadOnlyList<ScanCustomDef> CustomCategories() => Custom;

		public void MoveTo(ScanPos position) {
			Moves.Add(position);
			Cursor = position;
		}

		public void Landed(ScanPos reference, ScanPos position) => Landings.Add((reference, position));
		public void Error(string message) => Errors.Add(message);
	}

	/// <summary>A source of things the test lists, for the categories it names;
	/// counts its scans, and can be made to throw.</summary>
	internal sealed class FakeSource: IScanSource {
		private readonly HashSet<string> _categories;
		public readonly List<Thing> Things = new List<Thing>();
		public int Scans;
		public bool Throws;

		public sealed class Thing {
			public string Category, Subcategory, Name, Key;
			public ScanPos Position;
			// Places a cluster covers, for finding it again when its key changed.
			public List<ScanPos> Covers = new List<ScanPos>();
			public int Count = 1;
		}

		public FakeSource(params string[] categories) {
			_categories = new HashSet<string>(categories);
		}

		public string Name => "fake";

		public bool Produces(string category) => _categories.Contains(category);

		public Thing Add(string category, string subcategory, string name, int x, int y, string key = null) {
			var thing = new Thing { Category = category, Subcategory = subcategory, Name = name, Key = key ?? name + "@" + x + "," + y, Position = new ScanPos(x, y) };
			thing.Covers.Add(thing.Position);
			Things.Add(thing);
			return thing;
		}

		public void Scan(ScanRequest request, List<ScanEntry> into) {
			Scans++;
			if (Throws) throw new InvalidOperationException("broken");
			foreach (var thing in Things) {
				if (!request.Wants(thing.Category, thing.Subcategory)) continue;
				into.Add(new ScanEntry {
					Source = this, Category = thing.Category, Subcategory = thing.Subcategory,
					ItemName = thing.Name, Key = thing.Key, Count = thing.Count, Data = thing,
				}.At(thing.Position));
			}
		}

		public string FormatName(ScanEntry entry) => AnnouncementFormatter.WithCount(entry.Count, entry.ItemName);
		public string FormatDetail(ScanEntry entry) => null;
		public bool Covers(ScanEntry entry, ScanPos position) => ((Thing)entry.Data).Covers.Contains(position);
	}

	internal static class ScanFixture {
		public static ScanNav Nav(FakeHost host, params IScanSource[] sources) {
			var nav = new ScanNav(ScannerTaxonomy.Build(), new FakeGeometry(), host);
			foreach (var source in sources) nav.AddSource(source);
			return nav;
		}
	}
}
