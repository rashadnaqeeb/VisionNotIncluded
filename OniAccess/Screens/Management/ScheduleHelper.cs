using System.Collections.Generic;

using OniAccess.Util;

namespace OniAccess.Screens.Management {
	internal static class ScheduleHelper {
		/// Game ScheduleGroup IDs in number-key order: 1=Worktime, 2=Hygene,
		/// 3=Recreation, 4=Sleep. Differs from the game's allGroups insertion
		/// order (Hygene first) for usability — Work as key 1 is more natural.
		internal static readonly string[] BrushGroupIds = {
			"Worktime", "Hygene", "Recreation", "Sleep"
		};

		internal static string BuildDupeLabel(MinionIdentity mi) {
			string name = mi.GetProperName();
			var traits = mi.GetComponent<Klei.AI.Traits>();
			string traitTag = null;
			if (traits.HasTrait("NightOwl"))
				traitTag = Db.Get().traits.Get("NightOwl").Name;
			else if (traits.HasTrait("EarlyBird"))
				traitTag = Db.Get().traits.Get("EarlyBird").Name;
			string scheduleName = ScheduleManager.Instance.GetSchedule(mi.GetComponent<Schedulable>()).name;

			if (traitTag != null)
				return $"{name}, {traitTag}, {scheduleName}";
			return $"{name}, {scheduleName}";
		}

		internal static string GetGroupName(string groupId) => Db.Get().ScheduleGroups.Get(groupId).Name;

		internal static string BuildCellLabel(global::Schedule schedule, int timetableIdx, int col) {
			int blockIdx = timetableIdx * 24 + col;
			var block = schedule.GetBlock(blockIdx);
			string groupName = GetGroupName(block.GroupId);
			string label = string.Format(STRINGS.ONIACCESS.SCHEDULE.BLOCK_LABEL, groupName, col);
			if (col < TUNING.TRAITS.EARLYBIRD_SCHEDULEBLOCK)
				label += ", " + STRINGS.ONIACCESS.SCHEDULE.MORNING;
			else if (col >= 21)
				label += ", " + STRINGS.ONIACCESS.SCHEDULE.NIGHT;
			return label;
		}

		internal static string BuildWarnings(global::Schedule schedule) {
			var blockTypeCounts = new Dictionary<string, int>();
			foreach (var bt in Db.Get().ScheduleBlockTypes.resources)
				blockTypeCounts[bt.Id] = 0;
			foreach (var block in schedule.GetBlocks()) {
				foreach (var at in block.allowed_types)
					blockTypeCounts[at.Id]++;
			}
			var warnings = new List<string>();
			foreach (var kvp in blockTypeCounts) {
				if (kvp.Value == 0) {
					string typeName = Db.Get().ScheduleBlockTypes.Get(kvp.Key).Name;
					warnings.Add(string.Format(
						STRINGS.UI.SCHEDULEGROUPS.NOTIME, typeName));
				}
			}
			return warnings.Count > 0 ? string.Join(". ", warnings) : null;
		}

		internal static int GetTimetableCount(global::Schedule schedule) {
			return schedule.GetBlocks().Count / 24;
		}

		internal static void PlayPaintSound(int dragCount) {
			try {
				var pos = SoundListenerController.Instance.transform.GetPosition();
				string sound = GlobalAssets.GetSound("ScheduleMenu_Select");
				if (sound == null) {
					Log.Warn("The schedule paint sound is missing");
					return;
				}
				var instance = SoundEvent.BeginOneShot(sound, pos);
				instance.setParameterByName("Drag_Count", dragCount);
				SoundEvent.EndOneShot(instance);
			} catch (System.Exception ex) {
				Log.Warn($"PlayPaintSound failed: {ex.Message}");
			}
		}

		internal static void PlayPaintNoneSound() {
			try {
				var pos = SoundListenerController.Instance.transform.GetPosition();
				string sound = GlobalAssets.GetSound("ScheduleMenu_Select_none");
				if (sound == null) {
					Log.Warn("The schedule paint-nothing sound is missing");
					return;
				}
				SoundEvent.EndOneShot(SoundEvent.BeginOneShot(sound, pos));
			} catch (System.Exception ex) {
				Log.Warn($"PlayPaintNoneSound failed: {ex.Message}");
			}
		}
	}
}
