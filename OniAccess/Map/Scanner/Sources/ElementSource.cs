using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Scanner.Core;

namespace OniAccess.Map.Scanner.Sources {
	/// <summary>
	/// Solids, Liquids and Gases: contiguous cells of one element, and natural
	/// backwall. The game keeps elements per cell and no list of them, so this
	/// is the one source that reads every seen cell of the world, and only for
	/// the phases asked for.
	///
	/// - A cell with anything on the FoundationTile layer (a tile, a door, a tile
	///   being built) is not read as its element: the tile is listed instead.
	/// - Every element is listed, vacuum (under Gases) and neutronium included.
	///   Two separate pools of one liquid are two instances of one item.
	/// - Natural backwall counts only behind cells that are not solid, is routed
	///   by its own element, and is named with the game's Natural Backwall label.
	/// - Mass is the total for solids and liquids, and for a gas of more than one
	///   cell the average per cell; nothing for vacuum.
	/// </summary>
	internal sealed class ElementSource: SourceBase {
		private sealed class Cluster {
			public Element Element;
			public float Mass;
			public bool Backwall;
		}

		private readonly GridFlood _elements = new GridFlood();
		private readonly GridFlood _backwall = new GridFlood();
		private bool[] _foundation = new bool[0];
		private bool[] _wanted = new bool[0];
		private readonly Dictionary<int, Cluster> _clusters = new Dictionary<int, Cluster>();

		public override string Name => "elements";

		public override bool Produces(string category) =>
			category == ScannerTaxonomy.Categories.Solids
			|| category == ScannerTaxonomy.Categories.Liquids
			|| category == ScannerTaxonomy.Categories.Gases;

		public override void Scan(ScanRequest request, List<ScanEntry> into) {
			bool liquids = request.Wants(ScannerTaxonomy.Categories.Liquids);
			bool gases = request.Wants(ScannerTaxonomy.Categories.Gases);
			// Tiles are not element clusters: a request for Solids > Tiles alone reads no cell.
			bool solidElements = WantsAnySolidElement(request);
			if (!solidElements && !liquids && !gases) return;

			var elements = ElementLoader.elements;
			if (_wanted.Length != elements.Count) _wanted = new bool[elements.Count];
			// Only the elements of the subcategories asked for are read.
			for (int i = 0; i < elements.Count; i++) {
				Route(elements[i], out string category, out string subcategory);
				_wanted[i] = request.Wants(category, subcategory);
			}
			MarkFoundation();

			_clusters.Clear();
			_elements.Run(request,
				cell => {
					if (_foundation[cell]) return 0;
					int index = Grid.ElementIdx[cell];
					return _wanted[index] ? index + 1 : 0;
				},
				(cell, id) => Add(id, Grid.Mass[cell]),
				run => {
					var element = elements[run.Key - 1];
					var cluster = Finish(run.Id, element, false);
					Route(element, out string category, out string subcategory);
					if (!request.Wants(category, subcategory)) return;
					var entry = RunEntry(run, category, subcategory, element.name, "element:" + run.Key + ":" + run.Start);
					entry.Data = cluster;
					into.Add(entry);
				});

			if (!solidElements) return;
			_clusters.Clear();
			_backwall.Run(request,
				cell => {
					if (Grid.Solid[cell] || !BackwallManager.HasBackwall(cell)) return 0;
					return BackwallManager.At(cell).Element.idx + 1;
				},
				(cell, id) => Add(id, BackwallManager.At(cell).Mass),
				run => {
					var element = elements[run.Key - 1];
					var cluster = Finish(run.Id, element, true);
					string subcategory = ElementRouter.GetSolidSubcategory(element);
					if (!request.Wants(ScannerTaxonomy.Categories.Solids, subcategory)) return;
					var entry = RunEntry(run, ScannerTaxonomy.Categories.Solids, subcategory,
						ElementFormat.FormatBackwallName(element), "backwall:" + run.Key + ":" + run.Start);
					entry.Data = cluster;
					into.Add(entry);
				});
		}

		private static bool WantsAnySolidElement(ScanRequest request) {
			var def = ScannerSources.Taxonomy.Find(ScannerTaxonomy.Categories.Solids);
			foreach (var sub in def.Subcategories)
				if (sub.Key != ScannerTaxonomy.Subcategories.Tiles && request.Wants(ScannerTaxonomy.Categories.Solids, sub.Key))
					return true;
			return false;
		}

		private void Add(int id, float mass) {
			if (!_clusters.TryGetValue(id, out var cluster)) {
				cluster = new Cluster();
				_clusters[id] = cluster;
			}
			cluster.Mass += mass;
		}

		private Cluster Finish(int id, Element element, bool backwall) {
			var cluster = _clusters[id];
			_clusters.Remove(id);
			cluster.Element = element;
			cluster.Backwall = backwall;
			return cluster;
		}

		// Every cell on the FoundationTile layer, from the game's own map of it.
		private void MarkFoundation() {
			int count = Grid.CellCount;
			if (_foundation.Length != count) _foundation = new bool[count];
			else System.Array.Clear(_foundation, 0, count);
			foreach (var pair in Grid.ObjectLayers[(int)ObjectLayer.FoundationTile])
				if (pair.Value != null && pair.Key >= 0 && pair.Key < count) _foundation[pair.Key] = true;
		}

		private static void Route(Element element, out string category, out string subcategory) {
			if (element.IsSolid) {
				category = ScannerTaxonomy.Categories.Solids;
				subcategory = ElementRouter.GetSolidSubcategory(element);
			} else if (element.IsLiquid) {
				category = ScannerTaxonomy.Categories.Liquids;
				subcategory = ElementRouter.GetLiquidSubcategory(element);
			} else {
				category = ScannerTaxonomy.Categories.Gases;
				subcategory = ElementRouter.GetGasSubcategory(element);
			}
		}

		public override string FormatDetail(ScanEntry entry) {
			if (!ScannerSettings.MassReadout) return null;
			var cluster = (Cluster)entry.Data;
			if (cluster.Mass <= 0f) return null;
			if (entry.Category == ScannerTaxonomy.Categories.Gases && entry.Count > 1)
				return string.Format((string)STRINGS.ONIACCESS.SCANNER.MASS_AVERAGE,
					ElementFormat.FormatGlanceMass(cluster.Mass / entry.Count));
			return ElementFormat.FormatGlanceMass(cluster.Mass);
		}

		public override bool Covers(ScanEntry entry, ScanPos position) {
			var flood = ((Cluster)entry.Data).Backwall ? _backwall : _elements;
			return flood.ClusterAt(TileScan.Cell(position)) == entry.Tag;
		}
	}
}
