using System;
using System.Collections.Generic;

using Database;
using Klei.AI;

namespace OniAccess.Screens.Knowledge {
	/// <summary>What the skills screen says of a duplicant, a skill, a hat and a booster, read live.</summary>
	internal static class SkillsHelper {
		// ========================================
		// DUPE QUERIES
		// ========================================

		internal static void ResolveDupe(
			IAssignableIdentity identity,
			out MinionIdentity minionIdentity,
			out StoredMinionIdentity storedIdentity) {
			if (identity is MinionAssignablesProxy proxy) {
				var go = proxy.GetTargetGameObject();
				minionIdentity = go.GetComponent<MinionIdentity>();
				storedIdentity = go.GetComponent<StoredMinionIdentity>();
			} else {
				minionIdentity = identity as MinionIdentity;
				storedIdentity = identity as StoredMinionIdentity;
			}
		}

		internal static MinionResume GetResume(IAssignableIdentity identity) {
			ResolveDupe(identity, out var minionIdentity, out _);
			return minionIdentity != null
				? minionIdentity.GetComponent<MinionResume>()
				: null;
		}

		internal static Tag GetDupeModel(IAssignableIdentity identity) {
			ResolveDupe(identity, out var minionIdentity, out var storedIdentity);
			if (minionIdentity != null)
				return minionIdentity.model;
			if (storedIdentity != null)
				return storedIdentity.model;
			return Tag.Invalid;
		}

		internal static bool IsStored(IAssignableIdentity identity) {
			ResolveDupe(identity, out var minionIdentity, out _);
			return minionIdentity == null;
		}

		// ========================================
		// SKILL QUERIES
		// ========================================

		internal static List<Skill> GetSkillsForModel(Tag model) {
			var result = new List<Skill>();
			foreach (var skill in Db.Get().Skills.resources) {
				if (!Shows(skill, model)) continue;
				result.Add(skill);
			}
			result.Sort((a, b) => {
				int cmp = a.tier.CompareTo(b.tier);
				if (cmp != 0) return cmp;
				string groupA = Db.Get().SkillGroups.Get(a.skillGroup).Name;
				string groupB = Db.Get().SkillGroups.Get(b.skillGroup).Name;
				cmp = string.Compare(groupA, groupB, StringComparison.Ordinal);
				return cmp != 0 ? cmp : string.Compare(a.Name, b.Name, StringComparison.Ordinal);
			});
			return result;
		}

		/// <summary>Whether the game's skill screen shows a skill for a duplicant of this model:
		/// not deprecated, right for the save's DLC, and for this model or any.</summary>
		internal static bool Shows(Skill skill, Tag model) =>
			!skill.deprecated && Game.IsCorrectDlcActiveForCurrentSave(skill)
			&& (skill.requiredDuplicantModel == null || skill.requiredDuplicantModel == model);

		/// <summary>The skills that need this one, that the game shows for this model.</summary>
		internal static IList<Skill> GetChildren(Skill parent, Tag model) {
			var children = new List<Skill>();
			foreach (var skill in Db.Get().Skills.resources) {
				if (!Shows(skill, model)) continue;
				if (skill.priorSkills.Contains(parent.Id))
					children.Add(skill);
			}
			return children;
		}

		/// <summary>The skills this one needs, that the game shows for this model.</summary>
		internal static IList<Skill> GetParents(Skill child, Tag model) {
			var parents = new List<Skill>();
			foreach (var id in child.priorSkills) {
				var skill = Db.Get().Skills.TryGet(id);
				if (skill != null && Shows(skill, model))
					parents.Add(skill);
			}
			return parents;
		}

		// ========================================
		// BUCKET CLASSIFICATION
		// ========================================

		internal enum Bucket { Available, Locked, Mastered }

		internal static List<Skill> GetSkillsInBucket(
			Bucket bucket, IAssignableIdentity identity, Tag model) {
			var resume = GetResume(identity);
			var all = GetSkillsForModel(model);
			var result = new List<Skill>();

			foreach (var skill in all) {
				var skillBucket = ClassifySkill(skill, resume, identity);
				if (skillBucket == bucket)
					result.Add(skill);
			}
			return result;
		}

