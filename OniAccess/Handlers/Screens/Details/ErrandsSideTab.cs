using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

using OniAccess.Widgets;

namespace OniAccess.Handlers.Screens.Details {
	class ErrandsSideTab: IDetailTab {
		public string DisplayName => (string)STRINGS.UI.DETAILTABS.BUILDING_CHORES.NAME;
		public int StartLevel => 1;
		public string GameTabId => null;

		public bool IsAvailable(GameObject target) {
			var tab = DetailsScreen.Instance?.GetTabOfType(
				DetailsScreen.SidescreenTabTypes.Errands);
			return tab != null && tab.IsVisible;
		}

		public void OnTabSelected() {
			var tab = DetailsScreen.Instance?.GetTabOfType(
				DetailsScreen.SidescreenTabTypes.Errands);
			if (tab?.tabInstance != null)
				WidgetOps.ClickMultiToggle(tab.tabInstance);
		}

		public void Populate(GameObject target, List<DetailSection> sections) {
			var ds = DetailsScreen.Instance;
			if (ds == null) return;

			MinionTodoSideScreen screen = null;
			foreach (var s in ConfigSideTab.GetActiveScreens(
					ds, DetailsScreen.SidescreenTabTypes.Errands)) {
				screen = s as MinionTodoSideScreen;
				if (screen != null) break;
			}
			if (screen == null) return;

			AddScheduleSection(screen, sections);
			AddCurrentTaskSection(screen, sections);
			AddPriorityGroupSections(screen, sections);
		}

		private static void AddScheduleSection(
				MinionTodoSideScreen screen, List<DetailSection> sections) {
			string shiftText = screen.currentShiftLabel.text;
			if (string.IsNullOrEmpty(shiftText)) return;

			var section = new DetailSection();
			section.Key = "schedule";
			section.Header = (string)STRINGS.ONIACCESS.DETAILS.SCHEDULE;
			section.Items.Add(new LabelWidget {
				Key = "currentShift",
				Label = shiftText,
				SpeechFunc = () => screen.currentShiftLabel.text
			});
			sections.Add(section);
		}

		private static void AddCurrentTaskSection(
				MinionTodoSideScreen screen, List<DetailSection> sections) {
			var entry = screen.currentTask;
			if (entry == null || !entry.gameObject.activeSelf) return;

			var kbutton = entry.GetComponentInChildren<KButton>();
			var capturedEntry = entry;
			string choreKey = ReadChoreId(capturedEntry);
			var section = new DetailSection();
			section.Key = "currentTask";
			section.Header = (string)STRINGS.ONIACCESS.DETAILS.CURRENT_TASK;
			section.Items.Add(new ButtonWidget {
				Key = choreKey,
				Component = kbutton,
				GameObject = capturedEntry.gameObject,
				SuppressTooltip = true,
				SpeechFunc = () => BuildEntrySpeech(capturedEntry)
			});
			sections.Add(section);
		}

		private static void AddPriorityGroupSections(
				MinionTodoSideScreen screen, List<DetailSection> sections) {
			List<Tuple<PriorityScreen.PriorityClass, int, HierarchyReferences>> groups;
			try {
				groups = Traverse.Create(screen)
					.Field<List<Tuple<PriorityScreen.PriorityClass, int, HierarchyReferences>>>(
						"priorityGroups").Value;
			} catch (System.Exception ex) {
				Util.Log.Warn($"ErrandsSideTab: priorityGroups read failed: {ex.Message}");
				return;
			}
			if (groups == null) return;

			foreach (var group in groups) {
				var refs = group.third;
				if (!refs.gameObject.activeSelf) continue;

				var container = refs.GetReference<RectTransform>("EntriesContainer");
				if (container == null || container.childCount == 0) continue;

				var title = refs.GetReference<LocText>("Title");
				string header = title != null ? title.text : "";

				var section = new DetailSection();
				section.Key = $"priority_{group.first}_{group.second}";
				section.Header = header;

				for (int i = 0; i < container.childCount; i++) {
					var child = container.GetChild(i);
					if (!child.gameObject.activeSelf) continue;

					var entry = child.GetComponent<MinionTodoChoreEntry>();
					if (entry == null) continue;

					var kbutton = entry.GetComponentInChildren<KButton>();
					var capturedEntry = entry;
					string choreKey = ReadChoreId(capturedEntry);
					section.Items.Add(new ButtonWidget {
						Key = choreKey,
						Component = kbutton,
						GameObject = capturedEntry.gameObject,
						SuppressTooltip = true,
						SpeechFunc = () => BuildEntrySpeech(capturedEntry)
					});
				}

				if (section.Items.Count > 0)
					sections.Add(section);
			}
		}

