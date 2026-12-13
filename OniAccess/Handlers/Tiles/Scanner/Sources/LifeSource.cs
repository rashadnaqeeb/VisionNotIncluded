using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Util;
using OniAccess.Handlers.Tiles.Scanner.Core;
using UnityEngine;
using static OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy;

namespace OniAccess.Handlers.Tiles.Scanner.Sources {
	/// <summary>
	/// Life: duplicants (left out of browsing, found by the search and the
	/// player's own categories), robots, tame and wild critters, and wild and
	/// farmed plants.
	/// </summary>
	internal sealed class LifeSource: SourceBase {
		private readonly HashSet<GameObject> _robots = new HashSet<GameObject>();

		public override string Name => "life";

		public override bool Produces(string category) => category == Categories.Life;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			int worldId = TileScan.WorldId;
			const string life = Categories.Life;

			if (request.Wants(life, Subcategories.Duplicants)) {
				foreach (var identity in Components.LiveMinionIdentities.Items)
					Add(identity.gameObject, identity.GetComponent<KPrefabID>(), worldId, Subcategories.Duplicants, into);
			}

			bool robots = request.Wants(life, Subcategories.Robots);
			bool tame = request.Wants(life, Subcategories.TameCritters);
			bool wild = request.Wants(life, Subcategories.WildCritters);
			if (robots || tame || wild) {
				_robots.Clear();
				foreach (var brain in Components.Brains.Items) {
					var go = brain.gameObject;
					var prefab = go.GetComponent<KPrefabID>();
					if (prefab.HasTag(GameTags.Robot)) {
						_robots.Add(go);
						if (robots) Add(go, prefab, worldId, Subcategories.Robots, into);
						continue;
					}
					if (!(brain is CreatureBrain) && go.GetComponent<CreatureBrain>() == null) continue;
					bool isWild = prefab.HasTag(GameTags.Creatures.Wild);
					if (isWild ? wild : tame)
						Add(go, prefab, worldId, isWild ? Subcategories.WildCritters : Subcategories.TameCritters, into);
				}
				// Remote workers have no brain: each is found from its dock.
				if (robots) {
					foreach (var dock in Components.RemoteWorkerDocks.GetItems(worldId)) {
						var worker = dock.RemoteWorker;
						if (worker == null || !_robots.Add(worker.gameObject)) continue;
						Add(worker.gameObject, worker.GetComponent<KPrefabID>(), worldId, Subcategories.Robots, into);
					}
				}
				_robots.Clear();
			}

			bool farm = request.Wants(life, Subcategories.FarmPlants);
			bool wildPlants = request.Wants(life, Subcategories.WildPlants);
			if (farm || wildPlants) {
				foreach (var plant in Components.Uprootables.Items) {
					bool isFarm = IsFarmPlant(plant);
					if (!(isFarm ? farm : wildPlants)) continue;
					Add(plant.gameObject, plant.GetComponent<KPrefabID>(), worldId,
						isFarm ? Subcategories.FarmPlants : Subcategories.WildPlants, into);
				}
			}
		}

		// A branch has no planter of its own: it goes where its trunk goes.
		private static bool IsFarmPlant(Uprootable plant) {
			var trunk = plant.GetSMI<PlantBranch.Instance>()?.GetTrunk();
			if (trunk != null)
				plant = trunk.GetComponent<Uprootable>();
			return plant.GetPlanterStorage != null;
		}

		private void Add(GameObject go, KPrefabID prefab, int worldId, string subcategory, List<ScanEntry> into) {
			int cell = TileScan.CellOf(go);
			if (!TileScan.Seen(cell, worldId)) return;
			string name = go.GetComponent<KSelectable>().GetName();
			// Only a branch of a tree is named as one; the helper looks the prefab id up again.
			if (prefab != null && prefab.HasTag(GameTags.PlantBranch)) name = DebrisNameHelper.WithBranchSuffix(go, name);
			into.Add(ObjectEntry(go, cell, Categories.Life, subcategory, name));
		}
	}
}
