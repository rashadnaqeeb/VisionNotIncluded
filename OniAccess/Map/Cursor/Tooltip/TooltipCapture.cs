using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Cursor.Tooltip {
	/// <summary>
	/// Captures the content drawn by HoverTextDrawer during each hover tooltip
	/// render pass. The Harmony patches in HoverTextDrawerPatches.cs call
	/// BeginFrame/BeginBlock/AppendText/AppendIcon/AppendNewLine/EndFrame.
	/// What of it the I key reads is <see cref="TooltipSummary"/>'s to choose.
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