		internal static Bucket ClassifySkill(
			Skill skill, MinionResume resume, IAssignableIdentity identity) {
			if (resume != null) {
				if (resume.HasMasteredSkill(skill.Id))
					return Bucket.Mastered;
				var conditions = resume.GetSkillMasteryConditions(skill.Id);
				if (resume.CanMasterSkill(conditions))
					return Bucket.Available;
				return Bucket.Locked;
			}
			// Stored minion: check MasteryBySkillID directly
			ResolveDupe(identity, out _, out var stored);
			if (stored != null && stored.HasMasteredSkill(skill.Id))
				return Bucket.Mastered;
			return Bucket.Locked;
		}

		// ========================================
		// LABEL BUILDERS
		// ========================================

		internal static string BuildDupeLabel(IAssignableIdentity identity) {
			var parts = new List<string>();
			parts.Add(identity.GetProperName());

			if (IsStored(identity)) {
				parts.Add(STRINGS.ONIACCESS.TABLE.STORED);
				return string.Join(", ", parts);
			}

			var resume = GetResume(identity);
			if (resume != null) {
				int points = resume.AvailableSkillpoints;
				parts.Add(string.Format(STRINGS.ONIACCESS.SKILLS.POINTS, points));

				float morale = Db.Get().Attributes.QualityOfLife
					.Lookup(resume).GetTotalValue();
				float expectation = Db.Get().Attributes.QualityOfLifeExpectation
					.Lookup(resume).GetTotalValue();
				parts.Add(string.Format(STRINGS.ONIACCESS.SKILLS.MORALE_OF,
					$"{morale:F0}", $"{expectation:F0}"));
			}
			return string.Join(", ", parts);
		}

		/// <summary>
		/// A skill: "Name. group. status. description. perks. morale need. mastered by N". In
		/// the tree, where the column is the group, the group is left out and the skills it
		/// needs and leads to are added at the end.
		/// </summary>
		internal static string BuildSkillLabel(
			Skill skill, IAssignableIdentity identity, bool inTree = false) {
			var parts = new List<string>();
			parts.Add(skill.Name);

			var group = Db.Get().SkillGroups.Get(skill.skillGroup);
			if (!inTree && group != null && !string.IsNullOrEmpty(group.Name))
				parts.Add(group.Name);

			var resume = GetResume(identity);
			AddStatusDetail(parts, skill, resume, identity);

			if (!string.IsNullOrEmpty(skill.description))
				parts.Add(skill.description);

			string perks = BuildPerksList(skill);
			if (perks != null)
				parts.Add(perks);

			var bucket = ClassifySkill(skill, resume, identity);
			if (bucket != Bucket.Mastered) {
				bool granted = resume != null && resume.HasBeenGrantedSkill(skill);
				if (!granted) {
					int moraleCost = skill.GetMoraleExpectation();
					if (moraleCost > 0)
						parts.Add(string.Format(
							STRINGS.ONIACCESS.SKILLS.MORALE_NEED, moraleCost));
				}
			}

			int masteryCount = CountMasters(skill.Id);
			if (masteryCount > 0)
				parts.Add(string.Format(
					STRINGS.ONIACCESS.SKILLS.MASTERED_BY, masteryCount));

			if (inTree) {
				var model = GetDupeModel(identity);
				string needs = Names(GetParents(skill, model));
				if (needs != null) parts.Add(string.Format(STRINGS.ONIACCESS.RESEARCH.NEEDS_FMT, needs));
				string leads = Names(GetChildren(skill, model));
				if (leads != null) parts.Add(string.Format(STRINGS.ONIACCESS.RESEARCH.LEADS_TO_FMT, leads));
			}
			return ResearchHelper.Sentences(parts);
		}

		private static string Names(IList<Skill> skills) {
			if (skills.Count == 0) return null;
			var names = new List<string>(skills.Count);
			foreach (var skill in skills) names.Add(skill.Name);
			return string.Join(", ", names);
		}

		/// <summary>"Name, status", for a list of skills to go to.</summary>
		internal static string NameAndStatus(Skill skill, IAssignableIdentity identity) {
			var parts = new List<string>();
			AddStatusDetail(parts, skill, GetResume(identity), identity);
			return string.Format(STRINGS.ONIACCESS.SKILLS.NAME_STATUS, skill.Name, string.Join(", ", parts));
		}

