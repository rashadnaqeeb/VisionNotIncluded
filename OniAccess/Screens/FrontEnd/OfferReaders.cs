using System;
using System.Collections.Generic;
using OniAccess.Screens.Details;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The lines of one duplicant on offer, in a <c>CharacterContainer</c> of
	/// the duplicant selection or the Printing Pod: name, "Bionic Duplicant"
	/// for a bionic, interests, traits, expectations, attributes, the mod's
	/// appearance description and the game's bio. Every line reads the
	/// container at the moment of speaking.
	///
	/// A container makes its duplicant by coroutine a frame or two after it
	/// shows, and makes it anew on a reroll; until <c>stats</c> is set there
	/// is nothing to declare.
	/// </summary>
	internal static class CharacterReader {
		public static bool Ready(CharacterContainer c) => c.stats != null;

		public static bool IsBionic(CharacterContainer c) => c.stats.personality.model == GameTags.Minions.Models.Bionic;

		/// <summary>The identity of the name line.</summary>
		public static ControlId NameId(CharacterContainer c) => OfferIds.Of(c, "name");

		/// <summary>The name, and "Bionic Duplicant" under it for a bionic.</summary>
		public static void DeclareName(GraphBuilder b, CharacterContainer c) {
			b.AddItem(NameId(c), GraphNodes.Text(() => Name(c)));
			if (IsBionic(c))
				b.AddItem(OfferIds.Of(c, "model"), GraphNodes.Text(() => global::STRINGS.DUPLICANTS.MODEL.BIONIC.NAME));
		}

		/// <summary>Everything after the name: interests, traits, expectations,
		/// attributes, the appearance description and the bio.</summary>
		public static void DeclareDetails(GraphBuilder b, CharacterContainer c) {
			// The game shows one entry per interest, and hides them all for a bionic.
			foreach (var entry in c.aptitudeEntries) {
				if (!entry.activeInHierarchy) continue;
				var shown = entry;
				b.AddItem(ControlId.ForObject(shown), GraphNodes.Text(() => Interest(shown)));
			}

			bool bionic = IsBionic(c);
			var traits = c.stats.Traits;
			// The game leaves out the first trait, the personality's base trait (CharacterContainer.SetInfoText).
			for (int i = 1; i < traits.Count; i++) {
				var trait = traits[i];
				b.AddItem(OfferIds.Of(c, "trait:" + trait.Id), GraphNodes.Text(() => Trait(trait, bionic)));
			}

			// The stress reaction and the overjoyed response.
			foreach (var label in c.expectationLabels) {
				if (!Press.Shown(label)) continue;
				var shown = label;
				b.AddItem(ControlNodes.Id(shown), GraphNodes.Text(() => WithTooltip(Spoken.Text(shown), shown)));
			}

			// The attributes, which the game fills in a frame after the rest. Their
			// panel can be hidden while the rest shows (1.8.2 read them anyway).
			foreach (var group in c.iconGroups) {
				if (!group.activeSelf) continue;
				var shown = group;
				var text = shown.GetComponentInChildren<LocText>(includeInactive: true);
				var tooltip = shown.GetComponent<ToolTip>();
				b.AddItem(ControlId.ForObject(shown), GraphNodes.Text(() => {
					string tip = Spoken.Tooltip(tooltip);
					return Spoken.IsBlank(tip) ? Spoken.Text(text) : Spoken.Text(text) + ", " + tip;
				}));
			}

			if (Looks(c) != null)
				b.AddItem(OfferIds.Of(c, "appearance"), GraphNodes.Text(() => Looks(c)));

			b.Line(c.description).WithoutTooltip();
		}

		/// <summary>What a reroll, a filter change or a new name changes, as one
		/// answer: the name, "Bionic Duplicant" for a bionic, and each interest.</summary>
		public static string NameAndInterests(CharacterContainer c) {
			var parts = new List<string> { Name(c) };
			if (IsBionic(c)) parts.Add(global::STRINGS.DUPLICANTS.MODEL.BIONIC.NAME);
			foreach (var entry in c.aptitudeEntries)
				if (entry.activeInHierarchy) parts.Add(Interest(entry));
			return string.Join(", ", parts);
		}

		internal static string Name(CharacterContainer c) => Spoken.Text(c.characterNameTitle.titleText);

		// "Interest: Mining, +1 Digging": every text the entry shows.
		private static string Interest(GameObject entry) =>
			STRINGS.ONIACCESS.INFO.INTEREST + ": " + Spoken.Texts(entry.transform);

		// "Positive trait: Quick Learner, ..." with the trait's tooltip, as the
		// game shows it over the trait's name. A bionic's traits are its
		// upgrades and bugs.
		private static string Trait(Klei.AI.Trait trait, bool bionic) {
			string kind = bionic
				? (trait.PositiveTrait ? STRINGS.ONIACCESS.INFO.BIONIC_UPGRADE : STRINGS.ONIACCESS.INFO.BIONIC_BUG)
				: (trait.PositiveTrait ? STRINGS.ONIACCESS.INFO.POSITIVE_TRAIT : STRINGS.ONIACCESS.INFO.NEGATIVE_TRAIT);
			string line = kind + ": " + trait.GetName();
			string tooltip = Spoken.CleanTooltip(trait.GetTooltip());
			return Spoken.IsBlank(tooltip) ? line : line + ", " + tooltip;
		}

		// A line of text with the tooltip the game shows over it.
		private static string WithTooltip(string text, Component over) {
			string tooltip = Spoken.Tooltip(over);
			return Spoken.IsBlank(tooltip) ? text : text + ", " + tooltip;
		}

		private static string Looks(CharacterContainer c) {
			string looks = AppearanceDescriptions.ForPersonality(c.stats);
			return looks == null ? null : string.Format(STRINGS.ONIACCESS.INFO.DUPE_DESCRIPTION, looks);
		}
	}

	/// <summary>
	/// The lines of one care package on offer at the Printing Pod: name,
	/// quantity, what the colony has, description and effects. They are read
	/// through the container's own text methods, the ones its labels are set
	/// from, once the container has drawn its package
	/// (<c>carePackageInstanceData</c>).
	/// </summary>
	internal static class CarePackageReader {
		public static bool Ready(CarePackageContainer c) => c.carePackageInstanceData != null;

		public static void Declare(GraphBuilder b, CarePackageContainer c) {
			Line(b, c, "name", c.GetSpawnableName);
			Line(b, c, "quantity", c.GetSpawnableQuantityOnly);
			Line(b, c, "has", () => ColonyHas(c));
			Line(b, c, "description", c.GetSpawnableDescription);
			Line(b, c, "effects", c.GetSpawnableEffects);
		}

		private static void Line(GraphBuilder b, CarePackageContainer c, string key, Func<string> text) {
			if (Spoken.IsBlank(text())) return;
			b.AddItem(OfferIds.Of(c, key), GraphNodes.Text(text));
		}

		// The game's "Available: 200 kg" said as "Colony has: 200 kg", the
		// owner's wording. Should a translation of the game's line not match
		// its own format, the game's line is said as it is.
		private static string ColonyHas(CarePackageContainer c) {
			string shown = c.GetCurrentQuantity(ClusterManager.Instance.activeWorld.worldInventory);
			string amount = FormatArgument.Extract(global::STRINGS.UI.IMMIGRANTSCREEN.CARE_PACKAGE_CURRENT_AMOUNT, shown);
			return amount == null ? shown : string.Format(STRINGS.ONIACCESS.INFO.COLONY_HAS, amount);
		}
	}

	/// <summary>The value a one-argument format put into a text.</summary>
	internal static class FormatArgument {
		/// <summary>The text that stands where <c>{0}</c> is in
		/// <paramref name="format"/>, or null when <paramref name="text"/> was
		/// not made from it.</summary>
		public static string Extract(string format, string text) {
			if (format == null || text == null) return null;
			int at = format.IndexOf("{0}", StringComparison.Ordinal);
			if (at < 0 || format.IndexOf("{0}", at + 3, StringComparison.Ordinal) >= 0) return null;
			string before = format.Substring(0, at);
			string after = format.Substring(at + 3);
			if (text.Length < before.Length + after.Length) return null;
			if (!text.StartsWith(before, StringComparison.Ordinal) || !text.EndsWith(after, StringComparison.Ordinal)) return null;
			return text.Substring(before.Length, text.Length - before.Length - after.Length);
		}
	}
}

namespace OniAccess.Screens.FrontEnd {
	/// <summary>Identities of the lines of one offer. The screens show three or
	/// four offers at once, each with the same lines, and an identity is equal
	/// by its key alone, so the key names the offer's object too.</summary>
	internal static class OfferIds {
		public static UI.Graph.ControlId Of(UnityEngine.Object offer, string key) =>
			UI.Graph.ControlId.Referenced(offer, offer.GetInstanceID() + ":" + key);
	}
}
