using System.Collections.Generic;

namespace OniAccess.GameHelpers {
	/// <summary>
	/// Cells as the player hears them: coordinates relative to an origin, which
	/// is the cell below the bottom-left of the Printing Pod on a colony world,
	/// and the cell below the Rocket Control Station inside a rocket. A world
	/// with neither uses its centre.
	///
	/// The origin is looked up from the live game every time: a world that gets
	/// its Pod or Station later moves its origin there, and nothing has to be
	/// cleared when the player switches worlds.
	/// </summary>
	public static class GridCoordinates {
		/// <summary>The coordinates of a cell, relative to the active world's origin.</summary>
		public static string Format(int cell) => Format(Grid.CellColumn(cell), Grid.CellRow(cell));

		/// <summary>The coordinates of a grid position, relative to the active world's origin.</summary>
		public static string Format(int worldX, int worldY) {
			int origin = OriginCell();
			return string.Format(STRINGS.ONIACCESS.TILE_CURSOR.COORDS,
				worldX - Grid.CellColumn(origin), worldY - Grid.CellRow(origin));
		}

		/// <summary>The active world's origin cell.</summary>
		public static int OriginCell() => OriginCell(ClusterManager.Instance.activeWorld);

		/// <summary>A world's origin cell.</summary>
		public static int OriginCell(WorldContainer world) {
			int cell = world.IsModuleInterior
				? CellBelowFirst(Components.RocketControlStations, world)
				: CellBelowFirst(Components.Telepads, world);
			return cell != Grid.InvalidCell ? cell : WorldCentre(world);
		}

		private static int CellBelowFirst<T>(Components.Cmps<T> components, WorldContainer world) where T : KMonoBehaviour {
			var found = Scratch<T>.List;
			found.Clear();
			components.GetWorldItems(found, world.id);
			if (found.Count == 0) return Grid.InvalidCell;
			int bottomLeft = Grid.PosToCell(found[0].transform.GetPosition());
			found.Clear();
			int below = Grid.CellBelow(bottomLeft);
			return Grid.IsValidCell(below) ? below : bottomLeft;
		}

		// The lookup runs with every spoken coordinate: one list per component
		// type, emptied after use, in place of a new list each time.
		private static class Scratch<T> {
			public static readonly List<T> List = new List<T>();
		}

		private static int WorldCentre(WorldContainer world) {
			int x = (int)((world.minimumBounds.x + world.maximumBounds.x) / 2f);
			int y = (int)((world.minimumBounds.y + world.maximumBounds.y) / 2f);
			return Grid.XYToCell(x, y);
		}
	}
}
