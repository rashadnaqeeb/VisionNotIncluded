using System.Collections.Generic;
using OniAccess.Screens.Knowledge;
using Xunit;

namespace OniAccess.Tests.Knowledge {
	public class ResearchTextTests {
		[Fact]
		public void PartsJoinAsSentencesWithoutADoubleFullStop() {
			// A game description ends in a full stop: the next part follows after a space.
			var parts = new List<string> { "Plumbing", "available", "Rudimentary technologies.", "", "leads to Filtration" };
			Assert.Equal("Plumbing. available. Rudimentary technologies. leads to Filtration", ResearchHelper.Sentences(parts));
		}
	}
}