		private static void AddStatusDetail(
			List<string> parts, Skill skill,
			MinionResume resume, IAssignableIdentity identity) {
			if (resume != null) {
				if (resume.HasMasteredSkill(skill.Id)) {
					parts.Add(resume.HasBeenGrantedSkill(skill)
						? (string)STRINGS.ONIACCESS.SKILLS.GRANTED
						: (string)STRINGS.ONIACCESS.SKILLS.MASTERED);
					return;
				}
				var conditions = resume.GetSkillMasteryConditions(skill.Id);
				if (resume.CanMasterSkill(conditions)) {
					parts.Add(STRINGS.ONIACCESS.SKILLS.AVAILABLE);
					if (Array.Exists(conditions,
						c => c == MinionResume.SkillMasteryConditions.StressWarning))
						parts.Add(STRINGS.ONIACCESS.SKILLS.MORALE_DEFICIT);
					if (Array.Exists(conditions,
						c => c == MinionResume.SkillMasteryConditions.SkillAptitude))
						parts.Add(STRINGS.ONIACCESS.SKILLS.INTERESTED);
				} else {
					parts.Add(GetLockReason(skill, resume));
				}
				return;
			}
			// Stored
			ResolveDupe(identity, out _, out var stored);
			if (stored != null && stored.HasMasteredSkill(skill.Id)) {
				parts.Add(STRINGS.ONIACCESS.SKILLS.MASTERED);
				return;
			}
			parts.Add(STRINGS.ONIACCESS.SKILLS.LOCKED);
		}

		internal static string GetLockReason(Skill skill, MinionResume resume) {
			var conditions = resume.GetSkillMasteryConditions(skill.Id);
			if (Array.Exists(conditions,
				c => c == MinionResume.SkillMasteryConditions.UnableToLearn)) {
				string traitName = GetBlockingTraitName(skill, resume);
				return traitName != null
					? string.Format(STRINGS.ONIACCESS.SKILLS.BLOCKED_BY, traitName)
					: (string)STRINGS.ONIACCESS.SKILLS.CANNOT_LEARN;
			}
			if (Array.Exists(conditions,
				c => c == MinionResume.SkillMasteryConditions.MissingPreviousSkill)) {
				var missing = GetMissingPrereqs(skill, resume);
				return string.Format(STRINGS.ONIACCESS.RESEARCH.NEEDS_FMT, string.Join(", ", missing));
			}
			if (Array.Exists(conditions,
				c => c == MinionResume.SkillMasteryConditions.NeedsSkillPoints))
				return STRINGS.ONIACCESS.SKILLS.NO_SKILL_POINTS;
			return STRINGS.ONIACCESS.SKILLS.LOCKED;
		}

		private static string GetBlockingTraitName(Skill skill, MinionResume resume) {
			var group = Db.Get().SkillGroups.Get(skill.skillGroup);
			if (group == null || string.IsNullOrEmpty(group.choreGroupID))
				return null;
			var traits = resume.GetComponent<Klei.AI.Traits>();
			if (traits == null) return null;
			traits.IsChoreGroupDisabled(group.choreGroupID, out var disablingTrait);
			return disablingTrait?.Name;
		}

		private static List<string> GetMissingPrereqs(Skill skill, MinionResume resume) {
			var missing = new List<string>();
			foreach (var prereqId in skill.priorSkills) {
				if (!resume.HasMasteredSkill(prereqId)) {
					var prereq = Db.Get().Skills.TryGet(prereqId);
					missing.Add(prereq != null ? prereq.Name : prereqId);
				}
			}
			return missing;
		}

		internal static string BuildPerksList(Skill skill) {
			var perkParts = new List<string>();
			foreach (var perk in skill.perks) {
				if (!Game.IsCorrectDlcActiveForCurrentSave(perk)) continue;
				string desc = SkillPerk.GetDescription(perk.Id);
				if (!string.IsNullOrEmpty(desc))
					perkParts.Add(desc);
			}
			return perkParts.Count > 0 ? string.Join(", ", perkParts) : null;
		}

		internal static int CountMasters(string skillId) {
			int count = 0;
			foreach (var mi in Components.LiveMinionIdentities.Items) {
				var resume = mi.GetComponent<MinionResume>();
				if (resume != null && resume.HasMasteredSkill(skillId))
					count++;
			}
			return count;
		}

