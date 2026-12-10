using System;
using System.IO;
using System.Net;
using System.Threading;
using Newtonsoft.Json.Linq;
using OniAccess.Util;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// The launch update check: one background fetch of the mod's newest GitHub
	/// release, compared to the running version. The mod menu starts it once per
	/// game session (first module generation only, so a dev hot-reload neither
	/// re-checks nor re-announces); <see cref="UpdateAnnouncer"/> consumes the
	/// result on the main thread. Silent when up to date, and silent apart from a
	/// log line when the check fails: the player can do nothing about a network
	/// error at launch. Workshop installs never check, because Steam updates them
	/// itself and the Workshop upload can lag the GitHub release.
	/// </summary>
	public static class UpdateCheck {
		// The same release feed the installer reads.
		private const string ApiUrl = "https://api.github.com/repos/rashadnaqeeb/VisionNotIncluded/releases/latest";
		private const string UserAgent = "VisionNotIncluded-update-check";
		private const int TimeoutMs = 10000;

		private static volatile bool _finished;
		private static volatile bool _updateAvailable;

		/// <summary>True when ONI loaded this copy from the Steam Workshop.</summary>
		public static bool IsWorkshopInstall =>
			Mod.Instance.mod.label.distribution_platform == KMod.Label.DistributionPlatform.Steam;

		/// <summary>Forget the result (module unload).</summary>
		public static void Reset() {
			_finished = false;
			_updateAvailable = false;
		}

		/// <summary>True once the worker is done, whatever it found.</summary>
		public static bool Finished => _finished;

		/// <summary>Fetch the newest release on a background thread and stage the
		/// announcement if it is strictly newer than <paramref name="currentVersion"/>.
		/// <paramref name="fetch"/> answers the release's JSON: the GitHub feed, or
		/// in a Debug build a stand-in the tester gives (<see cref="DevReleaseFile"/>).</summary>
		public static void Start(string currentVersion, Func<string> fetch) {
			_finished = false;
			_updateAvailable = false;
			var worker = new Thread(() => Run(currentVersion, fetch)) {
				IsBackground = true,
				Name = "OniAccess update check",
			};
			worker.Start();
		}

		/// <summary>In a Debug build, a release body in this file of the mod's data
		/// folder stands in for GitHub's, so a test sees the announcement without
		/// reaching the network.</summary>
		public const string DevReleaseFile = "devserver.update-release.json";

		/// <summary>The newest release as GitHub's feed gives it.</summary>
		public static string FetchLatest() {
			var request = (HttpWebRequest)WebRequest.Create(ApiUrl);
			request.UserAgent = UserAgent;
			request.Accept = "application/vnd.github+json";
			request.Timeout = TimeoutMs;
			request.ReadWriteTimeout = TimeoutMs;
			using (var response = (HttpWebResponse)request.GetResponse())
			using (var reader = new StreamReader(response.GetResponseStream()))
				return reader.ReadToEnd();
		}

		private static void Run(string currentVersion, Func<string> fetch) {
			try {
				string json = fetch();
				string tag = ParseTagName(json);
				if (tag == null) {
					Log.Warn($"Update check: no tag_name in the GitHub release response: {Snippet(json)}");
				} else if (!TryParseVersion(tag, out _) || !TryParseVersion(currentVersion, out _)) {
					Log.Warn($"Update check: cannot compare release tag \"{tag}\" with running version \"{currentVersion}\"");
				} else if (IsNewer(currentVersion, tag)) {
					Log.Info($"Update check: {tag} is available (running {currentVersion})");
					_updateAvailable = true;
				} else {
					Log.Info($"Update check: up to date (running {currentVersion}, newest release {tag})");
				}
			} catch (Exception ex) {
				Log.Warn($"Update check failed: {ex.GetType().Name}: {ex.Message}");
			} finally {
				_finished = true;
			}
		}

		private static string Snippet(string text) {
			string flat = text.Replace('\r', ' ').Replace('\n', ' ');
			return flat.Length <= 160 ? flat : flat.Substring(0, 160) + "...";
		}

		/// <summary>True exactly once, on the first call after the check found a
		/// newer release (main thread).</summary>
		public static bool TakeUpdate() {
			if (!_updateAvailable) return false;
			_updateAvailable = false;
			return true;
		}

		/// <summary>The release's top-level tag_name, or null when the object has no
		/// string tag_name (GitHub's error bodies, such as a rate-limit message).
		/// Anything that is not a JSON object (an HTML page from a proxy, a
		/// truncated body) throws a JsonException, which Run logs.</summary>
		internal static string ParseTagName(string json) {
			var tag = JObject.Parse(json)["tag_name"];
			return tag != null && tag.Type == JTokenType.String ? (string)tag : null;
		}

		/// <summary>Whether <paramref name="latest"/> is a strictly newer version than
		/// <paramref name="current"/>. Equal, older, or either side unparseable is
		/// false, so a dev build ahead of the release stays quiet.</summary>
		internal static bool IsNewer(string current, string latest) {
			return TryParseVersion(current, out var cur)
				&& TryParseVersion(latest, out var lat)
				&& Compare(lat, cur) > 0;
		}

		/// <summary>A parsed version: up to four numeric components (missing ones
		/// read as 0, so the assembly's "1.8.0.0" equals the tag "v1.8.0") and the
		/// semver pre-release identifiers, if any.</summary>
		internal struct ParsedVersion {
			public int[] Core;
			public string[] PreRelease;
		}

		/// <summary>Parse "1.2.3", "v1.2.3", "1.2.3.0", "1.2.3-beta.1" or
		/// "1.2.3+build"; build metadata is ignored, as semver says.</summary>
		internal static bool TryParseVersion(string text, out ParsedVersion version) {
			version = default;
			if (text == null) return false;
			string s = text.Trim();
			if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
				s = s.Substring(1);
			int plus = s.IndexOf('+');
			if (plus >= 0) s = s.Substring(0, plus);
			string pre = null;
			int dash = s.IndexOf('-');
			if (dash >= 0) {
				pre = s.Substring(dash + 1);
				s = s.Substring(0, dash);
				if (pre.Length == 0) return false;
			}
			string[] parts = s.Split('.');
			if (parts.Length < 1 || parts.Length > 4) return false;
			var core = new int[4];
			for (int i = 0; i < parts.Length; i++) {
				if (parts[i].Length == 0 || !IsDigits(parts[i])
					|| !int.TryParse(parts[i], out core[i]))
					return false;
			}
			string[] preIds = pre?.Split('.');
			if (preIds != null)
				foreach (var id in preIds)
					if (id.Length == 0) return false;
			version = new ParsedVersion { Core = core, PreRelease = preIds };
			return true;
		}

		private static bool IsDigits(string s) {
			foreach (char c in s)
				if (c < '0' || c > '9') return false;
			return true;
		}

		/// <summary>Semver precedence: numeric core first, then a release outranks
		/// any pre-release of the same core, then pre-release identifiers in order
		/// (numeric ones numerically and below alphanumeric ones, a longer list
		/// above its own prefix).</summary>
		private static int Compare(ParsedVersion a, ParsedVersion b) {
			for (int i = 0; i < 4; i++) {
				int c = a.Core[i].CompareTo(b.Core[i]);
				if (c != 0) return c;
			}
			if (a.PreRelease == null) return b.PreRelease == null ? 0 : 1;
			if (b.PreRelease == null) return -1;
			int n = Math.Min(a.PreRelease.Length, b.PreRelease.Length);
			for (int i = 0; i < n; i++) {
				int c = ComparePreReleaseId(a.PreRelease[i], b.PreRelease[i]);
				if (c != 0) return c;
			}
			return a.PreRelease.Length.CompareTo(b.PreRelease.Length);
		}

		private static int ComparePreReleaseId(string a, string b) {
			long an = 0, bn = 0;
			bool aNum = IsDigits(a) && long.TryParse(a, out an);
			bool bNum = IsDigits(b) && long.TryParse(b, out bn);
			if (aNum && bNum) return an.CompareTo(bn);
			if (aNum) return -1;
			if (bNum) return 1;
			return string.CompareOrdinal(a, b);
		}
	}
}
