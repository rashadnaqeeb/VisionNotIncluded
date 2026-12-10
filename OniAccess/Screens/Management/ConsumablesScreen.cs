using System.Collections.Generic;
using Klei.AI;
using OniAccess.Input;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// The consumables table (<c>ConsumablesTableScreen</c>): a row per duplicant, then the
	/// default row for new duplicants; a column for morale, then one per consumable the game
	/// shows (its own columns, in its own order, only those it has revealed).
	///
	/// Enter on a cell presses the game's check box. Enter on a consumable's header presses the
	/// header's check box, which sets the default row and then every duplicant, a row per frame.
	/// A diet the duplicant cannot eat, and a duplicant in storage, are not pressed: the cell
	/// is read again.
	/// </summary>
	public sealed class ConsumablesScreen: DupeTableScreen<ConsumablesTableScreen> {
		private static readonly InputCategory[] Categories = { DupeTables.Keys, InputCategory.UI };
		private const string Stop = "consumables";

		public ConsumablesScreen(ConsumablesTableScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.CONSUMABLES_SCREEN.HANDLER_NAME;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override object InitialFocusStop => Stop;

		// The game's consumable columns it shows now, in its order.
		private static List<ConsumableInfoTableColumn> Consumables(ConsumablesTableScreen view) {
			var list = new List<ConsumableInfoTableColumn>();
			foreach (var column in view.columns.Values)
				if (column is ConsumableInfoTableColumn consumable && consumable.isRevealed) list.Add(consumable);
			return list;
		}

		protected override void Build(GraphBuilder b, ConsumablesTableScreen view) {
			if (view.header_row == null || view.default_row == null) return; // the game fills the table on its first update
			ChooseFilter();
			var consumables = Consumables(view);
			var morale = view.columns["QOLExpectations"];
			var names = new string[consumables.Count + 1];
			names[0] = STRINGS.UI.VITALSSCREEN.QUALITYOFLIFE_EXPECTATIONS;
			for (int i = 0; i < consumables.Count; i++) names[i + 1] = consumables[i].consumable_info.ConsumableName;

			b.BeginStop(Stop);
			var sheet = new GraphSheet(b, "consumables") { SearchColumns = true };

			sheet.Region(null, names);
			var header = view.header_row.GetComponent<TableRow>();
			var headers = new NodeVtable[consumables.Count + 1];
			headers[0] = GraphSheet.SortHeader(() => STRINGS.UI.VITALSSCREEN.QUALITYOFLIFE_EXPECTATIONS,
				// The game's comparison puts the lowest expectation first.
				() => DupeTables.SortOf(view, morale, firstIsDescending: false),
				() => Press.Click(morale.column_sort_toggle));
			headers[0].Target = morale.column_sort_toggle;
			for (int i = 0; i < consumables.Count; i++) headers[i + 1] = HeaderCell(view, header, consumables[i]);
			sheet.HeaderRow(DupeTables.NameHeader(view), headers);

			var worlds = DupeTables.Rows(view);
			var landing = DupeTables.Landing(worlds, Filter);
			foreach (var world in worlds) {
				if (!Shows(world.World)) continue;
				sheet.Region(WorldHeadings ? DupeTables.WorldName(world.World) : null, names);
				foreach (var row in world.Rows) {
					var primary = GraphNodes.Text(() => row.Identity.GetProperName());
					primary.Target = row.Row.GetWidget(view.columns["Names"]);
					var cells = new NodeVtable[consumables.Count + 1];
					cells[0] = Text(() => row.Live != null ? MoraleOf(row.Live) : DupeTables.NotAvailable(row.Stored));
					// The first column, as today.
					if (ReferenceEquals(row.Identity, landing)) cells[0].LandHere = () => true;
					for (int i = 0; i < consumables.Count; i++) cells[i + 1] = DupeCell(row, consumables[i]);
					sheet.Row(primary, row.Identity, cells);
				}
			}

			var defaults = view.default_row.GetComponent<TableRow>();
			sheet.Region(null, names);
			var defaultCells = new NodeVtable[consumables.Count + 1];
			defaultCells[0] = Text(() => "");
			for (int i = 0; i < consumables.Count; i++) defaultCells[i + 1] = DefaultCell(defaults, consumables[i]);
			sheet.Row(GraphNodes.Text(() => STRINGS.UI.JOBSCREEN_DEFAULT), defaults, defaultCells);
			sheet.Finish();
		}

		private static NodeVtable Text(System.Func<string> value) => new NodeVtable {
			ControlType = ControlTypes.Text,
			Announcements = new[] { GraphNodes.ValuePart(value) },
		};

		private static string MoraleOf(MinionIdentity mi) => Db.Get().Attributes.QualityOfLife.Lookup(mi).GetFormattedValue();

		// ---- the header ----

		private static NodeVtable HeaderCell(ConsumablesTableScreen view, TableRow header, ConsumableInfoTableColumn column) {
			var widget = header.GetWidget(column);
			var toggle = (MultiToggle)widget.GetComponent<HierarchyReferences>().GetReference("Toggle");
			var info = column.consumable_info;
			string answer = null;
			var node = new NodeVtable {
				ControlType = ControlTypes.Text,
				Announcements = new[] {
					GraphNodes.LabelPart(() => info.ConsumableName),
					// Not live: after a press the game sets the rows one per frame, and the state
					// would be read again as each row changes.
					GraphNodes.ValuePart(() => ColumnState(info), live: false),
				},
				SearchText = () => info.ConsumableName,
				Target = toggle,
				OnActivate = () => {
					// The game's header turns everything off when it is all on, else everything on.
					bool allOn = view.get_value_consumable_info(null, widget) == TableScreen.ResultValues.True;
					Press.Click(toggle);
					answer = allOn ? STRINGS.ONIACCESS.CONSUMABLES_SCREEN.ALL_FORBIDDEN : STRINGS.ONIACCESS.CONSUMABLES_SCREEN.ALL_PERMITTED;
				},
			};
			node.StateText = () => answer;
			return node;
		}

		/// <summary>Whether every duplicant may have this, none may, or some; "restricted" when
		/// no duplicant can eat it at all.</summary>
		private static string ColumnState(IConsumableUIItem info) {
			bool permitted = false, forbidden = false;
			foreach (var mi in Components.LiveMinionIdentities.Items) {
				var consumer = mi.GetComponent<ConsumableConsumer>();
				if (consumer.IsDietRestricted(info.ConsumableId)) continue;
				if (consumer.IsPermitted(info.ConsumableId)) permitted = true;
				else forbidden = true;
			}
			if (permitted && forbidden) return STRINGS.ONIACCESS.CONSUMABLES_SCREEN.MIXED;
			if (permitted) return STRINGS.ONIACCESS.CONSUMABLES_SCREEN.ALL_PERMITTED;
			if (forbidden) return STRINGS.ONIACCESS.CONSUMABLES_SCREEN.ALL_FORBIDDEN;
			return STRINGS.ONIACCESS.CONSUMABLES_SCREEN.RESTRICTED;
		}

		// ---- the cells ----

		private static NodeVtable DupeCell(DupeTables.DupeRow row, ConsumableInfoTableColumn column) {
			var info = column.consumable_info;
			var toggle = row.Row.GetWidget(column).GetComponent<MultiToggle>();
			var node = Text(() => row.Live != null ? Value(row.Live, info) : DupeTables.NotAvailable(row.Stored));
			node.Target = toggle;
			node.OnActivate = () => {
				// Storage and a diet the duplicant cannot eat are not the check box's to change.
				if (row.Live == null || row.Live.GetComponent<ConsumableConsumer>().IsDietRestricted(info.ConsumableId)) return;
				Press.Click(toggle);
			};
			node.StateText = () => row.Live != null ? Value(row.Live, info) : DupeTables.NotAvailable(row.Stored);
			return node;
		}

		private static NodeVtable DefaultCell(TableRow defaults, ConsumableInfoTableColumn column) {
			var info = column.consumable_info;
			var toggle = defaults.GetWidget(column).GetComponent<MultiToggle>();
			System.Func<string> value = () => ConsumerManager.instance.DefaultForbiddenTagsList.Contains(info.ConsumableId.ToTag())
				? (string)STRINGS.ONIACCESS.CONSUMABLES_SCREEN.FORBIDDEN
				: (string)STRINGS.ONIACCESS.CONSUMABLES_SCREEN.PERMITTED;
			var node = Text(value);
			node.Target = toggle;
			node.OnActivate = () => Press.Click(toggle);
			node.StateText = value;
			return node;
		}

		/// <summary>A duplicant's cell: permitted or forbidden, and for a food its quality, the
		/// morale it gives this duplicant, and its description. A diet the duplicant cannot eat
		/// is the game's reason.</summary>
		private static string Value(MinionIdentity mi, IConsumableUIItem info) {
			var consumer = mi.GetComponent<ConsumableConsumer>();
			string id = info.ConsumableId;
			if (consumer.IsDietRestricted(id))
				return string.Format(STRINGS.ONIACCESS.CONSUMABLES_SCREEN.DIET_RESTRICTED,
					string.Format(STRINGS.UI.CONSUMABLESSCREEN.FOOD_CANT_CONSUME, mi.GetProperName(), info.ConsumableName));
			string state = consumer.IsPermitted(id)
				? (string)STRINGS.ONIACCESS.CONSUMABLES_SCREEN.PERMITTED
				: (string)STRINGS.ONIACCESS.CONSUMABLES_SCREEN.FORBIDDEN;
			if (!(info is EdiblesManager.FoodInfo food)) return state;
			// The morale a food gives: its quality moved by the duplicant's food expectation, as
			// Edible works out the effect when it is eaten.
			int quality = food.Quality + UnityEngine.Mathf.RoundToInt(mi.GetAttributes().Get(Db.Get().Attributes.FoodExpectation).GetTotalValue());
			int morale = 0;
			foreach (var modifier in Db.Get().effects.Get(Edible.GetEffectForFoodQuality(quality)).SelfModifiers)
				if (modifier.AttributeId == Db.Get().Attributes.QualityOfLife.Id) morale += UnityEngine.Mathf.RoundToInt(modifier.Value);
			string result = state + ", " + GameUtil.GetFormattedFoodQuality(food.Quality) + ", "
				+ string.Format(STRINGS.ONIACCESS.CONSUMABLES_SCREEN.MORALE, GameUtil.AddPositiveSign(morale.ToString(), morale > 0));
			if (!string.IsNullOrEmpty(food.Description)) result += ". " + food.Description;
			return result;
		}
	}
}
