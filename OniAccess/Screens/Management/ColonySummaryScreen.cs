using System;
using System.Collections.Generic;
using Database;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// The colony summary (the game's <c>RetiredColonyInfoScreen</c>), from both of its
	/// entries: the main menu's colonies button and in game (the report, the pause menu, an
	/// achievement notification).
	///
	/// Two views, as the game shows them:
	///  - the explorer (main menu only): the retired colonies, then the achievements, then the
	///    buttons. Enter on a colony presses its tile, which opens its detail.
	///  - a colony's detail: its duplicants, buildings, statistics (each as last cycle and peak)
	///    and achievements, then the buttons. In game this is the colony being played, read
	///    afresh each time, and an achievement under way says its progress.
	/// Escape in a retired colony's detail presses "view other colonies"; anywhere else it is
	/// the game's and closes the screen.
	/// </summary>
	public sealed class ColonySummaryScreen: GameScreen<RetiredColonyInfoScreen> {
		public ColonySummaryScreen(RetiredColonyInfoScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.COLONY_SUMMARY;

		// The colony being played: the game shows only its detail.
		private static bool InGame => SaveGame.Instance != null;
		private static bool InDetail(RetiredColonyInfoScreen view) => !view.explorerRoot.activeSelf;

		// In a retired colony's detail Escape goes back to the explorer, as today.
		public override bool BackGoesToGame => !(InDetail(View) && !InGame);

		public override IEnumerable<ElementAction> GetActions() {
			// Back to the explorer, on the colony that was open.
			yield return new ElementAction(ActionIds.Back, () => {
				Press.Click(View.viewOtherColoniesButton);
				if (_openedTile != null) Navigation.FocusNode(ControlNodes.Id(_openedTile), byKey: true);
				else Navigation.FocusStop("colonies", byKey: true);
			});
		}

		// The explorer's tile of the retired colony whose detail is open, for going back to it.
		private KButton _openedTile;

		// A confirmation over this screen hides it; it is the same screen when it comes back.
		public override bool KeepStateOnPop => true;

		// In game, the record the game's screen shows: the game makes it once, when the screen
		// opens (LoadColony), and so is it read here. Making it again on every render would copy
		// every building and every cycle's statistics twice a second.
		private RetiredColonyData _shown;

		public override void OnPush() {
			base.OnPush();
			if (InGame) _shown = RetireColonyUtility.GetCurrentColonyRetiredColonyData();
		}

		public override void OnFocus() {
			base.OnFocus();
			AchievementsEarned.ScreenShown();
		}

		public override void OnPop() {
			base.OnPop();
			AchievementsEarned.ScreenGone();
		}

		/// <summary>The colony the detail shows: the one being played, or the retired colony
		/// whose name and cycle count the game's header shows.</summary>
		private RetiredColonyData DetailData(RetiredColonyInfoScreen view) {
			if (InGame) return _shown;
			if (view.retiredColonyData == null) return null;
			string cycles = view.cycleCount.text;
			foreach (var data in view.retiredColonyData)
				if (data.colonyName.ToUpper() == view.colonyName.text
					&& string.Format(STRINGS.UI.RETIRED_COLONY_INFO_SCREEN.CYCLE_COUNT, data.cycleCount.ToString()) == cycles)
					return data;
			return null;
		}

		protected override void Build(GraphBuilder b, RetiredColonyInfoScreen view) {
			if (InDetail(view)) Detail(b, view);
			else Explorer(b, view);
			b.BeginStop("buttons");
			if (!InGame) b.Button(view.viewOtherColoniesButton, () => STRINGS.ONIACCESS.BUTTONS.VIEW_OTHER_COLONIES);
			b.Button(view.closeScreenButton, () => InGame
				? (string)STRINGS.UI.RETIRED_COLONY_INFO_SCREEN.BUTTONS.RETURN_TO_GAME
				: (string)STRINGS.UI.TOOLTIPS.CLOSETOOLTIP);
			b.Button(view.quitToMainMenuButton, () => STRINGS.UI.RETIRED_COLONY_INFO_SCREEN.BUTTONS.QUIT_TO_MENU);
		}

		// ---- the explorer ----

		private void Explorer(GraphBuilder b, RetiredColonyInfoScreen view) {
			b.BeginStop("colonies");
			foreach (var kv in view.explorerColonyWidgets) {
				var tile = kv.Value;
				if (!tile.activeInHierarchy) continue;
				var refs = tile.GetComponent<HierarchyReferences>();
				Func<string> label = () => ColonyLabel(refs);
				var node = b.Button(tile.GetComponent<KButton>(), label);
				// The tile opens the colony's detail: its name, then its first duplicant.
				var press = node.OnActivate;
				var button = tile.GetComponent<KButton>();
				node.OnActivate = () => {
					_openedTile = button;
					press();
					Navigation.FocusStop("duplicants");
				};
				node.StateText = () => Spoken.Text(refs.GetReference<LocText>("ColonyNameLabel")) + ", "
					+ Spoken.Text(refs.GetReference<LocText>("CycleCountLabel"));
			}
			Achievements(b, view, null);
		}

		private static string ColonyLabel(HierarchyReferences refs) {
			string name = Spoken.Text(refs.GetReference<LocText>("ColonyNameLabel"));
			string cycles = Spoken.Text(refs.GetReference<LocText>("CycleCountLabel"));
			string date = Spoken.Text(refs.GetReference<LocText>("DateLabel"));
			return Spoken.IsBlank(date) ? name + ", " + cycles : name + ", " + cycles + ", " + date;
		}

		// ---- a colony's detail ----

		private void Detail(GraphBuilder b, RetiredColonyInfoScreen view) {
			var data = DetailData(view);
			if (data == null) return; // the game is still loading it

			b.BeginStop("duplicants");
			b.PushContext(STRINGS.UI.RETIRED_COLONY_INFO_SCREEN.TITLES.DUPLICANTS, null);
			if (data.Duplicants != null)
				for (int i = 0; i < data.Duplicants.Length; i++) {
					var dupe = data.Duplicants[i];
					b.AddItem(ControlId.Structural("dupe:" + i + ":" + dupe.name), GraphNodes.Text(() =>
						dupe.name + ", " + string.Format(STRINGS.UI.RETIRED_COLONY_INFO_SCREEN.DUPLICANT_AGE, dupe.age.ToString())
						+ ", " + string.Format(STRINGS.UI.RETIRED_COLONY_INFO_SCREEN.SKILL_LEVEL, dupe.skillPointsGained.ToString())));
				}
			b.PopContext();

			b.BeginStop("buildings");
			b.PushContext(STRINGS.UI.RETIRED_COLONY_INFO_SCREEN.TITLES.BUILDINGS, null);
			if (data.buildings != null) {
				// A copy: the game's own list is not reordered.
				var buildings = new List<Tuple<string, int>>(data.buildings);
				buildings.Sort((x, y) => y.second.CompareTo(x.second));
				foreach (var building in buildings) {
					var prefab = Assets.GetPrefab(new Tag(building.first));
					if (prefab == null) continue; // a building this game no longer has
					string count = string.Format(STRINGS.UI.RETIRED_COLONY_INFO_SCREEN.BUILDING_COUNT, building.second.ToString());
					b.AddItem(ControlId.Structural("building:" + building.first), GraphNodes.Text(() => prefab.GetProperName() + ", " + count));
				}
			}
			b.PopContext();

			b.BeginStop("stats");
			b.PushContext(STRINGS.ONIACCESS.PANELS.STATS, null);
			if (data.Stats != null)
				foreach (var stat in data.Stats) {
					var shown = stat;
					b.AddItem(ControlId.Structural("stat:" + stat.id), GraphNodes.Text(() => StatLabel(shown)));
				}
			b.PopContext();

			Achievements(b, view, data);
		}

		/// <summary>"name, last cycle N unit, peak M unit": a sighted player sees a graph. The peak
		/// is said only when it is above the last value and above nothing.</summary>
		private static string StatLabel(RetiredColonyData.RetiredColonyStatistic stat) {
			if (stat.value == null || stat.value.Length == 0) return stat.name + ", " + STRINGS.ONIACCESS.STATES.NONE;
			float latest = stat.value[stat.value.Length - 1].second;
			float peak = stat.GetByMaxValue().second;
			string unit = string.IsNullOrEmpty(stat.nameY) ? "" : " " + stat.nameY;
			string text = stat.name + ", " + string.Format(STRINGS.ONIACCESS.COLONY_STATS.LAST_CYCLE_VALUE, latest.ToString("N0") + unit);
			if (peak > latest && peak > 0) text += ", " + string.Format(STRINGS.ONIACCESS.COLONY_STATS.PEAK_VALUE, peak.ToString("N0") + unit);
			return text;
		}

		// ---- achievements ----

		/// <summary>The achievements the game lists, in the game's order: "status, name,
		/// description", a victory condition with its requirements, and in game the progress
		/// the game's own widget shows. <paramref name="data"/> is the colony of a detail, or
		/// null in the explorer.</summary>
		private static void Achievements(GraphBuilder b, RetiredColonyInfoScreen view, RetiredColonyData data) {
			b.BeginStop("achievements");
			b.PushContext(STRINGS.ONIACCESS.PANELS.ACHIEVEMENTS, null);
			bool victoryHeading = false;
			foreach (var achievement in Db.Get().ColonyAchievements.resources) {
				// The game hides the widgets of achievements for content not in play.
				if (!view.achievementEntries.TryGetValue(achievement.Id, out var widget) || !widget.activeSelf) continue;
				if (InGame && !achievement.IsValidForSave()) continue;
				if (achievement.isVictoryCondition && !victoryHeading) {
					victoryHeading = true;
					b.AddItem(ControlId.Structural("victory"), GraphNodes.Text(() => STRINGS.ONIACCESS.PANELS.VICTORY_CONDITIONS));
				}
				var shown = achievement;
				b.AddItem(ControlId.Referenced(widget, "achievement:" + achievement.Id),
					Achievement(() => AchievementLabel(view, shown, data, widget), shown));
			}
			b.PopContext();
		}

		// Found by its name: type-ahead reads a search text for every line on each letter, and
		// the label reads the game's progress widget.
		private static NodeVtable Achievement(Func<string> label, ColonyAchievement achievement) {
			var node = GraphNodes.Text(label);
			node.SearchText = () => achievement.Name;
			return node;
		}

		private static string AchievementLabel(RetiredColonyInfoScreen view, ColonyAchievement achievement, RetiredColonyData data, GameObject widget) {
			string text = Status(view, achievement, data) + ", " + achievement.Name;
			if (!string.IsNullOrEmpty(achievement.description)) text += ", " + achievement.description;
			if (achievement.isVictoryCondition) {
				var requirements = VictoryRequirements(achievement);
				if (requirements.Count > 0) text += ". " + string.Join(". ", requirements.ToArray());
			}
			if (InGame) {
				var progress = Progress(widget);
				if (progress.Count > 0) text += (text.EndsWith(".") ? " " : ". ") + string.Join(". ", progress.ToArray());
			}
			return text;
		}

		private static string Status(RetiredColonyInfoScreen view, ColonyAchievement achievement, RetiredColonyData data) {
			if (data == null) return MetByAny(view, achievement.Id) ? (string)STRINGS.ONIACCESS.STATES.CONDITION_MET : STRINGS.ONIACCESS.STATES.CONDITION_NOT_MET;
			if (data.achievements != null && Array.IndexOf(data.achievements, achievement.Id) >= 0) return STRINGS.ONIACCESS.STATES.CONDITION_MET;
			if (InGame) {
				var tracker = SaveGame.Instance.GetComponent<ColonyAchievementTracker>();
				if (tracker.achievements.TryGetValue(achievement.Id, out var status)) {
					if (status.success) return STRINGS.ONIACCESS.STATES.CONDITION_MET;
					if (status.failed) return STRINGS.ONIACCESS.STATES.CONDITION_FAILED;
				}
				return STRINGS.ONIACCESS.STATES.CONDITION_NOT_MET;
			}
			return MetByAny(view, achievement.Id) ? (string)STRINGS.ONIACCESS.STATES.CONDITION_MET_OTHER : STRINGS.ONIACCESS.STATES.CONDITION_NOT_MET;
		}

		private static bool MetByAny(RetiredColonyInfoScreen view, string id) {
			if (view.retiredColonyData == null) return false;
			foreach (var colony in view.retiredColonyData)
				if (colony.achievements != null && Array.IndexOf(colony.achievements, id) >= 0) return true;
			return false;
		}

		private static List<string> VictoryRequirements(ColonyAchievement achievement) {
			var list = new List<string>();
			foreach (var requirement in achievement.requirementChecklist) {
				if (!(requirement is VictoryColonyAchievementRequirement victory)) continue;
				// A description reads the colony being played; outside the game there is none, and
				// the requirement's name is read.
				string text = InGame ? victory.Description() : null;
				if (string.IsNullOrEmpty(text)) text = victory.Name();
				if (!string.IsNullOrEmpty(text)) list.Add(text);
			}
			return list;
		}

		/// <summary>The progress lines of the game's widget for an achievement under way. The
		/// game writes them under a parent that is closed until the player expands it, and lays
		/// them out only while it is open, so it is opened for the read and closed again.</summary>
		private static List<string> Progress(GameObject widgetObject) {
			var list = new List<string>();
			var widget = widgetObject.GetComponent<AchievementWidget>();
			var parent = widget.progressParent;
			if (parent == null || parent.childCount == 0) return list;
			bool wasOpen = parent.gameObject.activeSelf;
			if (!wasOpen) parent.gameObject.SetActive(true);
			try {
				Canvas.ForceUpdateCanvases();
				for (int i = 0; i < parent.childCount; i++) {
					var child = parent.GetChild(i);
					if (!child.gameObject.activeSelf) continue;
					var refs = child.GetComponent<HierarchyReferences>();
					if (refs == null || !refs.HasReference("Desc")) continue;
					string text = refs.GetReference<LocText>("Desc").GetParsedText();
					if (!string.IsNullOrEmpty(text)) list.Add(text);
				}
			} finally {
				if (!wasOpen) parent.gameObject.SetActive(false);
			}
			return list;
		}
	}

	/// <summary>
	/// The reader for achievements earned. The notification of new achievements opens the
	/// colony summary; its owner (the events area) hands the achievement ids here before it
	/// presses the notification. When the colony summary shows, each is spoken as
	/// "achievement earned: name", the first after 1.5 seconds and then every 2 seconds, on
	/// the game's flourish. They stop when the screen closes.
	/// </summary>
	public static class AchievementsEarned {
		private static readonly List<string> Pending = new List<string>();
		private static bool _showing;
		private static float _next;

		/// <summary>The ids of the achievements the notification is about to show.</summary>
		public static void Announce(IEnumerable<string> achievementIds) {
			Pending.Clear();
			foreach (string id in achievementIds) Pending.Add(id);
		}

		internal static void ScreenShown() {
			if (Pending.Count == 0 || _showing) return;
			_showing = true;
			_next = Time.unscaledTime + 1.5f;
		}

		internal static void ScreenGone() {
			_showing = false;
			Pending.Clear();
		}

		internal static void Tick() {
			if (!_showing || Time.unscaledTime < _next) return;
			if (Pending.Count == 0) {
				_showing = false;
				return;
			}
			string id = Pending[0];
			Pending.RemoveAt(0);
			var achievement = Db.Get().ColonyAchievements.TryGet(id);
			if (achievement != null)
				Tts.Speak(string.Format(STRINGS.ONIACCESS.NOTIFICATIONS.ACHIEVEMENT_EARNED, achievement.Name), SpeechKind.Event);
			else
				Log.Error("An achievement earned has no entry in the game's achievements: " + id);
			if (Pending.Count == 0) _showing = false;
			else _next = Time.unscaledTime + 2f;
		}

		internal static void Reset() {
			Pending.Clear();
			_showing = false;
		}
	}
}
