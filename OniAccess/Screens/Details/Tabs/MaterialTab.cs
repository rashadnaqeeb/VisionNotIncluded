using System;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The Material tab: the game's <c>DetailsScreenMaterialPanel</c>, shown for
	/// a building that can be rebuilt from another material. It reads what the
	/// building is made of, and gives the reconstruct order: the button that
	/// opens the material list, then the materials and the order button.
	///
	/// The game sets the panel's target each time the tab is shown, so the
	/// panel is always about the selected building while the tab shows.
	/// </summary>
	internal sealed class MaterialTab: SideTab {
		protected override DetailsScreen.SidescreenTabTypes Type => DetailsScreen.SidescreenTabTypes.Material;

		public override string Name => global::STRINGS.UI.DETAILTABS.MATERIAL.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) {
			// Found as DetailsScreen.RefreshSideScreenTabs finds it.
			var panel = GameTab(view).bodyInstance.GetComponentInChildren<DetailsScreenMaterialPanel>();
			CurrentMaterial(w, panel);
			ChangeMaterial(w, panel);
		}

		// The material's name and mass, its description, and what a building made of it gains.
		private void CurrentMaterial(TabWriter w, DetailsScreenMaterialPanel panel) {
			w.Section(DetailsIds.For(panel, "current"), () => Name);
			Text(w, panel.currentMaterialLabel);
			Text(w, panel.currentMaterialDescription);

			// The game hides the descriptors of a material that changes nothing.
			var descriptors = panel.descriptorPanel;
			if (!descriptors.gameObject.activeInHierarchy) return;
			string header = global::STRINGS.ELEMENTS.MATERIAL_MODIFIERS.EFFECTS_HEADER;
			foreach (var label in descriptors.labels) {
				if (!label.gameObject.activeSelf) continue;
				// The line that only introduces the ones after it.
				if (label.descriptor.text == header) continue;
				w.Line(DetailsIds.For(label.gameObject), ControlNodes.Line(label));
			}
		}

		// The game shows either the button that opens the material list, or the
		// list with the order button under it.
		private static void ChangeMaterial(TabWriter w, DetailsScreenMaterialPanel panel) {
			w.Section(DetailsIds.For(panel, "change"), () => global::STRINGS.UI.DETAILTABS.MATERIAL.BUTTON_CHANGE_MATERIAL);
			var selection = panel.materialSelectionPanel;
			if (!selection.gameObject.activeInHierarchy) {
				// Disabled for a building whose research is not done; its tooltip names the research.
				var open = panel.openChangeMaterialPanelButton;
				if (Press.Shown(open)) w.Line(ControlNodes.Id(open), OpenButton(open, selection));
				return;
			}
			Materials(w, selection);
			var order = panel.orderChangeMaterialButton;
			if (Press.Shown(order)) w.Line(ControlNodes.Id(order), OrderButton(order));
		}

		// The button that opens the material list goes away as the list appears:
		// focus goes to the list's first material, not to whatever line is left.
		private static NodeVtable OpenButton(KButton open, MaterialSelectionPanel selection) {
			var node = ControlNodes.Button(open);
			var press = node.OnActivate;
			node.OnActivate = () => {
				press();
				if (!selection.gameObject.activeInHierarchy) return; // the game refused
				var shown = ShownMaterials(selection.materialSelectors[0]);
				if (shown.Count > 0) Navigation.FocusNode(MaterialId(shown[0]));
			};
			return node;
		}

		// The button that orders the rebuild, or cancels the order: the game
		// writes which into its label when it is pressed, so the new label is
		// the answer to the press.
		private static NodeVtable OrderButton(KButton button) {
			var node = ControlNodes.Button(button);
			var refusal = node.StateText;
			node.StateText = () => refusal() ?? Spoken.Texts(button);
			return node;
		}

		private static void Text(TabWriter w, LocText text) {
			if (!Press.Shown(text) || Spoken.IsBlank(Spoken.Text(text))) return;
			w.Line(DetailsIds.For(text.gameObject), ControlNodes.Line(text));
		}

		// ---- the game's MaterialSelectionPanel ----
		// Everything this tab reads of that panel is below, to be replaced by the
		// shared reader for it.

		// The materials of the panel's first selector, in the order the game shows
		// them. A reconstruct order takes one material: the first selector's.
		private static void Materials(TabWriter w, MaterialSelectionPanel selection) {
			var selector = selection.materialSelectors[0];
			if (!selector.gameObject.activeInHierarchy) return;

			// Shown when no material can be picked: none discovered, or too little of each.
			var note = selector.OverallDescriptionText;
			if (Press.Shown(note)) w.Line(DetailsIds.For(note.gameObject), ControlNodes.Line(note));

			foreach (var pair in ShownMaterials(selector))
				w.Line(MaterialId(pair), Material(selector, pair.Key, pair.Value));
		}

		// The selector destroys and remakes its toggles; it hides those of
		// materials not yet discovered, and orders the rest by moving them.
		private static List<KeyValuePair<Tag, KToggle>> ShownMaterials(MaterialSelector selector) {
			var shown = new List<KeyValuePair<Tag, KToggle>>();
			foreach (var pair in selector.ElementToggles)
				if (pair.Value.gameObject.activeInHierarchy) shown.Add(pair);
			shown.Sort((a, b) => a.Value.transform.GetSiblingIndex().CompareTo(b.Value.transform.GetSiblingIndex()));
			return shown;
		}

		private static ControlId MaterialId(KeyValuePair<Tag, KToggle> material) =>
			ControlId.Referenced(material.Value.gameObject, ("material", material.Key));

		// "name, mass[, selected][, unavailable]", then the toggle's tooltip (what
		// the material changes). The game takes no click on a material there is
		// too little of: the toggle stays interactable and only its sound refuses.
		private static NodeVtable Material(MaterialSelector selector, Tag tag, KToggle toggle) {
			Func<bool> selected = () => selector.CurrentSelectedElement == tag;
			Func<bool> enough = () => selector.IsEnoughMass(tag);
			var node = ControlNodes.Choice(toggle, selected, label: () => tag.ProperName());
			var parts = new List<NodeAnnouncement>(node.Announcements);
			// Not live: the mass in store changes all the time while a colony works.
			parts.Add(GraphNodes.ValuePart(() => HeldMass(tag), live: false));
			parts.Add(GraphNodes.DisabledPart(enough));
			node.Announcements = parts;
			node.StateText = () => selected() ? (string)STRINGS.ONIACCESS.STATES.SELECTED
				: enough() ? null : GraphNodes.Unavailable();
			return node;
		}

		// What the toggle counts: the mass on the active world and the worlds related to it.
		private static string HeldMass(Tag tag) =>
			GameUtil.GetFormattedMass(ClusterManager.Instance.activeWorld.worldInventory.GetAmount(tag, includeRelatedWorlds: true));
	}
}
