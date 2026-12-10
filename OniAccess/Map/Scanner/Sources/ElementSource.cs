using System;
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
		private const string ElementKind = "element", BackwallKind = "backwall";

		private readonly GridFlood _elements = new GridFlood();
		private readonly GridFlood _backwall = new GridFlood();
		private bool[] _foundation = new bool[0];
		// By element index, for this scan: where the element goes, and whether
		// the request asks for it.
		private bool[] _wanted = new bool[0];
		private string[] _category = new string[0];
		private string[] _subcategory = new string[0];
		private readonly Dictionary<Element, string> _backwallNames = new Dictionary<Element, string>();
		private readonly List<int> _cells = new List<int>();
		private readonly float[] _sum = new float[1];
		private readonly Action<FloodCluster> _onElementRun, _onBackwallRun;
		// The list the two flood callbacks are adding to.
		private List<ScanEntry> _into;

		public ElementSource() {
			_onElementRun = OnElementRun;
			_onBackwallRun = OnBackwallRun;
		}

		public override string Name => "elements";

		public override bool Produces(string category) =>
			category == ScannerTaxonomy.Categories.Solids
			|| category == ScannerTaxonomy.Categories.Liquids
			|| category == ScannerTaxonomy.Categories.Gases;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			bool liquids = request.Wants(ScannerTaxonomy.Categories.Liquids);
			bool gases = request.Wants(ScannerTaxonomy.Categories.Gases);
			// Tiles are not element clusters: a request for Solids > Tiles alone reads no cell.
			bool solidElements = WantsAnySolidElement(request);
			if (!solidElements && !liquids && !gases) return;

			var elements = ElementLoader.elements;
			if (_wanted.Length != elements.Count) {
				_wanted = new bool[elements.Count];
				_category = new string[elements.Count];
				_subcategory = new string[elements.Count];
			}
			// Only the elements of the subcategories asked for are read.
			for (int i = 0; i < elements.Count; i++) {
				Route(elements[i], out _category[i], out _subcategory[i]);
				_wanted[i] = request.Wants(_category[i], _subcategory[i]);
			}
			MarkFoundation();
			ScanProbe.Mark("elements.prepare");

			_into = into;
			int worldId = TileScan.WorldId;
			int width = Grid.WidthInCells;
			var keys = _elements.Begin(out int x0, out int y0, out int x1, out int y1);
			for (int y = y0; y < y1; y++) {
				int cell = y * width + x0;
				for (int x = x0; x < x1; x++, cell++) {
					int key = 0;
					if (!_foundation[cell] && TileScan.Seen(cell, worldId)) {
						int index = Grid.ElementIdx[cell];
						if (_wanted[index]) key = index + 1;
					}
					keys[cell] = key;
				}
			}
			ScanProbe.Mark("elements.keys");
			_elements.Flood(request, _onElementRun);
			ScanProbe.Mark("elements.flood");

			if (solidElements) {
				keys = _backwall.Begin(out x0, out y0, out x1, out y1);
				for (int y = y0; y < y1; y++) {
					int cell = y * width + x0;
					for (int x = x0; x < x1; x++, cell++) {
						keys[cell] = TileScan.Seen(cell, worldId) && !Grid.Solid[cell] && BackwallManager.HasBackwall(cell)
							? BackwallManager.At(cell).Element.idx + 1
							: 0;
					}
				}
				ScanProbe.Mark("elements.backwall keys");
				_backwall.Flood(request, _onBackwallRun);
				_backwallNames.Clear();
				ScanProbe.Mark("elements.backwall flood");
			}
			_into = null;
		}

		private void OnElementRun(FloodCluster run) {
			int index = run.Key - 1;
			var element = ElementLoader.elements[index];
			var entry = RunEntry(run, _category[index], _subcategory[index], element.name, new ScanKey(ElementKind, run.Key, run.Start));
			entry.Data = element;
			_into.Add(entry);
		}

		private void OnBackwallRun(FloodCluster run) {
			// Only a solid element is backwall, so it is routed as the element itself is.
			int index = run.Key - 1;
			if (!_wanted[index]) return;
			var element = ElementLoader.elements[index];
			string subcategory = _subcategory[index];
			if (!_backwallNames.TryGetValue(element, out string name)) {
				name = ElementFormat.FormatBackwallName(element);
				_backwallNames[element] = name;
			}
			var entry = RunEntry(run, ScannerTaxonomy.Categories.Solids, subcategory, name, new ScanKey(BackwallKind, run.Key, run.Start));
			entry.Data = element;
			_into.Add(entry);
		}

		private static bool WantsAnySolidElement(ScanRequest request) {
			var def = ScannerSources.Taxonomy.Find(ScannerTaxonomy.Categories.Solids);
			foreach (var sub in def.Subcategories)
				if (sub.Key != ScannerTaxonomy.Subcategories.Tiles && request.Wants(ScannerTaxonomy.Categories.Solids, sub.Key))
					return true;
			return false;
		}

		// Every cell on the FoundationTile layer, from the game's own map of it.
		private void MarkFoundation() {
			int count = Grid.CellCount;
			if (_foundation.Length != count) _foundation = new bool[count];
			else Array.Clear(_foundation, 0, count);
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

		// The mass of the one run the scanner landed on, added up when it is
		// spoken, cell by cell in the order the flood met them.
		public override string FormatDetail(ScanEntry entry) {
			if (!ScannerSettings.MassReadout) return null;
			bool backwall = entry.Key.Kind == BackwallKind;
			_cells.Clear();
			(backwall ? _backwall : _elements).CellsOf(entry.Tag, (int)entry.Key.B, _cells);
			// Added up in an array, which holds each sum as a float: a local may
			// carry more digits between steps and round another way at the end.
			_sum[0] = 0f;
			foreach (int cell in _cells) _sum[0] += backwall ? BackwallManager.At(cell).Mass : Grid.Mass[cell];
			_cells.Clear();
			float mass = _sum[0];
			if (mass <= 0f) return null;
			if (entry.Category == ScannerTaxonomy.Categories.Gases && entry.Count > 1)
				return string.Format((string)STRINGS.ONIACCESS.SCANNER.MASS_AVERAGE,
					ElementFormat.FormatGlanceMass(mass / entry.Count));
			return ElementFormat.FormatGlanceMass(mass);
		}

		public override bool Covers(ScanEntry entry, ScanPos position) {
			var flood = entry.Key.Kind == BackwallKind ? _backwall : _elements;
			return flood.ClusterAt(TileScan.Cell(position)) == entry.Tag;
		}
	}
}
