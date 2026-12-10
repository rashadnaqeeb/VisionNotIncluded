using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The Hijacked Headquarters' choice of blueprint (the game's <c>PrinterceptorScreen</c>), in
	/// two parts:
	///  - Catalog: the game's own entries, critters by the creature that hatches and plants by
	///    the plant the seed grows, each group in alphabetical order. Enter presses the entry,
	///    which the game selects, and focus goes to the details.
	///  - Details: the selected entry's name and description, the data banks the next print
	///    costs and the ones stored, and the game's print button, which refuses with its own
	///    sound and says why in its tooltip when the data banks fall short.
	/// </summary>
	public sealed class PrinterceptorChoiceScreen: GameScreen<PrinterceptorScreen> {
		private const string CatalogStop = "catalog";
		private const string DetailsStop = "details";

		public PrinterceptorChoiceScreen(PrinterceptorScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.PRINTERCEPTOR;

		protected override void Build(GraphBuilder b, PrinterceptorScreen view) {
			b.BeginStop(CatalogStop);
			b.PushContext(STRINGS.ONIACCESS.PRINTERCEPTOR.CATALOG_TAB, null);
			var critters = new List<Printable.Entry>();
			var plants = new List<Printable.Entry>();
			foreach (var option in view.optionButtons) {
				var entry = new Printable.Entry(option.Key, option.Value);
				(entry.IsPlant ? plants : critters).Add(entry);
			}
			Group(b, view, "critters", () => STRINGS.UI.CODEX.SUBWORLDS.CRITTERS, critters);
			Group(b, view, "plants", () => STRINGS.UI.CODEX.SUBWORLDS.PLANTS, plants);
			b.PopContext();

			b.BeginStop(DetailsStop);
			b.PushContext(STRINGS.ONIACCESS.PRINTERCEPTOR.DETAILS_TAB, null);
			b.Line(view.selectedTitleText);
			b.Line(view.selectedEffectsText);
			b.Line("cost", () => string.Format(STRINGS.UI.PRINTERCEPTORSCREEN.DATABANKS_COST, Printable.Cost(view)));
			b.Line("wallet", () => string.Format(STRINGS.UI.PRINTERCEPTORSCREEN.DATABANKS_AVAILABLE, Printable.Wallet(view)));
			b.Button(view.printButton);
			b.PopContext();
		}

		private static void Group(GraphBuilder b, PrinterceptorScreen view, string key, System.Func<string> name, List<Printable.Entry> entries) {
			if (entries.Count == 0) return;
			Printable.SortByName(entries);
			b.BeginGroup(ControlId.Structural(key), GraphNodes.Group(name));
			foreach (var entry in entries) {
				var toggle = entry.Toggle;
				var node = GraphNodes.Button(() => entry.Name, () => Choose(view, toggle));
				node.Target = toggle;
				b.AddItem(ControlId.Referenced(toggle, "printable:" + entry.Tag.Name), node);
			}
			b.EndGroup();
		}

		// The entry's own toggle: the game's PrinterceptorScreen.SelectEntity fills the details and
		// sets whether the print button takes a click. Focus goes to the entry's name there.
		private static void Choose(PrinterceptorScreen view, MultiToggle toggle) {
			Press.Click(toggle);
			Navigation.FocusNode(ControlNodes.Id(view.selectedTitleText), byKey: true);
		}
	}
}
