namespace OniAccess.GameHelpers {
	/// <summary>How an errand priority is spoken: the number, or the emergency word.</summary>
	public static class PriorityFormat {
		/// <summary>"priority 5", or "emergency priority".</summary>
		public static string FormatPriority(PrioritySetting p) {
			if (p.priority_class == PriorityScreen.PriorityClass.topPriority)
				return (string)STRINGS.ONIACCESS.TOOLS.PRIORITY_EMERGENCY;
			return string.Format(
				STRINGS.ONIACCESS.TOOLS.PRIORITY_BASIC, p.priority_value);
		}

		/// <summary>The level alone, for a line that says "at priority" itself:
		/// "5", or "emergency priority".</summary>
		public static string FormatLevel(PrioritySetting p) =>
			p.priority_class == PriorityScreen.PriorityClass.topPriority
				? (string)STRINGS.ONIACCESS.TOOLS.PRIORITY_EMERGENCY
				: p.priority_value.ToString();

		/// <summary>The priority a digit key sets: 1 to 9, and 0 for emergency,
		/// as the game's own priority keys do (<c>DragTool.TryConsumePriorityKey</c>).</summary>
		public static PrioritySetting ForDigit(int digit) => digit == 0
			? new PrioritySetting(PriorityScreen.PriorityClass.topPriority, 1)
			: new PrioritySetting(PriorityScreen.PriorityClass.basic, digit);
	}
}
