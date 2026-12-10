namespace OniAccess.Input {
	/// <summary>
	/// Platform facts the input layer shares. Key combos in code and help are
	/// written the Windows way; <see cref="KeyboardBinding.ForPlatform"/> holds
	/// the Mac's rules.
	/// </summary>
	public static class InputUtil {
		/// <summary>Whether the game runs on a Mac.</summary>
		public static bool IsMac => IsMacOverride ?? _isMac.Value;

		/// <summary>The platform the offline tests register keys for. They have
		/// no Unity to ask, and check both platforms' keys. Null in the game.</summary>
		internal static bool? IsMacOverride;

		private static readonly System.Lazy<bool> _isMac = new System.Lazy<bool>(() =>
			UnityEngine.SystemInfo.operatingSystemFamily == UnityEngine.OperatingSystemFamily.MacOSX);
	}
}
