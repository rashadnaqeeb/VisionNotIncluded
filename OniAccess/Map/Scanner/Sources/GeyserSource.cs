using System.Collections.Generic;
using OniAccess.Map.Scanner.Core;
using UnityEngine;

namespace OniAccess.Map.Scanner.Sources {
	/// <summary>
	/// Geysers by what they give, and geothermal vents. A geyser or vent still
	/// buried (an <c>Uncoverable</c> not yet dug out) is not listed. Oil
	/// reservoirs, Thermal Gas Fissures and Tidal Springs are entities, not
	/// geysers: each is found by the attach point its tamer building uses.
	/// The name is the one the player gave, else the game's.
	/// </summary>
	internal sealed class GeyserSource: SourceBase {
		private readonly List<BuildingAttachPoint> _points = new List<BuildingAttachPoint>();

		public override string Name => "geysers";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Geysers;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			int worldId = TileScan.WorldId;
			foreach (var geyser in Components.Geysers.GetItems(worldId))
				Add(geyser.gameObject, ShapeSubcategory(geyser), worldId, request, into);
			foreach (var vent in Components.GeothermalVents.GetItems(worldId))
				Add(vent.gameObject, ScannerTaxonomy.Subcategories.Geothermal, worldId, request, into);
			_points.Clear();
			Components.BuildingAttachPoints.GetWorldItems(_points, worldId);
			foreach (var point in _points) {
				string subcategory = HardpointSubcategory(point);
				if (subcategory != null) Add(point.gameObject, subcategory, worldId, request, into);
			}
		}

		private void Add(GameObject go, string subcategory, int worldId, ScanRequest request, List<ScanEntry> into) {
			if (!request.Wants(ScannerTaxonomy.Categories.Geysers, subcategory)) return;
			int cell = TileScan.CellOf(go);
			if (!TileScan.Seen(cell, worldId)) return;
			var uncoverable = go.GetComponent<Uncoverable>();
			if (uncoverable != null && !uncoverable.IsUncovered) return;
			into.Add(ObjectEntry(go, cell, ScannerTaxonomy.Categories.Geysers, subcategory, NameOf(go)));
		}

		private static string HardpointSubcategory(BuildingAttachPoint attachPoint) {
			var points = attachPoint.points;
			for (int i = 0; i < points.Length; i++) {
				var type = points[i].attachableType;
				if (type == GameTags.OilWell)
					return ScannerTaxonomy.Subcategories.Liquid;
				// Thermal Gas Fissure: natural gas; the Marine Drill attaches
				if (type == GameTags.UnderwaterVentDrill)
					return ScannerTaxonomy.Subcategories.Gas;
				// Tidal Spring: the Tidal Turbine attaches
				if (type == GameTags.ReefGenerator)
					return ScannerTaxonomy.Subcategories.Liquid;
			}
			return null;
		}

		private static string ShapeSubcategory(Geyser geyser) {
			switch (geyser.configuration.geyserType.shape) {
				case GeyserConfigurator.GeyserShape.Liquid: return ScannerTaxonomy.Subcategories.Liquid;
				case GeyserConfigurator.GeyserShape.Molten: return ScannerTaxonomy.Subcategories.Molten;
				default: return ScannerTaxonomy.Subcategories.Gas;
			}
		}

		private static string NameOf(GameObject go) {
			var userNameable = go.GetComponent<UserNameable>();
			if (userNameable != null && !string.IsNullOrEmpty(userNameable.savedName))
				return userNameable.savedName;
			return go.GetComponent<KSelectable>().GetName();
		}
	}
}
