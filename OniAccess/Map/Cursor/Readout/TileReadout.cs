using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Util;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The one composer of the tile readout. For a cell it takes the sections of
	/// the active overlay's profile, changes them by the active tool's profile,
	/// runs each section that is visible on the cell, and joins what they say
	/// with ", ".
	///
	/// The fog rule lives here: on an unrevealed cell only sections that declare
	/// <see cref="SectionVisibility.Always"/> run, after the word "unexplored".
	///
	/// Nothing is kept between readouts except what was last spoken of the room
	/// and the biome, which exist to say a name once when the cursor crosses
	/// into it.
	/// </summary>
	public static class TileReadout {
		private const string Separator = ", ";

		// One readout's scratch, reused: the cursor reads a cell on every move.
		private static readonly CellContext _context = new CellContext();
		private static readonly List<string> _tokens = new List<string>();
		private static readonly List<ICellSection> _sections = new List<ICellSection>();
		private static readonly HashSet<string> _sectionErrors = new HashSet<string>();

		private static string _lastRoomName;
		private static string _lastBiomeName;

		/// <summary>
		/// What the cursor says on arriving at a cell: the cell's content under
		/// the active overlay and tool (or the area summary of the big cursor),
		/// with the room name in the Rooms overlay, the biome name when
		/// <paramref name="announceBiome"/> and the cursor crossed into another
		/// biome, the coordinates and the pending rectangle's size as the
		/// settings say.
		/// </summary>
		public static string OnArrival(int cell, bool announceBiome) {
			var overlay = UtilityNetworks.ActiveOverlay;
			string content = null;
			if (CursorSize.IsArea) content = AreaReadout.Read(cell, overlay);
			if (content == null) {
				content = Content(cell, overlay);
				if (Fog.IsRevealed(cell)) {
					if (overlay == OverlayModes.Rooms.ID) content = WithRoomName(content, cell);
					if (announceBiome) content = WithBiomeName(content, cell);
				}
			}
			if (!announceBiome) TrackBiome(cell);
			return WithRectangleSize(WithCoordinates(content, cell), cell);
		}

		/// <summary>The cell's content under the active overlay and tool, and
		/// nothing around it. Never null: an unrevealed cell is "unexplored", and
		/// a cell no section has anything to say about reads its element.</summary>
		public static string Content(int cell) => Content(cell, UtilityNetworks.ActiveOverlay);

		private static string Content(int cell, HashedString overlay) {
			_sections.Clear();
			var profile = OverlayProfiles.For(overlay);
			var tool = ToolProfiles.Active();
			if (tool == null) {
				_sections.AddRange(profile.Sections);
			} else if (tool.Mode == ToolProfileMode.Replace) {
				_sections.AddRange(tool.Sections);
			} else if (tool.Mode == ToolProfileMode.Prepend) {
				_sections.AddRange(tool.Sections);
				_sections.AddRange(profile.Sections);
			} else {
				_sections.AddRange(profile.Sections);
				_sections.AddRange(tool.Sections);
			}

			bool revealed = Fog.IsRevealed(cell);
			string content = Compose(cell, overlay, _sections);
			if (!revealed) {
				string unexplored = STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED;
				return content == null ? unexplored : unexplored + Separator + content;
			}
			if (content != null) return content;
			var element = Grid.Element[cell];
			return element.IsVacuum
				? element.name
				: string.Format(STRINGS.ONIACCESS.GLANCE.ELEMENT_MASS, element.name, ElementFormat.FormatGlanceMass(Grid.Mass[cell]));
		}

		/// <summary>
		/// Run sections for a cell under an overlay and join what they say. Null
		/// when none of them says anything. A section that is not visible on the
		/// cell is left out. A section that throws is reported as an error and
		/// the others still speak.
		/// </summary>
		public static string Compose(int cell, HashedString overlay, IReadOnlyList<ICellSection> sections) {
			bool revealed = Fog.IsRevealed(cell);
			_context.Begin(cell, overlay);
			_tokens.Clear();
			for (int i = 0; i < sections.Count; i++) {
				var section = sections[i];
				if (!revealed && section.Visibility != SectionVisibility.Always) continue;
				int before = _tokens.Count;
				try {
					section.Read(cell, _context, _tokens);
				} catch (Exception e) {
					// The player has lost this part of the readout. Once per
					// distinct fault: the cursor reads a cell on every move.
					_tokens.RemoveRange(before, _tokens.Count - before);
					string fault = section.GetType().Name + ": " + e.GetType().Name + ": " + e.Message;
					if (_sectionErrors.Count < 64 && _sectionErrors.Add(fault))
						Log.Error("TileReadout: " + section.GetType().Name + " threw: " + e);
				}
			}
			_tokens.RemoveAll(string.IsNullOrEmpty);
			return _tokens.Count == 0 ? null : string.Join(Separator, _tokens);
		}

		/// <summary>The content with the cell's coordinates, where the
		/// coordinate setting puts them.</summary>
		public static string WithCoordinates(string content, int cell) {
			switch (CursorSettings.CoordinateMode) {
				case ReadoutPlacement.Append: return content + Separator + GridCoordinates.Format(cell);
				case ReadoutPlacement.Prepend: return GridCoordinates.Format(cell) + Separator + content;
				default: return content;
			}
		}

		// While a rectangle is being dragged out, its size from the pending
		// corner to the cell. It sits outside the coordinates, so prepend
		// speaks it first of all.
		private static string WithRectangleSize(string content, int cell) {
			var mode = CursorSettings.RectSizeMode;
			if (mode == ReadoutPlacement.Off) return content;
			int corner = PendingRectangle.FirstCorner();
			if (corner == Grid.InvalidCell) return content;
			string size = RectangleGeometry.FormatDimensions(corner, cell);
			return mode == ReadoutPlacement.Prepend ? size + Separator + content : content + Separator + size;
		}

		// The room's type, or "no room", said only when it differs from the last one said.
		private static string WithRoomName(string content, int cell) {
			var cavity = Game.Instance.roomProber.GetCavityForCell(cell);
			string room = cavity != null && cavity.room != null
				? cavity.room.roomType.Name
				: (string)STRINGS.ONIACCESS.TILE_CURSOR.NO_ROOM;
			if (room == _lastRoomName) return content;
			_lastRoomName = room;
			return room + Separator + content;
		}

		private static string WithBiomeName(string content, int cell) {
			string biome = BiomeNameResolver.AtCell(cell);
			if (biome == null || biome == _lastBiomeName) return content;
			_lastBiomeName = biome;
			return CursorSettings.AnnounceBiomeChanges ? biome + Separator + content : content;
		}

		/// <summary>Take the cell's biome as the one last said, without saying it:
		/// after a jump, a camera follow and a world switch.</summary>
		internal static void TrackBiome(int cell) {
			string biome = BiomeNameResolver.AtCell(cell);
			if (biome != null) _lastBiomeName = biome;
		}

		/// <summary>The next readout in the Rooms overlay says the room again
		/// (the overlay changed, or the world).</summary>
		internal static void ForgetRoom() => _lastRoomName = null;

		internal static void ForgetBiome() => _lastBiomeName = null;

		internal static void Reset() {
			_lastRoomName = null;
			_lastBiomeName = null;
			_sectionErrors.Clear();
			_sections.Clear();
			_tokens.Clear();
		}
	}
}
