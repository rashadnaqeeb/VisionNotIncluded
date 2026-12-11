using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Cursor.Tooltip {
	/// <summary>Which of the hover card's blocks the I key reads, and without
	/// the name the player has heard already.</summary>
	internal static class TooltipSummary {
		/// <summary>
		/// The most relevant tooltip block for a quick summary, or null when
		/// no tooltip is captured. Priority: overlay-specific block, then
		/// conduit block (in utility overlays), then building, then first block.
		///
		/// Also reports which entity at the cell the returned block describes.
		/// Only the building branch names one; every other branch hands back
		/// an overlay, conduit, or fallback block, and sets describedEntity to
		/// null. Callers that want to extend a building's own readout must
		/// check this rather than assume the summary is about the building
		/// they care about, since in most overlays it is not.
		///
		/// The caller answers for the fog: the cell's objects are read here.
		/// </summary>
		internal static string Read(
				int cell, out GameObject describedEntity) {
			describedEntity = null;
			var lines = TooltipCapture.GetTooltipLines();
			if (lines == null || lines.Count == 0) return null;

			var entities = GetNonBackwallEntities(cell);
			var backwall = GetBackwall(cell);
			if (backwall != null && entities.Count > 0)
				entities.Add(new Entity(backwall.GetProperName(), backwall));

			// Overlay blocks are drawn first. If the active overlay produced
			// one, lines[0] is the overlay block. Guard against false
			// positives by checking lines[0] doesn't start with a building
			// name (overlay titles like "Decor" never match building names).
			if (HasOverlayTooltipBlock(cell)
				&& MatchEntity(lines[0], entities) == null)
				return lines[0];

			// In utility overlays, conduit status (circuit load, pipe
			// contents) is more relevant than the building block. Find
			// the conduit block first and strip its name prefix.
			string conduitResult = FindConduitBlock(lines, cell);
			if (conduitResult != null) return conduitResult;

			if (entities.Count > 0) {
				for (int i = 0; i < lines.Count; i++) {
					var match = MatchEntity(lines[i], entities);
					if (match != null) {
						describedEntity = match;
						return StripEntityPrefix(lines[i], cell)
							?? lines[i];
					}
				}
			}

			// Outside utility overlays, skip conduit/wire blocks that the
			// movement cursor doesn't mention: hearing them is disorienting.
			if (LineOverlayNetwork() == null) {
				var conduitNames = GetAllConduitNames(cell);
				if (conduitNames.Count > 0) {
					for (int i = 0; i < lines.Count; i++) {
						if (!MatchesAnyName(lines[i], conduitNames))
							return lines[i];
					}
				}
			}

			return lines[0];
		}

		/// <summary>
		/// In utility overlays, find the tooltip block for the conduit
		/// at this cell and return it with the name stripped. Returns
		/// null when not in a utility overlay or no conduit block found.
		/// </summary>
		private static string FindConduitBlock(IReadOnlyList<string> lines, int cell) {
			var network = LineOverlayNetwork();
			if (network == null) return null;

			var names = new List<string>(2);
			foreach (int layer in network.Layers)
				AddBuildingName(cell, layer, names);
			if (names.Count == 0) return null;

			for (int i = 0; i < lines.Count; i++) {
				if (!MatchesAnyName(lines[i], names)) continue;
				return StripFirstSegment(lines[i]) ?? lines[i];
			}
			return null;
		}

		/// <summary>
		/// Strip the first comma-separated segment (entity name line)
		/// from a tooltip block. Returns null if there is no separator
		/// or stripping would leave only whitespace.
		/// </summary>
		private static string StripFirstSegment(string block) {
			int sep = block.IndexOf(", ", System.StringComparison.Ordinal);
			if (sep < 0) return null;
			string remainder = block.Substring(sep + 2);
			return string.IsNullOrWhiteSpace(remainder) ? null : remainder;
		}

		/// <summary>
		/// Like StripFirstSegment but requires at least two segments
		/// after the name before stripping. A building with only one
		/// extra line (typically just temperature) keeps its name:
		/// hearing bare temperature with no context is disorienting.
		/// </summary>
		private static string StripFirstSegmentIfMultiple(string block) {
			int first = block.IndexOf(", ", System.StringComparison.Ordinal);
			if (first < 0) return null;
			int second = block.IndexOf(", ", first + 2,
				System.StringComparison.Ordinal);
			if (second < 0) return null;
			string remainder = block.Substring(first + 2);
			return string.IsNullOrWhiteSpace(remainder) ? null : remainder;
		}

		/// <summary>
		/// Strip the building identity (name and material) from a
		/// tooltip block. In the None overlay, requires multiple
		/// status lines after the name before stripping so a building
		/// with only temperature keeps its name. Other overlays strip
		/// temperature, so a single remaining line is still worth
		/// reading without the name prefix. Returns null when the
		/// block doesn't match any entity name at the cell, or when
		/// stripping would leave insufficient content.
		/// </summary>
		private static string StripEntityPrefix(string block, int cell) {
			var names = new List<string>(4);
			AddBuildingName(cell, (int)ObjectLayer.Building, names);
			AddBuildingName(cell, (int)ObjectLayer.FoundationTile, names);

			var network = LineOverlayNetwork();
			if (network != null) {
				foreach (int layer in network.Layers)
					AddBuildingName(cell, layer, names);
			}

			if (names.Count == 0) return null;
			if (!MatchesAnyName(block, names)) return null;

			bool isNoneOverlay = UtilityNetworks.ActiveOverlay == OverlayModes.None.ID;
			return isNoneOverlay
				? StripFirstSegmentIfMultiple(block)
				: StripFirstSegment(block);
		}

		/// <summary>
		/// The network of the active overlay when that overlay's answer is the
		/// line at the cell: Power, Plumbing, Ventilation and Conveyor. Null in
		/// every other overlay, Automation included, which draws a block of its
		/// own (see <see cref="HasOverlayTooltipBlock"/>).
		/// </summary>
		private static UtilityType LineOverlayNetwork() {
			var network = UtilityNetworks.Active;
			return network == UtilityNetworks.Automation ? null : network;
		}

		/// <summary>The names of every wire, pipe, rail, automation wire and
		/// bridge end at the cell.</summary>
		private static List<string> GetAllConduitNames(int cell) {
			var names = new List<string>(4);
			foreach (var network in UtilityNetworks.WithOverlay)
				foreach (int layer in network.Layers)
					AddBuildingName(cell, layer, names);
			return names;
		}

		/// <summary>
		/// Whether the active overlay draws its own tooltip block before
		/// the entity loop in SelectToolHoverTextCard.UpdateHoverElements.
		/// </summary>
		private static bool HasOverlayTooltipBlock(int cell) {
			var mode = UtilityNetworks.ActiveOverlay;

			if (mode == OverlayModes.Decor.ID) return true;
			if (mode == OverlayModes.Light.ID) return true;
			if (mode == OverlayModes.Radiation.ID) return true;
			if (mode == OverlayModes.Logic.ID) return true;
			if (mode == OverlayModes.Rooms.ID)
				return Game.Instance.roomProber.GetCavityForCell(cell) != null;
			if (mode == OverlayModes.Temperature.ID
				&& Game.Instance.temperatureOverlayMode
					== Game.TemperatureOverlayModes.HeatFlow
				&& !Grid.Solid[cell])
				return true;
			return false;
		}

		/// <summary>A named thing at a cell, paired with the object it is.</summary>
		private struct Entity {
			internal readonly string Name;
			internal readonly GameObject Go;

			internal Entity(string name, GameObject go) {
				Name = name;
				Go = go;
			}
		}

		private static List<Entity> GetNonBackwallEntities(int cell) {
			var entities = new List<Entity>(2);
			AddEntity(cell, (int)ObjectLayer.Building, entities);
			AddEntity(cell, (int)ObjectLayer.FoundationTile, entities);
			return entities;
		}

		private static void AddEntity(
				int cell, int layer, List<Entity> entities) {
			var go = Grid.Objects[cell, layer];
			if (go == null) return;
			string name = go.GetProperName();
			if (!string.IsNullOrEmpty(name))
				entities.Add(new Entity(name, go));
		}

		private static GameObject GetBackwall(int cell) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Backwall];
			if (go == null) return null;
			return string.IsNullOrEmpty(go.GetProperName()) ? null : go;
		}

		/// <summary>
		/// The entity whose name this tooltip block starts with, or null
		/// when the block belongs to none of them.
		/// </summary>
		private static GameObject MatchEntity(
				string line, List<Entity> entities) {
			for (int i = 0; i < entities.Count; i++) {
				if (line.StartsWith(entities[i].Name,
						System.StringComparison.OrdinalIgnoreCase))
					return entities[i].Go;
			}
			return null;
		}

		private static void AddBuildingName(
				int cell, int layer, List<string> names) {
			var go = Grid.Objects[cell, layer];
			if (go == null) return;
			string name = go.GetProperName();
			if (!string.IsNullOrEmpty(name))
				names.Add(name);
		}

		private static bool MatchesAnyName(string line, List<string> names) {
			for (int i = 0; i < names.Count; i++) {
				if (line.StartsWith(names[i],
						System.StringComparison.OrdinalIgnoreCase))
					return true;
			}
			return false;
		}
	}
}
