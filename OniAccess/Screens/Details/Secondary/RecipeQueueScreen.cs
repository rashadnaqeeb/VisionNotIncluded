using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using FABRICATOR = STRINGS.UI.UISIDESCREENS.FABRICATORSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The recipe queue (<c>SelectedRecipeQueueScreen</c>), the panel the game
	/// opens beside the details screen when a fabricator's recipe is pressed.
	///
	/// In order: the recipe's name, description and duration (with the support
	/// buildings' speed modifiers), its products and radbolts, the game's
	/// "Research Required" and "Undiscovered ingredients" where they apply; one
	/// group per ingredient slot, "Ingredient #1, chosen material, 2 other
	/// options", holding the slot's materials, "Sand: 100 kg, Available: 3 t",
	/// "selected" for the chosen one; the queue count; Forever; OK.
	///
	/// Enter on a material clicks its row and goes back to the slot, which says
	/// the new material. Left and Right on the count click the game's decrement
	/// and increment buttons once per unit: 1, then 5, 10 and 25 with Shift, Ctrl
	/// and Ctrl+Shift. The game's count wraps through Forever (below 0 and above
	/// 99), and a step that passes into or out of Forever on the way plays the
	/// boundary sound. Enter on the count types into the game's number field.
	/// Tab and Shift+Tab click the game's next and previous recipe buttons; the
	/// same instance then shows the other recipe, and the screen starts afresh
	/// in place at its name. (A line for cycling would lose its focus the same
	/// way, so there is none.) With one recipe nothing is
	/// clicked: the game would close the panel.
	///
	/// Escape and OK click the selected recipe's toggle on the fabricator's side
	/// screen, which is how the game closes the panel and leaves that toggle
	/// off, so the next Enter on it opens the queue again.
	///
	/// The game fills the panel in after it is shown and reuses one instance for
	/// every recipe, so every line is read from the recipe and the fabricator,
	/// not from the panel's labels.
	/// </summary>
	public sealed class RecipeQueueScreen: SecondaryScreen<SelectedRecipeQueueScreen> {
		/// <summary>The queue's own keys, live while it is focused, ahead of the menu keys.</summary>
		public static readonly InputCategory Keys = new InputCategory("recipe_queue", () => STRINGS.ONIACCESS.KEY_CATEGORIES.RECIPE_QUEUE, inMenus: true);

		private static readonly InputCategory[] Categories = { Keys, InputCategory.UI };

		public RecipeQueueScreen(SelectedRecipeQueueScreen view) : base(view) { }

		/// <summary>Tab and Shift+Tab cycle recipes. Called from the details area's
		/// <c>RegisterInput</c>.</summary>
		public static void RegisterInput() {
			InputManager.Register("recipe_queue.next", () => STRINGS.ONIACCESS.HELP.CYCLE_RECIPE, Keys,
				() => Cycle(Showing(), 1)).AddBinding(KeyCode.Tab).Repeating();
			InputManager.Register("recipe_queue.previous", () => STRINGS.ONIACCESS.HELP.CYCLE_RECIPE, Keys,
				() => Cycle(Showing(), -1)).AddBinding(KeyCode.Tab, shift: true).Repeating();
		}

		public override IReadOnlyList<InputCategory> InputCategories => Categories;

		// The recipe category the instance shows. Cycling changes it.
		protected override object Subject(SelectedRecipeQueueScreen view) => view.selectedRecipeCategoryID;

		// The game closes the panel when the recipe's own toggle is pressed again.
		protected override void Close(SelectedRecipeQueueScreen view) => Press.Click(view.ownerScreen.selectedToggle);

		// The recipe's row on the fabricator's side screen, as ComplexFabricatorSection
		// declares it: cycling moves on to another recipe, and focus goes back
		// to the row of the one shown last.
		protected override ControlId ReturnsTo(SelectedRecipeQueueScreen view) {
			var toggle = view.ownerScreen.selectedToggle;
			return toggle == null ? null : ControlId.Referenced(toggle.gameObject, ("recipe", view.selectedRecipeCategoryID));
		}

		// The keys are live only while this screen is focused, which is while the
		// details screen shows it.
		private static SelectedRecipeQueueScreen Showing() => (SelectedRecipeQueueScreen)DetailsScreen.Instance.activeSideScreen2;

		protected override void Build(GraphBuilder b, SelectedRecipeQueueScreen view) {
			b.BeginStop("recipe queue");
			var fab = view.target;
			var first = view.firstSelectedRecipe;
			Information(b, view, fab, first);
			for (int i = 0; i < first.ingredients.Length; i++) Slot(b, view, i);
			Count(b, view);
			b.Toggle(view.InfiniteButton, () => IsForever(view));
			b.AddItem(ControlId.Structural("recipe queue ok"),
				GraphNodes.Button(() => STRINGS.UI.CONFIRMDIALOG.OK, () => Close(view)));
		}

		// ---- the recipe ----

		private static void Information(GraphBuilder b, SelectedRecipeQueueScreen view, ComplexFabricator fab, ComplexRecipe first) {
			b.Line("recipe name", () => view.firstSelectedRecipe.GetUIName(includeAmounts: false));
			b.Line("recipe description", () => view.firstSelectedRecipe.description);
			b.Line("recipe duration", () => Duration(view.firstSelectedRecipe.time, view.target.GetTotalSpeedModifier()))
				.WithTooltip(() => DurationTooltip(view.firstSelectedRecipe.time, view.target));
			for (int i = 0; i < first.results.Length; i++) {
				int index = i;
				b.Line("recipe product " + i, () => Product(view.firstSelectedRecipe.results[index]));
			}
			if (first.producedHEP > 0)
				b.Line("recipe radbolts produced", () => string.Format(FABRICATOR.RECIPEPRODUCT,
					STRINGS.ITEMS.RADIATION.HIGHENERGYPARITCLE.NAME, view.firstSelectedRecipe.producedHEP));
			b.Line("recipe radbolts required", () => {
				var selected = view.selectedRecipe;
				return selected == null || selected.consumedHEP <= 0 ? null
					: GameUtil.SafeStringFormat(FABRICATOR.RECIPE_RADBOLTS_REQUIRED, selected.consumedHEP.ToString());
			});
			b.Line("recipe research", () => view.firstSelectedRecipe.IsRequiredTechOrPOIUnlocked() ? null
				: (string)FABRICATOR.RECIPE_RESEARCH_REQUIRED);
			b.Line("recipe undiscovered", () => ChosenUndiscovered(view) ? (string)FABRICATOR.RECIPE_UNDISCOVERED_INGREDIENTS : null);
		}

		// As the game names a product under the recipe: the facade's name for a
		// skin, else the material's, and the amount.
		private static string Product(ComplexRecipe.RecipeElement result) {
			string name = result.facadeID.IsNullOrWhiteSpace() ? result.material.ProperName() : GameTagExtensions.ProperName(result.facadeID);
			return string.Format(FABRICATOR.RECIPEPRODUCT, name, GameUtil.GetFormattedByTag(result.material, result.amount));
		}

		// Whether a material chosen for the recipe is one the colony has not
		// discovered, which the game marks under the recipe.
		private static bool ChosenUndiscovered(SelectedRecipeQueueScreen view) {
			if (DebugHandler.InstantBuildMode) return false;
			foreach (var tag in view.selectedMaterialOption)
				if (!DiscoveredResources.Instance.IsDiscovered(tag)) return true;
			return false;
		}

		/// <summary>The recipe's time in this building, as the game's duration
		/// label writes it: the time after the speed modifiers, the word for
		/// seconds, and the game's word for faster or slower when a modifier
		/// applies.</summary>
		internal static string Duration(float baseTime, float speedModifier) =>
			DurationText(baseTime * speedModifier, baseTime, STRINGS.UI.UNITSUFFIXES.SECONDS,
				STRINGS.UI.BUILDINGEFFECTS.COMPLEXFABRICATOR_SPEED_MODIFIER_GOOD, STRINGS.UI.BUILDINGEFFECTS.COMPLEXFABRICATOR_SPEED_MODIFIER_BAD);

		/// <summary>The duration as <c>SelectedRecipeQueueScreen.FormatDurationLabel</c>
		/// writes it, with the words passed in.</summary>
		internal static string DurationText(float current, float baseTime, string seconds, string faster, string slower) {
			string text = Seconds(current, seconds);
			if (current < baseTime) return text + " " + faster;
			if (current > baseTime) return text + " " + slower;
			return text;
		}

		// A number of seconds as the game's string builder writes a float ("G").
		private static string Seconds(float value, string seconds) => value.ToString("G") + " " + seconds;

		// The duration label's tooltip, as the game writes it: what the recipe
		// takes, then, when a modifier applies, the base time and each support
		// building's share.
		private static string DurationTooltip(float baseTime, ComplexFabricator fab) {
			float current = baseTime * fab.GetTotalSpeedModifier();
			string text = ((string)FABRICATOR.TOOLTIPS.RECIPE_WORKTIME).Replace("{0}", Seconds(current, STRINGS.UI.UNITSUFFIXES.SECONDS));
			if (current == baseTime) return text;
			return text + "\n\n" + ((string)STRINGS.UI.BUILDINGEFFECTS.TOOLTIPS.COMPLEXFABRICATOR_SPEED_MODIFIER_TITLE)
				.Replace("{BASE}", Seconds(baseTime, STRINGS.UI.UNITSUFFIXES.SECONDS))
				+ fab.GetSpeedModifierProvidersList();
		}

		// ---- the ingredient slots ----

		/// <summary>The materials offered in one ingredient slot, in the game's
		/// order: each distinct material of the slot across the category's
		/// variants, the discovered ones only unless instant build is on. The
		/// game makes one row per material in this order.</summary>
		private static List<Tag> Materials(SelectedRecipeQueueScreen view, int slot) {
			var tags = new List<Tag>();
			foreach (var recipe in view.selectedRecipes) {
				var tag = recipe.ingredients[slot].material;
				if (tags.Contains(tag)) continue;
				if (DiscoveredResources.Instance.IsDiscovered(tag) || DebugHandler.InstantBuildMode) tags.Add(tag);
			}
			return tags;
		}

		private static ControlId SlotId(int slot) => ControlId.Structural(("recipe slot", slot));

		private static string SlotName(int slot) => GameUtil.SafeStringFormat(FABRICATOR.INGREDIENT_CATEGORY, slot + 1);

		private static void Slot(GraphBuilder b, SelectedRecipeQueueScreen view, int slot) {
			var tags = Materials(view, slot);
			if (tags.Count == 0) {
				// The game shows "No ingredients discovered" in the slot, with the
				// undiscovered options in its tooltip.
				var empty = GraphNodes.Text(() => SlotName(slot)).WithValue(() => FABRICATOR.NO_DISCOVERED_INGREDIENTS, live: false)
					.WithTooltip(() => UndiscoveredTooltip(view, slot));
				b.AddItem(SlotId(slot), empty);
				return;
			}
			var header = GraphNodes.Group(() => SlotName(slot))
				.WithValue(() => SlotValue(view, slot))
				.WithTooltip(() => UndiscoveredTooltip(view, slot));
			var container = view.materialSelectionContainers[slot];
			header.Target = container;
			b.BeginGroup(SlotId(slot), header);
			var rows = view.materialSelectionRowsByContainer[container];
			if (rows.Count != tags.Count)
				throw new System.InvalidOperationException("Recipe queue: slot " + slot + " has " + rows.Count
					+ " material rows, " + tags.Count + " materials expected");
			for (int i = 0; i < tags.Count; i++) {
				var tag = tags[i];
				var toggle = rows[i].GetComponent<MultiToggle>();
				var node = GraphNodes.ChoiceOption(() => Material(view, slot, tag),
					() => view.selectedMaterialOption[slot] == tag,
					() => {
						Press.Click(toggle);
						// Back to the slot, which says the material now chosen.
						Navigation.FocusNode(SlotId(slot), byKey: true);
					});
				node.Target = toggle;
				b.AddItem(ControlId.Referenced(rows[i], ("recipe material", slot, tag)), node);
			}
			b.EndGroup();
		}

		// "Sand, 2 other options": the chosen material and how many more there are.
		private static string SlotValue(SelectedRecipeQueueScreen view, int slot) {
			string chosen = view.selectedMaterialOption[slot].ProperName();
			int others = Materials(view, slot).Count - 1;
			return others > 0 ? chosen + ", " + Counted.Of(others, STRINGS.ONIACCESS.RECIPE.OTHER_OPTIONS_ONE, STRINGS.ONIACCESS.RECIPE.OTHER_OPTIONS) : chosen;
		}

		// The slot header's tooltip, as the game writes it.
		private static string UndiscoveredTooltip(SelectedRecipeQueueScreen view, int slot) {
			var names = new List<string>();
			var seen = new HashSet<Tag>();
			foreach (var recipe in view.selectedRecipes) {
				var tag = recipe.ingredients[slot].material;
				if (seen.Add(tag) && !DiscoveredResources.Instance.IsDiscovered(tag)) names.Add(tag.ProperName());
			}
			if (names.Count == 0) return FABRICATOR.ALL_INGREDIENTS_IN_CATEGORY_DISOVERED;
			return GameUtil.SafeStringFormat(FABRICATOR.UNDISCOVERED_INGREDIENTS_IN_CATEGORY, "    • " + string.Join("\n    • ", names.ToArray()));
		}

		// One material of a slot as the game's row writes it: "Sand: 100 kg",
		// then "Available: 3 t" in the world, read now.
		private static string Material(SelectedRecipeQueueScreen view, int slot, Tag tag) {
			float needed = 0f;
			foreach (var recipe in view.selectedRecipes)
				if (recipe.ingredients[slot].material == tag) {
					needed = recipe.ingredients[slot].amount;
					break;
				}
			float available = view.target.GetMyWorld().worldInventory.GetAmount(tag, includeRelatedWorlds: true);
			return GameUtil.SafeStringFormat(FABRICATOR.RECIPE_REQUIREMENT, Assets.GetPrefab(tag).GetProperName(), GameUtil.GetFormattedByTag(tag, needed))
				+ ", " + GameUtil.SafeStringFormat(FABRICATOR.RECIPE_AVAILABLE, GameUtil.GetFormattedByTag(tag, available));
		}

		// ---- the count ----

		private static bool IsForever(SelectedRecipeQueueScreen view) {
			var recipe = view.selectedRecipe;
			return recipe != null && view.target.GetRecipeQueueCount(recipe) == ComplexFabricator.QUEUE_INFINITE;
		}

		private static string CountText(SelectedRecipeQueueScreen view) {
			var recipe = view.selectedRecipe;
			if (recipe == null) return null;
			int count = view.target.GetRecipeQueueCount(recipe);
			return string.Format(STRINGS.ONIACCESS.RECIPE.QUEUE_COUNT,
				count == ComplexFabricator.QUEUE_INFINITE ? (string)FABRICATOR.RECIPE_FOREVER : count.ToString());
		}

		// "Queue: 5" or "Queue: Forever". Left and Right click the game's buttons;
		// Enter types into the game's number field.
		private static void Count(GraphBuilder b, SelectedRecipeQueueScreen view) {
			var increment = view.IncrementButton;
			var decrement = view.DecrementButton;
			bool typed = false; // whether the last key was Enter, which says "Editing" itself
			var node = new NodeVtable {
				ControlType = ControlTypes.Slider,
				Announcements = new List<NodeAnnouncement> {
					new NodeAnnouncement(() => CountText(view), live: true, kind: AnnouncementKinds.Label),
					GraphNodes.DisabledPart(() => Press.Enabled(increment)),
				},
				SearchText = () => CountText(view),
				StateText = () => typed ? null : CountText(view),
				OnAdjust = (sign, step) => {
					typed = false;
					Step(view, sign, QueueSteps.Units(step));
				},
				OnActivate = () => {
					typed = true;
					TextEdit.Begin(view.QueueCount.field);
				},
				Target = increment,
			};
			b.AddItem(ControlId.Structural("recipe queue count"), node);
		}

		// Click one of the game's buttons once per unit, and say with a sound
		// whether the count went through Forever on the way.
		private static void Step(SelectedRecipeQueueScreen view, int sign, int units) {
			var recipe = view.selectedRecipe;
			if (recipe == null) {
				Press.Refused();
				return;
			}
			var button = sign > 0 ? view.IncrementButton : view.DecrementButton;
			var counts = new List<int> { view.target.GetRecipeQueueCount(recipe) };
			for (int i = 0; i < units; i++) {
				Press.Click(button);
				counts.Add(view.target.GetRecipeQueueCount(recipe));
			}
			if (QueueSteps.PassedForever(counts))
				Press.Sound(sign > 0 ? "Slider_Boundary_High" : "Slider_Boundary_Low");
		}

		// ---- changing recipe ----

		// Tab and Shift+Tab click the game's next and previous recipe buttons. The
		// panel then shows another recipe and starts again at its name.
		private static void Cycle(SelectedRecipeQueueScreen view, int sign) {
			// With one recipe the game's button would select it again, which
			// closes the panel.
			if (view.ownerScreen.recipeToggles.Count <= 1) {
				Press.Sound("Slider_Boundary_Low");
				return;
			}
			Press.Click(sign > 0 ? view.nextRecipeButton : view.previousRecipeButton);
		}
	}

	/// <summary>The recipe queue count's rules, as the game's buttons apply them.</summary>
	internal static class QueueSteps {
		/// <summary>The game's count for a recipe queued forever.</summary>
		public const int Forever = -1;

		/// <summary>How many clicks one step of Left or Right sends: 1, 5, 10 and
		/// 25 for no modifier, Shift, Ctrl and Ctrl+Shift.</summary>
		public static int Units(AdjustStep step) {
			switch (step) {
				case AdjustStep.Medium: return 5;
				case AdjustStep.Large: return 10;
				case AdjustStep.Huge: return 25;
				default: return 1;
			}
		}

		/// <summary>Whether a run of counts, read before the first click and after
		/// each, went into or out of Forever anywhere along the way.</summary>
		public static bool PassedForever(IList<int> counts) {
			for (int i = 1; i < counts.Count; i++)
				if ((counts[i - 1] == Forever) != (counts[i] == Forever)) return true;
			return false;
		}
	}
}
