namespace OniAccess {
	/// <summary>
	/// The verbose-UI setting. When on, item announcements gain the metadata a
	/// screen reader adds (the control's role, its position in a list, table row
	/// and column counts), always at the end of an utterance so the
	/// distinguishing word is never delayed. The announcer adds these; a label
	/// never contains them. Off by default, as it always was.
	/// </summary>
	public static class Verbosity {
		/// <summary>Reads the live setting. Set when the settings are registered.</summary>
		public static System.Func<bool> Source;

		public static bool IsOn => Source != null && Source();
	}
}
