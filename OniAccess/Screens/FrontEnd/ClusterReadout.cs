using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// What the destination screen says about a cluster, read from the game's
	/// data for it (<c>ColonyDestinationAsteroidBeltData</c>) at the moment of
	/// speaking. The game makes the trait list when it is first asked for after
	/// a pick or a reroll.
	///
	/// A world trait is a descriptor the game colours (its text starts with
	/// <c>&lt;color</c>); the others are layout (blank lines, world names in
	/// bold) or the game's "No Traits". The start world comes first, then the
	/// other worlds in the cluster's order (<c>belt.worlds</c>).
	/// </summary>
	internal static class ClusterReadout {
		internal static string Name(ColonyDestinationAsteroidBeltData belt) {
			if (belt == null) return null;
			string name = string.IsNullOrEmpty(belt.properName) ? null : (string)Strings.Get(belt.properName);
			return string.IsNullOrEmpty(name) ? belt.startWorldName : name;
		}

		private static Tuple<string, string, string> Difficulty(ColonyDestinationAsteroidBeltData belt) =>
			ColonyDestinationAsteroidBeltData.survivalOptions[Mathf.Clamp(belt.difficulty, 0, ColonyDestinationAsteroidBeltData.survivalOptions.Count - 1)];

		private static bool IsTrait(AsteroidDescriptor descriptor) =>
			descriptor.text != null && descriptor.text.Trim().StartsWith("<color");

		/// <summary>The cluster line: name, difficulty, how many world traits,
		/// and how many planetoids besides the start world where there are any.</summary>
		internal static string Summary(ColonyDestinationAsteroidBeltData belt) {
			if (belt == null) return null;
			int traits = 0;
			foreach (var descriptor in belt.GetTraitDescriptors())
				if (IsTrait(descriptor)) traits++;
			var parts = new List<string> {
				Name(belt),
				Difficulty(belt).first,
				string.Format(STRINGS.ONIACCESS.COLONY_SETUP.TRAIT_COUNT, traits, STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.TRAITS_HEADER),
			};
			if (belt.worlds.Count > 0) parts.Add(string.Format(STRINGS.ONIACCESS.COLONY_SETUP.PLANETOID_COUNT, belt.worlds.Count));
			return string.Join(", ", parts);
		}

		private static List<ProcGen.World> Worlds(ColonyDestinationAsteroidBeltData belt) {
			var worlds = new List<ProcGen.World> { belt.GetStartWorld };
			worlds.AddRange(belt.worlds);
			return worlds;
		}

		private static List<AsteroidDescriptor> Traits(ColonyDestinationAsteroidBeltData belt, ProcGen.World world) {
			var traits = new List<AsteroidDescriptor>();
			foreach (var descriptor in belt.GenerateTraitDescriptors(world))
				if (IsTrait(descriptor)) traits.Add(descriptor);
			return traits;
		}

		/// <summary>The answer to Shuffle: "world: trait, trait. world: No Traits",
		/// the start world first.</summary>
		internal static string WorldTraits(ColonyDestinationAsteroidBeltData belt) {
			if (belt == null) return null;
			var lines = new List<string>();
			foreach (var world in Worlds(belt)) {
				var names = new List<string>();
				foreach (var trait in Traits(belt, world)) names.Add(trait.text);
				string traits = names.Count > 0 ? string.Join(", ", names) : (string)STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.NO_TRAITS;
				lines.Add(world.GetProperName() + ": " + traits);
			}
			return string.Join(". ", lines);
		}

		// "Label: text", for a line the game shows under a heading of its own.
		private static string Labeled(string label, string text) =>
			string.IsNullOrEmpty(text) ? null : label + ": " + text;

		private static string WithTooltip(AsteroidDescriptor descriptor) =>
			string.IsNullOrEmpty(descriptor.tooltip) ? descriptor.text : descriptor.text + ", " + descriptor.tooltip;

		/// <summary>The cluster's details, for <see cref="DestinationInfoScreen"/>.</summary>
		internal static void Details(GraphBuilder b, ColonyDestinationAsteroidBeltData belt) {
			var start = belt.GetStartWorld;
			b.Line("description", () => Labeled(STRINGS.UI.FRONTEND.SCENARIOS_MENU.SCENARIO_DESCRIPTION, start.GetProperDescription()));
			b.Line("difficulty", () => {
				var difficulty = Difficulty(belt);
				string text = string.IsNullOrEmpty(difficulty.second) ? difficulty.first : difficulty.first + ", " + difficulty.second;
				return Labeled(STRINGS.ONIACCESS.INFO.DIFFICULTY, text);
			});

			if (belt.worlds.Count == 0) {
				SingleWorld(b, belt);
				return;
			}

			b.Line("nearby", () => Labeled(STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.HEADER_ASTEROID_NEARBY, Asteroids(belt, distant: false)));
			b.Line("distant", () => Labeled(STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.HEADER_ASTEROID_DISTANT, Asteroids(belt, distant: true)));

			foreach (var world in Worlds(belt)) {
				string key = "world:" + world.filePath;
				b.PushContext(world.GetProperName());
				b.Line(key + ":description", () => Labeled(STRINGS.UI.FRONTEND.SCENARIOS_MENU.SCENARIO_DESCRIPTION, world.GetProperDescription()));
				var traits = Traits(belt, world);
				foreach (var trait in traits) {
					b.Line(key + ":trait:" + trait.text, () => WithTooltip(trait));
				}
				if (traits.Count == 0)
					b.Line(key + ":no_traits", () => STRINGS.WORLD_TRAITS.NO_TRAITS.NAME + ", " + STRINGS.WORLD_TRAITS.NO_TRAITS.DESCRIPTION);
				b.PopContext();
			}
		}

		// The asteroids besides the start world, near or far: a world is far
		// when the cluster places it in the outer cluster.
		private static string Asteroids(ColonyDestinationAsteroidBeltData belt, bool distant) {
			var names = new List<string>();
			foreach (var world in belt.worlds) {
				var placement = belt.Layout.worldPlacements.Find(p => p.world == world.filePath);
				bool far = placement != null && placement.locationType == ProcGen.WorldPlacement.LocationType.Cluster;
				if (far == distant) names.Add(world.GetProperName());
			}
			return names.Count == 0 ? null : string.Join(", ", names);
		}

		// One world: its traits under the game's "World Traits" heading, each
		// with its description, and the game's notes in italics as they are.
		private static void SingleWorld(GraphBuilder b, ColonyDestinationAsteroidBeltData belt) {
			b.PushContext(STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.TRAITS_HEADER);
			bool any = false;
			foreach (var descriptor in belt.GetTraitDescriptors()) {
				if (descriptor.text == null) continue;
				string text = descriptor.text.Trim();
				if (text.StartsWith("<i>")) b.Line("note:" + text, () => descriptor.text);
				else if (IsTrait(descriptor)) b.Line("trait:" + text, () => WithTooltip(descriptor));
				else continue;
				any = true;
			}
			if (!any) b.Line("no_traits", () => STRINGS.WORLD_TRAITS.NO_TRAITS.NAME);
			b.PopContext();
		}
	}
}
