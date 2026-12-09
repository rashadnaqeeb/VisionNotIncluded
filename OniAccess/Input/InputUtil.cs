namespace OniAccess.Input {
	/// <summary>
	/// Platform facts the input layer shares. Key combos in code and help are
	/// written the Windows way; <see cref="KeyboardBinding.ForPlatform"/> holds
	/// the Mac's rules.
	/// </summary>
	public static class InputUtil {
		public static readonly bool IsMac =
			UnityEngine.SystemInfo.operatingSystemFamily == UnityEngine.OperatingSystemFamily.MacOSX;
	}
}
