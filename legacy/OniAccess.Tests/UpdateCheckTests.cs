using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using OniAccess.Updates;

namespace OniAccess.Tests {
	/// <summary>
	/// The update check's pure halves: reading the release tag out of GitHub's
	/// JSON, and deciding whether it is strictly newer than the running version.
	/// The fetch and the main-menu timing run against the game.
	/// </summary>
	static class UpdateCheckTests {
		private static (string, bool, string) Tag(string name, string json, string expected) {
			string actual = UpdateCheck.ParseTagName(json);
			bool ok = actual == expected;
			return (name, ok, ok ? "OK" : $"expected {Show(expected)}, got {Show(actual)}");
		}

		private static (string, bool, string) TagThrows(string name, string json) {
			try {
				string actual = UpdateCheck.ParseTagName(json);
				return (name, false, $"expected a JsonException, got {Show(actual)}");
			} catch (JsonException) {
				return (name, true, "OK");
			} catch (Exception e) {
				return (name, false, $"expected a JsonException, got {e.GetType().Name}");
			}
		}

		private static (string, bool, string) Newer(string name, string current, string latest, bool expected) {
			bool actual = UpdateCheck.IsNewer(current, latest);
			return (name, actual == expected,
				actual == expected ? "OK" : $"IsNewer(\"{current}\", \"{latest}\") was {actual}");
		}

		private static string Show(string s) => s == null ? "null" : $"\"{s}\"";

		public static IEnumerable<(string, bool, string)> All() {
			// A real release body: tag_name sits beside nested objects and arrays,
			// whose own "name" fields must not be mistaken for it.
			yield return Tag("UpdateTagFromRelease",
				"{\"url\":\"https://api.github.com/x\",\"tag_name\":\"v1.8.1\",\"name\":\"1.8.1\","
				+ "\"author\":{\"login\":\"someone\"},\"assets\":[{\"name\":\"release.zip\"}],\"prerelease\":false}",
				"v1.8.1");
			yield return Tag("UpdateTagOnlyTopLevel",
				"{\"assets\":[{\"tag_name\":\"v9.9.9\"}]}", null);
			// GitHub's error bodies (404, rate limit) are objects without a tag.
			yield return Tag("UpdateTagMissingInErrorBody",
				"{\"message\":\"API rate limit exceeded\",\"documentation_url\":\"https://docs.github.com\"}", null);
			yield return Tag("UpdateTagNotAString", "{\"tag_name\":null}", null);
			yield return TagThrows("UpdateTagHtmlThrows", "<html><body>Proxy login</body></html>");
			yield return TagThrows("UpdateTagTruncatedThrows", "{\"tag_name\":\"v1.8");
			yield return TagThrows("UpdateTagArrayThrows", "[{\"tag_name\":\"v1.8.1\"}]");

			// The running version is the assembly's four-part version.
			yield return Newer("UpdateNewerPatch", "1.8.0.0", "v1.8.1", true);
			yield return Newer("UpdateNewerMinorNumeric", "1.9.0.0", "v1.10.0", true);
			yield return Newer("UpdateNewerMajor", "1.8.0.0", "2.0.0", true);
			yield return Newer("UpdateSameVersionAcrossFormats", "1.8.0.0", "v1.8.0", false);
			yield return Newer("UpdateOlderNumericNotLexical", "1.10.0.0", "v1.9.0", false);
			// A dev build ahead of the published release stays quiet.
			yield return Newer("UpdateDevBuildAheadQuiet", "1.9.0.0", "v1.8.1", false);
			// Semver pre-release precedence.
			yield return Newer("UpdateReleaseBeatsItsPreRelease", "1.9.0-beta.2", "v1.9.0", true);
			yield return Newer("UpdatePreReleaseBelowRunningRelease", "1.9.0.0", "v1.9.0-rc.1", false);
			yield return Newer("UpdatePreReleaseNumericIds", "1.9.0-beta.2", "1.9.0-beta.10", true);
			yield return Newer("UpdateBuildMetadataIgnored", "1.8.1.0", "v1.8.1+abc", false);
			// Unparseable on either side never announces.
			yield return Newer("UpdateUnparseableTagQuiet", "1.8.0.0", "release-2", false);
			yield return Newer("UpdateTooManyPartsQuiet", "1.8.0.0", "1.8.0.0.1", false);
			yield return Newer("UpdateUnparseableCurrentQuiet", "dev", "v1.8.1", false);
		}
	}
}
