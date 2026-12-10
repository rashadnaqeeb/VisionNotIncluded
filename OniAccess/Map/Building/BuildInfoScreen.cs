using System.Collections.Generic;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Building {
	/// <summary>
	/// The building's information while placing it (I), over the game's own
	/// build panel (<c>ProductInfoScreen</c>). Three parts:
	/// - The panel's own texts, as the game writes them for the building and
	///   its chosen material: what it does, its description and attributes,
	///   then the rows of its requirements, effects and room categories. The
	///   game hides these until the mouse is over the panel; they are read
	///   all the same.
	/// - The game's material picker, one slot or one group per slot: Enter on
	///   a material clicks the game's toggle.
	/// - The game's blueprint picker, while the game shows it.
	/// Choosing a material or a blueprint makes the game start its build tool
	/// again; the placement mode says what that changed.
	/// </summary>
	internal sealed class BuildInfoScreen: Screen {
		public override string Key => "BuildInfo";
		public override string ScreenName => STRINGS.ONIACCESS.BUILD_MENU.INFO_PANEL;

		public override bool IsActive() => Placement.Current;

		public override void OnPush() => MapInput.PlaySound("HUD_Click_Open");

		public override void OnPop() => MapInput.PlaySound("HUD_Click_Close");

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => ParentScreen?.RemoveChild(this));
		}

		public override void Build(GraphBuilder b) {
			var product = PlanScreen.Instance.ProductInfoScreen;
			if (Placement.Def == null || product.currentDef == null) return;

			b.BeginStop("info");
			Text(b, product.productDescriptionText);
			Text(b, product.productFlavourText);
			Rows(b, product.ProductRequirementsPane);
			Rows(b, product.ProductEffectsPane);
			Rows(b, product.RoomConstrainsPanel);

			b.BeginStop("materials");
			b.MaterialPanel(product.materialSelectionPanel);

			b.BeginStop("facades");
			b.FacadePanel(product.FacadeSelectionPanel);
		}

		// One of the panel's texts, read whether or not the game shows it now.
		private static NodeVtable Text(GraphBuilder b, LocText text) {
			if (Spoken.IsBlank(Spoken.Text(text))) return null;
			var node = GraphNodes.Text(() => Spoken.Text(text));
			b.AddItem(ControlId.ForObject(text.gameObject), node);
			return node;
		}

		// The rows the game has put in one of the panel's descriptor lists, in
		// its order: a heading row, then its entries, each with the tooltip the
		// game gives the row.
		private static void Rows(GraphBuilder b, DescriptorPanel panel) {
			for (int i = 0; i < panel.activeLabelCount && i < panel.labels.Count; i++) {
				var label = panel.labels[i];
				var node = Text(b, label.locText);
				var tooltip = label.GetComponent<ToolTip>();
				if (node != null && tooltip != null) node.WithTooltip(() => Spoken.Tooltip(tooltip));
			}
		}
	}
}
