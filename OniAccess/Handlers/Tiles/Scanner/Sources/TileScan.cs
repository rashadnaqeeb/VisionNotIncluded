using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Handlers.Tiles.Scanner.Core;
using UnityEngine;

namespace OniAccess.Handlers.Tiles.Scanner.Sources {
	/// <summary>The tile map as the scanner's core sees it: a place is a cell's column and row.</summary>
	internal static class TileScan {
		public static ScanPos Pos(int cell) => new ScanPos(Grid.CellColumn(cell), Grid.CellRow(cell));

		public static int Cell(ScanPos position) => Grid.XYToCell(position.X, position.Y);

		/// <summary>The world the cursor is on: what every source scans.</summary>
		public static int WorldId => ClusterManager.Instance.activeWorldId;

		/// <summary>A cell of the world that the player has seen. The fog test is the
		/// one every reader uses.</summary>
		public static bool Seen(int cell, int worldId) =>
			Grid.IsValidCell(cell) && Grid.WorldIdx[cell] == worldId && Fog.IsRevealed(cell);

		/// <summary>The cell an object stands on.</summary>
		public static int CellOf(GameObject go) => Grid.PosToCell(go.transform.GetPosition());

		/// <summary>
		/// The cell a loose thing is at: the one the game keeps for it, which is
		/// where the cursor finds it. The thing itself is asked where it is
		/// whenever the kept cell may not be where it is now:
		/// - the game is not listening for its moves (one riding a rail, one in storage);
		/// - it may have left the grid, where the game stops moving the kept cell
		///   along and the thing must not be listed at all. That is a thing the
		///   game lets live off the grid (an artifact in space, the cargo of a
		///   payload or a lander), and any thing whose kept cell is near the grid's
		///   edge, which it must cross to leave.
		/// </summary>
		public static int CellOf(Pickupable pickupable) {
			if (pickupable.cellChangedHandlerID == -1 || !pickupable.deleteOffGrid) return CellOf(pickupable.gameObject);
			int cell = pickupable.cachedCell;
			return AtGridEdge(cell) ? CellOf(pickupable.gameObject) : cell;
		}

		// The fastest thing in the game, a rail gun's payload, climbs 7 cells in a
		// tick: anything that leaves the grid was within 8 cells of its edge the tick before.
		private const int EdgeMargin = 8;

		// Within the margin of the grid's edge, or no cell at all.
		private static bool AtGridEdge(int cell) {
			if (!Grid.IsValidCell(cell)) return true;
			int x = Grid.CellColumn(cell), y = Grid.CellRow(cell);
			return x < EdgeMargin || y < EdgeMargin || x >= Grid.WidthInCells - EdgeMargin || y >= Grid.HeightInCells - EdgeMargin;
		}

		/// <summary>A game object's key: the same for the same object on every scan.</summary>
		public static ScanKey KeyOf(GameObject go) => new ScanKey("go", go.GetInstanceID());

		/// <summary>
		/// The objects on a layer at seen cells of the world, from the game's map
		/// of the layer. The map can keep an entry for an object already destroyed
		/// (a placer of an order just done): those are left out.
		/// </summary>
		public static IEnumerable<KeyValuePair<int, GameObject>> Objects(int layer, int worldId) {
			foreach (var pair in Grid.ObjectLayers[layer])
				if (pair.Value != null && Seen(pair.Key, worldId)) yield return pair;
		}
	}

	/// <summary>Distance in cursor steps, and the direction as the cursor says it
	/// ("3 up 5 left"): vertical first, exact tile offsets.</summary>
	internal sealed class TileGeometry: IScanGeometry {
		public int Distance(ScanPos from, ScanPos to) {
			int dx = to.X - from.X;
			int dy = to.Y - from.Y;
			return (dx < 0 ? -dx : dx) + (dy < 0 ? -dy : dy);
		}

		public string Direction(ScanPos from, ScanPos to) =>
			GridDistance.FormatDistance(TileScan.Cell(from), TileScan.Cell(to));
	}

	/// <summary>
	/// The place of a thing that covers several cells, nearest the reference (where
	/// the scanner points and speaks from) and nearest the origin (what the lists
	/// are sorted by). Of cells as near as each other, the first offered stays.
	/// </summary>
	internal struct NearestCells {
		private readonly int _refX, _refY, _originX, _originY;
		private ScanPos _bestRef, _bestOrigin;
		private int _bestRefDistance, _bestOriginDistance;

		public NearestCells(ScanRequest request) {
			_refX = request.Reference.X;
			_refY = request.Reference.Y;
			_originX = request.Origin.X;
			_originY = request.Origin.Y;
			_bestRef = _bestOrigin = default;
			_bestRefDistance = _bestOriginDistance = int.MaxValue;
		}

		public void Offer(int cell) => Offer(Grid.CellColumn(cell), Grid.CellRow(cell));

		public void Offer(int x, int y) {
			int d = Math.Abs(x - _refX) + Math.Abs(y - _refY);
			if (d < _bestRefDistance) {
				_bestRefDistance = d;
				_bestRef = new ScanPos(x, y);
			}
			d = Math.Abs(x - _originX) + Math.Abs(y - _originY);
			if (d < _bestOriginDistance) {
				_bestOriginDistance = d;
				_bestOrigin = new ScanPos(x, y);
			}
		}

		public void Apply(ScanEntry entry) {
			entry.Position = _bestRef;
			entry.SortPosition = _bestOrigin;
		}
	}
}
