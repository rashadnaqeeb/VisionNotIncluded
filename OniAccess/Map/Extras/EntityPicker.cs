using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Map.Cursor.Tooltip;
using OniAccess.Screens;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Graph;
using UnityEngine;
using KeyCode = UnityEngine.KeyCode;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// Enter on the map: select what is on the cursor cell and open its
	/// details. With one thing there it is selected at once; with several, a
	/// list of them, read from the live cell on every render, and Enter on a
	/// line selects that one.
	/// </summary>
	internal sealed class EntityPicker: Screen {
		private static bool _open;
		private static int _cell = Grid.InvalidCell;

		internal static void RegisterInput() {
			// Enter: no game hotkey on the map.
			InputManager.Register("map.select", () => STRINGS.ONIACCESS.HELP.SELECT_ENTITY, MapInput.Category, Pick)
				.AddBinding(KeyCode.Return);
		}

		private static void Pick() {
			int cell = TileCursor.Cell;
			if (!Fog.IsRevealed(cell)) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
				return;
			}
			var found = Collect(cell);
			if (found.Count == 0) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.NOTHING_TO_SELECT);
				return;
			}
			// One thing: its details screen opening is the answer.
			if (found.Count == 1) {
				Tracking.Select(found[0].gameObject);
				return;
			}
			_cell = cell;
			_open = true;
			MapInput.PlaySound("HUD_Click_Open");
		}

		private static void Close() {
			_open = false;
			MapInput.PlaySound("HUD_Click_Close");
		}

		public override string Key => "EntityPicker";
		public override string ScreenName => STRINGS.ONIACCESS.TILE_CURSOR.SELECT_OBJECT;
		public override int Layer => Layers.Mod;
		public override bool IsPlayerWindow => true;

		// The list is for the cell it was opened on, while the cursor is there.
		public override bool IsActive() => _open && TileCursor.GameReady && TileCursor.Cell == _cell;

		public override void OnPop() => _open = false;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Close);
		}

		public override void Build(GraphBuilder b) {
			var found = Collect(_cell);
			var lines = TooltipCapture.GetTooltipLines();
			var claimed = lines == null ? null : new bool[lines.Count];
			foreach (var selectable in found) {
				var go = selectable.gameObject;
				string label = CardBlock(selectable, lines, claimed) ?? DebrisNameHelper.GetDisplayName(go);
				string settings = BuildingSettings.Describe(go);
				if (settings != null) label += ", " + settings;
				// Keyed by the object's id, not the object: a line keyed by a world
				// object would move the pointer to it, and the hover card and the
				// element's selection object follow the pointer off the cell.
				b.AddItem(ControlId.Structural(("picker", go.GetInstanceID())), GraphNodes.Button(() => label, () => Choose(go)));
			}
		}

		// The picker goes before the select: the details screen the select opens
		// must not find the picker over it.
		private static void Choose(GameObject go) {
			Close();
			Tracking.Select(go);
		}

		/// <summary>
		/// The hover card's block that starts with the thing's name, each block
		/// used once: it carries what the game shows about the thing. Null when
		/// no block describes it.
		/// </summary>
		private static string CardBlock(KSelectable selectable, IReadOnlyList<string> lines, bool[] claimed) {
			if (lines == null) return null;
			string name = selectable.GetName();
			for (int i = 0; i < lines.Count; i++) {
				if (claimed[i] || !lines[i].StartsWith(name, StringComparison.OrdinalIgnoreCase)) continue;
				claimed[i] = true;
				return lines[i];
			}
			return null;
		}

		private static readonly int[] SingleObjectLayers = {
			(int)ObjectLayer.Building,
			(int)ObjectLayer.FoundationTile,
			(int)ObjectLayer.Backwall,
			(int)ObjectLayer.Minion,
			(int)ObjectLayer.Wire,
			(int)ObjectLayer.WireConnectors,
			(int)ObjectLayer.LiquidConduit,
			(int)ObjectLayer.LiquidConduitConnection,
			(int)ObjectLayer.GasConduit,
			(int)ObjectLayer.GasConduitConnection,
			(int)ObjectLayer.SolidConduit,
			(int)ObjectLayer.SolidConduitConnection,
			(int)ObjectLayer.LogicWire,
			(int)ObjectLayer.LogicGate,
		};

		/// <summary>
		/// Everything selectable on a cell: the objects of the single-object
		/// layers, every duplicant standing there (the Minion layer holds only
		/// one), everything in the cell's pickupable chain, and whatever the
		/// collision query finds at the cell's centre, which is how the
		/// element's own selection object is found. Only active, selectable
		/// things; the element's object is left out when its alternate is
		/// already listed. Sorted: buildings, tiles and utilities, duplicants,
		/// critters, items and props, backwalls, the element.
		/// </summary>
		internal static List<KSelectable> Collect(int cell) {
			var result = new List<KSelectable>();
			var seen = new HashSet<GameObject>();

			foreach (int layer in SingleObjectLayers)
				Add(Grid.Objects[cell, layer], result, seen);

			foreach (var minion in Components.LiveMinionIdentities.GetWorldItems(Grid.WorldIdx[cell]))
				if (Grid.PosToCell(minion) == cell) Add(minion.gameObject, result, seen);

			var head = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (head != null)
				for (var item = head.GetComponent<Pickupable>().objectLayerListItem; item != null; item = item.nextItem)
					Add(item.gameObject, result, seen);

			// The element's selection object is on no object layer.
			Grid.CellToXY(cell, out int x, out int y);
			var centre = Grid.CellToPosCCC(cell, Grid.SceneLayer.Move);
			var entries = ListPool<ScenePartitionerEntry, EntityPicker>.Allocate();
			GameScenePartitioner.Instance.GatherEntries(x, y, 1, 1, GameScenePartitioner.Instance.collisionLayer, entries);
			foreach (var entry in entries) {
				var collider = entry.obj as KCollider2D;
				if (collider == null || !collider.Intersects(new Vector2(centre.x, centre.y))) continue;
				var selectable = collider.GetComponent<KSelectable>() ?? collider.GetComponentInParent<KSelectable>();
				if (selectable == null) continue;
				var element = selectable.GetComponent<CellSelectionObject>();
				if (element != null && element.alternateSelectionObject != null && seen.Contains(element.alternateSelectionObject.gameObject))
					continue;
				Add(selectable.gameObject, result, seen);
			}
			entries.Recycle();

			result.Sort((a, b) => SortKey(a).CompareTo(SortKey(b)));
			return result;
		}

		private static void Add(GameObject go, List<KSelectable> result, HashSet<GameObject> seen) {
			if (go == null || seen.Contains(go)) return;
			var selectable = go.GetComponent<KSelectable>();
			if (selectable == null || !selectable.isActiveAndEnabled || !selectable.IsSelectable) return;
			seen.Add(go);
			result.Add(selectable);
		}

		// Backwalls sit behind everything, as in the game's hover card.
		private static int SortKey(KSelectable selectable) {
			var building = selectable.GetComponent<global::Building>();
			if (building != null) {
				if (building.Def.ObjectLayer == ObjectLayer.Building) return 0;
				if (building.Def.ObjectLayer == ObjectLayer.Backwall) return 3;
				return 1;
			}
			if (selectable.GetComponent<CellSelectionObject>() != null) return 4;
			return 2;
		}
	}
}
