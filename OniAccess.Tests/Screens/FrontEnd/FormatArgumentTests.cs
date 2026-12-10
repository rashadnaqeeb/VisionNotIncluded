using OniAccess.Screens.FrontEnd;
using Xunit;

namespace OniAccess.Tests.Screens.FrontEnd {
	/// <summary>The amount taken back out of the game's "Available: {0}", so
	/// the Printing Pod can say "Colony has" in its place, and the game's own
	/// line kept whenever the text was not made from the format.</summary>
	public class FormatArgumentTests {
		[Theory]
		[InlineData("Available: {0}", "Available: 200 kg", "200 kg")]
		[InlineData("{0} disponibles", "3 disponibles", "3")]
		[InlineData("Il y a {0} ici", "Il y a 1,5 t ici", "1,5 t")]
		[InlineData("Available: {0}", "Available: ", "")]
		public void TheArgumentIsWhatStandsInThePlaceholder(string format, string text, string expected) {
			Assert.Equal(expected, FormatArgument.Extract(format, text));
		}

		[Theory]
		[InlineData("Available: {0}", "Stock: 200 kg")]  // a translation that does not match
		[InlineData("{0} available", "200 kg in stock")]
		[InlineData("Available: {0} of {0}", "Available: 1 of 1")]  // two placeholders: ambiguous
		[InlineData("Available", "Available")]           // no placeholder
		[InlineData("Available: {0}!", "Available:!")]   // shorter than the format's own text
		public void TextNotMadeFromTheFormatGivesNothing(string format, string text) {
			Assert.Null(FormatArgument.Extract(format, text));
		}
	}
}
