using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// The diagnostics browser (the game's <c>AllDiagnosticsScreen</c>): the game's rows for
	/// the active world, in its order (by name), each a group of its criteria.
	///  - A row says "name, message or opinion, value, pin state".
	///  - Space on a row presses its pin toggle (always, never, alert only; a diagnostic the
	///    tutorial turned off is turned back on first). Space or Enter on a criterion presses
	///    its toggle.
	///  - Opening a row presses its own toggle, which shows its criteria in the game too: the
	///    game's criteria take no click while closed.
	/// Type-ahead searches the diagnostics' names.
	/// </summary>
	public sealed class DiagnosticsScreen: GameScreen<AllDiagnosticsScreen> {
		public static readonly InputCategory Keys = new InputCategory("diagnostics", () => STRINGS.ONIACCESS.HANDLERS.DIAGNOSTICS, inMenus: true);
		private static readonly InputCategory[] Categories = { Keys, InputCategory.UI };
		private const string PinKey = "diagnostics.pin";

		public DiagnosticsScreen(AllDiagnosticsScreen view) : base(view) { }

		public static void RegisterInput() {
			InputManager.Register(PinKey, () => STRINGS.ONIACCESS.DIAGNOSTICS.HELP_TOGGLE_PIN, Keys, () => {
				if (!Navigation.RunKey(PinKey)) Press.Refused();
			}).AddBinding(KeyCode.Space);
		}

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.DIAGNOSTICS;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;
		public override UI.Graph.SearchScope SearchScope => UI.Graph.SearchScope.Roots;

		public override void OnFocus() {
			base.OnFocus();
			// Typed letters are type-ahead's, not the game's search field's.
			View.searchInputField.DeactivateInputField();
		}

		private static int World => ClusterManager.Instance.activeWorldId;

		protected override void Build(GraphBuilder b, AllDiagnosticsScreen view) {
			b.BeginStop("diagnostics");
			// The game's rows that show, in the order it lays them out.
			var rows = new List<KeyValuePair<string, GameObject>>();
			foreach (var kv in view.diagnosticRows)
				if (kv.Value.activeSelf) rows.Add(kv);
			rows.Sort((x, y) => x.Value.transform.GetSiblingIndex().CompareTo(y.Value.transform.GetSiblingIndex()));

			foreach (var kv in rows) {
				string id = kv.Key;
				var diagnostic = ColonyDiagnosticUtility.Instance.GetDiagnostic(id, World);
				if (diagnostic == null) continue; // not on this world; the game hides the row on its next refresh
				var refs = kv.Value.GetComponent<HierarchyReferences>();
				var pin = refs.GetReference<MultiToggle>("PinToggle");
				var subrows = refs.GetReference<MultiToggle>("SubrowToggle");
				var header = GraphNodes.Group(() => Label(diagnostic), searchInside: false)
					.On(PinKey, () => Press.Click(pin), () => PinState(id));
				header.SearchText = () => diagnostic.name;
				header.Target = pin;
				header.OnExpand = () => Press.Click(subrows);
				header.OnCollapse = () => Press.Click(subrows);
				var groupId = ControlId.Referenced(kv.Value, "diagnostic:" + id);
				b.BeginGroup(groupId, header, expanded: view.subrowContainerOpen[id]);
				foreach (var criterion in view.criteriaRows[id]) {
					string criterionId = criterion.Key;
					var toggle = criterion.Value.GetComponent<HierarchyReferences>().GetReference<MultiToggle>("PinToggle");
					System.Func<string> state = () => ColonyDiagnosticUtility.Instance.IsCriteriaEnabled(World, id, criterionId)
						? (string)STRINGS.ONIACCESS.STATES.ENABLED : STRINGS.ONIACCESS.STATES.DISABLED;
					var line = GraphNodes.Switch(() => Spoken.Text(criterion.Value.GetComponent<HierarchyReferences>().GetReference<LocText>("Label")),
						state, () => Press.Click(toggle))
						.On(PinKey, () => Press.Click(toggle), state);
					line.Target = toggle;
					line.ExcludeFromSearch = true;
					b.AddItem(ControlId.Referenced(criterion.Value, "criterion:" + id + ":" + criterionId), line);
				}
				b.EndGroup();
			}
		}

		/// <summary>"name, message or opinion, value, pin state", as the sidebar shows it.</summary>
		private static string Label(ColonyDiagnostic diagnostic) {
			string message = diagnostic.LatestResult.Message;
			string text = diagnostic.name + ", "
				+ (string.IsNullOrWhiteSpace(message) ? DiagnosticOpinion.OpinionWord(diagnostic.LatestResult.opinion) : message);
			string value = DiagnosticText.GetPresentedValue(diagnostic);
			if (!string.IsNullOrEmpty(value)) text += ", " + value;
			return text + ", " + PinState(diagnostic.id);
		}

		private static string PinState(string id) {
			if (ColonyDiagnosticUtility.Instance.IsDiagnosticTutorialDisabled(id)) return STRINGS.ONIACCESS.DIAGNOSTICS.PIN_TUTORIAL_DISABLED;
			switch (ColonyDiagnosticUtility.Instance.diagnosticDisplaySettings[World][id]) {
				case ColonyDiagnosticUtility.DisplaySetting.Always: return STRINGS.ONIACCESS.DIAGNOSTICS.PIN_ALWAYS;
				case ColonyDiagnosticUtility.DisplaySetting.AlertOnly: return STRINGS.ONIACCESS.DIAGNOSTICS.PIN_ALERT_ONLY;
				default: return STRINGS.ONIACCESS.DIAGNOSTICS.PIN_NEVER;
			}
		}
	}
}
