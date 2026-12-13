using System.Collections.Generic;
using System.Runtime.CompilerServices;
using OniAccess.Handlers.Tiles.Scanner.Core;
using static OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy;

namespace OniAccess.Handlers.Tiles.Scanner.Sources {
	/// <summary>
	/// Zones > Rooms: the game's rooms, named by their type, except Miscellaneous
	/// ones. The scanner points at the room's cell nearest the cursor. A room can
	/// stay in the game's list while its cavity is being rebuilt, so the cavity is
	/// checked before its cells are read.
	/// </summary>
	internal sealed class RoomSource: SourceBase {
		public override string Name => "rooms";

		public override bool Produces(string category) => category == Categories.Zones;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			if (!request.Wants(Categories.Zones, Subcategories.Rooms)) return;
			int worldId = TileScan.WorldId;
			var neutral = Db.Get().RoomTypes.Neutral;
			foreach (var room in Game.Instance.roomProber.rooms) {
				var cells = room.cavity?.cells;
				if (cells == null || cells.Count == 0) continue;
				if (room.roomType == neutral) continue;
				if (!TileScan.Seen(cells[0], worldId)) continue;
				var nearest = new NearestCells(request);
				for (int i = 0; i < cells.Count; i++) nearest.Offer(cells[i]);
				var entry = Entry(Categories.Zones, Subcategories.Rooms,
					room.roomType.Name, new ScanKey("room", RuntimeHelpers.GetHashCode(room)));
				nearest.Apply(entry);
				entry.Data = room;
				into.Add(entry);
			}
		}

		public override string FormatName(ScanEntry entry) => entry.ItemName;

		public override bool Covers(ScanEntry entry, ScanPos position) {
			var cells = ((Room)entry.Data).cavity?.cells;
			return cells != null && cells.Contains(TileScan.Cell(position));
		}
	}
}
