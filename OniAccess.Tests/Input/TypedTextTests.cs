using System;
using OniAccess.Input;
using Xunit;

namespace OniAccess.Tests.Input {
	/// <summary>The one buffer of typed characters: what a frame typed, who took it, and what is
	/// dropped.</summary>
	public class TypedTextTests: IDisposable {
		private string _typed = "";
		private bool _keyDown;
		private bool _backspace;

		public TypedTextTests() {
			TypedText.Reset();
			TypedText.Source = () => _typed;
			TypedText.KeyDown = () => _keyDown;
			TypedText.BackspaceDown = () => _backspace;
		}

		public void Dispose() => TypedText.Reset();

		private void Frame(string typed, bool keyDown) {
			TypedText.EndFrame();
			_typed = typed;
			_keyDown = keyDown;
			TypedText.Tick();
		}

		// The typed text carries Backspace on some platforms and not on others: the
		// search must get exactly one either way.
		[Fact]
		public void BackspaceIsTypedOnceWhetherOrNotTheTextCarriesIt() {
			_backspace = true;
			Frame("", true);
			Assert.Equal("\b", TypedText.Take());
			Frame("\b", true);
			Assert.Equal("\b", TypedText.Take());
		}

		[Fact]
		public void AFramesCharactersAreReadOnceAndDroppedWhenNobodyReadsThem() {
			Frame("ab", true);
			Assert.Equal("ab", TypedText.Take());
			Assert.Equal("", TypedText.Take());
			Frame("c", true);
			Frame("", false); // nobody took "c": it must not turn up a frame late
			Assert.Equal("", TypedText.Take());
		}

		[Fact]
		public void AConsumedCharacterIsOnePressHoweverLongTheKeyIsHeld() {
			Frame("?", true);
			Assert.True(TypedText.Consume('?'));
			Assert.False(TypedText.Consume('?'));
			Frame("?", true); // the key's own repeat
			Assert.False(TypedText.Contains('?'));
			Frame("", false);
			Frame("?", true); // released and pressed again
			Assert.True(TypedText.Consume('?'));
		}

		[Fact]
		public void AConsumedCharacterLeavesTheOthersOfItsFrame() {
			Frame("a?b", true);
			Assert.True(TypedText.Consume('?'));
			Assert.Equal("ab", TypedText.Take());
		}

		[Fact]
		public void ASpentKeyTypesNothingUntilItIsReleased() {
			// A map key that opens a menu: its own letter must not start a search there.
			Frame("r", true);
			TypedText.SpendKey();
			Assert.Equal("", TypedText.Take());
			Frame("r", true);
			Assert.Equal("", TypedText.Take());
			Frame("r", false); // a last repeat can arrive with the release
			Assert.Equal("", TypedText.Take());
			Frame("r", true);
			Assert.Equal("r", TypedText.Take());
		}

		[Fact]
		public void InjectedTextIsReadLikeTypedText() {
			Frame("", false);
			TypedText.Inject("co");
			Assert.Equal("co", TypedText.Take());
		}
	}
}
