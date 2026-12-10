using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>
	/// The appearance descriptions against the game's own assembly: every
	/// personality and every critter prefab the game has is described, and
	/// every entry reads the string written for it. A personality or a critter
	/// a game update adds fails here, not in a player's session.
	///
	/// The game's lists are read from its code, since its database is not
	/// there without a running game:
	/// - A personality is a class under <c>STRINGS.DUPLICANTS.PERSONALITIES</c>.
	///   The game builds a personality's name and bio keys from
	///   <c>Personality.nameStringKey</c>, so each personality in the game's
	///   data file has one. The data file itself cannot be read here.
	/// - A critter prefab is an entity config whose <c>CreatePrefab</c> leads to
	///   <c>EntityTemplates.AddCreatureBrain</c>, found by reading the calls in
	///   the game's methods; its prefab id is the config's <c>ID</c> constant.
	///   A config that also calls <c>ExtendEntityToBeingABaby</c> is a young
	///   critter, which is described as its adult through the game's own link
	///   (<c>BabyMonitor.Def.adultPrefab</c>) and needs no entry.
	/// </summary>
	public class AppearanceDescriptionsTests {
		// Prefabs the game gives a critter's brain for which no description has
		// been written: the Beeta hive and the four robots. The mod has never
		// described them, and a description is the owner's to write. A new name
		// goes here only with that decision.
		private static readonly string[] DeclaredGaps = {
			"BeeHive",
			"FetchDrone",
			"MorbRover",
			"ScoutRover",
			"SweepBot",
		};

		// ---- the game's lists ----

		private static List<string> GamePersonalities() =>
			typeof(STRINGS.DUPLICANTS.PERSONALITIES).GetNestedTypes(BindingFlags.Public)
				.Select(type => type.Name).OrderBy(name => name, StringComparer.Ordinal).ToList();

		private sealed class CritterPrefabs {
			public readonly List<string> Grown = new List<string>();
			public readonly List<string> Young = new List<string>();
			// Configs that make a critter in a way this test cannot give a prefab id for.
			public readonly List<string> Unnamed = new List<string>();
		}

		private static readonly Lazy<CritterPrefabs> Game = new Lazy<CritterPrefabs>(ReadCritterPrefabs);

		private static CritterPrefabs ReadCritterPrefabs() {
			Type[] types;
			try {
				types = typeof(EntityTemplates).Assembly.GetTypes();
			} catch (ReflectionTypeLoadException e) {
				// Types whose dependencies are not on the test's path are null here.
				types = e.Types.Where(t => t != null).ToArray();
			}

			const BindingFlags declared = BindingFlags.Public | BindingFlags.NonPublic
				| BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
			var callers = new Dictionary<MethodBase, List<MethodBase>>();
			foreach (var type in types) {
				foreach (var method in type.GetMethods(declared)) {
					foreach (var called in CalledMethods(method)) {
						if (!callers.TryGetValue(called, out var list)) callers[called] = list = new List<MethodBase>();
						list.Add(method);
					}
				}
			}

			MethodBase addBrain = typeof(EntityTemplates).GetMethod(nameof(EntityTemplates.AddCreatureBrain));
			MethodBase makeYoung = typeof(EntityTemplates).GetMethod(nameof(EntityTemplates.ExtendEntityToBeingABaby));
			Assert.NotNull(addBrain);
			Assert.NotNull(makeYoung);

			// Every method that leads to AddCreatureBrain, through any number of calls.
			var reach = new HashSet<MethodBase> { addBrain };
			var queue = new Queue<MethodBase>();
			queue.Enqueue(addBrain);
			while (queue.Count > 0) {
				if (!callers.TryGetValue(queue.Dequeue(), out var list)) continue;
				foreach (var caller in list)
					if (reach.Add(caller)) queue.Enqueue(caller);
			}

			var youngMakers = callers.TryGetValue(makeYoung, out var young) ? young : new List<MethodBase>();
			var result = new CritterPrefabs();
			foreach (var method in reach) {
				var config = method.DeclaringType;
				if (typeof(IMultiEntityConfig).IsAssignableFrom(config)) {
					result.Unnamed.Add(config.Name + " (makes several prefabs)");
					continue;
				}
				if (!typeof(IEntityConfig).IsAssignableFrom(config) || method.Name != nameof(IEntityConfig.CreatePrefab)) continue;
				var id = config.GetField("ID", BindingFlags.Public | BindingFlags.Static);
				if (id == null || !id.IsLiteral || id.FieldType != typeof(string)) {
					result.Unnamed.Add(config.Name + " (no ID constant)");
					continue;
				}
				(youngMakers.Contains(method) ? result.Young : result.Grown).Add((string)id.GetRawConstantValue());
			}
			result.Grown.Sort(StringComparer.Ordinal);
			result.Young.Sort(StringComparer.Ordinal);
			return result;
		}

		private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
			.GetFields(BindingFlags.Public | BindingFlags.Static)
			.Select(field => (OpCode)field.GetValue(null))
			.ToDictionary(op => op.Value);

		// The methods of the game's own assembly a method calls, read from its
		// instructions. Only a plain method of the same assembly is followed (a
		// method definition token): the config classes call each other and
		// EntityTemplates that way. A call into another assembly, or one through
		// a generic type or method, is not on the way to AddCreatureBrain.
		private static IEnumerable<MethodBase> CalledMethods(MethodBase method) {
			var body = method.GetMethodBody();
			if (body == null) yield break; // abstract or external
			byte[] il = body.GetILAsByteArray();
			int at = 0;
			while (at < il.Length) {
				short value = il[at++];
				if (value == 0xFE) value = (short)(0xFE00 | il[at++]);
				var op = OpCodesByValue[value];
				switch (op.OperandType) {
					case OperandType.InlineMethod:
						int token = BitConverter.ToInt32(il, at);
						if (token >> 24 == 0x06) yield return method.Module.ResolveMethod(token);
						at += 4;
						break;
					case OperandType.InlineNone:
						break;
					case OperandType.ShortInlineBrTarget:
					case OperandType.ShortInlineI:
					case OperandType.ShortInlineVar:
						at += 1;
						break;
					case OperandType.InlineVar:
						at += 2;
						break;
					case OperandType.InlineI8:
					case OperandType.InlineR:
						at += 8;
						break;
					case OperandType.InlineSwitch:
						at += 4 + 4 * BitConverter.ToInt32(il, at);
						break;
					default:
						at += 4;
						break;
				}
			}
		}

		// ---- the mod's strings ----

		// The English of every description string of one class, by field name.
		private static Dictionary<string, string> DescriptionStrings(Type strings) {
			var result = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (var field in strings.GetFields(BindingFlags.Public | BindingFlags.Static)) {
				if (field.FieldType != typeof(LocString)) continue;
				result.Add(field.Name, ((LocString)field.GetValue(null)).text);
			}
			return result;
		}

		// The string key the released mod built at run time for a personality:
		// its English name in capitals with "-" as "_". Only Mi-Ma's differs
		// from the game's own key for the personality.
		private static string DupeStringFor(string personality) => personality == "MIMA" ? "MI_MA" : personality;

		// The released mod's key for a critter: its prefab id in capitals.
		private static string CritterStringFor(string prefabId) => prefabId.ToUpperInvariant();

		private static List<string> WrongStrings(Dictionary<string, Func<string>> table, Dictionary<string, string> strings,
			Func<string, string> stringFor) {
			var problems = new List<string>();
			foreach (var entry in table) {
				string field = stringFor(entry.Key);
				if (!strings.TryGetValue(field, out string english)) problems.Add(entry.Key + ": there is no string " + field);
				else if (entry.Value() != english) problems.Add(entry.Key + ": does not read the string " + field);
				else if (string.IsNullOrWhiteSpace(english)) problems.Add(entry.Key + ": the string " + field + " is empty");
			}
			var read = new HashSet<string>(table.Keys.Select(stringFor), StringComparer.Ordinal);
			problems.AddRange(strings.Keys.Where(field => !read.Contains(field)).Select(field => field + ": no entry reads this string"));
			return problems;
		}

		// ---- the tests ----

		[Fact]
		public void TheGameHasPersonalitiesAndCritters() {
			// Guards the test itself: an empty list would pass everything below.
			Assert.True(GamePersonalities().Count >= 50, "personalities found in the game's strings: " + GamePersonalities().Count);
			Assert.True(Game.Value.Grown.Count >= 60, "grown critter prefabs found in the game's assembly: " + Game.Value.Grown.Count);
			Assert.True(Game.Value.Young.Count >= 50, "young critter prefabs found in the game's assembly: " + Game.Value.Young.Count);
			Assert.True(Game.Value.Unnamed.Count == 0,
				"configs that make a critter whose prefab id this test cannot read: " + string.Join(", ", Game.Value.Unnamed));
		}

		[Fact]
		public void EveryPersonalityOfTheGameHasADescription() {
			var missing = GamePersonalities().Where(name => !AppearanceDescriptions.Personalities.ContainsKey(name)).ToList();
			Assert.True(missing.Count == 0, "personalities with no appearance description: " + string.Join(", ", missing));
		}

		[Fact]
		public void EveryGrownCritterOfTheGameHasADescriptionOrIsADeclaredGap() {
			var missing = Game.Value.Grown
				.Where(id => !AppearanceDescriptions.Critters.ContainsKey(id) && !DeclaredGaps.Contains(id)).ToList();
			Assert.True(missing.Count == 0, "critter prefabs with no appearance description: " + string.Join(", ", missing));
		}

		[Fact]
		public void EveryCritterEntryIsAGrownCritterOfTheGame() {
			var extra = AppearanceDescriptions.Critters.Keys.Where(id => !Game.Value.Grown.Contains(id)).ToList();
			Assert.True(extra.Count == 0, "entries whose prefab the game does not give a critter's brain: " + string.Join(", ", extra));
		}

		[Fact]
		public void TheDeclaredGapsAreTheOnesTheModStaysSilentFor() {
			Assert.Equal(DeclaredGaps.OrderBy(id => id, StringComparer.Ordinal).ToList(),
				AppearanceDescriptions.Undescribed.OrderBy(id => id, StringComparer.Ordinal).ToList());
			foreach (string id in DeclaredGaps) {
				Assert.True(Game.Value.Grown.Contains(id), id + " is no longer a critter prefab of the game: take it off the list");
				Assert.False(AppearanceDescriptions.Critters.ContainsKey(id), id + " has a description now: take it off the list");
			}
		}

		[Fact]
		public void EveryPersonalityEntryReadsItsOwnString() {
			var problems = WrongStrings(AppearanceDescriptions.Personalities,
				DescriptionStrings(typeof(STRINGS.ONIACCESS.DUPE_DESCRIPTIONS)), DupeStringFor);
			Assert.True(problems.Count == 0, string.Join("\n", problems));
		}

		[Fact]
		public void EveryCritterEntryReadsItsOwnString() {
			var problems = WrongStrings(AppearanceDescriptions.Critters,
				DescriptionStrings(typeof(STRINGS.ONIACCESS.CRITTER_DESCRIPTIONS)), CritterStringFor);
			Assert.True(problems.Count == 0, string.Join("\n", problems));
		}

		[Fact]
		public void APersonalityIsFoundWhateverTheCaseOfItsKey() {
			// The game upper-cases the key before it uses it, so a save may hold any case.
			Assert.Equal(AppearanceDescriptions.ForPersonality("MIMA"), AppearanceDescriptions.ForPersonality("Mima"));
			Assert.NotNull(AppearanceDescriptions.ForPersonality("abe"));
		}
	}
}
