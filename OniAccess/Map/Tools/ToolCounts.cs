using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// How many things each drag tool would act on in a cell, read from the live
	/// game with the tool's current filters. A rectangle's summary and the count
	/// before confirming add these up; they are taken before anything is
	/// submitted, because the tool changes the cells it acts on.
	///
	/// Each mirrors the tool's own <c>OnDragTool</c>. Filters are the tool's own
	/// public tests (<c>FilteredDragTool.IsActiveLayer</c> and
	/// <c>GetFilterLayerFromGameObject</c>, which the priority tool overrides).
	/// </summary>
	internal static class ToolCounts {
		private const int LayerCount = (int)ObjectLayer.NumLayers;

		private static FilteredDragTool ActiveFiltered => PlayerController.Instance.ActiveTool as FilteredDragTool;

		// Whether a game object passes the active tool's filters.
		private static bool Passes(FilteredDragTool tool, GameObject go) =>
			tool == null || tool.IsActiveLayer(tool.GetFilterLayerFromGameObject(go));

		/// <summary>Mirrors <c>DigTool.PlaceDig</c>: a cell that is not a
		/// foundation and has no dig order, solid with the Tiles filter on, or a
		/// natural backwall with its filter on.</summary>
		public static int Dig(int cell) {
			if (Grid.Foundation[cell]) return 0;
			if (Grid.Objects[cell, (int)ObjectLayer.DigPlacer] != null) return 0;
			var tool = ActiveFiltered;
			if (Grid.Solid[cell])
				return tool.IsActiveLayer(ToolParameterMenu.FILTERLAYERS.TILES) ? 1 : 0;
			if (BackwallManager.HasBackwall(cell))
				return tool.IsActiveLayer(ToolParameterMenu.FILTERLAYERS.NATURALBACKWALL) ? 1 : 0;
			return 0;
		}

		/// <summary>Whether the dig tool also uproots plants (its Plants filter).</summary>
		public static bool DigUproots() =>
			PlayerController.Instance.ActiveTool is DigTool dig && dig.IsActiveLayer(ToolParameterMenu.FILTERLAYERS.UPROOTPLANTS);

		/// <summary>Mirrors <c>DigAction.Uproot</c>'s lookup: the Building layer
		/// first, then the Plants layer (carvables register there). An object
		/// already marked is not counted, and each object once.</summary>
		public static int Uproot(int cell, HashSet<GameObject> seen) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Building];
			if (go == null) go = Grid.Objects[cell, (int)ObjectLayer.Plants];
			if (go == null || !seen.Add(go)) return 0;
			if (go.GetComponent<IDigActionEntity>() == null) return 0;
			var uprootable = go.GetComponent<Uprootable>();
			if (uprootable != null && uprootable.IsMarkedForUproot) return 0;
			var carvable = go.GetComponent<Carvable>();
			if (carvable != null && carvable.IsMarkedForCarve) return 0;
			return 1;
		}

		public static int Mop(int cell) {
			if (Grid.Objects[cell, (int)ObjectLayer.MopPlacer] != null) return 0;
			if (Grid.Solid[cell]) return 0;
			if (!Grid.Element[cell].IsLiquid) return 0;
			int below = Grid.CellBelow(cell);
			if (!Grid.IsValidCell(below) || !Grid.Solid[below]) return 0;
			return Grid.Mass[cell] <= 150f ? 1 : 0;
		}

		public static int Sweep(int cell) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (go == null) return 0;
			var pickupable = go.GetComponent<Pickupable>();
			if (pickupable == null) return 0;
			for (var item = pickupable.objectLayerListItem; item != null; item = item.nextItem) {
				var itemGo = item.gameObject;
				if (itemGo == null) continue;
				var p = itemGo.GetComponent<Pickupable>();
				if (p == null || p.KPrefabID.HasTag(GameTags.BaseMinion)) continue;
				var clearable = itemGo.GetComponent<Clearable>();
				if (clearable != null && clearable.isClearable) return 1;
			}
			return 0;
		}

		public static int Disinfect(int cell) {
			for (int i = 0; i < LayerCount; i++) {
				var go = Grid.Objects[cell, i];
				if (go == null || go.GetComponent<Disinfectable>() == null) continue;
				if (go.GetComponent<PrimaryElement>().DiseaseCount > 0) return 1;
			}
			return 0;
		}

		/// <summary>The plants the harvest tool can set over the selected cells,
		/// each once however many cells it covers.</summary>
		public static int Harvest(HashSet<int> cells) {
			var plants = new HashSet<HarvestDesignatable>();
			foreach (var item in Components.HarvestDesignatables.Items) {
				int root = Grid.PosToCell(item);
				if (cells.Contains(root)) {
					plants.Add(item);
					continue;
				}
				var area = item.area;
				if (area == null) continue;
				foreach (var offset in area.OccupiedCellsOffsets)
					if (cells.Contains(Grid.OffsetCell(root, offset))) {
						plants.Add(item);
						break;
					}
			}
			return plants.Count;
		}

		public static int Deconstruct(int cell) {
			var tool = ActiveFiltered;
			for (int i = 0; i < LayerCount; i++) {
				var go = Grid.Objects[cell, i];
				if (go == null) continue;
				if (go.GetComponent<Deconstructable>() == null && go.GetComponent<Demolishable>() == null) continue;
				if (Passes(tool, go)) return 1;
			}
			return 0;
		}

		/// <summary>Any object the filters allow. The attack and capture marks
		/// the cancel tool also clears are not counted.</summary>
		public static int Cancel(int cell) {
			var tool = ActiveFiltered;
			for (int i = 0; i < LayerCount; i++) {
				var go = Grid.Objects[cell, i];
				if (go != null && Passes(tool, go)) return 1;
			}
			return 0;
		}

		public static int Prioritize(int cell) {
			var tool = ActiveFiltered;
			for (int i = 0; i < LayerCount; i++) {
				var go = Grid.Objects[cell, i];
				if (go == null) continue;
				var pickupable = go.GetComponent<Pickupable>();
				if (pickupable == null) {
					if (Prioritizable(tool, go)) return 1;
					continue;
				}
				for (var item = pickupable.objectLayerListItem; item != null; item = item.nextItem) {
					var itemGo = item.gameObject;
					if (itemGo == null || itemGo.GetComponent<MinionIdentity>() != null) continue;
					if (Prioritizable(tool, itemGo)) return 1;
				}
			}
			return 0;
		}

		private static bool Prioritizable(FilteredDragTool tool, GameObject go) {
			if (!Passes(tool, go)) return false;
			var p = go.GetComponent<Prioritizable>();
			return p != null && p.showIcon && p.IsPrioritizable();
		}

		/// <summary>Mirrors <c>EmptyPipeTool.OnDragTool</c>: an object with an
		/// empty-conduit workable on a layer the filters allow.</summary>
		public static int EmptyPipe(int cell) {
			var tool = ActiveFiltered;
			for (int i = 0; i < LayerCount; i++) {
				if (!tool.IsActiveLayer((ObjectLayer)i)) continue;
				var go = Grid.Objects[cell, i];
				if (go != null && go.GetComponent<IEmptyConduitWorkable>() != null) return 1;
			}
			return 0;
		}

		/// <summary>Mirrors <c>DisconnectTool.RunOnRegion</c>: a building the
		/// filters allow whose finished form belongs to a utility network.</summary>
		public static int Disconnect(int cell) {
			var tool = ActiveFiltered;
			for (int i = 0; i < LayerCount; i++) {
				var go = Grid.Objects[cell, i];
				if (go == null || !Passes(tool, go)) continue;
				var building = go.GetComponent<global::Building>();
				if (building == null) continue;
				if (building.Def.BuildingComplete.GetComponent<IHaveUtilityNetworkMgr>() != null) return 1;
			}
			return 0;
		}

		/// <summary>Every faction member on the cell that the duplicants do not assist.</summary>
		public static int Attack(int cell) => CellsOf(ref _attack, CountAttack).TryGetValue(cell, out int n) ? n : 0;

		public static int Capture(int cell) => CellsOf(ref _capture, CountCapture).TryGetValue(cell, out int n) ? n : 0;

		// ---- the counts that walk one of the game's component lists ----

		// The attack and capture counts walk a whole component list.
		// Each walk is done once per frame for every cell of every rectangle,
		// into a count by cell.
		private sealed class ByCell {
			public int Frame = -1;
			public readonly Dictionary<int, int> Counts = new Dictionary<int, int>();
		}

		private static ByCell _attack = new ByCell(), _capture = new ByCell();

		private static Dictionary<int, int> CellsOf(ref ByCell cache, System.Action<Dictionary<int, int>> fill) {
			if (cache.Frame != Time.frameCount) {
				cache.Counts.Clear();
				fill(cache.Counts);
				cache.Frame = Time.frameCount;
			}
			return cache.Counts;
		}

		private static void Add(Dictionary<int, int> counts, int cell) {
			counts.TryGetValue(cell, out int n);
			counts[cell] = n + 1;
		}

		private static void CountAttack(Dictionary<int, int> counts) {
			foreach (var item in Components.FactionAlignments.Items) {
				if (item.IsNullOrDestroyed()) continue;
				if (FactionManager.Instance.GetDisposition(FactionManager.FactionID.Duplicant, item.Alignment)
					== FactionManager.Disposition.Assist) continue;
				Add(counts, Grid.PosToCell(item.transform.GetPosition()));
			}
		}

		private static void CountCapture(Dictionary<int, int> counts) {
			foreach (var item in Components.Capturables.Items)
				if (item.allowCapture) Add(counts, Grid.PosToCell(item.transform.GetPosition()));
		}

		/// <summary>
		/// Mirrors <c>CopyCosmeticsTool.OnDragTool</c> and its copy: from a
		/// duplicant, every other duplicant that wears clothes; from a building,
		/// every other building of the same type that takes blueprints. Each is
		/// counted once however many selected cells it covers.
		/// </summary>
		public static int PasteBlueprint(HashSet<int> cells) {
			var source = CopyCosmeticsTool.Instance.sourceGameObject;
			if (source == null) return 0;
			bool dupeSource = source.GetComponent<MinionIdentity>() != null;
			ObjectLayer layer;
			Tag type = Tag.Invalid;
			if (dupeSource) {
				layer = ObjectLayer.Minion;
			} else {
				var building = source.GetComponent<global::Building>();
				if (building == null) return 0;
				layer = building.Def.ObjectLayer;
				type = building.Def.Tag;
			}
			var seen = new HashSet<GameObject>();
			int count = 0;
			foreach (int cell in cells) {
				var go = Grid.Objects[cell, (int)layer];
				if (go == null || go == source || !seen.Add(go)) continue;
				if (dupeSource) {
					if (go.GetComponent<MinionIdentity>() != null && go.GetComponent<WearableAccessorizer>() != null)
						count++;
				} else {
					var building = go.GetComponent<global::Building>();
					if (go.GetComponent<BuildingFacade>() != null && building != null && building.Def.Tag == type)
						count++;
				}
			}
			return count;
		}
	}
}
