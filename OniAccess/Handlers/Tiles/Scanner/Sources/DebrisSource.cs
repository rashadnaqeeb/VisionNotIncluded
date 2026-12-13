using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Util;
using OniAccess.Handlers.Tiles.Scanner.Core;
using static OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy;

namespace OniAccess.Handlers.Tiles.Scanner.Sources {
	/// <summary>
	/// Debris: loose things on the ground, from the game's list of pickupables,
	/// leaving out what is in storage, duplicants, critters, robots, geyser parts
	/// and plants still in a planter. Grouped by the game's name; spoken with the
	/// mod's "Loose" and "Bottled".
	///
	/// A packed map has hundreds of thousands of these and every key reads them
	/// all, so each is read through what the game already holds on the
	/// pickupable (its prefab id, its selectable, the cell the game keeps it at)
	/// and nothing is looked up on the object again.
	/// </summary>
	internal sealed class DebrisSource: SourceBase {
		private const string Kind = "debris";
		private readonly HashSet<KPrefabID> _planted = new HashSet<KPrefabID>();
		private readonly DebrisRouter.Memo _kinds = new DebrisRouter.Memo();

		public override string Name => "debris";

		public override bool Produces(string category) => category == Categories.Debris;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			const string debris = Categories.Debris;
			int worldId = TileScan.WorldId;
			bool materials = request.Wants(debris, Subcategories.Materials);
			bool food = request.Wants(debris, Subcategories.Food);
			bool items = request.Wants(debris, Subcategories.Items);
			bool bottles = request.Wants(debris, Subcategories.Bottles);

			// Plants in a planter are pickupables too. There are few: found once
			// here, not asked of every loose thing.
			_planted.Clear();
			foreach (var plant in Components.Uprootables.Items)
				if (plant.GetPlanterStorage != null) _planted.Add(plant.GetComponent<KPrefabID>());

			// Every pickupable of the game: those of other worlds fail the test of the cell.
			_kinds.Clear();
			var pickupables = Components.Pickupables.Items;
			for (int i = 0; i < pickupables.Count; i++) {
				var pickupable = pickupables[i];
				if (pickupable.storage != null) continue;
				var prefab = pickupable.KPrefabID;
				if (prefab == null) continue;
				string subcategory = DebrisRouter.Route(_kinds.Kinds(prefab));
				if (subcategory == null) continue;
				if (_planted.Count > 0 && _planted.Contains(prefab)) continue;
				bool wanted = ReferenceEquals(subcategory, Subcategories.Materials) ? materials
					: ReferenceEquals(subcategory, Subcategories.Food) ? food
					: ReferenceEquals(subcategory, Subcategories.Items) ? items
					: bottles;
				if (!wanted) continue;
				int cell = TileScan.CellOf(pickupable);
				if (!TileScan.Seen(cell, worldId)) continue;
				// Its name is its selectable's, which the game holds on the
				// clearable it gives every pickupable.
				var entry = Entry(debris, subcategory, pickupable.Clearable.selectable.GetName(),
					new ScanKey(Kind, pickupable.GetInstanceID())).At(TileScan.Pos(cell));
				entry.Data = pickupable;
				into.Add(entry);
			}
			_planted.Clear();
		}

		public override string FormatName(ScanEntry entry) => DebrisNameHelper.GetDisplayName(((Pickupable)entry.Data).gameObject);
	}
}