		private static string BuildEntrySpeech(MinionTodoChoreEntry entry) {
			string label = StripNulls(entry.label.GetParsedText());
			string sub = StripNulls(entry.subLabel.GetParsedText());
			string priority = StripNulls(entry.priorityLabel.GetParsedText());
			string more = entry.moreLabel.text;

			var sb = new System.Text.StringBuilder();
			AppendNonEmpty(sb, label);
			if (!string.IsNullOrEmpty(sub) && !label.EndsWith(sub))
				AppendNonEmpty(sb, sub);
			AppendNonEmpty(sb, priority);
			AppendNonEmpty(sb, more);
			if (sb.Length > 0) sb.Append('.');

			string tooltip = GetPriorityTooltip(entry);
			if (tooltip != null) {
				sb.Append(' ');
				sb.Append(tooltip);
			}
			return sb.ToString();
		}

		/// <summary>
		/// The priority breakdown the entry's tooltip ends with: the total and
		/// what it is made of. The rest of the tooltip says again which errand
		/// this is and which group it is in.
		/// </summary>
		private static string GetPriorityTooltip(MinionTodoChoreEntry entry) {
			var tt = entry.GetComponent<ToolTip>();
			if (tt == null || tt.multiStringCount == 0) return null;
			string tooltip = tt.GetMultiString(0);
			if (string.IsNullOrEmpty(tooltip)) return null;

			// The priority the game composed the tooltip for.
			string format = TooltipFormat(entry.lastPrioritySetting.priority_class);
			string breakdown = ErrandsBreakdown.From(tooltip, format);
			if (breakdown == null) {
				// A translation that left the total out: nothing marks where the
				// breakdown starts, so the whole tooltip is read.
				if (!_noTotalReported) {
					_noTotalReported = true;
					Util.Log.Warn("ErrandsSideTab: the errand tooltip format has no {TotalPriority}, "
						+ "reading the whole tooltip. Format: " + format);
				}
				breakdown = tooltip;
			}
			return Speech.TextFilter.FilterForSpeech(WidgetOps.CleanTooltipEntry(breakdown));
		}

		private static bool _noTotalReported;

		// The format the game fills in for an errand's tooltip, chosen as
		// MinionTodoChoreEntry.TooltipForChore chooses it.
		private static string TooltipFormat(PriorityScreen.PriorityClass priority) {
			switch (priority) {
				case PriorityScreen.PriorityClass.idle:
					return STRINGS.UI.UISIDESCREENS.MINIONTODOSIDESCREEN.TOOLTIP_IDLE;
				case PriorityScreen.PriorityClass.personalNeeds:
					return STRINGS.UI.UISIDESCREENS.MINIONTODOSIDESCREEN.TOOLTIP_PERSONAL;
				case PriorityScreen.PriorityClass.topPriority:
					return STRINGS.UI.UISIDESCREENS.MINIONTODOSIDESCREEN.TOOLTIP_EMERGENCY;
				case PriorityScreen.PriorityClass.compulsory:
					return STRINGS.UI.UISIDESCREENS.MINIONTODOSIDESCREEN.TOOLTIP_COMPULSORY;
				default:
					return STRINGS.UI.UISIDESCREENS.MINIONTODOSIDESCREEN.TOOLTIP_NORMAL;
			}
		}

		private static string StripNulls(string text) {
			if (string.IsNullOrEmpty(text)) return "";
			text = text.Replace("\0", "").Trim();
			return text;
		}

		private static void AppendNonEmpty(System.Text.StringBuilder sb, string text) {
			if (string.IsNullOrEmpty(text)) return;
			if (sb.Length > 0) sb.Append(", ");
			sb.Append(text);
		}

		private static string ReadChoreId(MinionTodoChoreEntry entry) {
			try {
				var chore = Traverse.Create(entry)
					.Field<Chore>("targetChore").Value;
				if (chore != null) return chore.id.ToString();
			} catch (System.Exception ex) {
				Util.Log.Debug($"ErrandsSideTab: targetChore read failed: {ex.Message}");
			}
			return null;
		}
	}
}
