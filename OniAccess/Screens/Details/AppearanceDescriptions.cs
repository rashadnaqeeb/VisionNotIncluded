using System;
using System.Collections.Generic;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Details {
	using Critter = global::STRINGS.ONIACCESS.CRITTER_DESCRIPTIONS;
	using Dupe = global::STRINGS.ONIACCESS.DUPE_DESCRIPTIONS;
	using Person = global::STRINGS.DUPLICANTS.PERSONALITIES;

	/// <summary>
	/// What a duplicant or a critter looks like, in the mod's words: the game
	/// shows it only as a picture.
	///
	/// A duplicant's looks belong to its personality, which the game names by
	/// <c>Personality.nameStringKey</c>: the name of its class under
	/// <c>STRINGS.DUPLICANTS.PERSONALITIES</c>. A critter's belong to its
	/// prefab, named by its config class's <c>ID</c>. Both tables are keyed by
	/// those names taken from the game's own code, so a name the game changes
	/// stops the build. Each entry reads its string when asked: the game
	/// replaces a <c>LocString</c> when a translation loads.
	///
	/// An offline test holds both tables against the game's assembly: every
	/// personality and every critter prefab has an entry.
	/// </summary>
	public static class AppearanceDescriptions {
		internal static readonly Dictionary<string, Func<string>> Personalities =
			// The game matches the key without regard to case (MinionPersonalityPanel upper-cases it).
			new Dictionary<string, Func<string>>(StringComparer.OrdinalIgnoreCase) {
				{ nameof(Person.ABE), () => Dupe.ABE },
				{ nameof(Person.ADA), () => Dupe.ADA },
				{ nameof(Person.AMARI), () => Dupe.AMARI },
				{ nameof(Person.ARI), () => Dupe.ARI },
				{ nameof(Person.ASHKAN), () => Dupe.ASHKAN },
				{ nameof(Person.BANHI), () => Dupe.BANHI },
				{ nameof(Person.BUBBLES), () => Dupe.BUBBLES },
				{ nameof(Person.BURT), () => Dupe.BURT },
				{ nameof(Person.CAMILLE), () => Dupe.CAMILLE },
				{ nameof(Person.CATALINA), () => Dupe.CATALINA },
				{ nameof(Person.DEVON), () => Dupe.DEVON },
				{ nameof(Person.ELLIE), () => Dupe.ELLIE },
				{ nameof(Person.FRANKIE), () => Dupe.FRANKIE },
				{ nameof(Person.GOSSMANN), () => Dupe.GOSSMANN },
				{ nameof(Person.HAROLD), () => Dupe.HAROLD },
				{ nameof(Person.HASSAN), () => Dupe.HASSAN },
				{ nameof(Person.JEAN), () => Dupe.JEAN },
				{ nameof(Person.JOSHUA), () => Dupe.JOSHUA },
				{ nameof(Person.LEIRA), () => Dupe.LEIRA },
				{ nameof(Person.LIAM), () => Dupe.LIAM },
				{ nameof(Person.LINDSAY), () => Dupe.LINDSAY },
				{ nameof(Person.MAE), () => Dupe.MAE },
				{ nameof(Person.MARIE), () => Dupe.MARIE },
				{ nameof(Person.MAX), () => Dupe.MAX },
				{ nameof(Person.MEEP), () => Dupe.MEEP },
				// The one whose string key is not the game's name for it.
				{ nameof(Person.MIMA), () => Dupe.MI_MA },
				{ nameof(Person.NAILS), () => Dupe.NAILS },
				{ nameof(Person.NIKOLA), () => Dupe.NIKOLA },
				{ nameof(Person.NISBET), () => Dupe.NISBET },
				{ nameof(Person.OTTO), () => Dupe.OTTO },
				{ nameof(Person.PEI), () => Dupe.PEI },
				{ nameof(Person.QUINN), () => Dupe.QUINN },
				{ nameof(Person.REN), () => Dupe.REN },
				{ nameof(Person.ROWAN), () => Dupe.ROWAN },
				{ nameof(Person.RUBY), () => Dupe.RUBY },
				{ nameof(Person.STEVE), () => Dupe.STEVE },
				{ nameof(Person.STINKY), () => Dupe.STINKY },
				{ nameof(Person.TRAVALDO), () => Dupe.TRAVALDO },
				{ nameof(Person.FREYJA), () => Dupe.FREYJA },
				{ nameof(Person.HIGBY), () => Dupe.HIGBY },
				{ nameof(Person.MAYA), () => Dupe.MAYA },
				{ nameof(Person.SENA), () => Dupe.SENA },
				{ nameof(Person.JORGE), () => Dupe.JORGE },
				{ nameof(Person.TURNER), () => Dupe.TURNER },
				{ nameof(Person.CHIP), () => Dupe.CHIP },
				{ nameof(Person.EDWIREDO), () => Dupe.EDWIREDO },
				{ nameof(Person.GIZMO), () => Dupe.GIZMO },
				{ nameof(Person.SONYAR), () => Dupe.SONYAR },
				{ nameof(Person.STEELA), () => Dupe.STEELA },
				{ nameof(Person.ULTI), () => Dupe.ULTI },
				{ nameof(Person.KAI), () => Dupe.KAI },
				{ nameof(Person.MINNOW), () => Dupe.MINNOW },
				{ nameof(Person.ZOE), () => Dupe.ZOE },
			};

		// The grown critters. A young one is described as its adult.
		internal static readonly Dictionary<string, Func<string>> Critters =
			new Dictionary<string, Func<string>>(StringComparer.Ordinal) {
				{ HatchConfig.ID, () => Critter.HATCH },
				{ HatchHardConfig.ID, () => Critter.HATCHHARD },
				{ HatchVeggieConfig.ID, () => Critter.HATCHVEGGIE },
				{ HatchMetalConfig.ID, () => Critter.HATCHMETAL },
				{ LightBugConfig.ID, () => Critter.LIGHTBUG },
				{ LightBugOrangeConfig.ID, () => Critter.LIGHTBUGORANGE },
				{ LightBugPurpleConfig.ID, () => Critter.LIGHTBUGPURPLE },
				{ LightBugPinkConfig.ID, () => Critter.LIGHTBUGPINK },
				{ LightBugBlueConfig.ID, () => Critter.LIGHTBUGBLUE },
				{ LightBugBlackConfig.ID, () => Critter.LIGHTBUGBLACK },
				{ LightBugCrystalConfig.ID, () => Critter.LIGHTBUGCRYSTAL },
				{ SquirrelConfig.ID, () => Critter.SQUIRREL },
				{ SquirrelHugConfig.ID, () => Critter.SQUIRRELHUG },
				{ SquirrelAquaticConfig.ID, () => Critter.SQUIRRELAQUATIC },
				{ DreckoConfig.ID, () => Critter.DRECKO },
				{ DreckoPlasticConfig.ID, () => Critter.DRECKOPLASTIC },
				{ CrabConfig.ID, () => Critter.CRAB },
				{ CrabWoodConfig.ID, () => Critter.CRABWOOD },
				{ CrabFreshWaterConfig.ID, () => Critter.CRABFRESHWATER },
				{ PuftConfig.ID, () => Critter.PUFT },
				{ PuftAlphaConfig.ID, () => Critter.PUFTALPHA },
				{ PuftOxyliteConfig.ID, () => Critter.PUFTOXYLITE },
				{ PuftBleachstoneConfig.ID, () => Critter.PUFTBLEACHSTONE },
				{ PacuConfig.ID, () => Critter.PACU },
				{ PacuTropicalConfig.ID, () => Critter.PACUTROPICAL },
				{ PacuCleanerConfig.ID, () => Critter.PACUCLEANER },
				{ OilFloaterConfig.ID, () => Critter.OILFLOATER },
				{ OilFloaterHighTempConfig.ID, () => Critter.OILFLOATERHIGHTEMP },
				{ OilFloaterDecorConfig.ID, () => Critter.OILFLOATERDECOR },
				{ MoleConfig.ID, () => Critter.MOLE },
				{ MoleDelicacyConfig.ID, () => Critter.MOLEDELICACY },
				{ MooConfig.ID, () => Critter.MOO },
				{ DieselMooConfig.ID, () => Critter.DIESELMOO },
				{ GlomConfig.ID, () => Critter.GLOM },
				{ StaterpillarConfig.ID, () => Critter.STATERPILLAR },
				{ StaterpillarLiquidConfig.ID, () => Critter.STATERPILLARLIQUID },
				{ StaterpillarGasConfig.ID, () => Critter.STATERPILLARGAS },
				{ DivergentBeetleConfig.ID, () => Critter.DIVERGENTBEETLE },
				{ DivergentWormConfig.ID, () => Critter.DIVERGENTWORM },
				{ BeeConfig.ID, () => Critter.BEE },
				{ WoodDeerConfig.ID, () => Critter.WOODDEER },
				{ GlassDeerConfig.ID, () => Critter.GLASSDEER },
				{ IceBellyConfig.ID, () => Critter.ICEBELLY },
				{ GoldBellyConfig.ID, () => Critter.GOLDBELLY },
				{ SealConfig.ID, () => Critter.SEAL },
				{ StegoConfig.ID, () => Critter.STEGO },
				{ AlgaeStegoConfig.ID, () => Critter.ALGAESTEGO },
				{ ButterflyConfig.ID, () => Critter.BUTTERFLY },
				{ RaptorConfig.ID, () => Critter.RAPTOR },
				{ ChameleonConfig.ID, () => Critter.CHAMELEON },
				{ PrehistoricPacuConfig.ID, () => Critter.PREHISTORICPACU },
				{ MosquitoConfig.ID, () => Critter.MOSQUITO },
				{ SnailConfig.ID, () => Critter.SNAIL },
				{ SnailIronConfig.ID, () => Critter.SNAILIRON },
				{ SeaHorseConfig.ID, () => Critter.SEAHORSE },
				{ SquidConfig.ID, () => Critter.SQUID },
				{ SeaTurtleConfig.ID, () => Critter.SEATURTLE },
				{ ParrotFishConfig.ID, () => Critter.PARROTFISH },
				{ PufferFishConfig.ID, () => Critter.PUFFERFISH },
				{ SeaFairyConfig.ID, () => Critter.SEAFAIRY },
			};

		/// <summary>Prefabs the game gives a critter's brain that have no
		/// description: the robots and the Beeta hive. Nothing is said for them,
		/// and nothing is logged.</summary>
		internal static readonly HashSet<string> Undescribed = new HashSet<string>(StringComparer.Ordinal) {
			BaseBeeHiveConfig.ID,
			SweepBotConfig.ID,
			ScoutRoverConfig.ID,
			MorbRoverConfig.ID,
			FetchDroneConfig.ID,
		};

		// ---- duplicants ----

		/// <summary>The description of a personality's looks. Null when there is none.</summary>
		public static string ForPersonality(Personality personality) => ForPersonality(personality.nameStringKey);

		/// <summary>The description of a duplicant's looks. Null when there is none.</summary>
		public static string ForPersonality(MinionIdentity duplicant) => ForPersonality(duplicant.nameStringKey);

		/// <summary>The description of a duplicant on offer (the Printing Pod, the
		/// starting crew). Null when there is none.</summary>
		public static string ForPersonality(MinionStartingStats stats) => ForPersonality(stats.personality);

		/// <summary>The description for the game's key of a personality
		/// (<c>Personality.nameStringKey</c>, <c>MinionIdentity.nameStringKey</c>).
		/// Null when there is none.</summary>
		public static string ForPersonality(string nameStringKey) {
			if (Personalities.TryGetValue(nameStringKey, out var text)) return text();
			Missing("personality", nameStringKey);
			return null;
		}

		// ---- critters ----

		/// <summary>The description of a critter's looks, a young one's being its
		/// adult's. Ask only for a thing with a <c>CreatureBrain</c>. Null when
		/// there is none.</summary>
		public static string ForCritter(GameObject critter) {
			string id = critter.GetComponent<KPrefabID>().PrefabTag.Name;
			if (Critters.TryGetValue(id, out var text)) return text();
			// The game's own link from a young critter to what it grows into.
			var young = critter.GetDef<BabyMonitor.Def>();
			if (young != null && Critters.TryGetValue(young.adultPrefab.Name, out text)) return text();
			if (!Undescribed.Contains(id)) Missing("critter", id);
			return null;
		}

		/// <summary>The description of a critter prefab's looks. Null when there is none.</summary>
		public static string ForCritter(Tag prefabId) => ForCritter(Assets.GetPrefab(prefabId));

		// ---- a miss ----

		private static readonly HashSet<string> _reported = new HashSet<string>(StringComparer.Ordinal);

		// The offline test fails the build for a personality or critter of the
		// game's own with no entry, so what arrives here comes from a Workshop
		// mod, or from a game update newer than the build. The line is left out;
		// ending the session over it would cost the player far more than the line.
		private static void Missing(string kind, string id) {
			if (_reported.Add(kind + ":" + id))
				Log.Warn("No appearance description for the " + kind + " " + id + ": the description line is left out");
		}
	}
}
