using System;
using System.IO;

namespace OniAccess.Speech {
	/// <summary>
	/// Whether a screen reader is running on the Mac, asked of macOS and of the
	/// reader itself, not of Prism: the answers cost nothing, so they can be
	/// read every second, and they decide whether the direct Prism backend is
	/// opened at all. Only called on macOS, on the main thread.
	/// </summary>
	internal static class MacReaders {
		/// <summary>The socket Macaw listens on while it runs, under the user's home.</summary>
		internal const string MacawSocketRelativePath = "Library/Application Support/Macaw/speech.sock";

		const string VoiceOverBundleId = "com.apple.VoiceOver";

		/// <summary>
		/// VoiceOver itself is running. Asked as "is its application running", not
		/// through <c>NSWorkspace.isVoiceOverEnabled</c>: Macaw sets the flag behind
		/// that property while it runs, so that applications behave as they do
		/// under VoiceOver, and the property is then true with VoiceOver off.
		/// </summary>
		public static bool VoiceOverOn {
			get {
				ObjC.LoadSpeechFrameworks(); // AppKit
				IntPtr pool = ObjC.AutoreleasePoolPush();
				try {
					IntPtr running = ObjC.Send(ObjC.Class("NSRunningApplication"),
						ObjC.Sel("runningApplicationsWithBundleIdentifier:"), ObjC.NSString(VoiceOverBundleId));
					return ObjC.Count(running) > 0;
				} finally {
					ObjC.AutoreleasePoolPop(pool);
				}
			}
		}

		/// <summary>Macaw is running: it creates its socket at launch and removes it on exit.</summary>
		public static bool MacawRunning => File.Exists(MacawSocketPath());

		internal static string MacawSocketPath() {
			string home = Environment.GetEnvironmentVariable("HOME");
			if (string.IsNullOrEmpty(home))
				home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
			return Path.Combine(home, MacawSocketRelativePath);
		}
	}
}
