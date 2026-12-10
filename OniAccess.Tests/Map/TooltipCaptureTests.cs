using OniAccess.Map.Cursor.Tooltip;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>How the hover card's draw calls become text: pieces of a line
	/// joined directly, lines and blocks joined with ", ". The calls are the ones
	/// the patches on <c>HoverTextDrawer</c> make, so no game is needed.</summary>
	public class TooltipCaptureTests {
		public TooltipCaptureTests() {
			TooltipCapture.Reset();
		}

		[Fact]
		public void EmptyFrameReturnsNull() {
			TooltipCapture.BeginFrame();
			TooltipCapture.EndFrame();
			Assert.Null(TooltipCapture.GetTooltipText());
		}

		[Fact]
		public void TextOutsideBlockDiscarded() {
			TooltipCapture.BeginFrame();
			TooltipCapture.AppendText("orphan");
			TooltipCapture.EndFrame();
			Assert.Null(TooltipCapture.GetTooltipText());
		}

		[Fact]
		public void SingleBlock() {
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("Copper Ore");
			TooltipCapture.EndFrame();
			Assert.Equal("Copper Ore", TooltipCapture.GetTooltipText());
		}

		[Fact]
		public void TwoBlocks() {
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("Copper Ore");
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("Hot");
			TooltipCapture.EndFrame();
			Assert.Equal("Copper Ore, Hot", TooltipCapture.GetTooltipText());
		}

		[Fact]
		public void MultipleTokensInBlock() {
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("1657");
			TooltipCapture.AppendText(".3");
			TooltipCapture.AppendText(" g");
			TooltipCapture.EndFrame();
			Assert.Equal("1657.3 g", TooltipCapture.GetTooltipText());
		}

		[Fact]
		public void NewLineSeparatesLines() {
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("OXYGEN");
			TooltipCapture.AppendNewLine();
			TooltipCapture.AppendText("Breathable Gas");
			TooltipCapture.AppendNewLine();
			TooltipCapture.AppendText("1657");
			TooltipCapture.AppendText(".3 g");
			TooltipCapture.EndFrame();
			Assert.Equal("OXYGEN, Breathable Gas, 1657.3 g", TooltipCapture.GetTooltipText());
		}

		[Fact]
		public void EmptyTextSkipped() {
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText(null);
			TooltipCapture.AppendText("");
			TooltipCapture.AppendText("   ");
			TooltipCapture.AppendText("real");
			TooltipCapture.EndFrame();
			Assert.Equal("real", TooltipCapture.GetTooltipText());
		}

		[Fact]
		public void ResetClearsState() {
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("should vanish");
			TooltipCapture.Reset();
			Assert.Null(TooltipCapture.GetTooltipText());
		}

		[Fact]
		public void GetLinesGroupsByBlock() {
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("OXYGEN");
			TooltipCapture.AppendNewLine();
			TooltipCapture.AppendText("Breathable Gas");
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("21.8 C");
			TooltipCapture.EndFrame();
			Assert.Equal(new[] { "OXYGEN, Breathable Gas", "21.8 C" }, TooltipCapture.GetTooltipLines());
		}

		// The game draws the card every frame; a key read in the middle of a pass
		// hears the last finished one, and each finished pass replaces it.
		[Fact]
		public void APassInProgressLeavesTheLastFinishedOne() {
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("Copper Ore");
			TooltipCapture.EndFrame();
			TooltipCapture.BeginFrame();
			TooltipCapture.BeginBlock();
			TooltipCapture.AppendText("Iron Ore");
			Assert.Equal("Copper Ore", TooltipCapture.GetTooltipText());
			TooltipCapture.EndFrame();
			Assert.Equal("Iron Ore", TooltipCapture.GetTooltipText());
			Assert.Equal(new[] { "Iron Ore" }, TooltipCapture.GetTooltipLines());
		}
	}
}
