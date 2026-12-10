using System.Collections.Generic;

namespace OniAccess.GameHelpers {
	/// <summary>
	/// Germs counted by type: the types in the order they were first met, each
	/// with its total. A type is an index into <c>Db.Get().Diseases</c>.
	/// </summary>
	public sealed class GermTally {
		private readonly List<byte> _types = new List<byte>();
		private readonly List<int> _counts = new List<int>();

		/// <summary>How many germ types were found.</summary>
		public int TypeCount => _types.Count;

		/// <summary>One bit per germ type found, bit n for disease index n. The
		/// game has a handful of diseases, far fewer than the 32 an int holds.</summary>
		public int TypeMask { get; private set; }

		public byte TypeAt(int i) => _types[i];

		public int CountAt(int i) => _counts[i];

		public void Clear() {
			_types.Clear();
			_counts.Clear();
			TypeMask = 0;
		}

		// The game marks "no germs" with the index 255, and leaves the count
		// of such an entry at whatever it was.
		internal void Add(byte type, int count) {
			if (type == byte.MaxValue || count <= 0) return;
			TypeMask |= 1 << type;
			int at = _types.IndexOf(type);
			if (at >= 0) {
				_counts[at] += count;
			} else {
				_types.Add(type);
				_counts.Add(count);
			}
		}
	}

	/// <summary>
	/// The one place that knows where germs sit on a cell. The disease readout,
	/// the disease skip rule and the area scanner all count from here.
	///
	/// The sources: the cell's surface, the Building and FoundationTile objects,
	/// what those two store, every item lying on the cell, the contents of the
	/// liquid and gas pipes, and the item on the conveyor rail.
	/// </summary>
	public static class GermSources {
		/// <summary>Add the germs of every source on a cell to
		/// <paramref name="into"/>. The caller clears the tally.</summary>
		public static void Collect(int cell, GermTally into) => Collect(cell, into, null);

		/// <summary>
		/// As <see cref="Collect(int, GermTally)"/>, leaving out the building,
		/// tile and items for which <paramref name="leaveOut"/> answers true
		/// (objects another reader has already spoken for). What a left-out
		/// building stores is still counted. Answers whether anything was left out.
		/// </summary>
		public static bool Collect(int cell, GermTally into, System.Func<UnityEngine.GameObject, bool> leaveOut) {
			bool leftOut = false;
			into.Add(Grid.DiseaseIdx[cell], Grid.DiseaseCount[cell]);

			var building = Grid.Objects[cell, (int)ObjectLayer.Building];
			var foundation = Grid.Objects[cell, (int)ObjectLayer.FoundationTile];
			if (Skip(building, leaveOut)) leftOut = true;
			else AddObject(building, into);
			if (Skip(foundation, leaveOut)) leftOut = true;
			else AddObject(foundation, into);
			AddStored(building, into);
			AddStored(foundation, into);

			var head = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (head != null) {
				for (var item = head.GetComponent<Pickupable>().objectLayerListItem; item != null; item = item.nextItem) {
					if (Skip(item.gameObject, leaveOut)) leftOut = true;
					else Add(item.pickupable.PrimaryElement, into);
				}
			}

			AddPipe(UtilityNetworks.Liquid, cell, into);
			AddPipe(UtilityNetworks.Gas, cell, into);

			// A rail's contents are a handle to the item riding it; the handle
			// is invalid on a cell with no rail or an empty one.
			var rail = UtilityNetworks.Conveyor.SolidFlow;
			var riding = rail.GetPickupable(rail.GetContents(cell).pickupableHandle);
			if (riding != null) Add(riding.PrimaryElement, into);
			return leftOut;
		}

		private static bool Skip(UnityEngine.GameObject go, System.Func<UnityEngine.GameObject, bool> leaveOut) =>
			leaveOut != null && go != null && leaveOut(go);

		// Not everything on the two layers has a primary element of its own.
		private static void AddObject(UnityEngine.GameObject go, GermTally into) {
			if (go == null) return;
			var element = go.GetComponent<PrimaryElement>();
			if (element != null) Add(element, into);
		}

		private static void AddStored(UnityEngine.GameObject go, GermTally into) {
			if (go == null) return;
			var storage = go.GetComponent<Storage>();
			if (storage == null) return;
			var items = storage.items;
			for (int i = 0; i < items.Count; i++) {
				// The game's own storage code skips null entries in this list.
				if (items[i] != null) Add(items[i].GetComponent<PrimaryElement>(), into);
			}
		}

		// A cell with no pipe has empty contents, which carry no germs.
		private static void AddPipe(UtilityType network, int cell, GermTally into) {
			var contents = network.FluidFlow.GetContents(cell);
			into.Add(contents.diseaseIdx, contents.diseaseCount);
		}

		private static void Add(PrimaryElement element, GermTally into) => into.Add(element.DiseaseIdx, element.DiseaseCount);
	}
}
