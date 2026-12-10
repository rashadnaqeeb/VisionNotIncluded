using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Cursor.Tooltip {
	/// <summary>
	/// Captures the content drawn by HoverTextDrawer during each hover tooltip
	/// render pass. The Harmony patches in HoverTextDrawerPatches.cs call
	/// BeginFrame/BeginBlock/AppendText/AppendIcon/AppendNewLine/EndFrame.
	/// The I key (<see cref="TooltipKey"/>) reads the summary.
	///
	/// Text segments within a visual line are concatenated directly (no separator).
	/// NewLine boundaries create separate lines, joined with ", " within a block.
	/// Blocks (shadow bars) are joined with ", ".
	/// Sprites are emitted as synthetic sprite tags that TextFilter resolves
	/// when the line is spoken.
	///
	/// The pieces of the most recent completed draw pass are kept. This is a
	/// deliberate exception to the "never cache game state" rule:
	/// HoverTextDrawer has no queryable API, so capture-and-store is the only
	/// way to read tooltip content. Staleness is at most one frame behind the
	/// cursor position (drawing runs in LateUpdate, keys are read in Update).
	/// The card is drawn for the cell under the mouse, so the capture describes
	/// the cursor's cell only while the mouse lock holds the mouse on it.
	///
	/// The game draws the card every frame and the mod reads it only when a key
	/// asks: a draw only records its pieces into a list that is reused, and the
	/// text is put together when it is read.
	/// </summary>
	public static class TooltipCapture {
		private enum PieceKind : byte { Block, Text, Icon, NewLine }

		private struct Piece {
			public PieceKind Kind;
			public string Text;
			public Sprite Icon;
		}

		// The pass being drawn, and the last one finished. Swapped at the end of
		// a pass, so neither is allocated again.
		private static List<Piece> _drawing = new List<Piece>();
		private static List<Piece> _drawn = new List<Piece>();
		private static bool _capturing;
		private static bool _inBlock;

		// The text of the last finished pass, put together on the first read after it.
		private static int _drawnVersion;
		private static int _joinedVersion = -1;
		private static string _capturedText;
		private static IReadOnlyList<string> _capturedLines;

		internal static void BeginFrame() {
			_drawing.Clear();
			_inBlock = false;
			_capturing = true;
		}

		internal static void BeginBlock() {
			if (!_capturing) return;
			_drawing.Add(new Piece { Kind = PieceKind.Block });
			_inBlock = true;
		}

		internal static void AppendText(string text) {
			if (!_capturing || !_inBlock || string.IsNullOrWhiteSpace(text)) return;
			_drawing.Add(new Piece { Kind = PieceKind.Text, Text = text });
		}

		internal static void AppendIcon(Sprite icon) {
			if (!_capturing || !_inBlock || icon == null) return;
			_drawing.Add(new Piece { Kind = PieceKind.Icon, Icon = icon });
		}

		internal static void AppendNewLine() {
			if (!_capturing || !_inBlock) return;
			_drawing.Add(new Piece { Kind = PieceKind.NewLine });
		}

		internal static void EndFrame() {
			if (!_capturing) return;
			_capturing = false;
			var finished = _drawing;
			_drawing = _drawn;
			_drawn = finished;
			_drawnVersion++;
		}

		internal static string GetTooltipText() {
			Join();
			return _capturedText;
		}

		/// <summary>The blocks of the last finished draw, one string per block,
		/// or null when the card was empty.</summary>
		public static IReadOnlyList<string> GetTooltipLines() {
			Join();
			return _capturedLines;
		}

		// A block's lines joined with ", ", the blocks joined with ", ". A line is
		// its pieces run together, trimmed; empty lines and blocks are dropped.
		private static void Join() {
			if (_joinedVersion == _drawnVersion) return;
			_joinedVersion = _drawnVersion;
			var blocks = new List<string>();
			var lines = new List<string>();
			var line = new System.Text.StringBuilder();
			bool inBlock = false;
			foreach (var piece in _drawn) {
				switch (piece.Kind) {
					case PieceKind.Block:
						if (inBlock) EndBlock(line, lines, blocks);
						inBlock = true;
						break;
					case PieceKind.Text:
						line.Append(piece.Text);
						break;
					case PieceKind.Icon:
						// A sprite destroyed since the draw has nothing to name.
						if (piece.Icon != null) line.Append("<sprite name=\"").Append(piece.Icon.name).Append("\">");
						break;
					case PieceKind.NewLine:
						EndLine(line, lines);
						break;
				}
			}
			if (inBlock) EndBlock(line, lines, blocks);
			_capturedText = blocks.Count > 0 ? string.Join(", ", blocks) : null;
			_capturedLines = blocks.Count > 0 ? blocks.AsReadOnly() : null;
		}

		private static void EndLine(System.Text.StringBuilder line, List<string> lines) {
			string text = line.ToString();
			line.Length = 0;
			if (!string.IsNullOrWhiteSpace(text)) lines.Add(text.Trim());
		}

		private static void EndBlock(System.Text.StringBuilder line, List<string> lines, List<string> blocks) {
			EndLine(line, lines);
			if (lines.Count > 0) blocks.Add(string.Join(", ", lines));
			lines.Clear();
		}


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
		internal static string GetPrioritySummary(
				int cell, out GameObject describedEntity) {
			describedEntity = null;
			var lines = GetTooltipLines();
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

		/// <summary>Drop the capture and any draw in progress (module unload).</summary>
		internal static void Reset() {
			_drawing.Clear();
			_drawn.Clear();
			_capturing = false;
			_inBlock = false;
			_drawnVersion++;
			_joinedVersion = -1;
			_capturedText = null;
			_capturedLines = null;
		}
	}
}
