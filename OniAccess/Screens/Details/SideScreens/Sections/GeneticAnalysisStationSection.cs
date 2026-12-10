using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>GeneticAnalysisStationSideScreen</c> (the Botanical Analyzer): the
	/// game's message, then one toggle per seed with mutant varieties, on while
	/// the station may analyse it, with the game's word for it (allowed,
	/// forbidden, no mutants). Enter clicks the row's toggle.
	///
	/// The game reuses its rows by position, in the order of its own walk over
	/// the discovered species. A line takes its identity from the seed at the
	/// same place, and reads the setting from the station.
	/// </summary>
	internal sealed class GeneticAnalysisStationSection: SideScreenSection<GeneticAnalysisStationSideScreen> {
		protected override void Build(GraphBuilder b, GeneticAnalysisStationSideScreen screen, GameObject target) {
			b.Line(screen.message);
			var station = screen.target;
			var seeds = RowSeeds();
			for (int i = 0; i < seeds.Count && i < screen.rows.Count; i++) {
				var row = screen.rows[i];
				var toggle = row.GetComponent<KToggle>();
				if (!Press.Shown(toggle)) continue;
				var seed = seeds[i];
				var label = row.GetReference<LocText>("Label");
				var progress = row.GetReference<LocText>("ProgressLabel");
				var node = ControlNodes.Toggle(toggle, () => !station.GetSeedForbidden(seed), () => Spoken.Text(label))
					.WithValue(() => Spoken.Text(progress));
				b.AddItem(ControlId.Structural(("botanical analyzer seed", seed)), node);
			}
		}

		// The seeds behind the game's rows, in the game's order (DrawPickerMenu):
		// each discovered species with more than one subspecies whose plant
		// makes a seed the colony has discovered.
		private static List<Tag> RowSeeds() {
			var catalog = PlantSubSpeciesCatalog.Instance;
			var seeds = new List<Tag>();
			foreach (var species in catalog.GetAllDiscoveredSpecies()) {
				if (catalog.GetAllSubSpeciesForSpecies(species).Count <= 1) continue;
				var prefab = Assets.GetPrefab(species);
				if (prefab == null) continue;
				var producer = prefab.GetComponent<SeedProducer>();
				if (producer == null) continue;
				var seed = producer.seedInfo.seedId.ToTag();
				if (DiscoveredResources.Instance.IsDiscovered(seed)) seeds.Add(seed);
			}
			return seeds;
		}
	}
}
