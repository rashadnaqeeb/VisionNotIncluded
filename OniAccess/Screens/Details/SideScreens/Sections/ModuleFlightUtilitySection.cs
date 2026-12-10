using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using FLIGHT = STRINGS.UI.UISIDESCREENS.MODULEFLIGHTUTILITYSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ModuleFlightUtilitySideScreen</c> (a rocket in flight with a Rover's
	/// Module, Trailblazer Module or Orbital Cargo Module, Spaced Out): one group
	/// per module, named by the module, with duplicate names numbered. In each:
	/// the deploy button, the repeat toggle for a module that can repeat, Select
	/// target and Clear target for a module that targets, and the duplicant
	/// choice for a module that takes one.
	///
	/// The game destroys and makes the panels whenever the rocket moves to
	/// another hex, so a module's lines take their identity from the module.
	/// It writes a panel's texts only then, so the texts are read from the
	/// module.
	/// </summary>
	internal sealed class ModuleFlightUtilitySection: SideScreenSection<ModuleFlightUtilitySideScreen> {
		protected override void Build(GraphBuilder b, ModuleFlightUtilitySideScreen screen, GameObject target) {
			foreach (var kv in screen.modulePanels) {
				var module = kv.Key;
				var panel = kv.Value;
				if (!Press.Shown(panel)) continue;
				var go = module.master.gameObject;
				var header = GraphNodes.Group(() => NameOf(screen, module));
				header.Target = panel;
				b.BeginGroup(ControlId.ForObject(go), header);

				var deploy = panel.GetReference<KButton>("button");
				if (Press.Shown(deploy))
					b.AddItem(ControlId.Referenced(deploy, (go, "deploy")),
						ControlNodes.Button(deploy, label: () => module.GetButtonText)
							.WithTooltip(() => Spoken.CleanTooltip(module.GetButtonToolip)));

				var repeat = panel.GetReference<KButton>("repeatButton");
				if (module.CanAutoDeploy && Press.Shown(repeat))
					b.AddItem(ControlId.Referenced(repeat, (go, "repeat")),
						ControlNodes.Toggle(repeat, () => module.AutoDeploy, label: () => (string)FLIGHT.REPEAT_BUTTON_TOOLTIP));

				if (module.CanTargetClusterGridEntities && Press.Shown(panel.GetReference<RectTransform>("targetButtons")))
					TargetButtons(b, panel, module, go);

				var dropDown = panel.GetReference<DropDown>("dropDown");
				if (module.ChooseDuplicant)
					// With nobody chosen the game shows its label's own words there.
					b.DropDown(dropDown, () => (string)FLIGHT.SELECT_DUPLICANT, id: ControlId.Referenced(dropDown, (go, "duplicant")),
						value: () => module.ChosenDuplicant == null ? null : Spoken.Text(dropDown.selectedLabel));

				b.EndGroup();
			}
		}

		// The game writes the chosen target's name on the select button, but only
		// when it builds the panel; the target is read from the module.
		private static void TargetButtons(GraphBuilder b, HierarchyReferences panel, IEmptyableCargo module, GameObject go) {
			var selector = go.GetComponent<EntityClusterDestinationSelector>();
			var select = panel.GetReference<KButton>("selectTargetButton");
			if (Press.Shown(select))
				b.AddItem(ControlId.Referenced(select, (go, "select target")),
					ControlNodes.Button(select, label: () => {
						var chosen = selector.GetClusterEntityTarget();
						return chosen != null ? chosen.GetProperName() : (string)FLIGHT.SELECT_TARGET_BUTTON;
					}));
			var clear = panel.GetReference<KButton>("clearTargetButton");
			if (selector.GetClusterEntityTarget() != null && Press.Shown(clear))
				b.AddItem(ControlId.Referenced(clear, (go, "clear target")),
					ControlNodes.Button(clear, label: () => (string)FLIGHT.CLEAR_TARGET_BUTTON_TOOLTIP));
		}

		// The module's name, numbered among the modules of the same name.
		private static string NameOf(ModuleFlightUtilitySideScreen screen, IEmptyableCargo module) {
			var names = new List<string>();
			int at = -1;
			foreach (var other in screen.modulePanels.Keys) {
				if (other == module) at = names.Count;
				names.Add(other.master.gameObject.GetProperName());
			}
			return NumberedNames(names, STRINGS.ONIACCESS.SPACE_SIDESCREENS.NUMBERED_NAME)[at];
		}

		/// <summary>
		/// The names as given, except that a name shared by several is numbered
		/// in order, from 1, with <paramref name="format"/> ({0} the name, {1}
		/// the number): "Rover's Module 1", "Rover's Module 2".
		/// </summary>
		internal static string[] NumberedNames(IReadOnlyList<string> names, string format) {
			var counts = new Dictionary<string, int>();
			foreach (var name in names)
				counts[name] = counts.TryGetValue(name, out int n) ? n + 1 : 1;
			var seen = new Dictionary<string, int>();
			var result = new string[names.Count];
			for (int i = 0; i < names.Count; i++) {
				string name = names[i];
				if (counts[name] == 1) {
					result[i] = name;
					continue;
				}
				int number = seen.TryGetValue(name, out int s) ? s + 1 : 1;
				seen[name] = number;
				result[i] = string.Format(format, name, number);
			}
			return result;
		}
	}
}
