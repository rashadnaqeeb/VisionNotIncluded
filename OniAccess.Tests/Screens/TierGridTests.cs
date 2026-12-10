using System;
using System.Collections.Generic;
using OniAccess.Screens.Knowledge;
using OniAccess.Tests.UI;
using OniAccess.UI;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Screens {
	/// <summary>The research and skill trees as a grid: tiers as rows, categories as columns.</summary>
	public class TierGridTests: IDisposable {
		private NavKit _nav;

		public void Dispose() => _nav?.Dispose();

		private sealed class Tech {
			public string Name;
			public int Tier, Column;
			public float Order;
		}

		private static readonly string[] Columns = { "Food", "Power" };

		// Tier 1: Farming (Food), Power. Tier 2: Meals and Ranching (both Food). Tier 3: Batteries (Power).
		private static List<Tech> Tree() => new List<Tech> {
			new Tech { Name = "Farming", Tier = 1, Column = 0 },
			new Tech { Name = "Power", Tier = 1, Column = 1 },
			new Tech { Name = "Ranching", Tier = 2, Column = 0, Order = 2 },
			new Tech { Name = "Meals", Tier = 2, Column = 0, Order = 1 },
			new Tech { Name = "Batteries", Tier = 3, Column = 1 },
		};

		private static TestScreen Grid(List<Tech> techs) => new TestScreen {
			Name = "Research",
			Content = b => {
				b.BeginStop("tree");
				var entries = new List<TierGrid.Entry>();
				foreach (var tech in techs) {
					var t = tech;
					entries.Add(new TierGrid.Entry { Item = t, Tier = t.Tier, Column = t.Column, Order = t.Order, Node = GraphNodes.Text(() => t.Name) });
				}
				TierGrid.Declare(b, "tree", tier => "Tier " + tier, col => Columns[col], entries);
			},
		};

		[Fact]
		public void RightWalksTheTierAndSaysTheCategoryOnlyWhenItChanges() {
			_nav = new NavKit();
			_nav.Open(Grid(Tree()));
			Assert.Equal(new[] { "ScreenChange: Tier 1, Food, Farming" }, _nav.Take());
			_nav.Press("ui.down");
			_nav.Press("ui.right");
			// The two Food techs of tier 2, in the game's order, then the next tier's Power by Down.
			Assert.Equal(new[] { "KeyAnswer: Tier 2, Meals", "KeyAnswer: Ranching" }, _nav.Take());
		}

		[Fact]
		public void DownStaysInTheCategoryAndSkipsATierWithoutIt() {
			_nav = new NavKit();
			_nav.Open(Grid(Tree()));
			_nav.Take();
			Assert.Equal(new string[0], _nav.Errors.ToArray());
			Assert.True(_nav.Press("ui.right"));
			Assert.Equal(new[] { "KeyAnswer: Power, Power" }, _nav.Take());
			_nav.Press("ui.down");
			// Tier 2 has no Power tech: Down lands on tier 3's, in the same column.
			Assert.Equal(new[] { "KeyAnswer: Tier 3, Batteries" }, _nav.Take());
			_nav.Press("ui.up");
			Assert.Equal(new[] { "KeyAnswer: Tier 1, Power" }, _nav.Take());
		}

		[Fact]
		public void RightGoesRoundFromTheTiersEndToItsStart() {
			_nav = new NavKit();
			_nav.Open(Grid(Tree()));
			_nav.Take();
			_nav.Press("ui.right");
			_nav.Press("ui.right");
			Assert.Equal(new[] { "KeyAnswer: Power, Power", "KeyAnswer: Food, Farming" }, _nav.Take());
			// End is the category's last tier, the bottom of the column.
			_nav.Press("ui.end");
			Assert.Equal(new[] { "KeyAnswer: Tier 2, Meals" }, _nav.Take());
		}

		[Fact]
		public void DownAtTheCategorysLastTierGoesRoundToItsFirstWithTheWrapSound() {
			_nav = new NavKit();
			_nav.Open(Grid(Tree()));
			_nav.Take();
			_nav.Press("ui.down");
			_nav.Take();
			_nav.TakeSounds();
			// Tier 2 is Food's last: Down goes round to tier 1, by the navigator's own wrap.
			_nav.Press("ui.down");
			Assert.Equal(new[] { "KeyAnswer: Tier 1, Farming" }, _nav.Take());
			Assert.Equal(new[] { "wrap" }, _nav.TakeSounds());
		}

		[Fact]
		public void SeveralLettersInOneFrameSpeakTheLastMatch() {
			_nav = new NavKit();
			var tree = Tree();
			tree.Add(new Tech { Name = "Plumbing", Tier = 1, Column = 1, Order = 1 });
			tree.Add(new Tech { Name = "Pathogens", Tier = 3, Column = 0 });
			_nav.Open(Grid(tree));
			_nav.Take();
			_nav.Type("path");
			var spoken = string.Join(" | ", _nav.Take());
			Assert.Contains("Pathogens", spoken);
		}

		[Fact]
		public void TypeAheadFindsACellThatIsNotFirstInItsTier() {
			_nav = new NavKit();
			_nav.Open(Grid(Tree()));
			_nav.Take();
			_nav.Type("r");
			var spoken = string.Join(" | ", _nav.Take());
			Assert.Contains("Ranching", spoken);
		}
	}
}
