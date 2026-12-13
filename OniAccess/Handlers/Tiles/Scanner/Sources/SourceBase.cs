using System.Collections.Generic;
using OniAccess.Handlers.Tiles.Scanner.Core;
using UnityEngine;

namespace OniAccess.Handlers.Tiles.Scanner.Sources {
	/// <summary>What every source shares: its entries, taken from a pool it
	/// empties at the start of each scan, names with their count, no detail, and
	/// nothing covered unless it says otherwise.</summary>
	internal abstract class SourceBase: IScanSource {
		private readonly ScanEntryPool _pool = new ScanEntryPool();

		public abstract string Name { get; }
		public abstract bool Produces(string category);

		public void Scan(ScanRequest request, List<ScanEntry> into) {
			_pool.Reset();
			try {
				Find(request, into);
			} finally {
				_pool.Trim();
			}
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
