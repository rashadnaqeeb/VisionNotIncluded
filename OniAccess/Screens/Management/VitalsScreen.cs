using System;
using System.Collections.Generic;
using Klei.AI;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// The vitals table (<c>VitalsTableScreen</c>): a row per duplicant, a column per vital
	/// (stress, morale, power banks with the Bionic Booster pack, fullness, health, disease),
	/// read from the game's rows in the game's order. The header cells press the game's sort
	/// toggles. Enter on a row double-clicks the duplicant's name, which selects the
	/// duplicant and moves the camera to it, and the tile cursor follows.
	/// </summary>
	public sealed class VitalsScreen: DupeTableScreen<VitalsTableScreen> {
		private static readonly InputCategory[] Categories = { DupeTables.Keys, InputCategory.UI };
		private const string Stop = "vitals";

		private struct Column {
			public string Key;
			public Func<string> Name;
			public Func<string> Description;
			public Func<MinionIdentity, string> Value;
			// Which way the game's comparison for this column orders the rows before it reverses them.
			public bool FirstIsDescending;
		}

		private static readonly Column[] AllColumns = {
			new Column { Key = "Stress", Name = () => STRINGS.UI.VITALSSCREEN.STRESS,
				Description = () => Db.Get().Amounts.Stress.description, Value = Stress, FirstIsDescending = true },
			new Column { Key = "QOLExpectations", Name = () => STRINGS.UI.VITALSSCREEN.QUALITYOFLIFE_EXPECTATIONS,
				Description = () => Db.Get().Attributes.QualityOfLife.Description, Value = Morale, FirstIsDescending = false },
			new Column { Key = "PowerBanks", Name = () => STRINGS.UI.VITALSSCREEN_POWERBANKS,
				Description = () => Db.Get().Amounts.BionicInternalBattery.description, Value = PowerBanks, FirstIsDescending = true },
			new Column { Key = "Fullness", Name = () => STRINGS.UI.VITALSSCREEN_CALORIES,
				Description = () => STRINGS.ONIACCESS.VITALS_SCREEN.FULLNESS_HEADER, Value = Fullness, FirstIsDescending = true },
			new Column { Key = "Health", Name = () => STRINGS.UI.VITALSSCREEN_HEALTH,
				Description = () => Db.Get().Amounts.HitPoints.description, Value = Health, FirstIsDescending = true },
			new Column { Key = "Immunity", Name = () => STRINGS.UI.VITALSSCREEN_SICKNESS,
				Description = () => STRINGS.ONIACCESS.VITALS_SCREEN.DISEASE_HEADER, Value = Sickness, FirstIsDescending = true },
		};

		public VitalsScreen(VitalsTableScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.VITALS_SCREEN.HANDLER_NAME;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override object InitialFocusStop => Stop;

		// ---- the table ----

		protected override void Build(GraphBuilder b, VitalsTableScreen view) {
			if (view.header_row == null) return; // the game fills the table on its first update
			ChooseFilter();
			// The power banks column is there only with the Bionic Booster pack.
			var columns = new List<Column>();
			foreach (var column in AllColumns)
				if (view.columns.ContainsKey(column.Key)) columns.Add(column);
			var names = new string[columns.Count];
			for (int i = 0; i < columns.Count; i++) names[i] = columns[i].Name();

			b.BeginStop(Stop);
			var sheet = new GraphSheet(b, "vitals") { SearchColumns = true };

			sheet.Region(null, names);
			var headers = new NodeVtable[columns.Count];
			for (int i = 0; i < columns.Count; i++) {
				var column = columns[i];
				var game = view.columns[column.Key];
				var header = GraphSheet.SortHeader(column.Name, () => DupeTables.SortOf(view, game, column.FirstIsDescending),
					() => Press.Click(game.column_sort_toggle))
					.WithTooltip(column.Description);
				header.Target = game.column_sort_toggle;
				headers[i] = header;
			}
			sheet.HeaderRow(DupeTables.NameHeader(view), headers);

			var worlds = DupeTables.Rows(view);
			bool labels = WorldHeadings;
			var landing = DupeTables.Landing(worlds, Filter);
			foreach (var world in worlds) {
				if (!Shows(world.World)) continue;
				sheet.Region(labels ? DupeTables.WorldName(world.World) : null, names);
				foreach (var row in world.Rows) {
					var primary = NameCell(view, row);
					var cells = new NodeVtable[columns.Count];
					for (int i = 0; i < columns.Count; i++) {
						var value = columns[i].Value;
						// Not live: the vitals tick all the time.
						cells[i] = DupeTables.Cell(row.Live != null ? (Func<string>)(() => value(row.Live)) : () => DupeTables.NotAvailable(row.Stored), live: false);
					}
					// The first vital, as today.
					if (ReferenceEquals(row.Identity, landing)) cells[0].LandHere = () => true;
					sheet.Row(primary, row.Identity, cells);
				}
			}
			sheet.Finish();
		}

		// The name: Enter double-clicks the game's name button, which selects the duplicant
		// and moves the camera to it (TableRow.SelectAndFocusMinion), and the tile cursor goes
		// there too. Every cell of the row does the same.
		private static NodeVtable NameCell(VitalsTableScreen view, DupeTables.DupeRow row) {
			var button = row.Row.GetWidget(view.columns["Names"]).GetComponent<KButton>();
			var node = GraphNodes.Text(() => row.Identity.GetProperName());
			node.Target = button;
			if (row.Live == null) return node; // a stored duplicant is nowhere to go
			node.OnActivate = () => {
				DupeTables.DoubleClick(button);
				int from = TileCursor.Cell;
				ReturnPoint.Arm(from);
				TileCursor.JumpTo(Grid.PosToCell(row.Live), MoveCause.FromScreen, MoveSpeech.Silent);
			};
			node.StateText = () => STRINGS.ONIACCESS.VITALS_SCREEN.FOCUSED;
			return node;
		}

		// ---- the values ----

		/// <summary>An amount's change per cycle, then each thing that changes it.</summary>
		private static string Breakdown(AmountInstance amount) {
			var formatter = amount.amount.displayer.Formatter;
			var parts = new List<string> {
				string.Format(STRINGS.ONIACCESS.VITALS_SCREEN.CHANGE,
					formatter.GetFormattedValue(amount.deltaAttribute.GetTotalDisplayValue(), formatter.DeltaTimeSlice)),
			};
			var modifiers = amount.deltaAttribute.Modifiers;
			for (int i = 0; i < modifiers.Count; i++)
				parts.Add(modifiers[i].GetDescription() + ": " + formatter.GetFormattedModifier(modifiers[i]));
			return string.Join(". ", parts.ToArray());
		}

		private static string Stress(MinionIdentity mi) {
			var amount = Db.Get().Amounts.Stress.Lookup(mi);
			return amount.GetValueString() + ". " + Breakdown(amount);
		}

		private static string Morale(MinionIdentity mi) {
			var morale = Db.Get().Attributes.QualityOfLife.Lookup(mi);
			var parts = new List<string> { morale.GetFormattedValue() };
			var modifiers = morale.Modifiers;
			for (int i = 0; i < modifiers.Count; i++) {
				string formatted = modifiers[i].GetFormattedString();
				if (formatted != null) parts.Add(modifiers[i].GetDescription() + ": " + formatted);
			}
			return string.Join(". ", parts.ToArray());
		}

		private static string PowerBanks(MinionIdentity mi) {
			if (!mi.HasTag(GameTags.Minions.Models.Bionic)) return STRINGS.UI.TABLESCREENS.NA;
			var parts = new List<string> { mi.GetAmounts().Get(Db.Get().Amounts.BionicInternalBattery).GetValueString() };
			var battery = mi.GetSMI<BionicBatteryMonitor.Instance>();
			if (battery != null) {
				parts.Add(string.Format(STRINGS.DUPLICANTS.MODIFIERS.BIONIC_WATTS.TOOLTIP.CURRENT_WATTAGE_LABEL,
					GameUtil.GetFormattedWattage(battery.Wattage)));
				foreach (var modifier in battery.Modifiers)
					if (modifier.value != 0f) parts.Add(modifier.name);
			}
			return string.Join(". ", parts.ToArray());
		}

		private static string Fullness(MinionIdentity mi) {
			var amount = Db.Get().Amounts.Calories.Lookup(mi);
			if (amount == null) return STRINGS.UI.TABLESCREENS.NA;
			string result = amount.GetValueString() + ". " + Breakdown(amount);
			var ration = mi.GetSMI<RationMonitor.Instance>();
			if (ration != null)
				result += ". " + string.Format(STRINGS.ONIACCESS.VITALS_SCREEN.EATEN_TODAY,
					GameUtil.GetFormattedCalories(ration.GetRationsAteToday()));
			return result;
		}

		private static string Health(MinionIdentity mi) {
			var amount = Db.Get().Amounts.HitPoints.Lookup(mi);
			return amount.GetValueString() + ". " + Breakdown(amount);
		}

		private static string Sickness(MinionIdentity mi) {
			string detail = SicknessDetail(mi);
			return detail != null ? SicknessLabel(mi) + ". " + detail : SicknessLabel(mi);
		}

		/// <summary>The game's summary line: no disease, one with its time left, or several with
		/// the shortest time left. Radiation sickness counts where radiation is on.</summary>
		private static string SicknessLabel(MinionIdentity mi) {
			var list = new List<KeyValuePair<string, float>>();
			foreach (var sickness in mi.GetComponent<MinionModifiers>().sicknesses.ModifierList)
				list.Add(new KeyValuePair<string, float>(sickness.modifier.Name, sickness.GetInfectedTimeRemaining()));
			if (DlcManager.FeatureRadiationEnabled()) {
				var radiation = mi.GetSMI<RadiationMonitor.Instance>();
				if (radiation != null && radiation.sm.isSick.Get(radiation))
					list.Add(new KeyValuePair<string, float>(RadiationSicknessName(mi), radiation.SicknessSecondsRemaining()));
			}
			if (list.Count == 0) return STRINGS.UI.VITALSSCREEN.NO_SICKNESSES;
			if (list.Count > 1) {
				float shortest = float.MaxValue;
				foreach (var item in list) shortest = Math.Min(shortest, item.Value);
				return string.Format(STRINGS.UI.VITALSSCREEN.MULTIPLE_SICKNESSES, GameUtil.GetFormattedCycles(shortest));
			}
			return string.Format(STRINGS.UI.VITALSSCREEN.SICKNESS_REMAINING, list[0].Key, GameUtil.GetFormattedCycles(list[0].Value));
		}

		// The bionic effects are named as the ordinary ones.
		private static string RadiationSicknessName(MinionIdentity mi) {
			var effects = mi.GetComponent<Effects>();
			if (effects.HasEffect(RadiationMonitor.minorSicknessEffect) || effects.HasEffect(RadiationMonitor.bionic_minorSicknessEffect))
				return Db.Get().effects.Get(RadiationMonitor.minorSicknessEffect).Name;
			if (effects.HasEffect(RadiationMonitor.majorSicknessEffect) || effects.HasEffect(RadiationMonitor.bionic_majorSicknessEffect))
				return Db.Get().effects.Get(RadiationMonitor.majorSicknessEffect).Name;
			if (effects.HasEffect(RadiationMonitor.extremeSicknessEffect) || effects.HasEffect(RadiationMonitor.bionic_extremeSicknessEffect))
				return Db.Get().effects.Get(RadiationMonitor.extremeSicknessEffect).Name;
			return STRINGS.DUPLICANTS.MODIFIERS.RADIATIONEXPOSUREDEADLY.NAME;
		}

		private static string SicknessDetail(MinionIdentity mi) {
			var parts = new List<string>();
			if (DlcManager.FeatureRadiationEnabled()) {
				var radiation = mi.GetSMI<RadiationMonitor.Instance>();
				if (radiation != null && radiation.sm.isSick.Get(radiation)) parts.Add(radiation.GetEffectStatusTooltip());
			}
			var sicknesses = mi.GetComponent<MinionModifiers>().sicknesses;
			if (sicknesses.IsInfected())
				foreach (var item in sicknesses.ModifierList) {
					parts.Add(item.modifier.Name);
					parts.Add(item.GetStatusItem().GetTooltip(item.ExposureInfo));
				}
			return parts.Count == 0 ? null : string.Join(", ", parts.ToArray());
		}
	}
}
