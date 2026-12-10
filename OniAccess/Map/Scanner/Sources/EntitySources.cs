using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Scanner.Core;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Map.Scanner.Sources {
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
		private readonly List<BuildingComplete> _buildings = new List<BuildingComplete>();
		private readonly HashSet<GameObject> _seen = new HashSet<GameObject>();

		public override string Name => "buildings";

		public override bool Produces(string category) =>
			category == ScannerTaxonomy.Categories.Buildings
			|| category == ScannerTaxonomy.Categories.Networks
			|| category == ScannerTaxonomy.Categories.Automation;

		internal static void Reset() {
			_router = null;
			_warned.Clear();
		}

		public override void Scan(ScanRequest request, List<ScanEntry> into) {
			if (_router == null) _router = new BuildingRouter();
			int worldId = TileScan.WorldId;
			_buildings.Clear();
			Components.BuildingCompletes.GetWorldItems(_buildings, worldId);
			foreach (var building in _buildings) {
				var def = building.Def;
				if (def.isKAnimTile || def.isUtility) continue;
				var (category, subcategory) = _router.Route(def.PrefabID);
				// Spaced Out's rocket modules are built from the rocket's own menu, not
				// the build menu, so the build menu's tables do not have them.
				if (category == null && building.GetComponent<RocketModuleCluster>() != null) {
					category = ScannerTaxonomy.Categories.Buildings;
					subcategory = ScannerTaxonomy.Subcategories.Rocketry;
				}
				if (category == null) {
					category = ScannerTaxonomy.Categories.Buildings;
					subcategory = ScannerTaxonomy.Subcategories.Other;
					if (_warned.Add(def.PrefabID))
						Log.Warn("Scanner: building '" + def.PrefabID + "' is in none of the routing tables: listed under Buildings > Other");
				}
				if (!request.Wants(category, subcategory)) continue;
				var go = building.gameObject;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				into.Add(ObjectEntry(go, cell, category, subcategory, NameOf(go, def)));
			}

			if (!request.Wants(ScannerTaxonomy.Categories.Buildings, ScannerTaxonomy.Subcategories.Gravitas)) return;
			ScanGravitasProps(worldId, into);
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
			foreach (var pair in Grid.ObjectLayers[(int)ObjectLayer.Building]) {
				var go = pair.Value;
				if (go == null || !_seen.Add(go)) continue;
				if (Grid.WorldIdx[pair.Key] != worldId) continue;
				if (go.GetComponent<global::Building>() != null) continue;
				var prefab = go.GetComponent<KPrefabID>();
				if (prefab == null || !prefab.HasTag(GameTags.Gravitas)) continue;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				into.Add(ObjectEntry(go, cell, ScannerTaxonomy.Categories.Buildings, ScannerTaxonomy.Subcategories.Gravitas,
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
				into.Add(ObjectEntry(go, cell, ScannerTaxonomy.Categories.Buildings, ScannerTaxonomy.Subcategories.Gravitas,
					go.GetComponent<KSelectable>().GetName()));
			}
		}
	}

	/// <summary>
	/// Debris: loose things on the ground, from the game's list of pickupables,
	/// leaving out what is in storage, duplicants, critters, robots, geyser parts
	/// and plants still in a planter. Grouped by the game's name; spoken with the
	/// mod's "Loose" and "Bottled".
	/// </summary>
	internal sealed class DebrisSource: SourceBase {
		private readonly List<Pickupable> _items = new List<Pickupable>();

		public override string Name => "debris";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Debris;

		public override void Scan(ScanRequest request, List<ScanEntry> into) {
			int worldId = TileScan.WorldId;
			_items.Clear();
			Components.Pickupables.GetWorldItems(_items, worldId);
			foreach (var pickupable in _items) {
				if (pickupable.storage != null) continue;
				var prefab = pickupable.GetComponent<KPrefabID>();
				if (prefab == null || DebrisRouter.ShouldExclude(prefab)) continue;
				string subcategory = DebrisRouter.GetSubcategory(prefab);
				if (!request.Wants(ScannerTaxonomy.Categories.Debris, subcategory)) continue;
				var go = pickupable.gameObject;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				into.Add(ObjectEntry(go, cell, ScannerTaxonomy.Categories.Debris, subcategory, go.GetComponent<KSelectable>().GetName()));
			}
		}

		public override string FormatName(ScanEntry entry) => DebrisNameHelper.GetDisplayName((GameObject)entry.Data);
	}

	/// <summary>
	/// Life: duplicants (left out of browsing, found by the search and the
	/// player's own categories), robots, tame and wild critters, and wild and
	/// farmed plants.
	/// </summary>
	internal sealed class LifeSource: SourceBase {
		private readonly List<MinionIdentity> _minions = new List<MinionIdentity>();
		private readonly List<Brain> _brains = new List<Brain>();
		private readonly List<Uprootable> _plants = new List<Uprootable>();
		private readonly HashSet<GameObject> _robots = new HashSet<GameObject>();

		public override string Name => "life";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Life;

		public override void Scan(ScanRequest request, List<ScanEntry> into) {
			int worldId = TileScan.WorldId;
			const string life = ScannerTaxonomy.Categories.Life;

			if (request.Wants(life, ScannerTaxonomy.Subcategories.Duplicants)) {
				_minions.Clear();
				Components.LiveMinionIdentities.GetWorldItems(_minions, worldId);
				foreach (var identity in _minions)
					Add(identity.gameObject, worldId, ScannerTaxonomy.Subcategories.Duplicants, into);
			}

			bool robots = request.Wants(life, ScannerTaxonomy.Subcategories.Robots);
			bool tame = request.Wants(life, ScannerTaxonomy.Subcategories.TameCritters);
			bool wild = request.Wants(life, ScannerTaxonomy.Subcategories.WildCritters);
			if (robots || tame || wild) {
				_brains.Clear();
				_robots.Clear();
				Components.Brains.GetWorldItems(_brains, worldId);
				foreach (var brain in _brains) {
					var go = brain.gameObject;
					var prefab = go.GetComponent<KPrefabID>();
					if (prefab.HasTag(GameTags.Robot)) {
						_robots.Add(go);
						if (robots) Add(go, worldId, ScannerTaxonomy.Subcategories.Robots, into);
						continue;
					}
					if (go.GetComponent<CreatureBrain>() == null) continue;
					bool isWild = LifeRouter.IsWild(go);
					if (isWild ? wild : tame)
						Add(go, worldId, isWild ? ScannerTaxonomy.Subcategories.WildCritters : ScannerTaxonomy.Subcategories.TameCritters, into);
				}
				// Remote workers have no brain: each is found from its dock.
				if (robots) {
					foreach (var dock in Components.RemoteWorkerDocks.GetItems(worldId)) {
						var worker = dock.RemoteWorker;
						if (worker == null || !_robots.Add(worker.gameObject)) continue;
						Add(worker.gameObject, worldId, ScannerTaxonomy.Subcategories.Robots, into);
					}
				}
			}

			bool farm = request.Wants(life, ScannerTaxonomy.Subcategories.FarmPlants);
			bool wildPlants = request.Wants(life, ScannerTaxonomy.Subcategories.WildPlants);
			if (farm || wildPlants) {
				_plants.Clear();
				Components.Uprootables.GetWorldItems(_plants, worldId);
				foreach (var plant in _plants) {
					bool isFarm = LifeRouter.IsFarmPlant(plant);
					if (!(isFarm ? farm : wildPlants)) continue;
					Add(plant.gameObject, worldId, isFarm ? ScannerTaxonomy.Subcategories.FarmPlants : ScannerTaxonomy.Subcategories.WildPlants, into);
				}
			}
		}

		private void Add(GameObject go, int worldId, string subcategory, List<ScanEntry> into) {
			int cell = TileScan.CellOf(go);
			if (!TileScan.Seen(cell, worldId)) return;
			string name = DebrisNameHelper.WithBranchSuffix(go, go.GetComponent<KSelectable>().GetName());
			into.Add(ObjectEntry(go, cell, ScannerTaxonomy.Categories.Life, subcategory, name));
		}
	}
}
