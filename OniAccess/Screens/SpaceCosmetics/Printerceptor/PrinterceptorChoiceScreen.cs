using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The Hijacked Headquarters' choice of blueprint (the game's <c>PrinterceptorScreen</c>), in
	/// two parts:
	///  - Catalog: the game's own entries, critters by the creature that hatches and plants by
	///    the plant the seed grows, each group in alphabetical order. Landing on an entry presses
	///    it, which the game selects. Enter goes to the details.
	///  - Details: the selected entry's name and description, the data banks the next print
	///    costs and the ones stored, and the game's print button, which refuses with its own
	///    sound and says why in its tooltip when the data banks fall short.
	/// Tab on an entry goes to its details too; Escape on the details goes back to the entry,
	/// and Escape on the catalog closes the screen.
	/// </summary>
	public sealed class PrinterceptorChoiceScreen: GameScreen<PrinterceptorScreen> {
		private const string CatalogStop = "catalog";
		private const string DetailsStop = "details";

		private const string TabKey = "printerceptor.next_part";
		public static readonly InputCategory Keys =
			new InputCategory("printerceptor", () => STRINGS.ONIACCESS.HANDLERS.PRINTERCEPTOR, inMenus: true);
		private static readonly InputCategory[] Categories = { Keys, InputCategory.UI };

		public PrinterceptorChoiceScreen(PrinterceptorScreen view) : base(view) { }

		/// <summary>Tab: on an entry, its details, as Enter; elsewhere the other part.
		/// The screen has two parts, so Shift+Tab is the menus' own.</summary>
		public static void RegisterInput() {
			InputManager.Register(TabKey, () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, Keys, () => {
				if (Navigation.RunKey(TabKey)) return;
				Navigation.FocusStop(Equals(Navigation.FocusedStop, CatalogStop) ? DetailsStop : CatalogStop, byKey: true);
			}).AddBinding(UnityEngine.KeyCode.Tab);
		}

		public override IReadOnlyList<InputCategory> InputCategories => Categories;

		public override bool BackGoesToGame => base.BackGoesToGame && !Equals(Navigation.FocusedStop, DetailsStop);

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => Navigation.FocusStop(CatalogStop, byKey: true));
		}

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
			Printable.SortByName(entries, entry => entry.Name);
			b.BeginGroup(ControlId.Structural(key), GraphNodes.Group(name));
			foreach (var entry in entries) {
				var toggle = entry.Toggle;
				var node = GraphNodes.Button(() => entry.Name, null)
					.SelectsOnLanding(toggle, () => toggle.CurrentState == 1, () => ShowDetails(view))
					.On(TabKey, () => ShowDetails(view));
				node.Target = toggle;
				b.AddItem(ControlId.Referenced(toggle, "printable:" + entry.Tag.Name), node);
			}
			b.EndGroup();
		}

		// Focus goes to the selected entry's name in the details. (Landing on the entry pressed
		// its toggle: the game's PrinterceptorScreen.SelectEntity fills the details and sets
		// whether the print button takes a click.)
		private static void ShowDetails(PrinterceptorScreen view) =>
			Navigation.FocusNode(ControlNodes.Id(view.selectedTitleText), byKey: true);
	}
}
