using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using OniAccess.Tests.GameHelpers;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>The readout composer: which sections run on a cell, what
	/// becomes of what they say, and what they share through the context.</summary>
	public class TileReadoutTests: IDisposable {
		private static readonly HashedString DefaultView = OverlayModes.None.ID;

		private readonly TestGrid _grid = new TestGrid();
		private readonly SettingsLogCapture _log = new SettingsLogCapture();
		private readonly int _cell = Grid.XYToCell(5, 5);

		public TileReadoutTests() {
			TileReadout.Reset();
		}

		public void Dispose() {
			TileReadout.Reset();
			_log.Dispose();
			_grid.Dispose();
		}

		private sealed class Says: ICellSection {
			private readonly string[] _pieces;
			public SectionVisibility Visibility { get; }

			public Says(params string[] pieces) : this(SectionVisibility.Revealed, pieces) { }

			public Says(SectionVisibility visibility, params string[] pieces) {
				Visibility = visibility;
				_pieces = pieces;
			}

			public void Read(int cell, CellContext ctx, List<string> into) => into.AddRange(_pieces);
		}

		// Adds a piece, then fails: what it had said must not be spoken either.
		private sealed class Throws: CellSection {
			public override void Read(int cell, CellContext ctx, List<string> into) {
				into.Add("half");
				throw new InvalidOperationException("section exploded");
			}
		}

		private sealed class Does: CellSection {
			private readonly Action<int, CellContext, List<string>> _read;
			public Does(Action<int, CellContext, List<string>> read) { _read = read; }
			public override void Read(int cell, CellContext ctx, List<string> into) => _read(cell, ctx, into);
		}

		private string Compose(params ICellSection[] sections) => TileReadout.Compose(_cell, DefaultView, sections);

		[Fact]
		public void AThrowingSectionDoesNotStopTheOthers() {
			Assert.Equal("alpha, beta", Compose(new Says("alpha"), new Throws(), new Says("beta")));
		}

		[Fact]
		public void AThrowingSectionIsAnErrorOncePerFault() {
			Compose(new Throws());
			Compose(new Throws());
			string error = Assert.Single(_log.Errors);
			Assert.Contains("Throws", error);
			Assert.Contains("section exploded", error);
		}

		[Fact]
		public void SectionsThatSayNothingGiveNull() {
			Assert.Null(Compose(new Says("", null), new Says()));
		}

		[Fact]
		public void EmptyPiecesAreDroppedFromBetweenTheOthers() {
			Assert.Equal("alpha, beta, gamma", Compose(new Says("alpha", "", "beta"), new Says(null, "gamma")));
		}

		[Fact]
		public void OnAnUnrevealedCellOnlyAnAlwaysSectionSpeaks() {
			_grid.Hide(_cell);
			var sections = new ICellSection[] {
				new Says(SectionVisibility.Revealed, "the world"),
				new Says(SectionVisibility.Always, "the selection"),
			};
			Assert.Equal("the selection", TileReadout.Compose(_cell, DefaultView, sections));

			_grid.Reveal(_cell);
			Assert.Equal("the world, the selection", TileReadout.Compose(_cell, DefaultView, sections));
		}

		[Fact]
		public void ACellOffTheGridIsReadAsUnrevealed() {
			var sections = new ICellSection[] {
				new Says(SectionVisibility.Revealed, "the world"),
				new Says(SectionVisibility.Always, "the selection"),
			};
			Assert.Equal("the selection", TileReadout.Compose(Grid.InvalidCell, DefaultView, sections));
			Assert.Equal("the selection", TileReadout.Compose(Grid.CellCount, DefaultView, sections));
		}

		[Fact]
		public void WithTheFogSwitchedOffEveryCellIsRevealed() {
			_grid.Hide(_cell);
			_grid.SwitchFogOff();
			Assert.Equal("the world", Compose(new Says(SectionVisibility.Revealed, "the world")));
		}

		[Fact]
		public void TheContextAnswersNothingForACellInTheFog() {
			int hidden = Grid.XYToCell(6, 5);
			_grid.Hide(hidden);
			bool neighbourRevealed = true, ownRevealed = false;
			GameObject found = null;
			Compose(new Does((cell, ctx, into) => {
				ownRevealed = ctx.IsRevealed(cell);
				neighbourRevealed = ctx.IsRevealed(hidden);
				// Nothing is on any layer here, so this passes only because the
				// fog test comes first: reading the layer itself would throw.
				found = ctx.ObjectAt(hidden, ObjectLayer.Building);
			}));
			Assert.Empty(_log.Errors);
			Assert.True(ownRevealed);
			Assert.False(neighbourRevealed);
			Assert.True((object)found == null);
		}

		// The claims are kept by object, and a Unity object cannot be made or
		// compared without the engine, so the object claimed here is null: the
		// set holds it like any other.
		[Fact]
		public void AClaimLastsForOneReadout() {
			bool firstClaim = false, secondClaim = true, seenLater = false;
			var claims = new Does((cell, ctx, into) => firstClaim = ctx.Claim(null));
			var claimsAgain = new Does((cell, ctx, into) => secondClaim = ctx.Claim(null));
			var looks = new Does((cell, ctx, into) => seenLater = ctx.IsClaimed(null));

			Compose(claims, claimsAgain, looks);
			Assert.True(firstClaim, "the first section to claim an object gets it");
			Assert.False(secondClaim, "a second claim on the same object is refused");
			Assert.True(seenLater, "a later section sees the claim");

			Compose(looks);
			Assert.False(seenLater, "the next readout starts with nothing claimed");
			Assert.Empty(_log.Errors);
		}

		[Fact]
		public void TheContextNamesTheCellTheOverlayAndItsNetwork() {
			int cell = -1;
			HashedString overlay = HashedString.Invalid;
			UtilityType network = null;
			var looks = new Does((c, ctx, into) => {
				cell = ctx.Cell;
				overlay = ctx.Overlay;
				network = ctx.Network;
			});

			TileReadout.Compose(_cell, OverlayModes.Power.ID, new ICellSection[] { looks });
			Assert.Equal(_cell, cell);
			Assert.True(overlay == OverlayModes.Power.ID);
			Assert.Same(UtilityNetworks.Power, network);

			TileReadout.Compose(_cell, OverlayModes.Decor.ID, new ICellSection[] { looks });
			Assert.Null(network);
		}
	}
}
