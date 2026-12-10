using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The Blueprints tab: the game's <c>CosmeticsPanel</c>, shown for a
	/// duplicant and for a building that takes blueprints.
	///
	/// One panel serves both, and hides what does not apply:
	/// - A building: the blueprint's name and description, Drywall's Rotate
	///   button, the Copy button, and one choice per blueprint the player owns.
	///   The Printing Pod also has its vistas.
	/// - A duplicant: the outfit's name and items, the Edit and Copy buttons,
	///   the outfit categories, and the outfits of the chosen category.
	///
	/// The game sets the panel's target each time the tab is shown, so the
	/// panel is always about the selected thing while the tab shows.
	/// </summary>
	internal sealed class BlueprintTab: SideTab {
		protected override DetailsScreen.SidescreenTabTypes Type => DetailsScreen.SidescreenTabTypes.Blueprints;

		public override string Name => global::STRINGS.UI.DETAILTABS.COSMETICS.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) {
			// Found as DetailsScreen.RefreshSideScreenTabs finds it.
			var panel = GameTab(view).bodyInstance.GetComponent<HierarchyReferences>().GetReference<CosmeticsPanel>("CosmeticsPanel");
			// The panel's own test for which of its two layouts it shows.
			bool duplicant = target.GetComponent<MinionIdentity>() != null;

			w.Section(DetailsIds.For(panel, "blueprint"), () => Name);
			var name = panel.nameLabel;
			Text(w, name, () => Spoken.Text(name));
			// For a duplicant the game writes the outfit's items where a building's description goes.
			var description = panel.descriptionLabel;
			if (duplicant) Text(w, description, () => ItemList(description));
			else Text(w, description, () => Spoken.Text(description));

			Button(w, panel.editButton);
			Rotate(w, panel.rotateButton, target);
			Button(w, panel.copyButton);

			if (duplicant) {
				Categories(w, panel);
				w.Section(DetailsIds.For(panel.selectionPanel, "outfits"), () => CategoryName(panel.selectedOutfitCategory));
			}
			Facades(w, panel.selectionPanel);
			Vistas(w, panel);
		}

		private static void Text(TabWriter w, LocText label, Func<string> text) {
			if (!Press.Shown(label) || Spoken.IsBlank(text())) return;
			w.Text(DetailsIds.For(label.gameObject), text);
		}

		private static void Button(TabWriter w, KButton button) {
			if (Press.Shown(button)) w.Line(ControlNodes.Id(button), ControlNodes.Button(button));
		}

		// The outfit's items, which the game writes one " - name" line each, as a comma list.
		private static string ItemList(LocText label) {
			var items = new List<string>();
			foreach (string line in Spoken.Text(label).Split('\n')) {
				string item = line.Trim();
				if (item.StartsWith("-", StringComparison.Ordinal)) item = item.Substring(1).Trim();
				if (item.Length > 0) items.Add(item);
			}
			return string.Join(", ", items);
		}

		// Drywall's Rotate button turns the selected wall's pattern, and nothing
		// on the panel shows which way it now faces: the button reads the wall's
		// orientation, and the new one is the answer to a press.
		private static void Rotate(TabWriter w, KButton button, GameObject target) {
			if (!Press.Shown(button)) return;
			var rotatable = target.GetComponent<Rotatable>();
			var def = target.GetComponent<Building>().Def;
			Func<string> orientation = () => BuildingOrientation.GetOrientationName(rotatable.GetOrientation(), def);
			var node = ControlNodes.Button(button, label: () =>
				string.Format(STRINGS.ONIACCESS.DETAILS.BLUEPRINT_ROTATION, ButtonName(button), orientation()));
			var refusal = node.StateText;
			node.StateText = () => refusal() ?? orientation();
			w.Line(ControlNodes.Id(button), node);
		}

		// A button's name as the control nodes take it: the text inside it, or its
		// tooltip when it is only a picture.
		private static string ButtonName(KButton button) {
			string text = Spoken.Texts(button);
			return Spoken.IsBlank(text) ? Spoken.Tooltip(button) : text;
		}

		// ---- a duplicant's outfit categories ----

		// The panel destroys and remakes the category buttons on every refresh,
		// which a press on one of them causes: a line is the category, and says
		// "selected" from the panel's own choice, not from a button that is going.
		private static void Categories(TabWriter w, CosmeticsPanel panel) {
			foreach (var pair in panel.outfitCategories) {
				var type = pair.Key;
				var toggle = pair.Value.GetComponent<MultiToggle>();
				if (!Press.Shown(toggle)) continue;
				w.Line(ControlId.Referenced(pair.Value, ("outfit category", type)),
					ControlNodes.Choice(toggle, () => panel.selectedOutfitCategory == type, label: () => CategoryName(type)));
			}
		}

		// A category's name: the string the game writes on its button
		// (CosmeticsPanel.RefreshOutfitCategories). The button is made anew on
		// every refresh, and its label cannot be read before its first layout.
		private static string CategoryName(ClothingOutfitUtility.OutfitType type) {
			switch (type) {
				case ClothingOutfitUtility.OutfitType.AtmoSuit: return global::STRINGS.UI.UISIDESCREENS.BLUEPRINT_TAB.SUBCATEGORY_ATMOSUIT;
				case ClothingOutfitUtility.OutfitType.JetSuit: return global::STRINGS.UI.UISIDESCREENS.BLUEPRINT_TAB.SUBCATEGORY_JETSUIT;
				default: return global::STRINGS.UI.UISIDESCREENS.BLUEPRINT_TAB.SUBCATEGORY_OUTFIT;
			}
		}

		// ---- blueprints and outfits ----

		// One choice per toggle of the game's picker, in the order the game shows
		// them: the default first. The picker pools its toggles and gives one to
		// another blueprint later, so a line is the blueprint or outfit, not the toggle.
		private static void Facades(TabWriter w, FacadeSelectionPanel selection) {
			var shown = new List<FacadeSelectionPanel.FacadeToggle>();
			foreach (var facade in selection.activeFacadeToggles.Values)
				if (facade.gameObject.activeInHierarchy) shown.Add(facade);
			shown.Sort((a, b) => a.gameObject.transform.GetSiblingIndex().CompareTo(b.gameObject.transform.GetSiblingIndex()));
			foreach (var facade in shown) {
				string id = facade.id;
				var tooltip = facade.gameObject.GetComponent<ToolTip>();
				w.Line(ControlId.Referenced(facade.gameObject, ("facade", id)),
					ControlNodes.Choice(facade.multiToggle, () => selection.SelectedFacade == id, label: () => Title(tooltip))
						.WithTooltip(() => BelowTitle(tooltip)));
			}
		}

		// A blueprint toggle shows only a picture. Its tooltip is the name on the
		// first line and the description under it, so the two are read from the
		// tooltip's own text: once cleaned for speech its line breaks are sentence
		// breaks, and the name can no longer be told from the description.
		private static string Title(ToolTip tooltip) {
			string text = tooltip.GetMultiString(0);
			int end = text.IndexOf('\n');
			return end < 0 ? text : text.Substring(0, end);
		}

		private static string BelowTitle(ToolTip tooltip) {
			string text = tooltip.GetMultiString(0);
			int end = text.IndexOf('\n');
			return end < 0 ? null : Spoken.CleanTooltip(text.Substring(end + 1));
		}

		// ---- the Printing Pod's vistas ----

		private static bool _vistaErrorReported;

		// "No Vista" and each vista the player owns. The game shows the picker
		// for the Printing Pod alone.
		private static void Vistas(TabWriter w, CosmeticsPanel panel) {
			var holder = panel.vistaSelectionPanel;
			if (!holder.activeInHierarchy) return;
			var picker = holder.GetComponentInChildren<VistaSelectionPanel>(true);
			if (picker == null) {
				VistaError("The Printing Pod's vista panel has no VistaSelectionPanel: the vistas are not read");
				return;
			}
			// The picker makes its toggles when it spawns, which can be the frame after it is first shown.
			if (!picker.isSpawned) return;
			// "No Vista" is always there once the picker has spawned.
			if (picker.toggles.Count == 0) {
				VistaError("The Printing Pod's vista picker has no toggles: the vistas are not read");
				return;
			}

			w.Section(DetailsIds.For(picker, "vistas"), () => STRINGS.ONIACCESS.DETAILS.VISTAS);
			foreach (var pair in picker.toggles) {
				string id = pair.Key;
				var toggle = pair.Value;
				w.Line(ControlNodes.Id(toggle), ControlNodes.Choice(toggle, () => toggle.CurrentState == 1, label: () => VistaName(id)));
			}
		}

		// The one toggle that stands for no vista has an id of the picker's own.
		private static string VistaName(string id) {
			foreach (var vista in VistaConfigs.VISTAS)
				if (vista.id == id) return vista.Name;
			return global::STRINGS.UI.DETAILTABS.COSMETICS.VISTAS.NONE.NAME;
		}

		// The player loses the vista choice, so it is an error; once, not on every render.
		private static void VistaError(string message) {
			if (_vistaErrorReported) return;
			_vistaErrorReported = true;
			Log.Error(message);
		}
	}
}