		// ========================================
		// DUPE INFO LABELS
		// ========================================

		internal static List<string> BuildDupeInfoLabels(IAssignableIdentity identity) {
			var labels = new List<string>();
			var resume = GetResume(identity);

			if (resume == null) {
				labels.Add(string.Format(STRINGS.ONIACCESS.SKILLS.NAME_STORED,
					identity.GetProperName()));
				return labels;
			}

			// Name and points
			labels.Add(string.Format(STRINGS.ONIACCESS.SKILLS.NAME_POINTS,
				identity.GetProperName(),
				string.Format(STRINGS.ONIACCESS.SKILLS.POINTS, resume.AvailableSkillpoints)));

			// Interests (skill groups with aptitude)
			labels.Add(BuildInterestsLabel(resume));

			// Morale breakdown
			var moraleAttr = Db.Get().Attributes.QualityOfLife.Lookup(resume);
			labels.Add(BuildModifierBreakdown(
				STRINGS.UI.SKILLS_SCREEN.MORALE, moraleAttr));

			// Morale need breakdown
			var expectAttr = Db.Get().Attributes.QualityOfLifeExpectation.Lookup(resume);
			labels.Add(BuildModifierBreakdown(
				STRINGS.UI.SKILLS_SCREEN.MORALE_EXPECTATION, expectAttr));

			// XP progress
			float xp = resume.TotalExperienceGained;
			float prevBar = MinionResume.CalculatePreviousExperienceBar(
				resume.TotalSkillPointsGained);
			float nextBar = MinionResume.CalculateNextExperienceBar(
				resume.TotalSkillPointsGained);
			labels.Add(string.Format(STRINGS.ONIACCESS.SKILLS.XP_PROGRESS,
				$"{xp - prevBar:F0}", $"{nextBar - prevBar:F0}"));

			return labels;
		}

		/// <summary>"hat: name", the hat the duplicant is changing to, else the one worn.</summary>
		internal static string HatLabel(MinionResume resume) =>
			string.Format(STRINGS.ONIACCESS.SKILLS.HAT_LABEL,
				GetCurrentHatName(resume) ?? (string)STRINGS.ONIACCESS.SKILLS.NO_HAT);

		private static string BuildInterestsLabel(MinionResume resume) {
			var names = new List<string>();
			foreach (var group in Db.Get().SkillGroups.resources) {
				if (resume.AptitudeBySkillGroup.TryGetValue(
					new HashedString(group.Id), out float aptitude) && aptitude > 0f)
					names.Add(group.Name);
			}
			if (names.Count == 0)
				return STRINGS.ONIACCESS.SKILLS.NO_INTERESTS;
			return string.Format(STRINGS.ONIACCESS.SKILLS.INTERESTS,
				string.Join(", ", names));
		}

		private static string BuildModifierBreakdown(
			string header, AttributeInstance attr) {
			string total = $"{attr.GetTotalValue():F0}";
			var parts = new List<string>();
			parts.Add(string.Format(STRINGS.ONIACCESS.SKILLS.HEADER_TOTAL,
				header, total));
			for (int i = 0; i < attr.Modifiers.Count; i++) {
				var mod = attr.Modifiers[i];
				float val = mod.Value;
				if (val == 0f) continue;
				string sign = val > 0 ? "+" : "";
				parts.Add(string.Format(STRINGS.ONIACCESS.SKILLS.MODIFIER_LINE,
					mod.GetDescription(), sign, $"{val:F0}"));
			}
			// ". " so the Alt+Up/Down reviewer breaks each modifier onto its own line;
			// the total and every contributor step one at a time instead of one long blob.
			return string.Join(". ", parts);
		}

		// ========================================
		// HAT QUERIES
		// ========================================

		internal static string GetCurrentHatName(MinionResume resume) {
			string hatId = string.IsNullOrEmpty(resume.TargetHat)
				? resume.CurrentHat
				: resume.TargetHat;
			if (string.IsNullOrEmpty(hatId)) return null;
			foreach (var skill in Db.Get().Skills.resources) {
				if (skill.hat == hatId)
					return skill.Name;
			}
			return hatId;
		}

		// ========================================
		// BOOSTER QUERIES (DLC3-safe)
		// ========================================

