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
	/// Enter on a skill presses the game's skill widget, which learns it when it can. A
	/// booster's row has Assign, which presses the game's increment button, and Unassign (see
	/// <see cref="Unassign"/>).
	/// </summary>
	public sealed class SkillsTreeScreen: GameScreen<SkillsScreen> {
		private static readonly InputCategory[] Categories = { TierGrid.Keys, InputCategory.UI };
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

		// Whether Dupe Info is open: the screen's own, so it opens when the screen does and when
		// Enter on a duplicant goes to it.
		private bool _infoOpen;

		public SkillsTreeScreen(SkillsScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.SKILLS.HANDLER_NAME;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override object InitialFocusStop => DupesStop;

		public override void OnPush() {
			base.OnPush();
			_opening = true;
			_infoOpen = true;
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
				// Enter goes into the duplicant's Dupe Info.
				node.OnActivate = () => {
					_infoOpen = true;
					Navigation.FocusNode(InfoLine(0), byKey: true);
				};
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
			var info = GraphNodes.Group(() => STRINGS.ONIACCESS.SKILLS.BUCKET_DUPE_INFO);
			info.OnExpand = () => _infoOpen = true;
			info.OnCollapse = () => _infoOpen = false;
			b.BeginGroup(DupeInfo, info, expanded: _infoOpen);
			if (_infoOpen) DupeInfoLines(b, view, selected);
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

		private static ControlId InfoLine(int line) => ControlId.Structural("skills.info:" + line);

		private void DupeInfoLines(GraphBuilder b, SkillsScreen view, IAssignableIdentity selected) {
			var labels = SkillsHelper.BuildDupeInfoLabels(selected);
			for (int i = 0; i < labels.Count; i++) {
				int line = i;
				var node = GraphNodes.Text(() => {
					var now = SkillsHelper.BuildDupeInfoLabels(Selected);
					return line < now.Count ? now[line] : null;
				});
				node.ExcludeFromSearch = true;
				b.AddItem(InfoLine(line), node);
			}
			var resume = SkillsHelper.GetResume(selected);
			if (resume == null) return; // a duplicant in storage: the game offers no hat list
			HatList(b, view);
		}

		// The game's hat list (its DropDown), read here: the shared dropdown line reads the
		// dropdown's chosen-value label, which this one has not got. The line says the hat; Enter
		// or Right presses the game's button, which builds and shows its rows; Enter on a row
		// presses it, and the game makes the choice (no hat applies at once; a hat the
		// duplicant owns starts the chore to put it on) and closes the list.
		private void HatList(GraphBuilder b, SkillsScreen view) {
			var dropdown = view.hatDropDown;
			System.Func<string> label = () => SkillsHelper.HatLabel(SkillsHelper.GetResume(Selected));
			var id = ControlId.Structural("skills.hat");
			if (!Press.Shown(dropdown.openButton)) {
				b.AddItem(id, GraphNodes.Text(label));
				return;
			}
			var header = new NodeVtable {
				ControlType = ControlTypes.Group,
				Announcements = new List<NodeAnnouncement> { GraphNodes.LabelPart(label) },
				SearchText = label,
				ExcludeFromSearch = true,
				SpeaksOwnExpansion = true,
				Target = dropdown.openButton,
				OnExpand = () => { if (!dropdown.open) Press.Click(dropdown.openButton); },
				OnCollapse = () => { if (dropdown.open) Press.Click(dropdown.openButton); },
			};
			b.BeginGroup(id, header, expanded: dropdown.open);
			if (dropdown.open) {
				var rows = dropdown.contentContainer;
				for (int i = 0; i < rows.childCount; i++) {
					var entry = rows.GetChild(i).GetComponent<DropDownEntry>();
					if (entry == null || !Press.Shown(entry.button)) continue;
					var row = GraphNodes.Button(() => Spoken.Text(entry.label), () => {
						Press.Click(entry.button);
						if (!dropdown.open) Navigation.FocusNode(id);
					});
					row.ExcludeFromSearch = true;
					row.Target = entry.button;
					b.AddItem(ControlId.Structural(new TierGrid.ItemKey("skills.hat_row", entry.entryData ?? (object)"none")), row);
				}
			}
			b.EndGroup();
		}

		private void SkillBucket(GraphBuilder b, SkillsScreen view, ControlId id, System.Func<string> name, SkillsHelper.Bucket bucket, Tag model) {
			b.BeginGroup(id, GraphNodes.Group(name, searchInside: true));
			if (b.IsExpanded(id))
				foreach (var skill in SkillsHelper.GetSkillsInBucket(bucket, Selected, model)) {
					var s = skill;
					b.AddItem(ControlId.Structural(new TierGrid.ItemKey(SkillsStop, s)),
						SkillNode(view, s, () => SkillsHelper.BuildSkillLabel(s, Selected)));
				}
			b.EndGroup();
		}

		// ---- Boosters ----

		// A table of the booster kinds, in the game's order: a row's name, then its Assign and
		// Unassign buttons, reached with Right; Up and Down keep the column and say the row. A
		// button that cannot act says why.
		private void BoosterLines(GraphBuilder b, SkillsScreen view, MinionIdentity minion) {
			var summary = GraphNodes.Text(() => SkillsHelper.BuildSlotSummary(minion));
			summary.ExcludeFromSearch = true;
			b.AddItem(ControlId.Structural("skills.booster_slots"), summary);
			var sheet = new GraphSheet(b, "skills.boosters");
			sheet.Region(null, new[] { (string)STRINGS.ONIACCESS.SKILLS.BOOSTER_ASSIGN, (string)STRINGS.ONIACCESS.SKILLS.BOOSTER_UNASSIGN });
			foreach (var kv in view.boosterWidgets) {
				var tag = kv.Key;
				var row = kv.Value;
				// The game's row: a click on it is the game's assign, which it wires only while a
				// booster of the kind is free and a slot is unused. The row's increment button
				// shows only under the mouse.
				var toggle = row.GetComponent<MultiToggle>();
				var name = GraphNodes.Text(() => Assets.GetPrefab(tag).GetProperName())
					.WithValue(() => SkillsHelper.BuildBoosterDetail(minion, tag), live: false);
				name.ExcludeFromSearch = true;
				name.Target = row;

				string assigned = null;
				var assign = GraphNodes.Button(() => STRINGS.ONIACCESS.SKILLS.BOOSTER_ASSIGN, () => {
					int before = SkillsHelper.AssignedBoosters(minion, tag);
					Press.Click(toggle);
					assigned = SkillsHelper.AssignedBoosters(minion, tag) > before ? (string)STRINGS.ONIACCESS.SKILLS.BOOSTER_ASSIGNED : null;
				}, () => AssignRefusal(minion, tag) == null, () => AssignRefusal(minion, tag), pressWhenDisabled: false);
				assign.StateText = () => assigned;
				assign.ExcludeFromSearch = true;
				assign.Target = toggle;

				string unassigned = null;
				var unassign = GraphNodes.Button(() => STRINGS.ONIACCESS.SKILLS.BOOSTER_UNASSIGN, () => {
					Unassign(view, minion, tag);
					unassigned = STRINGS.ONIACCESS.SKILLS.BOOSTER_UNASSIGNED;
				}, () => SkillsHelper.SlotToUnassign(minion, tag) >= 0, () => STRINGS.ONIACCESS.SKILLS.NONE_ASSIGNED, pressWhenDisabled: false);
				unassign.StateText = () => unassigned;
				unassign.ExcludeFromSearch = true;
				unassign.Target = row;

				sheet.Row(name, row, new[] { assign, unassign });
			}
			sheet.Finish();
		}

		// Why the game's row cannot assign one, or null when it can: no free booster of the
		// kind, or no slot that is unlocked, empty and not ejecting one.
		private static string AssignRefusal(MinionIdentity minion, Tag tag) {
			if (SkillsHelper.FreeBoosters(minion, tag) <= 0) return STRINGS.ONIACCESS.SKILLS.NO_BOOSTERS_AVAILABLE;
			if (!SkillsHelper.HasEmptySlot(minion)) return STRINGS.ONIACCESS.SKILLS.NO_EMPTY_SLOTS;
			return null;
		}

		// AssignableSlotInstance.Unassign on the slot the game's decrement button means to empty,
		// called directly: that button tests its condition the wrong way round and does nothing
		// (an allowed call, see the rulings). Then the game's own refresh of its booster panel,
		// as its slot icons do after the same call.
		private static void Unassign(SkillsScreen view, MinionIdentity minion, Tag tag) {
			int slot = SkillsHelper.SlotToUnassign(minion, tag);
			if (slot < 0) return;
			minion.GetSMI<BionicUpgradesMonitor.Instance>().upgradeComponentSlots[slot].GetAssignableSlotInstance().Unassign();
			view.RefreshBoosters();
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
