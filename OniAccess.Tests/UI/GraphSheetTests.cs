using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.UI;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.UI {
	/// <summary>Tables: a row is the game object it stands for, and a cell says where it is only
	/// as far as the move changed it.</summary>
	public class GraphSheetTests: IDisposable {
		private NavKit _nav;

		public void Dispose() => _nav?.Dispose();

		// Two different objects with one hash code, as a game type with a careless GetHashCode has.
		private sealed class Dupe {
			public string Name;
			public string Job;
			public override int GetHashCode() => 7;
			public override bool Equals(object obj) => obj is Dupe;
		}

		private static void Table(GraphBuilder b, IEnumerable<Dupe> dupes) {
			var sheet = new GraphSheet(b, "dupes");
			sheet.Region("Duplicants", new[] { "Job" });
			foreach (var dupe in dupes) {
				var d = dupe;
				sheet.Row(GraphNodes.Text(() => d.Name), d, () => d.Job);
			}
			sheet.Finish();
		}

		[Fact]
		public void RowsAreToldApartByTheObjectNotByItsHashCode() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "Dig" }, new Dupe { Name = "Bubbles", Job = "Cook" } };
			_nav = new NavKit(new TestScreen { Content = b => Table(b, dupes) });
			Assert.Empty(_nav.Errors); // no two controls with one id
			Assert.Equal(4, _nav.Nav.CurrentRender.Order.Count);
			_nav.Press("ui.down");
			_nav.Take();
			// The focused row moves up the list: focus goes with the duplicant.
			dupes.Reverse();
			_nav.Tick(0.6f);
			Assert.Empty(_nav.Take());
			_nav.Press("ui.right");
			Assert.Equal(new[] { "KeyAnswer: Job, Cook" }, _nav.Take());
		}

		[Fact]
		public void WhenARowGoesFocusLandsOnTheNextRowInTheSameColumn() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "Dig" }, new Dupe { Name = "Bubbles", Job = "Cook" }, new Dupe { Name = "Camille", Job = "Farm" } };
			_nav = new NavKit(new TestScreen { Content = b => Table(b, dupes) });
			_nav.Press("ui.down");
			_nav.Press("ui.right");
			_nav.Take();
			dupes.RemoveAt(1);
			_nav.Tick(0.6f);
			Assert.Equal(new[] { "LiveChange: Farm" }, _nav.Take());
		}

		[Fact]
		public void ACellSaysItsRowGoingDownAndItsColumnGoingAcrossWhenVerbose() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "Dig" }, new Dupe { Name = "Bubbles", Job = "Cook" } };
			_nav = new NavKit { Verbose = true };
			_nav.Open(new TestScreen { Content = b => Table(b, dupes) });
			Assert.Equal(new[] { "ScreenChange: Duplicants, table, Ada, row 1 of 2, column 1 of 2" }, _nav.Take());
			_nav.Press("ui.down");
			_nav.Press("ui.right");
			Assert.Equal(new[] { "KeyAnswer: Bubbles, row 2 of 2", "KeyAnswer: Job, Cook, column 2 of 2" }, _nav.Take());
			_nav.Verbose = false;
			_nav.Press("ui.up");
			Assert.Equal(new[] { "KeyAnswer: Ada, Dig" }, _nav.Take());
		}

		[Fact]
		public void ASparseRowKeepsItsCellsInTheirColumns() {
			_nav = new NavKit(new TestScreen {
				Content = b => {
					var sheet = new GraphSheet(b, "tech");
					sheet.Region("Research", new[] { "Food", "Power", "Gases" });
					sheet.RowAt(GraphNodes.Text(() => "Tier 1"), "t1", new[] {
						new KeyValuePair<int, NodeVtable>(1, GraphNodes.Text(() => "Farming")),
						new KeyValuePair<int, NodeVtable>(3, GraphNodes.Text(() => "Ventilation")),
					});
					sheet.RowAt(GraphNodes.Text(() => "Tier 2"), "t2", new[] {
						new KeyValuePair<int, NodeVtable>(3, GraphNodes.Text(() => "Pressure")),
					});
					sheet.Finish();
				},
			});
			_nav.Press("ui.right");
			_nav.Press("ui.right");
			_nav.Take();
			_nav.Press("ui.down"); // Gases stays Gases, though tier 2 has only that one cell
			Assert.Equal(new[] { "KeyAnswer: Tier 2, Pressure" }, _nav.Take());
		}
	}
}
