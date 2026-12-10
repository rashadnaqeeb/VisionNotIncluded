using System.Collections.Generic;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Area scan for the Rooms overlay: each distinct room once, by type, with
	/// rooms of no type counted together as uncategorized.
	/// </summary>
	internal static class RoomsAreaScanner {
		internal static string Scan(CursorArea area) {
			var tokens = new List<string>();
			AreaScanUtil.AddUnexploredToken(tokens, area);

			var roomNames = new Dictionary<string, int>();
			int uncategorized = 0;
			var seenCavities = new HashSet<CavityInfo>();

			var cells = area.Cells;
			for (int i = 0; i < cells.Count; i++) {
				var cavity = Game.Instance.roomProber.GetCavityForCell(cells[i]);
				if (cavity == null) continue;
				if (!seenCavities.Add(cavity)) continue;

				if (cavity.room == null
					|| cavity.room.roomType == Db.Get().RoomTypes.Neutral) {
					uncategorized++;
				} else {
					string name = cavity.room.roomType.Name;
					if (roomNames.ContainsKey(name))
						roomNames[name]++;
					else
						roomNames[name] = 1;
				}
			}

			var parts = new List<string>();
			foreach (var kv in roomNames) {
				if (kv.Value > 1)
					parts.Add(string.Format(STRINGS.ONIACCESS.BIG_CURSOR.ROOM_COUNT, kv.Value, kv.Key));
				else
					parts.Add(kv.Key);
			}
			if (uncategorized > 0)
				parts.Add(string.Format(
					STRINGS.ONIACCESS.BIG_CURSOR.UNCATEGORIZED_ROOMS,
					uncategorized));

			if (parts.Count == 0) {
				tokens.Add(STRINGS.ONIACCESS.BIG_CURSOR.NO_ROOMS);
			} else {
				tokens.Add(string.Join(", ", parts));
			}

			return string.Join(", ", tokens);
		}
	}
}
