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

			ScanProbe.Mark("buildings.list");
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
			foreach (var pair in TileScan.Objects((int)ObjectLayer.Building, worldId)) {
				var go = pair.Value;
				if (!_seen.Add(go)) continue;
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
	///
	/// A packed map has hundreds of thousands of these and every key reads them
	/// all, so each is read through what the game already holds on the
	/// pickupable (its prefab id, its selectable, the cell the game keeps it at)
	/// and nothing is looked up on the object again.
	/// </summary>
	internal sealed class DebrisSource: SourceBase {
		private const string Kind = "debris";
		private readonly HashSet<KPrefabID> _planted = new HashSet<KPrefabID>();

		public override string Name => "debris";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Debris;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			const string debris = ScannerTaxonomy.Categories.Debris;
			int worldId = TileScan.WorldId;
			bool materials = request.Wants(debris, ScannerTaxonomy.Subcategories.Materials);
			bool food = request.Wants(debris, ScannerTaxonomy.Subcategories.Food);
			bool items = request.Wants(debris, ScannerTaxonomy.Subcategories.Items);
			bool bottles = request.Wants(debris, ScannerTaxonomy.Subcategories.Bottles);

			// Plants in a planter are pickupables too. There are few: found once
			// here, not asked of every loose thing.
			_planted.Clear();
			foreach (var plant in Components.Uprootables.Items)
				if (plant.GetPlanterStorage != null) _planted.Add(plant.GetComponent<KPrefabID>());

			// Every pickupable of the game: those of other worlds fail the test of the cell.
			var pickupables = Components.Pickupables.Items;
			for (int i = 0; i < pickupables.Count; i++) {
				var pickupable = pickupables[i];
				if (pickupable.storage != null) continue;
				var prefab = pickupable.KPrefabID;
				if (prefab == null) continue;
				string subcategory = DebrisRouter.Route(prefab);
				if (subcategory == null) continue;
				if (_planted.Count > 0 && _planted.Contains(prefab)) continue;
				bool wanted = ReferenceEquals(subcategory, ScannerTaxonomy.Subcategories.Materials) ? materials
					: ReferenceEquals(subcategory, ScannerTaxonomy.Subcategories.Food) ? food
					: ReferenceEquals(subcategory, ScannerTaxonomy.Subcategories.Items) ? items
					: bottles;
				if (!wanted) continue;
				// The cell the game keeps the thing at, which is where the cursor
				// finds it. The game keeps it only while it listens for the thing's
				// moves: a thing riding a rail is stored in nothing and yet not
				// listened to, and is asked where it is.
				int cell = pickupable.cellChangedHandlerID != -1 ? pickupable.cachedCell : TileScan.CellOf(pickupable.gameObject);
				if (!TileScan.Seen(cell, worldId)) continue;
				// Its name is its selectable's, which the game holds on the
				// clearable it gives every pickupable.
				var entry = Entry(debris, subcategory, pickupable.Clearable.selectable.GetName(),
					new ScanKey(Kind, pickupable.GetInstanceID())).At(TileScan.Pos(cell));
				entry.Data = pickupable;
				into.Add(entry);
			}
			_planted.Clear();
		}

		public override string FormatName(ScanEntry entry) => DebrisNameHelper.GetDisplayName(((Pickupable)entry.Data).gameObject);
	}

	/// <summary>
	/// Life: duplicants (left out of browsing, found by the search and the
	/// player's own categories), robots, tame and wild critters, and wild and
	/// farmed plants.
	/// </summary>
	internal sealed class LifeSource: SourceBase {
		private readonly HashSet<GameObject> _robots = new HashSet<GameObject>();

		public override string Name => "life";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Life;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			int worldId = TileScan.WorldId;
			const string life = ScannerTaxonomy.Categories.Life;

			if (request.Wants(life, ScannerTaxonomy.Subcategories.Duplicants)) {
				foreach (var identity in Components.LiveMinionIdentities.Items)
					Add(identity.gameObject, identity.GetComponent<KPrefabID>(), worldId, ScannerTaxonomy.Subcategories.Duplicants, into);
			}

			bool robots = request.Wants(life, ScannerTaxonomy.Subcategories.Robots);
			bool tame = request.Wants(life, ScannerTaxonomy.Subcategories.TameCritters);
			bool wild = request.Wants(life, ScannerTaxonomy.Subcategories.WildCritters);
			if (robots || tame || wild) {
				_robots.Clear();
				foreach (var brain in Components.Brains.Items) {
					var go = brain.gameObject;
					var prefab = go.GetComponent<KPrefabID>();
					if (prefab.HasTag(GameTags.Robot)) {
						_robots.Add(go);
						if (robots) Add(go, prefab, worldId, ScannerTaxonomy.Subcategories.Robots, into);
						continue;
					}
					if (!(brain is CreatureBrain) && go.GetComponent<CreatureBrain>() == null) continue;
					bool isWild = prefab.HasTag(GameTags.Creatures.Wild);
					if (isWild ? wild : tame)
						Add(go, prefab, worldId, isWild ? ScannerTaxonomy.Subcategories.WildCritters : ScannerTaxonomy.Subcategories.TameCritters, into);
				}
				// Remote workers have no brain: each is found from its dock.
				if (robots) {
					foreach (var dock in Components.RemoteWorkerDocks.GetItems(worldId)) {
						var worker = dock.RemoteWorker;
						if (worker == null || !_robots.Add(worker.gameObject)) continue;
						Add(worker.gameObject, worker.GetComponent<KPrefabID>(), worldId, ScannerTaxonomy.Subcategories.Robots, into);
					}
				}
			}

			bool farm = request.Wants(life, ScannerTaxonomy.Subcategories.FarmPlants);
			bool wildPlants = request.Wants(life, ScannerTaxonomy.Subcategories.WildPlants);
			if (farm || wildPlants) {
				foreach (var plant in Components.Uprootables.Items) {
					bool isFarm = LifeRouter.IsFarmPlant(plant);
					if (!(isFarm ? farm : wildPlants)) continue;
					Add(plant.gameObject, plant.GetComponent<KPrefabID>(), worldId,
						isFarm ? ScannerTaxonomy.Subcategories.FarmPlants : ScannerTaxonomy.Subcategories.WildPlants, into);
				}
			}
		}

		private void Add(GameObject go, KPrefabID prefab, int worldId, string subcategory, List<ScanEntry> into) {
			int cell = TileScan.CellOf(go);
			if (!TileScan.Seen(cell, worldId)) return;
			string name = go.GetComponent<KSelectable>().GetName();
			// Only a branch of a tree is named as one; the helper looks the prefab id up again.
			if (prefab != null && prefab.HasTag(GameTags.PlantBranch)) name = DebrisNameHelper.WithBranchSuffix(go, name);
			into.Add(ObjectEntry(go, cell, ScannerTaxonomy.Categories.Life, subcategory, name));
		}
	}
}
