using System;
using System.Collections.Generic;
using OniAccess.UI.Graph;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// The game's material picker (<c>MaterialSelectionPanel</c>), which the
	/// build menu, the rocket module screen and the details screen's material
	/// tab all host. The panel holds one <c>MaterialSelector</c> per material
	/// the building needs (a slot), and each slot holds one toggle per material
	/// the colony has discovered.
	///
	/// Everything is declared from the live panel and read when spoken. The
	/// methods open no Tab stop: the caller calls <c>b.BeginStop</c> first, or
	/// adds the lines to a stop of its own.
	///
	/// <c>b.MaterialPanel(panel)</c> declares the whole panel:
	/// - While the building needs research: the game's title, its reason and
	///   its button that opens the research screen.
	/// - With one slot: the slot's lines (<c>b.MaterialSlot</c>).
	/// - With several slots: one group per slot, closed until the player opens
	///   it. Its header is the slot's header with the chosen material after it
	///   ("Select Refined Metal: Copper, 400 kg"), and type-ahead finds the
	///   materials inside a closed group.
	///
	/// <c>b.MaterialSlot(selector)</c> declares one slot, for a caller that lays
	/// the slots out itself (<see cref="Slots"/> lists them):
	/// - The game's header and the amount the slot needs ("Select Raw Mineral:,
	///   400 kg"), with the chosen material and "insufficient" when the colony
	///   lacks it ("Select Refined Metal: Copper, 400 kg, insufficient"). With
	///   nothing discovered the game's header names the amount itself
	///   ("Requires Raw Mineral: 400 kg").
	/// - The game's message while no material will do ("Insufficient Raw
	///   Mineral available", "Raw Mineral has yet to be discovered").
	/// - One line per material toggle the game shows, those the colony has
	///   enough of first, each part in the game's order: "Sandstone, 12.5 t,
	///   selected", or "Granite, 150 kg, insufficient", then the toggle's
	///   tooltip (the material's properties). Enter clicks the toggle; the game selects the
	///   material, or refuses with its own sound.
	/// - The chosen material's description and effects, while the game shows
	///   them (the build menu's expanded information).
	///
	/// The panel's priority buttons and its rotate button are not declared
	/// here: they belong to the screen that hosts the panel.
	/// </summary>
	public static class MaterialPanelNodes {
		/// <summary>The whole panel (see the class comment). Nothing while the
		/// game hides the panel.</summary>
		public static void MaterialPanel(this GraphBuilder b, MaterialSelectionPanel panel) {
			if (!Press.Shown(panel)) return;

			// The research section and its texts are hidden while it does not apply.
			b.Line(panel.ResearchRequiredTitle);
			b.Line(panel.ResearchRequiredDescription);
			// The button is a picture with no text and no tooltip: the game's word
			// for the same button on the research station's side screen.
			b.Button(panel.OpenResearchButton, () => global::STRINGS.UI.UISIDESCREENS.RESEARCHSIDESCREEN.OPENRESEARCHBUTTON);

			var slots = Slots(panel);
			if (slots.Count == 1) {
				b.MaterialSlot(slots[0]);
				return;
			}
			foreach (var slot in slots) {
				b.BeginGroup(ControlNodes.Id(slot), Header(slot, asGroup: true));
				b.SlotLines(slot);
				b.EndGroup();
			}
		}

		/// <summary>The slots the game shows now, in its order. A slot the game
		/// has not given a material category yet shows nothing and is left out.</summary>
		public static List<MaterialSelector> Slots(MaterialSelectionPanel panel) {
			var slots = new List<MaterialSelector>();
			foreach (var selector in panel.materialSelectors)
				if (Press.Shown(selector) && selector.activeIngredient != null) slots.Add(selector);
			return slots;
		}

		/// <summary>One slot: its header line, then its message, its materials
		/// and the chosen material's description (see the class comment).</summary>
		public static void MaterialSlot(this GraphBuilder b, MaterialSelector selector) {
			b.AddItem(ControlId.ForObject(selector.Headerbar), Header(selector, asGroup: false));
			b.SlotLines(selector);
		}

		private static void SlotLines(this GraphBuilder b, MaterialSelector selector) {
			b.Line(selector.OverallDescriptionText);

			var toggles = new List<KeyValuePair<Tag, KToggle>>();
			foreach (var pair in selector.ElementToggles)
				if (Press.Shown(pair.Value)) toggles.Add(pair);
			// The materials the colony has enough of first, as 1.8.2 listed them, each part
			// in the game's order (it orders the toggles by moving them among their siblings).
			toggles.Sort((x, y) => {
				int enough = Enough(selector, y.Value).CompareTo(Enough(selector, x.Value));
				return enough != 0 ? enough : x.Value.transform.GetSiblingIndex().CompareTo(y.Value.transform.GetSiblingIndex());
			});
			// Keyed by the material, not the toggle: the game destroys the toggles and makes them
			// anew when the colony's stock changes, and focus stays on the material.
			foreach (var pair in toggles)
				b.AddItem(ControlId.Referenced(selector, ("material", pair.Key)), Material(selector, pair.Key, pair.Value));

			b.Line(selector.MaterialDescriptionText);
			// The details screen's panel has no effects pane.
			if (selector.MaterialEffectsPane != null)
				foreach (var effect in selector.MaterialEffectsPane.labels)
					b.Line(effect);
		}

		// The slot's header: the game's header text, then the chosen material with the amount the
		// slot needs, "insufficient" when the colony has too little of it, as 1.8.2's slot row
		// said ("Select Refined Metal: Copper, 400 kg"). The game's header for a slot with
		// nothing discovered holds the amount already.
		private static NodeVtable Header(MaterialSelector selector, bool asGroup) {
			// The header's text is reached as the game reaches it (UpdateHeader).
			Func<string> label = () => Spoken.Text(selector.Headerbar.GetComponentInChildren<LocText>());
			var parts = new List<NodeAnnouncement> {
				GraphNodes.LabelPart(label),
				GraphNodes.ValuePart(() => Chosen(selector)),
			};
			if (!asGroup) return new NodeVtable { ControlType = ControlTypes.Text, Announcements = parts };
			return new NodeVtable {
				ControlType = ControlTypes.Group,
				Announcements = parts,
				SearchText = label,
				SearchInside = true,
				SpeaksOwnExpansion = true,
			};
		}

		private static string Chosen(MaterialSelector selector) {
			if (!selector.LayoutContainer.activeSelf) return null;
			string needed = Amount(selector.activeIngredient.tag, selector.activeMass);
			var chosen = selector.selectedToggle;
			if (chosen == null || !selector.CurrentSelectedElement.IsValid) return needed;
			return string.Format(Enough(selector, chosen) ? STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_ENTRY : STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_INSUFFICIENT,
				selector.CurrentSelectedElement.ProperName(), needed);
		}

		// The game's own test for accepting a click on the toggle: enough in the colony, or
		// sandbox, instant build or the allow-insufficient setting.
		private static bool Enough(MaterialSelector selector, KToggle toggle) => selector.toggleRefs[toggle].enoughMass;

		/// <summary>
		/// One material toggle: "name, amount the colony has[, insufficient][, selected]", then
		/// the toggle's tooltip, as 1.8.2 said it. The amount is the number the game keeps for
		/// the toggle and writes on it, in the game's format for a build material. The selected
		/// one is the toggle the selector holds as selected: the toggle's own flag and picture
		/// are briefly wrong after a refused click. "Insufficient" is the game's own test for
		/// accepting a click on the toggle. Enter clicks the toggle either way, so a refusal is
		/// the game's, with its sound, and the line is said again. Tab into the part of the
		/// screen that holds the materials lands on the chosen one.
		/// </summary>
		public static NodeVtable Material(MaterialSelector selector, Tag material, KToggle toggle) {
			// The game's own record for the toggle, kept as long as the toggle is.
			var refs = selector.toggleRefs[toggle];
			Func<string> name = () => material.ProperName();
			Func<string> line = () => string.Format(refs.enoughMass ? STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_ENTRY : STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_INSUFFICIENT,
				name(), Amount(material, refs.heldMass));
			Func<bool> selected = () => selector.selectedToggle == toggle;
			bool refused = false;
			return new NodeVtable {
				ControlType = ControlTypes.RadioButton,
				Announcements = new List<NodeAnnouncement> {
					GraphNodes.LabelPart(line),
					GraphNodes.SelectedPart(selected),
				},
				SearchText = name,
				LandHere = selected,
				StateText = () => refused ? line()
					: selected() ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null,
				OnActivate = () => {
					refused = !refs.enoughMass;
					Press.Click(toggle);
				},
			}.WithTooltip(() => Spoken.Tooltip(toggle))
				// The amount and "insufficient" are in the label: a change in stock under the
				// focus is spoken.
				.LiveLabel();
		}

		// An amount of a build material as the game formats one
		// (BuildMaterialAmountFormatter): a count for what is counted, else a mass.
		private static string Amount(Tag material, float amount) =>
			Assets.IsTagCountable(material) ? GameUtil.GetFormattedUnits(amount) : GameUtil.GetFormattedMass(amount);
	}
}
