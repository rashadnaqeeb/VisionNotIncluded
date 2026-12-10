using System.Collections.Generic;
using Database;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// The skills screen (the game's <c>SkillsScreen</c>), in three parts, Tab between them:
	///  - Duplicants: the game's duplicant rows, in its order. Moving onto a row presses it, so
	///    the game selects that duplicant and the rest of the screen shows them. Enter goes to
	///    Skills.
	///  - Skills, for the selected duplicant: Dupe Info (points, interests, morale and its
	///    expectation broken down, experience, the hat with the game's hat list), then the
	///    skills available, locked and mastered, then, for a bionic duplicant, the boosters.
	///  - Tree: the duplicant's skill tree as a grid (<see cref="TierGrid"/>): tiers as rows,
	///    the game's skill groups as columns.
	///
	/// Enter on a skill presses the game's skill widget, which learns it when it can. On a
	/// booster, Plus presses the game's increment button and Minus presses the game's control
	/// for the slot to empty (see <see cref="Unassign"/>).
	/// </summary>
	public sealed class SkillsTreeScreen: GameScreen<SkillsScreen> {
		public static readonly InputCategory Keys = new InputCategory("skills");
		private static readonly InputCategory[] Categories = { Keys, TierGrid.Keys, InputCategory.UI };
		private const string AssignKey = "skills.booster_assign";
		private const string UnassignKey = "skills.booster_unassign";
		private const string DupesStop = "dupes";
		private const string SkillsStop = "skills";
		private const string TreeStop = "tree";

		private static readonly ControlId DupeInfo = ControlId.Structural("skills.info");
		private static readonly ControlId Available = ControlId.Structural("skills.available");
		private static readonly ControlId Locked = ControlId.Structural("skills.locked");
		private static readonly ControlId Mastered = ControlId.Structural("skills.mastered");
		private static readonly ControlId Boosters = ControlId.Structural("skills.boosters");

		// The first build after the screen opens lands on the selected duplicant and opens Dupe Info.
		private bool _opening;

		public SkillsTreeScreen(SkillsScreen view) : base(view) { }

		public static void RegisterInput() {
			InputManager.Register(AssignKey, () => STRINGS.ONIACCESS.SKILLS.HELP_BOOSTER_ASSIGN, Keys, () => Run(AssignKey))
				.AddBinding(KeyCode.Equals).AddBinding(KeyCode.KeypadPlus);
			InputManager.Register(UnassignKey, () => STRINGS.ONIACCESS.SKILLS.HELP_BOOSTER_UNASSIGN, Keys, () => Run(UnassignKey))
				.AddBinding(KeyCode.Minus).AddBinding(KeyCode.KeypadMinus);
		}

		private static void Run(string key) {
			if (!Navigation.RunKey(key)) Press.Refused();
		}

		public override string ScreenName => STRINGS.ONIACCESS.SKILLS.HANDLER_NAME;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override object InitialFocusStop => DupesStop;

		public override void OnPush() {
			base.OnPush();
			_opening = true;
		}

		// The duplicant the game's screen shows: the row the player last pressed, a duplicant the
		// screen was opened on, or the game's first.
		private IAssignableIdentity Selected => View.CurrentlySelectedMinion;

		private static GameObject Target(IAssignableIdentity identity) {
			if (identity == null) return null;
			SkillsHelper.ResolveDupe(identity, out var live, out var stored);
			return live != null ? live.gameObject : stored != null ? stored.gameObject : null;
		}

		public override void OnUpdate() {
			base.OnUpdate();
			// Focus on a duplicant's row selects that duplicant, by pressing the row as a click
			// would, so the skills and the tree show whoever focus is on.
			if (!Equals(Navigation.FocusedStop, DupesStop)) return;
			if (!(Navigation.FocusedTarget is SkillMinionWidget row) || !Press.Shown(row)) return;
			if (Target(row.assignableIdentity) == Target(Selected)) return;
			Press.Click(row);
		}

		protected override void Build(GraphBuilder b, SkillsScreen view) {
			var selected = Selected;
			bool opening = _opening;
			_opening = false;
			Dupes(b, view, opening);
			if (selected == null) return; // a colony with no duplicants
			Skills(b, view, selected, opening);
			Tree(b, view, selected);
		}

		// ---- Duplicants ----

		private void Dupes(GraphBuilder b, SkillsScreen view, bool opening) {
			b.BeginStop(DupesStop);
			b.PushContext(STRINGS.ONIACCESS.SKILLS.DUPES_TAB);
			var selected = Target(Selected);
			foreach (var row in view.sortableRows) {
				if (row == null || row.assignableIdentity.IsNullOrDestroyed()) continue;
				var widget = row;
				var identity = row.assignableIdentity;
				var node = GraphNodes.Text(() => SkillsHelper.BuildDupeLabel(identity));
				node.SearchText = () => identity.GetProperName();
				node.Target = widget;
				node.OnActivate = () => Navigation.FocusStop(SkillsStop, byKey: true);
				var id = ControlId.Referenced(identity, new TierGrid.ItemKey(DupesStop, identity));
				b.AddItem(id, node);
				if (opening && Target(identity) == selected) b.SetStart(id);
			}
			b.PopContext();
		}

		// ---- Skills ----

		private void Skills(GraphBuilder b, SkillsScreen view, IAssignableIdentity selected, bool opening) {
			b.BeginStop(SkillsStop);
			b.PushContext(STRINGS.ONIACCESS.SKILLS.SKILLS_TAB);
			if (opening) b.Open(DupeInfo);

			b.BeginGroup(DupeInfo, GraphNodes.Group(() => STRINGS.ONIACCESS.SKILLS.BUCKET_DUPE_INFO));
			if (b.IsExpanded(DupeInfo)) DupeInfoLines(b, view, selected);
			b.EndGroup();

			var model = SkillsHelper.GetDupeModel(selected);
			SkillBucket(b, view, Available, () => STRINGS.ONIACCESS.RESEARCH.BUCKET_AVAILABLE, SkillsHelper.Bucket.Available, model);
			SkillBucket(b, view, Locked, () => STRINGS.ONIACCESS.RESEARCH.BUCKET_LOCKED, SkillsHelper.Bucket.Locked, model);
			SkillBucket(b, view, Mastered, () => STRINGS.ONIACCESS.SKILLS.BUCKET_MASTERED, SkillsHelper.Bucket.Mastered, model);

			SkillsHelper.ResolveDupe(selected, out var live, out _);
			// Boosters only for a live bionic duplicant, as the game shows its booster panel.
			if (live != null && SkillsHelper.IsBionic(selected)) {
				var group = GraphNodes.Group(() => STRINGS.ONIACCESS.SKILLS.BUCKET_BOOSTERS);
				group.ExcludeFromSearch = true;
				b.BeginGroup(Boosters, group);
				if (b.IsExpanded(Boosters)) BoosterLines(b, view, live);
				b.EndGroup();
			}
			b.PopContext();
		}

		private void DupeInfoLines(GraphBuilder b, SkillsScreen view, IAssignableIdentity selected) {
			var labels = SkillsHelper.BuildDupeInfoLabels(selected);
			for (int i = 0; i < labels.Count; i++) {
				int line = i;
				var node = GraphNodes.Text(() => {
					var now = SkillsHelper.BuildDupeInfoLabels(Selected);
					return line < now.Count ? now[line] : null;
				});
				node.ExcludeFromSearch = true;
				b.AddItem(ControlId.Structural("skills.info:" + line), node);
			}
			var resume = SkillsHelper.GetResume(selected);
			if (resume == null) return; // a duplicant in storage: the game offers no hat list
			// The game's hat list: Enter opens it, and picking a hat is the game's own choice
			// (no hat applies at once; a hat starts the chore to put it on if the duplicant has it).
			var hat = b.DropDown(view.hatDropDown, () => SkillsHelper.HatLabel(SkillsHelper.GetResume(Selected)),
				id: ControlId.Structural("skills.hat"));
			hat.ExcludeFromSearch = true;
			if (!Press.Shown(view.hatDropDown.openButton))
				b.AddItem(ControlId.Structural("skills.hat_text"), GraphNodes.Text(() => SkillsHelper.HatLabel(SkillsHelper.GetResume(Selected))));
		}

		private void SkillBucket(GraphBuilder b, SkillsScreen view, ControlId id, System.Func<string> name, SkillsHelper.Bucket bucket, Tag model) {
			b.BeginGroup(id, GraphNodes.Group(name, searchInside: true));
			if (b.IsExpanded(id))
				foreach (var skill in SkillsHelper.GetSkillsInBucket(bucket, Selected, model)) {
					var s = skill;
					b.AddItem(ControlId.Referenced(s, new TierGrid.ItemKey(SkillsStop, s)),
						SkillNode(view, s, () => SkillsHelper.BuildSkillLabel(s, Selected)));
				}
			b.EndGroup();
		}

		// ---- Boosters ----

		private void BoosterLines(GraphBuilder b, SkillsScreen view, MinionIdentity minion) {
			var summary = GraphNodes.Text(() => SkillsHelper.BuildSlotSummary(minion));
			summary.ExcludeFromSearch = true;
			b.AddItem(ControlId.Structural("skills.booster_slots"), summary);
			// The game's booster rows, one per kind, in its order.
			foreach (var kv in view.boosterWidgets) {
				var tag = kv.Key;
				var row = kv.Value;
				var increment = row.GetReference<KButton>("AssignmentIncrementButton");
				string answer = null;
				var node = GraphNodes.Text(() => SkillsHelper.BuildBoosterLabel(minion, tag))
					.On(AssignKey, () => answer = Assign(minion, tag, increment), () => answer)
					.On(UnassignKey, () => answer = Unassign(view, minion, tag), () => answer);
				node.ExcludeFromSearch = true;
				node.Target = row;
				node.OnActivate = () => answer = Assign(minion, tag, increment);
				node.StateText = () => answer;
				b.AddItem(ControlId.Referenced(row.gameObject, "skills.booster:" + tag.Name), node);
			}
		}

		// The game's increment button takes the first free booster of the kind and assigns it
		// without asking whether a slot is free; the refusals are said first, as today.
		private static string Assign(MinionIdentity minion, Tag tag, KButton increment) {
			if (SkillsHelper.FreeBoosters(minion, tag) <= 0) {
				Press.Refused();
				return STRINGS.ONIACCESS.SKILLS.NO_BOOSTERS_AVAILABLE;
			}
			if (!SkillsHelper.HasEmptySlot(minion)) {
				Press.Refused();
				return STRINGS.ONIACCESS.SKILLS.NO_EMPTY_SLOTS;
			}
			int before = SkillsHelper.AssignedBoosters(minion, tag);
			Press.Click(increment);
			return SkillsHelper.AssignedBoosters(minion, tag) > before ? (string)STRINGS.ONIACCESS.SKILLS.BOOSTER_ASSIGNED : null;
		}

		// The game's decrement button does nothing (it tests its condition the wrong way round).
		// Each assigned slot's icon on the game's booster bar unassigns that slot when clicked:
		// the slot the decrement means to empty is found, and its icon is pressed.
		private static string Unassign(SkillsScreen view, MinionIdentity minion, Tag tag) {
			int slot = SkillsHelper.SlotToUnassign(minion, tag);
			if (slot < 0) {
				Press.Refused();
				return STRINGS.ONIACCESS.SKILLS.NONE_ASSIGNED;
			}
			var icon = slot < view.boosterSlotIcons.Count
				? view.boosterSlotIcons[slot].transform.GetChild(0).GetComponent<MultiToggle>() : null;
			if (!Press.Click(icon)) {
				// The bar does not show the slot: AssignableSlotInstance.Unassign, what the
				// slot's icon does, called directly (an allowed call: the game's decrement is broken).
				minion.GetSMI<BionicUpgradesMonitor.Instance>().upgradeComponentSlots[slot].GetAssignableSlotInstance().Unassign();
				view.RefreshBoosters();
			}
			return STRINGS.ONIACCESS.SKILLS.BOOSTER_UNASSIGNED;
		}

		// ---- Tree ----

		private void Tree(GraphBuilder b, SkillsScreen view, IAssignableIdentity selected) {
			b.BeginStop(TreeStop);
			b.PushContext(STRINGS.ONIACCESS.RESEARCH.TREE_TAB);
			var model = SkillsHelper.GetDupeModel(selected);
			// The game's skill groups, in its order, that have a skill for this duplicant.
			var groups = new List<SkillGroup>();
			var columns = new Dictionary<string, int>();
			var entries = new List<TierGrid.Entry>();
			bool landing = false;
			foreach (var group in Db.Get().SkillGroups.resources) {
				int order = 0;
				foreach (var skill in view.GetSkillsBySkillGroup(group.Id)) {
					order++;
					if (!SkillsHelper.Shows(skill, model)) continue;
					if (!columns.TryGetValue(group.Id, out int col)) {
						col = groups.Count;
						columns[group.Id] = col;
						groups.Add(group);
					}
					var s = skill;
					var node = SkillNode(view, s, () => SkillsHelper.BuildSkillLabel(s, Selected, inTree: true))
						.Links(this, () => SkillsHelper.GetParents(s, SkillsHelper.GetDupeModel(Selected)),
							() => SkillsHelper.GetChildren(s, SkillsHelper.GetDupeModel(Selected)),
							x => SkillsHelper.NameAndStatus(x, Selected),
							() => STRINGS.ONIACCESS.RESEARCH.ROOT_NODE, () => STRINGS.ONIACCESS.SKILLS.DEAD_END);
					// Tab into the tree lands on the first skill the duplicant can learn.
					if (!landing && SkillsHelper.ClassifySkill(s, SkillsHelper.GetResume(selected), selected) == SkillsHelper.Bucket.Available) {
						landing = true;
						node.LandHere = () => true;
					}
					entries.Add(new TierGrid.Entry { Item = s, Tier = s.tier, Column = col, Order = order, Node = node });
				}
			}
			// The game counts tiers from 0; the player from 1.
			TierGrid.Declare(b, TreeStop, tier => string.Format(STRINGS.ONIACCESS.RESEARCH.TIER_FMT, tier + 1),
				col => groups[col].Name, entries);
			b.PopContext();
		}

		// ---- a skill ----

		// A skill: found by its name; Enter presses the game's skill widget, which learns it when
		// the duplicant can (and refuses with its own sound when not).
		private NodeVtable SkillNode(SkillsScreen view, Skill skill, System.Func<string> label) {
			var node = GraphNodes.Text(label);
			node.SearchText = () => skill.Name;
			var widget = view.skillWidgets.TryGetValue(skill.Id, out var go) ? go.GetComponent<SkillWidget>() : null;
			node.Target = widget;
			string answer = null;
			node.OnActivate = () => answer = Learn(widget, skill);
			node.StateText = () => answer;
			return node;
		}

		private string Learn(SkillWidget widget, Skill skill) {
			var resume = SkillsHelper.GetResume(Selected);
			if (resume == null) {
				// A duplicant in storage: the game's widget does nothing.
				Press.Refused();
				return STRINGS.ONIACCESS.SKILLS.CANNOT_LEARN;
			}
			string refusal = null;
			if (resume.HasMasteredSkill(skill.Id))
				refusal = string.Format(STRINGS.ONIACCESS.SKILLS.NAME_STATUS, skill.Name, STRINGS.ONIACCESS.SKILLS.MASTERED);
			else if (!resume.CanMasterSkill(resume.GetSkillMasteryConditions(skill.Id)))
				refusal = string.Format(STRINGS.ONIACCESS.SKILLS.NAME_STATUS, skill.Name, SkillsHelper.GetLockReason(skill, resume));
			// The widget plays the game's refusal itself on a skill it will not learn.
			Press.Click(widget);
			if (refusal != null) return refusal;
			return resume.HasMasteredSkill(skill.Id) ? string.Format(STRINGS.ONIACCESS.SKILLS.LEARNED, skill.Name) : null;
		}
	}
}
