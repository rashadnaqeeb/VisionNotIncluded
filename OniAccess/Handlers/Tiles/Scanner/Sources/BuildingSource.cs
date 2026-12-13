using System.Collections.Generic;
using OniAccess.Handlers.Tiles.Scanner.Core;
using OniAccess.Util;
using UnityEngine;
using static OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy;

namespace OniAccess.Handlers.Tiles.Scanner.Sources {
	/// <summary>
	/// Buildings, and the network and automation buildings, one entry each, from
	/// the game's list of completed buildings (<c>Components.BuildingCompletes</c>).
	/// Plain tiles and line pieces are left to their own sources; bridges are
	/// buildings and are one entry each. Also the things that are in no such
	/// list: Gravitas props and Minnow quest sites, under Buildings > Gravitas.
	///
	/// Spaced Out's rocket modules are under Buildings > Rocketry. A building the
	/// routing tables do not know is listed under Buildings > Other, and logged
	/// once as a warning.
	/// </summary>
	internal sealed class BuildingSource: SourceBase {
		private static BuildingRouter _router;
		private static readonly HashSet<string> _warned = new HashSet<string>();
		private readonly HashSet<GameObject> _seen = new HashSet<GameObject>();

		public override string Name => "buildings";

		public override bool Produces(string category) =>
			category == Categories.Buildings
			|| category == Categories.Networks
			|| category == Categories.Automation;

		internal static void Reset() {
			_router = null;
			_warned.Clear();
		}

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			if (_router == null) _router = new BuildingRouter();
			int worldId = TileScan.WorldId;
			// Every building of the game: those of other worlds fail the test of the cell.
			foreach (var building in Components.BuildingCompletes.Items) {
				var def = building.Def;
				if (def.isKAnimTile || def.isUtility) continue;
				var (category, subcategory) = _router.Route(def.PrefabID);
				// Spaced Out's rocket modules are built from the rocket's own menu, not
				// the build menu, so the build menu's tables do not have them.
				if (category == null && building.GetComponent<RocketModuleCluster>() != null) {
					category = Categories.Buildings;
					subcategory = Subcategories.Rocketry;
				}
				if (category == null) {
					category = Categories.Buildings;
					subcategory = Subcategories.Other;
					if (_warned.Add(def.PrefabID))
						Log.Warn("Scanner: building '" + def.PrefabID + "' is in none of the routing tables: listed under Buildings > Other");
				}
				if (!request.Wants(category, subcategory)) continue;
				var go = building.gameObject;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				into.Add(ObjectEntry(go, cell, category, subcategory, NameOf(go, def)));
			}

			if (!request.Wants(Categories.Buildings, Subcategories.Gravitas)) return;
			ScanGravitasProps(worldId, into);
			_seen.Clear();
			ScanMinnowSites(worldId, into);
		}

		// A building wearing a skin is grouped and named as the building itself.
		private static string NameOf(GameObject go, BuildingDef def) {
			var facade = go.GetComponent<BuildingFacade>();
			if (facade != null && !facade.IsOriginal) return def.Name;
			return go.GetComponent<KSelectable>().GetName();
		}

		// Props of the Gravitas facilities: on the Building layer with no Building
		// component, tagged Gravitas. The game lists them nowhere else.
		private void ScanGravitasProps(int worldId, List<ScanEntry> into) {
			_seen.Clear();
			foreach (var pair in TileScan.Objects((int)ObjectLayer.Building, worldId)) {
				var go = pair.Value;
				if (!_seen.Add(go)) continue;
				if (go.GetComponent<global::Building>() != null) continue;
				var prefab = go.GetComponent<KPrefabID>();
				if (prefab == null || !prefab.HasTag(GameTags.Gravitas)) continue;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				into.Add(ObjectEntry(go, cell, Categories.Buildings, Subcategories.Gravitas,
					go.GetComponent<KSelectable>().GetName()));
			}
		}

		// Minnow quest sites ("Unknown Duplicant", Aquatic): state machine
		// instances, so the list's own world filter (which casts to a component)
		// would throw; filtered by world here.
		private void ScanMinnowSites(int worldId, List<ScanEntry> into) {
			foreach (var smi in Components.MinnowImperativePOIs.Items) {
				var go = smi.gameObject;
				if (go.GetMyWorldId() != worldId) continue;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				into.Add(ObjectEntry(go, cell, Categories.Buildings, Subcategories.Gravitas,
					go.GetComponent<KSelectable>().GetName()));
			}
		}
	}
}
