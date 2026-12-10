using System.Diagnostics;
using OniAccess.Util;

namespace OniAccess.Audio {
	/// <summary>
	/// A Debug build's account of every sound the mod starts, with its
	/// parameters, for the tester, who cannot hear: one log line each, prefixed
	/// "[audio]", read with the dev server's <c>/log?grep=[audio]</c>. A
	/// Release build compiles the calls away, arguments included.
	/// </summary>
	internal static class AudioTrace {
		[Conditional("DEBUG")]
		public static void Write(string line) => Log.Debug("[audio] " + line);
	}
}
