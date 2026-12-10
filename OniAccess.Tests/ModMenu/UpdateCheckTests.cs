using Newtonsoft.Json;
using OniAccess.Screens.ModMenu;
using Xunit;

namespace OniAccess.Tests.ModMenu {
	/// <summary>
	/// The update check's pure halves: reading the release tag out of GitHub's
	/// JSON, and deciding whether it is strictly newer than the running version.
	/// The fetch and the main-menu timing run against the game.
	/// </summary>
	public class UpdateCheckTests {
		// A real release body: tag_name sits beside nested objects and arrays,
		// whose own "name" fields must not be mistaken for it.
		[Theory]
		[InlineData("{\"url\":\"https://api.github.com/x\",\"tag_name\":\"v1.8.1\",\"name\":\"1.8.1\","
			+ "\"author\":{\"login\":\"someone\"},\"assets\":[{\"name\":\"release.zip\"}],\"prerelease\":false}", "v1.8.1")]
		[InlineData("{\"assets\":[{\"tag_name\":\"v9.9.9\"}]}", null)]
		// GitHub's error bodies (404, rate limit) are objects without a tag.
		[InlineData("{\"message\":\"API rate limit exceeded\",\"documentation_url\":\"https://docs.github.com\"}", null)]
		[InlineData("{\"tag_name\":null}", null)]
		public void TheTagIsTheTopLevelTagName(string json, string expected) {
			Assert.Equal(expected, UpdateCheck.ParseTagName(json));
		}

		[Theory]
		[InlineData("<html><body>Proxy login</body></html>")]
		[InlineData("{\"tag_name\":\"v1.8")]
		[InlineData("[{\"tag_name\":\"v1.8.1\"}]")]
		public void ABodyThatIsNotAJsonObjectThrows(string json) {
			Assert.ThrowsAny<JsonException>(() => UpdateCheck.ParseTagName(json));
		}

		[Theory]
		// The running version is the assembly's four-part version.
		[InlineData("1.8.0.0", "v1.8.1", true)]
		[InlineData("1.9.0.0", "v1.10.0", true)]
		[InlineData("1.8.0.0", "2.0.0", true)]
		[InlineData("1.8.0.0", "v1.8.0", false)]
		[InlineData("1.10.0.0", "v1.9.0", false)]
		// A dev build ahead of the published release stays quiet.
		[InlineData("1.9.0.0", "v1.8.1", false)]
		// Semver pre-release precedence.
		[InlineData("1.9.0-beta.2", "v1.9.0", true)]
		[InlineData("1.9.0.0", "v1.9.0-rc.1", false)]
		[InlineData("1.9.0-beta.2", "1.9.0-beta.10", true)]
		[InlineData("1.8.1.0", "v1.8.1+abc", false)]
		// Unparseable on either side never announces.
		[InlineData("1.8.0.0", "release-2", false)]
		[InlineData("1.8.0.0", "1.8.0.0.1", false)]
		[InlineData("dev", "v1.8.1", false)]
		public void OnlyAStrictlyNewerReleaseCounts(string current, string latest, bool newer) {
			Assert.Equal(newer, UpdateCheck.IsNewer(current, latest));
		}
	}
}
