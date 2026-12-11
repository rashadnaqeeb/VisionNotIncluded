using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The rocket module picker (<c>SelectModuleSideScreen</c>), the secondary
	/// screen opened by a rocket module's Add module and Change module and by a
	/// Rocket Platform's Start new rocket. Four parts, each a Tab stop: the
	/// modules, the materials of the chosen module (the game's material panel),
	/// its skins (the game's blueprint panel, while the module has any), and
	/// Build.
	///
	/// A module says its name, "not buildable" with the game's reasons, whether
	/// it is chosen, then its description and the game's tooltip (effect and
	/// what it changes on the rocket). Landing on it clicks its toggle; Enter goes
	/// to its materials. After Build the game selects the new module and opens
	/// the picker again on it: the screen starts afresh in place, on the module
	/// that was chosen.
	/// </summary>
	internal sealed class SelectModuleScreen: SecondaryScreen<SelectModuleSideScreen> {
		public SelectModuleScreen(SelectModuleSideScreen view) : base(view) { }

		// The module the picker adds to or replaces, or the platform it starts a rocket on.
		protected override object Subject(SelectModuleSideScreen view) =>
			view.module != null ? (object)view.module : view.launchPad;

		protected override void Build(GraphBuilder b, SelectModuleSideScreen view) {
			b.BeginStop("modules");
			b.PushContext(STRINGS.ONIACCESS.MODULE_SCREEN.MODULES);
			foreach (var pair in Modules(view)) {
				var id = ControlId.Referenced(pair.Value, ("module", pair.Key.PrefabID));
				b.AddItem(id, Module(view, pair.Key, pair.Value.GetComponent<MultiToggle>()));
				if (pair.Key == view.selectedModuleDef) b.SetStart(id);
			}
			b.PopContext();

			if (view.selectedModuleDef != null) {
				b.BeginStop("materials");
				b.PushContext(STRINGS.ONIACCESS.MODULE_SCREEN.MATERIALS);
				b.MaterialPanel(view.materialSelectionPanel);
				b.PopContext();

				b.BeginStop("skin");
				b.PushContext(STRINGS.ONIACCESS.MODULE_SCREEN.FACADE);
				b.FacadePanel(view.facadeSelectionPanel);
				b.PopContext();
			}

			b.BeginStop("build");
			b.Button(view.buildSelectedModuleButton);
		}

		// The module buttons the game shows (those researched), in its order.
		private static List<KeyValuePair<BuildingDef, GameObject>> Modules(SelectModuleSideScreen view) {
			var shown = new List<KeyValuePair<BuildingDef, GameObject>>();
			foreach (var pair in view.buttons)
				if (pair.Value.activeSelf) shown.Add(pair);
			shown.Sort((x, y) => x.Value.transform.GetSiblingIndex().CompareTo(y.Value.transform.GetSiblingIndex()));
			return shown;
		}

		private static NodeVtable Module(SelectModuleSideScreen view, BuildingDef def, MultiToggle toggle) {
			var name = toggle.GetComponentInChildren<LocText>();
			System.Func<bool> selected = () => def == view.selectedModuleDef;
			var node = ControlNodes.Choice(toggle, selected, () => Spoken.Text(name))
				.SelectsOnLanding(toggle, selected, () => Navigation.FocusStop("materials", byKey: true))
				.WithValue(() => view.moduleBuildableState[def] ? null : NotBuildable(view.GetErrorTooltips(def)));
			// The game's tooltip: the name, the effect, what the module changes on
			// the rocket, and the reasons it cannot be built.
			return node.WithTooltip(() => def.Desc + "\n" + Spoken.Tooltip(toggle));
		}

		private static string NotBuildable(string reasons) => Spoken.IsBlank(reasons)
			? (string)STRINGS.ONIACCESS.BUILD_MENU.NOT_BUILDABLE
			: STRINGS.ONIACCESS.BUILD_MENU.NOT_BUILDABLE + ", " + reasons;

		// The game has no control that closes the picker: a sighted player leaves
		// it open, or selects something else. Stands in for that.
		protected override void Close(SelectModuleSideScreen view) => DetailsScreen.Instance.ClearSecondarySideScreen();
	}
}
