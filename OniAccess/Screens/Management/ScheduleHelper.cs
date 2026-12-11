using System.Collections.Generic;

using OniAccess.Util;

namespace OniAccess.Screens.Management {
	internal static class ScheduleHelper {
		/// <summary>The game's schedule group ids in the order of the number keys: work,
		/// hygiene, recreation, sleep. The game's own order puts hygiene first.</summary>
		internal static readonly string[] BrushGroupIds = {
			"Worktime", "Hygene", "Recreation", "Sleep"
		};

		internal static string BuildDupeLabel(MinionIdentity mi) {
			string label = mi.GetProperName();
			var traits = mi.GetComponent<Klei.AI.Traits>();
			if (traits.HasTrait("NightOwl"))
				label += ", " + Db.Get().traits.Get("NightOwl").Name;
			else if (traits.HasTrait("EarlyBird"))
				label += ", " + Db.Get().traits.Get("EarlyBird").Name;
			return label + ", " + ScheduleManager.Instance.GetSchedule(mi.GetComponent<Schedulable>()).name;
		}

		internal static string GetGroupName(string groupId) => Db.Get().ScheduleGroups.Get(groupId).Name;

		internal static string BuildCellLabel(global::Schedule schedule, int timetableIdx, int col) {
			string group = GetGroupName(schedule.GetBlock(timetableIdx * 24 + col).GroupId);
			string label = string.Format(STRINGS.ONIACCESS.SCHEDULE.BLOCK_LABEL, group, col);
			if (col < TUNING.TRAITS.EARLYBIRD_SCHEDULEBLOCK)
				label += ", " + STRINGS.ONIACCESS.SCHEDULE.MORNING;
			else if (col >= 21)
				label += ", " + STRINGS.ONIACCESS.SCHEDULE.NIGHT;
			return label;
		}

		internal static string BuildWarnings(global::Schedule schedule) {
			var warnings = new List<string>();
			foreach (var type in Db.Get().ScheduleBlockTypes.resources)
				if (!schedule.GetBlocks().Exists(block => block.allowed_types.Contains(type)))
					warnings.Add(string.Format(STRINGS.UI.SCHEDULEGROUPS.NOTIME, type.Name));
			return warnings.Count > 0 ? string.Join(". ", warnings) : null;
		}

		internal static int GetTimetableCount(global::Schedule schedule) => schedule.GetBlocks().Count / 24;

		internal static void PlayPaintSound(int dragCount) {
			string sound = PaintSound("ScheduleMenu_Select");
			if (sound == null) return;
			var instance = SoundEvent.BeginOneShot(sound, SoundListenerController.Instance.transform.GetPosition());
			instance.setParameterByName("Drag_Count", dragCount);
			SoundEvent.EndOneShot(instance);
		}

		internal static void PlayPaintNoneSound() {
			string sound = PaintSound("ScheduleMenu_Select_none");
			if (sound != null) SoundEvent.EndOneShot(SoundEvent.BeginOneShot(sound, SoundListenerController.Instance.transform.GetPosition()));
		}

		// A missing sound is an error: the paint is heard, not seen.
		private static string PaintSound(string name) {
			string sound = GlobalAssets.GetSound(name);
			if (sound == null) Log.Error("The schedule sound " + name + " is missing");
			return sound;
		}
	}
}
