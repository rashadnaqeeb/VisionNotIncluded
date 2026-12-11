using System.Collections.Generic;

namespace OniAccess.Tests {
	internal static class EventTestKit {
		/// <summary>The shim's Assert.Equal takes one type for both sides; this compares a list with
		/// the lines expected of it.</summary>
		public static void AssertLines(IEnumerable<string> actual, params string[] expected)
			=> Xunit.Assert.Equal<IEnumerable<string>>(expected, actual);
	}
}
