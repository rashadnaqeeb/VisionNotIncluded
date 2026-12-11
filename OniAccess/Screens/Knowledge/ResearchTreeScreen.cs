using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// The research screen (the game's <c>ResearchScreen</c>), in three parts, Tab between them:
	///  - Browse: the techs in three groups, available, locked and completed, each by tier and
	///    name. Opens inside Available.
	///  - Queue: the banked research points, then the research queue in the game's order.
	///  - Tree: the tech tree as a grid (<see cref="TierGrid"/>): tiers as rows, the game's
	///    categories as columns.
	///
	/// Enter on a tech presses the game's own toggle for it, which queues the tech and every
	/// prerequisite it lacks, in place of the queue there was. On a queued tech the game's toggle
	/// would clear the whole queue: in Browse and the tree it is not pressed there, and the tech
	/// stays queued; in Queue, where Enter is cancel, it is pressed. A completed tech's toggle
	/// does nothing and is not pressed.
	/// </summary>
	public sealed class ResearchTreeScreen: GameScreen<global::ResearchScreen> {
		private static readonly InputCategory[] Categories = { TierGrid.Keys, InputCategory.UI };
		private const string BrowseStop = "browse";
		private const string QueueStop = "queue";
		private const string TreeStop = "tree";

		private static readonly ControlId Available = ControlId.Structural("research.available");
		private static readonly ControlId Locked = ControlId.Structural("research.locked");
		private static readonly ControlId Completed = ControlId.Structural("research.completed");

		// Browse is opened inside Available the first time the screen is built after it opens.
		private bool _opening;

		public ResearchTreeScreen(global::ResearchScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.RESEARCH.HANDLER_NAME;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override object InitialFocusStop => BrowseStop;

		public override void OnPush() {
			base.OnPush();
			_opening = true;
		}

		public override void OnFocus() {
			bool regained = ScreenManager.Regained;
			base.OnFocus();
			// The banked points, after the screen's name, when the screen opens.
			if (!regained) {
				string points = ResearchHelper.BuildPointInventoryString();
				if (points != null) Tts.Speak(points, SpeechKind.ScreenChange);
			}
		}

		protected override void Build(GraphBuilder b, global::ResearchScreen view) {
			if (view.entryMap == null) return; // the game makes its entries when it spawns
			var techs = ResearchHelper.GetAllTechs();
			Browse(b, view, techs);
			Queue(b, view);
			Tree(b, view, techs);
		}

		// ---- Browse ----

		private void Browse(GraphBuilder b, global::ResearchScreen view, List<Tech> techs) {
			b.BeginStop(BrowseStop);
			b.PushContext(STRINGS.ONIACCESS.RESEARCH.BROWSE_TAB);
			if (_opening) {
				_opening = false;
				b.Open(Available);
				foreach (var tech in techs)
					if (BucketOf(tech) == Bucket.Available) {
						b.SetStart(ControlId.Structural(new TierGrid.ItemKey(BrowseStop, tech)));
						break;
					}
			}
			TechBucket(b, view, techs, Available, Bucket.Available, () => STRINGS.ONIACCESS.RESEARCH.BUCKET_AVAILABLE);
			TechBucket(b, view, techs, Locked, Bucket.Locked, () => STRINGS.ONIACCESS.RESEARCH.BUCKET_LOCKED);
			TechBucket(b, view, techs, Completed, Bucket.Completed, () => STRINGS.ONIACCESS.RESEARCH.BUCKET_COMPLETED);
			b.PopContext();
		}

		private enum Bucket { Available, Locked, Completed }

		private static Bucket BucketOf(Tech tech) =>
			tech.IsComplete() ? Bucket.Completed : tech.ArePrerequisitesComplete() ? Bucket.Available : Bucket.Locked;

		private static void TechBucket(GraphBuilder b, global::ResearchScreen view, List<Tech> techs, ControlId id, Bucket bucket, System.Func<string> name) {
			b.BeginGroup(id, GraphNodes.Group(name, searchInside: true));
			if (b.IsExpanded(id))
				foreach (var tech in techs) {
					if (BucketOf(tech) != bucket) continue;
					b.AddItem(ControlId.Structural(new TierGrid.ItemKey(BrowseStop, tech)), TechNode(view, tech, () => ResearchHelper.BuildTechLabel(tech)));
				}
			b.EndGroup();
		}

		// ---- Queue ----

		private static void Queue(GraphBuilder b, global::ResearchScreen view) {
			b.BeginStop(QueueStop);
			b.PushContext(STRINGS.ONIACCESS.RESEARCH.QUEUE_TAB);
			System.Func<string> points = () => ResearchHelper.BuildPointInventoryString() ?? STRINGS.ONIACCESS.RESEARCH.NO_BANKED_POINTS;
			var pointsLine = GraphNodes.Text(points);
			// Enter reads the points again.
			pointsLine.OnActivate = () => { };
			pointsLine.StateText = points;
			b.AddItem(ControlId.Structural("research.points"), pointsLine);
			var queue = global::Research.Instance.GetResearchQueue();
			if (queue.Count == 0)
				b.AddItem(ControlId.Structural("research.queue_empty"), GraphNodes.Text(() => STRINGS.ONIACCESS.RESEARCH.QUEUE_EMPTY));
			foreach (var instance in queue) {
				var tech = instance.tech;
				var node = GraphNodes.Text(() => {
					var now = global::Research.Instance.GetResearchQueue();
					foreach (var ti in now)
						if (ti.tech == tech) return ResearchHelper.BuildQueuedTechLabel(ti, now[0] == ti);
					return tech.Name; // cancelled a moment ago
				});
				node.SearchText = () => tech.Name;
				node.OnEnter(() => Cancel(view, tech));
				node.Target = view.entryMap.TryGetValue(tech, out var shown) ? shown.toggle : null;
				b.AddItem(ControlId.Structural(new TierGrid.ItemKey(QueueStop, tech)), node);
			}
			b.PopContext();
		}

		// The game's toggle on a queued tech cancels it, and with it the whole queue.
		private static string Cancel(global::ResearchScreen view, Tech tech) {
			if (!view.entryMap.TryGetValue(tech, out var entry)) {
				Log.Error("Research: the game's screen has no entry for queued " + tech.Id);
				return null;
			}
			bool others = global::Research.Instance.GetResearchQueue().Count > 1;
			Press.Click(entry.toggle);
			return string.Format(others ? STRINGS.ONIACCESS.RESEARCH.CANCELED_QUEUE_CLEARED : STRINGS.ONIACCESS.RESEARCH.CANCELED, tech.Name);
		}

		// ---- Tree ----

		private void Tree(GraphBuilder b, global::ResearchScreen view, List<Tech> techs) {
			b.BeginStop(TreeStop);
			b.PushContext(STRINGS.ONIACCESS.RESEARCH.TREE_TAB);
			// The game's categories, top of its tree first, as the game lays them out.
			var titles = new List<TechTreeTitle>(Db.Get().TechTreeTitles.resources);
			titles.Sort((x, y) => y.center.y.CompareTo(x.center.y));
			var columns = new Dictionary<string, int>();
			for (int i = 0; i < titles.Count; i++) columns[titles[i].Id] = i;

			var active = global::Research.Instance.GetActiveResearch()?.tech;
			var entries = new List<TierGrid.Entry>(techs.Count);
			bool landing = false;
			foreach (var tech in techs) {
				var node = TechNode(view, tech, () => ResearchHelper.BuildTreeLabel(tech))
					.Links(this, () => tech.requiredTech, () => tech.unlockedTech, ResearchHelper.NameAndState,
						() => STRINGS.ONIACCESS.RESEARCH.ROOT_NODE, () => STRINGS.ONIACCESS.RESEARCH.DEAD_END);
				node.SearchText = () => tech.Name;
				// Tab into the tree lands on the research under way, else the first available tech.
				if (!landing && (active != null ? tech == active : BucketOf(tech) == Bucket.Available)) {
					landing = true;
					node.LandHere = () => true;
				}
				entries.Add(new TierGrid.Entry {
					Item = tech,
					Tier = tech.tier,
					Column = columns.TryGetValue(tech.category, out int col) ? col : titles.Count,
					Order = -tech.center.y,
					Node = node,
				});
			}
			TierGrid.Declare(b, TreeStop,
				tier => string.Format(STRINGS.ONIACCESS.RESEARCH.TIER_FMT, tier),
				col => col < titles.Count ? titles[col].Name : "",
				entries);
			b.PopContext();
		}

		// ---- a tech ----

		// A tech: its text, found by its name and what it unlocks, Enter pressing the game's toggle.
		private static NodeVtable TechNode(global::ResearchScreen view, Tech tech, System.Func<string> label) {
			var node = GraphNodes.Text(label);
			node.SearchText = () => tech.Name;
			node.SearchSecondary = () => ResearchHelper.BuildSearchSecondary(tech);
			if (view.entryMap.TryGetValue(tech, out var entry)) node.Target = entry.toggle;
			return node.OnEnter(() => Select(view, tech));
		}

		// Queue a tech by pressing its toggle, and say what came of it.
		private static string Select(global::ResearchScreen view, Tech tech) {
			if (tech.IsComplete()) {
				// The game's toggle on a completed tech has no listener.
				Press.Refused();
				return string.Format(STRINGS.ONIACCESS.SKILLS.NAME_STATUS, tech.Name, STRINGS.ONIACCESS.RESEARCH.COMPLETED);
			}
			if (!view.entryMap.TryGetValue(tech, out var entry)) {
				Log.Error("Research: the game's screen has no entry for " + tech.Id);
				return null;
			}
			// The game's toggle is on while the tech is queued, and then it cancels the whole
			// queue. Enter keeps the tech queued, as it always has: the toggle is not pressed.
			if (!entry.toggle.isOn) Press.Click(entry.toggle);
			return string.Format(STRINGS.ONIACCESS.RESEARCH.QUEUED, tech.Name);
		}
	}
}
