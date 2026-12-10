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
		private bool[] _wanted = new bool[0];
		// Each run's mass, by its id, for the last scan: kept and reused.
		private readonly List<float> _elementMass = new List<float>();
		private readonly List<float> _backwallMass = new List<float>();
		private readonly Dictionary<Element, string> _backwallNames = new Dictionary<Element, string>();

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
			if (_wanted.Length != elements.Count) _wanted = new bool[elements.Count];
			// Only the elements of the subcategories asked for are read.
			for (int i = 0; i < elements.Count; i++) {
				Route(elements[i], out string category, out string subcategory);
				_wanted[i] = request.Wants(category, subcategory);
			}
			MarkFoundation();
			ScanProbe.Mark("elements.prepare");

			_elementMass.Clear();
			_elementMass.Add(0f);
			_elements.Run(request,
				cell => {
					if (_foundation[cell]) return 0;
					int index = Grid.ElementIdx[cell];
					return _wanted[index] ? index + 1 : 0;
				},
				(cell, id) => AddMass(_elementMass, id, Grid.Mass[cell]),
				run => {
					var element = elements[run.Key - 1];
					Route(element, out string category, out string subcategory);
					if (!request.Wants(category, subcategory)) return;
					var entry = RunEntry(run, category, subcategory, element.name, new ScanKey(ElementKind, run.Key, run.Start));
					entry.Data = element;
					into.Add(entry);
				});

			ScanProbe.Mark("elements.flood");
			if (!solidElements) return;
			_backwallMass.Clear();
			_backwallMass.Add(0f);
			_backwall.Run(request,
				cell => {
					if (Grid.Solid[cell] || !BackwallManager.HasBackwall(cell)) return 0;
					return BackwallManager.At(cell).Element.idx + 1;
				},
				(cell, id) => AddMass(_backwallMass, id, BackwallManager.At(cell).Mass),
				run => {
					var element = elements[run.Key - 1];
					string subcategory = ElementRouter.GetSolidSubcategory(element);
					if (!request.Wants(ScannerTaxonomy.Categories.Solids, subcategory)) return;
					if (!_backwallNames.TryGetValue(element, out string name)) {
						name = ElementFormat.FormatBackwallName(element);
						_backwallNames[element] = name;
					}
					var entry = RunEntry(run, ScannerTaxonomy.Categories.Solids, subcategory, name, new ScanKey(BackwallKind, run.Key, run.Start));
					entry.Data = element;
					into.Add(entry);
				});
			_backwallNames.Clear();
			ScanProbe.Mark("elements.backwall");
		}

		// Run ids count up from 1 in the order the runs are found.
		private static void AddMass(List<float> masses, int id, float mass) {
			if (id == masses.Count) masses.Add(0f);
			masses[id] += mass;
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
			float mass = (entry.Key.Kind == BackwallKind ? _backwallMass : _elementMass)[entry.Tag];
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
