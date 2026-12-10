using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using FABRICATOR = STRINGS.UI.UISIDESCREENS.FABRICATORSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>ComplexFabricatorSideScreen</c> (every fabricator: the Microbe Musher,
	/// the Rock Crusher, the Kiln): the current and next order, then either the
	/// game's "no recipes discovered" text or the subtitle with its discovery
	/// count, then one line per recipe: "name, queue state", with "unavailable"
	/// when no variant of it has its ingredients, or the game's "Research
	/// Required" when its technology is not researched. Enter clicks the recipe's
	/// toggle, which opens the recipe queue (<see cref="RecipeQueueScreen"/>).
	/// Beside a recipe that needs research, Right reaches the game's button that
	/// opens the research screen at that technology.
	///
	/// The game destroys and makes the rows again for every target, so a row's
	/// identity is its recipe category. Its state is read from the fabricator
	/// and the game's own ingredient test, not from the row's count label and
	/// colour, which the game repaints a frame later.
	/// </summary>
	internal sealed class ComplexFabricatorSection: SideScreenSection<ComplexFabricatorSideScreen> {
		protected override void Build(GraphBuilder b, ComplexFabricatorSideScreen screen, GameObject target) {
			b.Line(screen.currentOrderLabel);
			b.Line(screen.nextOrderLabel);
			// The subtitle carries the count of recipes discovered; its tooltip
			// names the ones still undiscovered.
			b.Line(screen.subtitleLabel).WithTooltip(() => Spoken.Tooltip(screen.subtitleTooltip));
			if (Press.Shown(screen.noRecipesDiscoveredLabel)) {
				b.Line(screen.noRecipesDiscoveredLabel);
				return;
			}
			foreach (var row in screen.recipeToggles) {
				if (!Press.Shown(row.transform)) continue;
				var recipes = screen.recipeCategoryToggleMap[row];
				string category = recipes[0].recipeCategoryID;
				var toggle = row.GetComponent<KToggle>();
				var refs = row.GetComponent<HierarchyReferences>();
				var research = refs.GetReference<RectTransform>("TechRequired").GetComponent<KButton>();
				var tooltip = refs.GetReference<ToolTip>("ButtonTooltip");

				b.StartRow(("recipe", category));
				var node = ControlNodes.Button(toggle, () => recipes[0].GetUIName(includeAmounts: false))
					.WithValue(() => State(screen, recipes))
					.WithTooltip(() => Spoken.Tooltip(tooltip));
				node.Target = toggle;
				b.AddItem(ControlId.Referenced(row, ("recipe", category)), node);
				if (Press.Shown(research)) {
					var button = ControlNodes.Button(research, () => FABRICATOR.RECIPE_RESEARCH_REQUIRED);
					b.AddItem(ControlId.Referenced(research, ("recipe research", category)), button);
				}
				b.EndRow();
			}
		}

		// "3 queued", "continuous" or "not queued", then why it cannot be made now.
		private static string State(ComplexFabricatorSideScreen screen, List<ComplexRecipe> recipes) {
			string queue = QueueState(screen.targetFab.GetRecipeCategoryQueueCount(recipes[0].recipeCategoryID));
			if (!recipes[0].IsRequiredTechOrPOIUnlocked())
				return queue + ", " + FABRICATOR.RECIPE_RESEARCH_REQUIRED;
			foreach (var recipe in recipes)
				if (screen.HasAllRecipeRequirements(recipe)) return queue;
			return queue + ", " + STRINGS.ONIACCESS.FABRICATOR.UNAVAILABLE;
		}

		// A recipe category's queue count in words: the category total across
		// its variants, or continuous when any variant is queued forever.
		private static string QueueState(int count) {
			if (count == ComplexFabricator.QUEUE_INFINITE) return STRINGS.ONIACCESS.FABRICATOR.CONTINUOUS;
			if (count == 0) return STRINGS.ONIACCESS.FABRICATOR.NOT_QUEUED;
			return string.Format(STRINGS.ONIACCESS.FABRICATOR.QUEUED, count);
		}
	}
}
