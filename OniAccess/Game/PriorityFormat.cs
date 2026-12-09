namespace OniAccess.GameHelpers {
	/// <summary>How an errand priority is spoken: the number, or the emergency word.</summary>
	public static class PriorityFormat {
		public static string FormatPriority(PrioritySetting p) {
			if (p.priority_class == PriorityScreen.PriorityClass.topPriority)
				return (string)STRINGS.ONIACCESS.TOOLS.PRIORITY_EMERGENCY;
			return string.Format(
				STRINGS.ONIACCESS.TOOLS.PRIORITY_BASIC, p.priority_value);
		}
	}
}
