using System.Collections.Generic;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// What a tech says, read live from the game's research on every call.
	/// </summary>
	internal static class ResearchHelper {
		/// <summary>
		/// A tech in the Browse tab: "Name. state[. needs prerequisites]. progress or cost.
		/// unlocks items. description". The prerequisites only for a locked tech.
		/// </summary>
		internal static string BuildTechLabel(Tech tech) {
			var parts = new List<string> { tech.Name, State(tech) };
			if (!tech.IsComplete() && !tech.ArePrerequisitesComplete()) parts.Add(BuildPrereqList(tech));
			AddBody(tech, parts);
			return Sentences(parts);
		}

		/// <summary>
		/// A tech in the tree: "Name. state. progress or cost. unlocks items. description.
		/// needs prerequisites. leads to techs", the last two where there are any.
		/// </summary>
		internal static string BuildTreeLabel(Tech tech) {
			var parts = new List<string> { tech.Name, State(tech) };
			AddBody(tech, parts);
			parts.Add(BuildPrereqList(tech));
			if (tech.unlockedTech.Count > 0) {
				var names = new List<string>();
				foreach (var next in tech.unlockedTech) names.Add(next.Name);
				parts.Add(string.Format(STRINGS.ONIACCESS.RESEARCH.LEADS_TO_FMT, string.Join(", ", names)));
			}
			return Sentences(parts);
		}

		/// <summary>"Name, state", for a list of techs to go to.</summary>
		internal static string NameAndState(Tech tech) =>
			string.Format(STRINGS.ONIACCESS.SKILLS.NAME_STATUS, tech.Name, State(tech));

		/// <summary>"completed", "available" or "locked", with "queued" after it while the tech is
		/// in the research queue.</summary>
		internal static string State(Tech tech) {
			if (tech.IsComplete()) return STRINGS.ONIACCESS.RESEARCH.COMPLETED;
			string state = tech.ArePrerequisitesComplete() ? (string)STRINGS.ONIACCESS.RESEARCH.AVAILABLE : STRINGS.ONIACCESS.RESEARCH.LOCKED;
			foreach (var queued in global::Research.Instance.GetResearchQueue())
				if (queued.tech == tech) return state + ", " + STRINGS.ONIACCESS.STATES.QUEUED;
			return state;
		}

		// Progress if any points are in the tech, else its cost; then what it unlocks and its description.
		private static void AddBody(Tech tech, List<string> parts) {
			var ti = !tech.IsComplete() ? global::Research.Instance.Get(tech) : null;
			parts.Add((ti != null && HasProgress(ti) ? BuildProgressString(ti) : null) ?? BuildCostString(tech));
			parts.Add(BuildUnlocksList(tech));
			parts.Add(tech.desc);
		}

		/// <summary>A queued tech: "Name[. active]. progress per type. unlocks items. description".</summary>
		internal static string BuildQueuedTechLabel(TechInstance ti, bool isActive) {
			var parts = new List<string> { ti.tech.Name };
			if (isActive) parts.Add(STRINGS.ONIACCESS.RESEARCH.ACTIVE);
			parts.Add(BuildProgressString(ti));
			parts.Add(BuildUnlocksList(ti.tech));
			parts.Add(ti.tech.desc);
			return Sentences(parts);
		}

		// "15 Alpha Research, 30 Beta Research"; null for a tech that costs nothing.
		private static string BuildCostString(Tech tech) {
			var costParts = new List<string>();
			foreach (var kv in tech.costsByResearchTypeID) {
				if (kv.Value <= 0f) continue;
				string typeName = GetResearchTypeName(kv.Key);
				costParts.Add(string.Format(STRINGS.ONIACCESS.RESEARCH.POINTS_ENTRY, $"{kv.Value:F0}", typeName));
			}
			return costParts.Count > 0 ? string.Join(", ", costParts) : null;
		}

		// "15 of 50 Alpha Research, 0 of 30 Beta Research"; null for a tech that costs nothing.
		private static string BuildProgressString(TechInstance ti) {
			var progressParts = new List<string>();
			foreach (var kv in ti.tech.costsByResearchTypeID) {
				if (kv.Value <= 0f) continue;
				string typeName = GetResearchTypeName(kv.Key);
				ti.progressInventory.PointsByTypeID.TryGetValue(kv.Key, out float current);
				progressParts.Add(string.Format(STRINGS.ONIACCESS.RESEARCH.PROGRESS_ENTRY,
				$"{current:F0}", $"{kv.Value:F0}", typeName));
			}
			return progressParts.Count > 0 ? string.Join(", ", progressParts) : null;
		}

		// "needs Tech A completed, Tech B"; null for a tech that needs none.
		private static string BuildPrereqList(Tech tech) {
			if (tech.requiredTech == null || tech.requiredTech.Count == 0)
				return null;
			var prereqParts = new List<string>();
			foreach (var prereq in tech.requiredTech) {
				string entry = prereq.Name;
				if (prereq.IsComplete())
					entry = string.Format(STRINGS.ONIACCESS.RESEARCH.PREREQ_COMPLETED, entry);
				prereqParts.Add(entry);
			}
			return string.Format(STRINGS.ONIACCESS.RESEARCH.NEEDS_FMT, string.Join(", ", prereqParts));
		}

		// "unlocks Gas Pipe, Gas Pump"; null for a tech that unlocks nothing.
		private static string BuildUnlocksList(Tech tech) {
			var names = new List<string>();
			foreach (var item in tech.unlockedItems)
				if (Game.IsCorrectDlcActiveForCurrentSave(item)) names.Add(item.Name);
			if (names.Count == 0)
				return null;
			return string.Format(STRINGS.ONIACCESS.RESEARCH.UNLOCKS_FMT, string.Join(", ", names));
		}

		/// <summary>The research points banked for the whole colony; null where the game
		/// keeps none, or there are none.</summary>
		internal static string BuildPointInventoryString() {
			if (!global::Research.Instance.UseGlobalPointInventory)
				return null;
			var inv = global::Research.Instance.globalPointInventory;
			if (inv == null) return null;
			var parts = new List<string>();
			foreach (var kv in inv.PointsByTypeID) {
				if (kv.Value <= 0f) continue;
				string typeName = GetResearchTypeName(kv.Key);
				parts.Add(string.Format(STRINGS.ONIACCESS.RESEARCH.POINTS_ENTRY, $"{kv.Value:F0}", typeName));
			}
			return parts.Count > 0
				? string.Format(STRINGS.ONIACCESS.RESEARCH.BANKED_POINTS_FMT, string.Join(", ", parts))
				: null;
		}

		/// <summary>Every tech, by tier and then name.</summary>
		internal static List<Tech> GetAllTechs() {
			var result = new List<Tech>(Db.Get().Techs.resources);
			result.Sort((a, b) => {
				int cmp = a.tier.CompareTo(b.tier);
				return cmp != 0 ? cmp : string.Compare(a.Name, b.Name, System.StringComparison.Ordinal);
			});
			return result;
		}

		/// <summary>
		/// What else type-ahead finds a tech by: the name and description of each item it
		/// unlocks, the text of the game's own tooltip on the tech. Never spoken.
		/// </summary>
		internal static string BuildSearchSecondary(Tech tech) {
			var parts = new List<string>();
			foreach (var item in tech.unlockedItems) {
				if (!Game.IsCorrectDlcActiveForCurrentSave(item)) continue;
				parts.Add(item.Name);
				if (!string.IsNullOrEmpty(item.description))
					parts.Add(item.description);
			}
			return string.Join(" ", parts);
		}

		/// <summary>Parts joined as sentences: ". " between them, or a space after a part that
		/// already ends a sentence (a game description ending in a full stop). Null and empty
		/// parts are left out.</summary>
		internal static string Sentences(List<string> parts) {
			var sb = new System.Text.StringBuilder();
			foreach (var part in parts) {
				if (string.IsNullOrEmpty(part)) continue;
				if (sb.Length > 0) {
					char last = sb[sb.Length - 1];
					sb.Append(last == '.' || last == '!' || last == '?' ? " " : ". ");
				}
				sb.Append(part);
			}
			return sb.ToString();
		}

		private static bool HasProgress(TechInstance ti) {
			foreach (var kv in ti.progressInventory.PointsByTypeID) {
				if (kv.Value > 0f) return true;
			}
			return false;
		}

		private static string GetResearchTypeName(string typeId) {
			var researchType = global::Research.Instance.GetResearchType(typeId);
			return researchType != null ? researchType.name : typeId;
		}
	}
}
