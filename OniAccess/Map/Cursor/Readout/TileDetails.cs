using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Speech;
using UnityEngine;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The key that reads the environment of the cursor's cell, whatever the
	/// overlay: temperature, room, germs, radiation, light, decor and biome.
	/// What tells the player nothing is left out: the room of a cell in no
	/// room or in one with no type, germs on a clean cell, radiation and light
	/// at zero. An unrevealed cell says only that it is unexplored.
	/// </summary>
	public static class TileDetails {
		private static readonly ICellSection _room = new RoomSection();
		private static readonly ICellSection _biome = new BiomeSection();

		// One key press's scratch.
		private static readonly List<ICellSection> _sections = new List<ICellSection>();
		private static readonly GermTally _germs = new GermTally();

		internal static void RegisterInput() {
			// Bare A is the game's camera pan left, which the mod blocks everywhere.
			InputManager.Register("map.tile_details", () => STRINGS.ONIACCESS.HELP.READ_TILE_DETAILS, MapInput.Category, Speak)
				.AddBinding(KeyCode.A);
		}

		private static void Speak() {
			int cell = TileCursor.Cell;
			string details = Fog.IsRevealed(cell) ? Read(cell) : (string)STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED;
			Tts.Speak(TileReadout.WithCoordinates(details, cell), SpeechKind.KeyAnswer);
		}

		// Decor always speaks, so a revealed cell always has details.
		private static string Read(int cell) {
			_sections.Clear();
			_sections.Add(Sections.Temperature);
			_sections.Add(_room);
			_germs.Clear();
			GermSources.Collect(cell, _germs);
			if (_germs.TypeCount > 0) _sections.Add(Sections.Disease);
			if (Grid.Radiation[cell] > 0f) _sections.Add(Sections.Radiation);
			if (Grid.LightIntensity[cell] > 0) _sections.Add(Sections.Light);
			_sections.Add(Sections.Decor);
			_sections.Add(_biome);
			return TileReadout.Compose(cell, UtilityNetworks.ActiveOverlay, _sections);
		}

		// The type of the room the cell is in. A cell in no room, or in a room
		// that is none of the game's types, says nothing.
		private sealed class RoomSection: CellSection {
			public override void Read(int cell, CellContext ctx, List<string> into) {
				var cavity = Game.Instance.roomProber.GetCavityForCell(cell);
				if (cavity == null || cavity.room == null) return;
				var type = cavity.room.roomType;
				if (type != Db.Get().RoomTypes.Neutral) into.Add(type.Name);
			}
		}

		// The game's own name for the biome ("Sandstone Biome"); where the game
		// has none, the short name made from the zone type.
		private sealed class BiomeSection: CellSection {
			public override void Read(int cell, CellContext ctx, List<string> into) {
				// The world's zone data does not exist yet early in a load.
				var zones = World.Instance.zoneRenderData;
				if (zones == null) return;
				var zone = zones.GetSubWorldZoneType(cell);
				into.Add(BiomeNameResolver.GetGameName(zone) ?? BiomeNameResolver.GetName(zone));
			}
		}
	}
}
