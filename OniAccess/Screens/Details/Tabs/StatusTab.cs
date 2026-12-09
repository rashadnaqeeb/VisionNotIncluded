using System.Collections.Generic;
using System.Text;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The Status tab: the game's <c>SimpleInfoScreen</c>. Each of its panels
	/// the game is showing is a section, in the order the game shows them:
	/// the launch checklists, status items, starmap point of interest, hex cell
	/// contents, rocket, condition, egg and song chances, description,
	/// requirements, effects, the asteroid's panels, contents, stress and
	/// things being moved.
	///
	/// Most panels are read row by row (<see cref="StatusPanelRows"/>). Read
	/// from the game's data, because the panel does not hold what is needed:
	/// - the launch checklists, from the conditions themselves: the game
	///   destroys and remakes their rows every second, and a row shows a
	///   warning and a failure alike but for its colour;
	/// - the hex cell contents, from the inventory, largest first: the game
	///   leaves its rows in the order they were first made;
	/// - the biomes, from the world's list: the panel's label cuts a long
	///   description short.
	/// </summary>
	internal sealed class StatusTab: MainTab {
		protected override string GameId => "SIMPLEINFO";

		public override string Name => global::STRINGS.UI.DETAILTABS.SIMPLEINFO.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) {
			var panel = Panel<SimpleInfoScreen>(view);
			ProcessConditions(w, panel, target);
			StatusItems(w, panel);
			StatusPanelRows.Panel(w, panel.spacePOIPanel);
			HexCellInventory(w, panel, target);
			StatusPanelRows.Panel(w, panel.rocketStatusContainer);
			Vitals(w, panel.vitalsPanel);
			StatusPanelRows.Panel(w, panel.fertilityPanel);
			StatusPanelRows.Panel(w, panel.mooFertilityPanel);
			StatusPanelRows.Panel(w, panel.infoPanel);
			Descriptors(w, panel.requirementsPanel, panel.requirementContent);
			Descriptors(w, panel.effectsPanel, panel.effectsContent);
			StatusPanelRows.Panel(w, panel.worldMeteorShowersPanel);
			StatusPanelRows.Panel(w, panel.worldElementsPanel);
			StatusPanelRows.Panel(w, panel.worldGeysersPanel);
			WorldTraits(w, panel);
			Biomes(w, panel, target);
			StatusPanelRows.Panel(w, panel.worldLifePanel);
			StatusPanelRows.Panel(w, panel.StoragePanel);
			StatusPanelRows.Panel(w, panel.stressPanel);
			StatusPanelRows.Panel(w, panel.movePanel);
		}

		// ---- launch checklists ----

		private static readonly ProcessCondition.ProcessConditionType[] EveryCondition = {
			ProcessCondition.ProcessConditionType.All,
		};

		private static readonly ProcessCondition.ProcessConditionType[] RocketChecklists = {
			ProcessCondition.ProcessConditionType.RocketPrep,
			ProcessCondition.ProcessConditionType.RocketStorage,
			ProcessCondition.ProcessConditionType.RocketBoard,
		};

		private static readonly ProcessCondition.ProcessConditionType[] ClusterRocketChecklists = {
			ProcessCondition.ProcessConditionType.RocketFlight,
			ProcessCondition.ProcessConditionType.RocketPrep,
			ProcessCondition.ProcessConditionType.RocketStorage,
			ProcessCondition.ProcessConditionType.RocketBoard,
		};

		// The checklists the game shows for a thing, chosen as
		// SimpleInfoScreen.RefreshProcessConditionsPanel chooses them.
		private static ProcessCondition.ProcessConditionType[] ChecklistsOf(GameObject target) {
			if (!DlcManager.FeatureClusterSpaceEnabled())
				return target.GetComponent<LaunchableRocket>() != null ? RocketChecklists : EveryCondition;
			return target.GetComponent<LaunchPad>() != null || target.GetComponent<RocketProcessConditionDisplayTarget>() != null
				? ClusterRocketChecklists : EveryCondition;
		}

		/// <summary>
		/// One section per checklist, each condition as its message and its
		/// state: ready, warning or not ready. The conditions shown are chosen
		/// as SimpleInfoScreen.RefreshProcessConditionsForType chooses them: the
		/// ones the game marks for the interface, one per kind of condition.
		/// A checklist's header carries the game's tooltip for it, which a
		/// section declared through the writer cannot, so each is declared as a
		/// group on the top level.
		/// </summary>
		private static void ProcessConditions(TabWriter w, SimpleInfoScreen panel, GameObject target) {
			var container = panel.processConditionContainer;
			// The game shows the container for a thing with a set of conditions.
			if (!PanelLines.Shown(container)) return;
			var set = target.GetComponent<IProcessConditionSet>();
			foreach (var type in ChecklistsOf(target)) {
				var all = new List<ProcessCondition>();
				if (set.PopulateConditionSet(type, all) == 0) continue;
				var shown = new List<ProcessCondition>();
				foreach (var condition in all) {
					if (!condition.ShowInUI()) continue;
					var kind = condition.GetType();
					if (kind != typeof(RequireAttachedComponent) && shown.Exists(other => other.GetType() == kind)) continue;
					shown.Add(condition);
				}
				if (shown.Count == 0) continue;

				// The game's own keys for a checklist's name and tooltip.
				string key = "STRINGS.UI.DETAILTABS.PROCESS_CONDITIONS." + type.ToString().ToUpper();
				var checklist = type;
				w.EndSection();
				w.BeginGroup(DetailsIds.For(container, "checklist:" + checklist),
					GraphNodes.Group(() => Strings.Get(key).String)
						.WithTooltip(() => Spoken.CleanTooltip(Strings.Get(key + "_TOOLTIP").String)));
				foreach (var condition in shown) {
					var c = condition;
					w.Line(ControlId.Referenced(c, (c, checklist)), GraphNodes.Text(() => c.GetStatusMessage())
						.WithValue(() => StateOf(c.EvaluateCondition()))
						.WithTooltip(() => Spoken.CleanTooltip(c.GetStatusTooltip())));
				}
				w.EndGroup();
			}
		}

		private static string StateOf(ProcessCondition.Status status) {
			switch (status) {
				case ProcessCondition.Status.Ready: return global::STRINGS.ONIACCESS.STARMAP.CHECK_READY;
				case ProcessCondition.Status.Warning: return global::STRINGS.ONIACCESS.STARMAP.CHECK_WARNING;
				default: return global::STRINGS.ONIACCESS.STARMAP.CHECK_NOT_READY;
			}
		}

		// ---- status items ----

		// An entry the game gave something to do when clicked is a button; the
		// game switches the button of any other entry off.
		private static void StatusItems(TabWriter w, SimpleInfoScreen panel) {
			if (!PanelLines.Begin(w, panel.statusItemPanel)) return;
			// In the order shown: the game moves an entry's widget, not its place in the list.
			var entries = new List<SimpleInfoScreen.StatusItemEntry>(panel.statusItems);
			entries.Sort((a, b) => a.GetIndex().CompareTo(b.GetIndex()));
			foreach (var entry in entries) {
				var text = entry.text;
				var tooltip = entry.toolTip;
				var node = entry.button.enabled
					? ControlNodes.Button(entry.button, label: () => Spoken.Text(text))
					: GraphNodes.Text(() => Spoken.Text(text));
				w.Line(DetailsIds.For(entry.widget), node.WithTooltip(() => Spoken.Tooltip(tooltip)));
			}
		}

		// ---- hex cell contents ----

		// The game's panel shows the same things, name and amount, under the same
		// header, so the panel's own rows are not read as well.
		private static void HexCellInventory(TabWriter w, SimpleInfoScreen panel, GameObject target) {
			// The game shows the panel for a thing with a hex cell inventory.
			if (!PanelLines.Begin(w, panel.spaceHexCellStoragePanel)) return;
			var inventory = target.GetComponent<StarmapHexCellInventory>();
			var items = new List<StarmapHexCellInventory.SerializedItem>(inventory.Items);
			items.Sort((a, b) => b.Mass.CompareTo(a.Mass));
			foreach (var item in items) {
				var stored = item;
				w.Text(ControlId.Referenced(stored, (inventory.GetInstanceID(), stored.ID)), () => StatusPanelRows.Join(
					stored.IsEntity ? stored.ID.ProperName() : ElementLoader.GetElement(stored.ID).name,
					stored.IsEntity ? GameUtil.GetFormattedUnits(stored.Mass) : GameUtil.GetFormattedMass(stored.Mass)));
			}
		}

		// ---- condition ----

		/// <summary>
		/// The condition panel: a duplicant's or critter's amounts and attributes,
		/// or a plant's growing conditions, each "met" or "not met", under the
		/// growth line of the box the game puts them in. The lines are declared
		/// in the order the panel lays them out.
		/// </summary>
		private static void Vitals(TabWriter w, MinionVitalsPanel vitals) {
			if (!PanelLines.Begin(w, vitals)) return;
			var lines = new Dictionary<GameObject, System.Action>();
			foreach (var line in vitals.amountsLines) {
				if (!line.go.activeSelf) continue;
				GameObject go = line.go;
				LocText text = line.locText;
				ToolTip tooltip = line.toolTip;
				lines[go] = () => ValueLine(w, go, text, tooltip);
			}
			foreach (var line in vitals.attributesLines) {
				if (!line.go.activeSelf) continue;
				GameObject go = line.go;
				LocText text = line.locText;
				ToolTip tooltip = line.toolTip;
				lines[go] = () => ValueLine(w, go, text, tooltip);
			}
			foreach (var line in vitals.checkboxLines) {
				if (!line.go.activeSelf) continue;
				GameObject go = line.go;
				LocText text = line.locText;
				lines[go] = () => CheckLine(w, go, text);
			}
			foreach (var box in new[] { vitals.conditionsContainerNormal, vitals.conditionsContainerOptional, vitals.conditionsContainerAdditional }) {
				var container = box;
				lines[container.gameObject] = () => {
					GrowthLine(w, container);
					Walk(container, lines);
				};
			}
			Walk(vitals.transform, lines);
		}

		// Declare the lines under a part of the panel, top to bottom. A line's
		// own children are not looked into.
		private static void Walk(Transform parent, Dictionary<GameObject, System.Action> lines) {
			for (int i = 0; i < parent.childCount; i++) {
				var child = parent.GetChild(i);
				if (!child.gameObject.activeSelf) continue;
				if (lines.TryGetValue(child.gameObject, out var declare)) declare();
				else Walk(child, lines);
			}
		}

		private static void ValueLine(TabWriter w, GameObject go, LocText text, ToolTip tooltip) {
			w.Line(DetailsIds.For(go), GraphNodes.Text(() => Spoken.Text(text))
				.WithTooltip(() => Spoken.Tooltip(tooltip)));
		}

		// A growing condition. The game shows whether it is met as a check mark.
		private static void CheckLine(TabWriter w, GameObject go, LocText text) {
			var check = go.GetComponent<HierarchyReferences>().GetReference("Check").gameObject;
			w.Line(DetailsIds.For(go), GraphNodes.Text(() => Spoken.Text(text))
				.WithValue(() => check.activeSelf
					? (string)global::STRINGS.ONIACCESS.STATES.CONDITION_MET
					: (string)global::STRINGS.ONIACCESS.STATES.CONDITION_NOT_MET)
				.WithTooltip(() => StatusPanelRows.OwnTooltip(go.transform)));
		}

		// The line heading one of the plant condition boxes: how long growth
		// takes in the wild, and with the conditions under it met. The game
		// writes one for two of the three boxes; the third may have none.
		private static void GrowthLine(TabWriter w, Transform container) {
			var references = container.GetComponent<HierarchyReferences>();
			if (references == null || !references.HasReference("Label")) return;
			var label = references.GetReference<LocText>("Label");
			if (Spoken.IsBlank(StatusPanelRows.Shown(label))) return;
			w.Line(DetailsIds.For(label.gameObject), ControlNodes.Line(label)
				.WithTooltip(() => StatusPanelRows.OwnTooltip(label)));
		}

		// ---- requirements and effects ----

		/// <summary>
		/// A panel of descriptor lines. An indented line belongs to the line
		/// before it (a converter's inputs, an effect's amounts), and the run is
		/// one item. The game marks the indentation in the descriptor, not in the
		/// label's text, and writes the label without setting its text property,
		/// so both are read from where the game put them.
		/// </summary>
		private static void Descriptors(TabWriter w, CollapsibleDetailContentPanel wrapper, DescriptorPanel content) {
			// The game hides the content while it has no descriptors.
			if (!content.gameObject.activeSelf || !PanelLines.Begin(w, wrapper)) return;
			var rows = new List<DescriptorLabel>();
			foreach (var label in content.labels)
				if (label.gameObject.activeSelf) rows.Add(label);
			int at = 0;
			while (at < rows.Count) {
				int next = at + 1;
				while (next < rows.Count && Indented(rows[next])) next++;
				var run = rows.GetRange(at, next - at);
				at = next;
				if (run.Count == 1 && Spoken.IsBlank(run[0].descriptor.text)) continue;
				w.Line(DetailsIds.For(run[0].gameObject), GraphNodes.Text(() => RunText(run))
					.WithTooltip(() => RunTooltip(run)));
			}
		}

		// As DescriptorLabel.AppendHangingIndentedText counts it: the
		// descriptor's indent, or four leading spaces in its text. A descriptor
		// may have no text; the game writes such a label empty.
		private static bool Indented(DescriptorLabel label) {
			var descriptor = label.descriptor;
			return descriptor.indent > 0
				|| (descriptor.text != null && descriptor.text.StartsWith("    ", System.StringComparison.Ordinal));
		}

		private static string RunText(List<DescriptorLabel> run) {
			var parts = new string[run.Count];
			for (int i = 0; i < run.Count; i++) parts[i] = Spoken.Text(run[i].locText);
			return IndentFold.Join(parts, 0, parts.Length);
		}

		// Every line of the run has a tooltip of its own.
		private static string RunTooltip(List<DescriptorLabel> run) {
			var sb = new StringBuilder();
			foreach (var label in run) {
				string tooltip = Spoken.Tooltip(label.toolTip);
				if (string.IsNullOrEmpty(tooltip)) continue;
				if (sb.Length > 0) {
					char last = sb[sb.Length - 1];
					if (last != '.' && last != '!' && last != '?') sb.Append('.');
					sb.Append(' ');
				}
				sb.Append(tooltip);
			}
			return sb.Length == 0 ? null : sb.ToString();
		}

		// ---- the asteroid ----

		// The world's traits, then its light and radiation. The game destroys and
		// remakes the last two rows every four seconds, light first, so what
		// stays the same about one of them is its place in the game's list.
		private static void WorldTraits(TabWriter w, SimpleInfoScreen panel) {
			var traits = panel.worldTraitsPanel;
			if (!PanelLines.Begin(w, traits)) return;
			foreach (var row in panel.worldTraitRows)
				if (row.activeSelf) StatusPanelRows.WorldRow(w, row.GetComponent<HierarchyReferences>(), DetailsIds.For(row));
			for (int i = 0; i < panel.surfaceConditionRows.Count; i++) {
				var row = panel.surfaceConditionRows[i];
				StatusPanelRows.WorldRow(w, row.GetComponent<HierarchyReferences>(),
					ControlId.Referenced(row, (traits.GetInstanceID(), "surface", i)));
			}
		}

		// Name and description from the game's strings, by the keys the game
		// itself builds for the panel (SimpleInfoScreen.RefreshWorldPanel).
		private static void Biomes(TabWriter w, SimpleInfoScreen panel, GameObject target) {
			// The game shows the panel for an asteroid whose biomes are known.
			if (!PanelLines.Begin(w, panel.worldBiomesPanel)) return;
			foreach (string biome in target.GetComponent<WorldContainer>().Biomes) {
				var row = panel.biomeRows[biome];
				if (!row.activeSelf) continue;
				string key = "STRINGS.SUBWORLDS." + biome.ToUpper() + ".";
				w.Text(DetailsIds.For(row), () => StatusPanelRows.Join(
					Strings.Get(key + "NAME").String, Strings.Get(key + "DESC").String));
			}
		}
	}
}
