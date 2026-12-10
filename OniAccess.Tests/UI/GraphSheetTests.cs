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
			Assert.Equal(new[] { "LiveChange: Camille, Farm" }, _nav.Take()); // another row: its name first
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

		private static void Jobs(GraphBuilder b, IList<Dupe> dupes, bool searchColumns = false, System.Action<GraphSheet> header = null) {
			var sheet = new GraphSheet(b, "jobs") { SearchColumns = searchColumns };
			sheet.Region("Priorities", new[] { "Digging", "Cooking", "Farming" });
			header?.Invoke(sheet);
			foreach (var dupe in dupes) {
				var d = dupe;
				sheet.Row(GraphNodes.Text(() => d.Name), d, () => d.Job, () => "3", () => "7");
			}
			sheet.Finish();
		}

		[Fact]
		public void ACellSaysItsRowAndColumnOnlyAsFarAsTheMoveChangedThem() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "5" }, new Dupe { Name = "Bubbles", Job = "9" } };
			_nav = new NavKit(new TestScreen { Content = b => Jobs(b, dupes) });
			_nav.Press("ui.right");
			_nav.Press("ui.right");
			_nav.Press("ui.down");
			Assert.Equal(new[] { "ScreenChange: Priorities, Ada", "KeyAnswer: Digging, 5", "KeyAnswer: Cooking, 3", "KeyAnswer: Bubbles, 3" }, _nav.Take());
			// Read again where it stands (Home with nowhere to go): the whole of it.
			_nav.Press("ui.end");
			Assert.Equal(new[] { "KeyAnswer: Bubbles, Cooking, 3" }, _nav.Take());
			// Line review always has all three.
			Assert.Equal("Bubbles, Cooking, 3", _nav.Nav.FocusedText());
		}

		[Fact]
		public void AHeaderRowIsLandedOnAndIsNotCountedAmongTheRows() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "5" } };
			var sort = SheetSort.None;
			_nav = new NavKit { Verbose = true };
			_nav.Open(new TestScreen {
				Content = b => Jobs(b, dupes, header: sheet => sheet.HeaderRow(GraphNodes.Text(() => "Name"),
					GraphSheet.SortHeader(() => "Digging", () => sort, () => sort = GraphSheet.NextSort(sort)))),
			});
			Assert.Equal(new[] { "ScreenChange: Priorities, table, Name, column 1 of 4" }, _nav.Take());
			_nav.Press("ui.right");
			Assert.Equal(new[] { "KeyAnswer: Digging, sort button, column 2 of 4" }, _nav.Take());
			_nav.Press("ui.activate");
			_nav.Press("ui.activate");
			_nav.Press("ui.activate");
			Assert.Equal(new[] { "KeyAnswer: Digging, sorted high to low", "KeyAnswer: Digging, sorted low to high", "KeyAnswer: Digging, sort cleared" }, _nav.Take());
			_nav.Press("ui.down"); // the same column: only the row is new
			Assert.Equal(new[] { "KeyAnswer: Ada, 5, row 1 of 1" }, _nav.Take());
		}

		[Fact]
		public void ATableSearchedAcrossFindsTheColumnsOfTheFocusedRow() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "5" }, new Dupe { Name = "Farah", Job = "9" } };
			_nav = new NavKit(new TestScreen { Content = b => Jobs(b, dupes, searchColumns: true) });
			_nav.Press("ui.down");
			_nav.Take();
			_nav.Type("f"); // Farming, in Farah's row: the row does not change
			Assert.Equal(new[] { "KeyAnswer: Farming, 7" }, _nav.Take());
			_nav.Press("ui.back");
			_nav.Take();
			_nav.Type("c");
			_nav.Type("o"); // the same cell again: read as it was the first time
			Assert.Equal(new[] { "KeyAnswer: Cooking, 3", "KeyAnswer: Cooking, 3" }, _nav.Take());
		}

		[Fact]
		public void AScreenCanFocusARowByItsObjectKeepingTheColumn() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "5" }, new Dupe { Name = "Bubbles", Job = "9" }, new Dupe { Name = "Camille", Job = "2" } };
			_nav = new NavKit(new TestScreen { Content = b => Jobs(b, dupes) });
			_nav.Press("ui.right");
			_nav.Press("ui.right");
			_nav.Take();
			Navigation.FocusRow(dupes[2], byKey: true); // the column focus is in
			_nav.Tick();
			Assert.Equal(new[] { "KeyAnswer: Camille, 3" }, _nav.Take());
			Navigation.FocusRow(dupes[0], column: 1);
			_nav.Tick();
			Assert.Equal(new[] { "LiveChange: Ada, Digging, 5" }, _nav.Take());
			// A row that is not there leaves focus where it is.
			Navigation.FocusRow(new Dupe { Name = "Nobody" });
			_nav.Tick();
			Assert.Empty(_nav.Take());
		}

		[Fact]
		public void ATableCanStartOnARowsCell() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "5" }, new Dupe { Name = "Bubbles", Job = "9" } };
			_nav = new NavKit(new TestScreen {
				Content = b => {
					Jobs(b, dupes);
					b.SetStart(GraphSheet.CellId("jobs", dupes[1], 2));
				},
			});
			Assert.Equal(new[] { "ScreenChange: Priorities, Bubbles, Cooking, 3" }, _nav.Take());
		}

		[Fact]
		public void AKeyThatChangesWhatTheLineIsAboutReadsItAgainInFull() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "5" } };
			_nav = new NavKit(new TestScreen { Content = b => Jobs(b, dupes) });
			_nav.Press("ui.right");
			_nav.Take();
			dupes[0].Job = "8";
			Assert.True(Navigation.ReadFocused("Terra"));
			Assert.Equal(new[] { "KeyAnswer: Terra, Ada, Digging, 8" }, _nav.Take());
			_nav.Tick(0.6f);
			Assert.Empty(_nav.Take()); // the change was just read
		}

		[Fact]
		public void EnterOnACellGivesThePrimarysAnswerWithItsAction() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "Dig" } };
			int pressed = 0;
			_nav = new NavKit(new TestScreen {
				Content = b => {
					var sheet = new GraphSheet(b, "dupes");
					sheet.Region("Duplicants", new[] { "Job", "Note" });
					foreach (var dupe in dupes) {
						var d = dupe;
						var name = GraphNodes.Text(() => d.Name);
						name.OnActivate = () => pressed++;
						name.StateText = () => "focused";
						// A cell with an Enter of its own keeps its own answer.
						var own = GraphNodes.Button(() => "Note", () => { });
						own.StateText = () => "noted";
						sheet.Row(name, d, new[] { GraphNodes.Text(() => d.Job), own });
					}
					sheet.Finish();
				},
			});
			_nav.Press("ui.right");
			_nav.Take();
			_nav.Press("ui.activate");
			Assert.Equal(1, pressed);
			Assert.Equal(new[] { "KeyAnswer: focused" }, _nav.Take());
			_nav.Press("ui.right");
			_nav.Take();
			_nav.Press("ui.activate");
			Assert.Equal(1, pressed);
			Assert.Equal(new[] { "KeyAnswer: noted" }, _nav.Take());
		}

		[Fact]
		public void AColumnOfNamesSaysItsSortInLetters() {
			var sort = SheetSort.Ascending;
			var header = GraphSheet.SortHeader(() => "Name", () => sort, () => { }, alphabetical: true);
			Assert.Equal("Name, sorted A to Z", header.StateText());
			sort = SheetSort.Descending;
			Assert.Equal("Name, sorted Z to A", header.StateText());
			sort = SheetSort.None;
			Assert.Equal("Name, sort cleared", header.StateText());
		}

		[Fact]
		public void ATableSearchedByRowsKeepsTheColumn() {
			var dupes = new List<Dupe> { new Dupe { Name = "Ada", Job = "5" }, new Dupe { Name = "Farah", Job = "9" } };
			_nav = new NavKit(new TestScreen { Content = b => Jobs(b, dupes) });
			_nav.Press("ui.right");
			_nav.Take();
			_nav.Type("f");
			Assert.Equal(new[] { "KeyAnswer: Farah, 9" }, _nav.Take());
		}
	}
}