		internal static bool IsBionic(IAssignableIdentity identity) {
			if (!DlcManager.IsContentSubscribed(DlcManager.DLC3_ID))
				return false;
			return GetDupeModel(identity) == GameTags.Minions.Models.Bionic;
		}

		internal static string BuildSlotSummary(MinionIdentity minionIdentity) {
			var smi = minionIdentity.GetSMI<BionicUpgradesMonitor.Instance>();
			return string.Format(STRINGS.ONIACCESS.SKILLS.BOOSTER_SLOTS,
				smi.AssignedSlotCount, smi.UnlockedSlotCount);
		}

		/// <summary>
		/// One kind of booster for a bionic duplicant, as the game's booster row counts it:
		/// assigned is the duplicant's slots holding one of this kind, available the boosters
		/// of this kind on the duplicant's world assigned to nobody.
		/// </summary>
		internal static string BuildBoosterLabel(MinionIdentity minionIdentity, Tag tag) {
			int assigned = AssignedBoosters(minionIdentity, tag);
			var parts = new List<string>();
			parts.Add(Assets.GetPrefab(tag).GetProperName());
			parts.Add(string.Format(STRINGS.ONIACCESS.SKILLS.ASSIGNED, assigned));
			parts.Add(string.Format(STRINGS.ONIACCESS.SKILLS.BOOSTER_AVAILABLE, FreeBoosters(minionIdentity, tag)));
			if (BionicUpgradeComponentConfig.UpgradesData.TryGetValue(tag, out var upgradeData)
				&& !string.IsNullOrEmpty(upgradeData.stateMachineDescription))
				parts.Add(upgradeData.stateMachineDescription);
			return ResearchHelper.Sentences(parts);
		}

		/// <summary>The boosters of a kind on the duplicant's world that nobody has.</summary>
		internal static int FreeBoosters(MinionIdentity minionIdentity, Tag tag) {
			var items = ClusterManager.Instance.GetWorld(minionIdentity.GetMyWorldId()).worldInventory.CreatePickupablesList(tag);
			int free = 0;
			if (items != null)
				foreach (var item in items)
					if (item.GetComponent<Assignable>().assignee == null) free++;
			return free;
		}

		/// <summary>Whether the duplicant has a slot a new booster can go in: unlocked,
		/// holding no assignment and no installed booster (one being ejected).</summary>
		internal static bool HasEmptySlot(MinionIdentity minionIdentity) {
			foreach (var slot in minionIdentity.GetSMI<BionicUpgradesMonitor.Instance>().upgradeComponentSlots)
				if (!slot.IsLocked && !slot.HasUpgradeComponentAssigned && !slot.HasUpgradeInstalled)
					return true;
			return false;
		}

		/// <summary>How many of the duplicant's slots hold a booster of this kind.</summary>
		internal static int AssignedBoosters(MinionIdentity minionIdentity, Tag tag) {
			int count = 0;
			foreach (var slot in minionIdentity.GetSMI<BionicUpgradesMonitor.Instance>().upgradeComponentSlots)
				if (slot.assignedUpgradeComponent != null && slot.assignedUpgradeComponent.PrefabID() == tag) count++;
			return count;
		}

		/// <summary>
		/// The slot to take a booster of this kind out of, in the order the game's own
		/// decrement means to (its button tests its condition the wrong way round and does
		/// nothing): the last one whose booster is installed and is the one assigned, else the
		/// last one holding this kind. -1 when none does.
		/// </summary>
		internal static int SlotToUnassign(MinionIdentity minionIdentity, Tag tag) {
			var slots = minionIdentity.GetSMI<BionicUpgradesMonitor.Instance>().upgradeComponentSlots;
			for (int i = slots.Length - 1; i >= 0; i--) {
				var slot = slots[i];
				if (slot.assignedUpgradeComponent != null && slot.assignedUpgradeComponent.PrefabID() == tag
					&& slot.HasUpgradeInstalled && slot.AssignedUpgradeMatchesInstalledUpgrade)
					return i;
			}
			for (int i = slots.Length - 1; i >= 0; i--) {
				var slot = slots[i];
				if (slot.assignedUpgradeComponent != null && slot.assignedUpgradeComponent.PrefabID() == tag)
					return i;
			}
			return -1;
		}
	}
}
