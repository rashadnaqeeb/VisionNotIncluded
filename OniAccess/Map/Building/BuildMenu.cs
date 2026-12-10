using System.Collections.Generic;
using System.Text;
using OniAccess.GameHelpers;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;

namespace OniAccess.Map.Building {
	/// <summary>
	/// The game's build menu, read live: the categories and buildings come
	/// from the game's own plan order (<c>TUNING.BUILDINGS.PLANORDER</c>) and
	/// the plan screen's state for each building, so every building the plan
	/// screen would show is listed, including the ones that cannot be built
	/// now, which say why. Choosing a building presses the plan screen's own
	/// category toggle and building toggle.
	/// </summary>
	public static class BuildMenu {
		/// <summary>One category of the plan screen, with its listed buildings.</summary>
		public sealed class Category {
			public HashedString Id;
			public readonly List<Subcategory> Subcategories = new List<Subcategory>();
		}

		/// <summary>One subcategory of a category: the game's key and its buildings, in plan order.</summary>
		public sealed class Subcategory {
			public string Key;
			public readonly List<BuildingDef> Buildings = new List<BuildingDef>();
		}

		/// <summary>The categories the plan screen shows, in plan order, each
		/// with its buildings. A category is left out when the save's DLC
		/// excludes it, when the game hides it until something in it is
		/// researched and nothing is, and when none of its buildings is listed
		/// (as 1.8.2: a category with nothing researched would open to nothing).</summary>
		public static List<Category> Categories() {
			var result = new List<Category>();
			foreach (var planInfo in TUNING.BUILDINGS.PLANORDER) {
				if (!Game.IsCorrectDlcActiveForCurrentSave(planInfo)) continue;
				if (planInfo.hideIfNotResearched && !AnyResearched(planInfo)) continue;
				var category = new Category { Id = planInfo.category };
				category.Subcategories.AddRange(Subcategories(planInfo));
				if (category.Subcategories.Count > 0) result.Add(category);
			}
			return result;
		}

		/// <summary>
		/// A category's buildings by subcategory. Subcategories come in the
		/// order their first building appears in the plan order, and the ones
		/// the game moves to the end of every category
		/// (<c>PlanScreen.LAST_SUBCATEGORIES</c>, the support buildings) last,
		/// as the plan screen shows them.
		/// </summary>
		public static List<Subcategory> Subcategories(PlanScreen.PlanInfo planInfo) {
			var result = new List<Subcategory>();
			var last = new List<Subcategory>();
			var byKey = new Dictionary<string, Subcategory>();
			foreach (var pair in planInfo.buildingAndSubcategoryData) {
				var def = Assets.GetBuildingDef(pair.Key);
				if (def == null || !IsListed(def)) continue;
				if (!byKey.TryGetValue(pair.Value, out var sub)) {
					sub = new Subcategory { Key = pair.Value };
					byKey[pair.Value] = sub;
					if (System.Array.IndexOf(PlanScreen.LAST_SUBCATEGORIES, pair.Value) >= 0) last.Add(sub);
					else result.Add(sub);
				}
				sub.Buildings.Add(def);
			}
			result.AddRange(last);
			return result;
		}

		/// <summary>
		/// Whether the plan screen lists a building: it exists for this save and
		/// is shown in the build menu, and the plan screen's state for it is
		/// neither invalid nor unresearched. The game shows unresearched
		/// buildings only in sandbox and instant build, where their state is not
		/// "needs research" either.
		/// </summary>
		public static bool IsListed(BuildingDef def) {
			if (!def.IsAvailable() || !def.ShouldShowInBuildMenu() || !Game.IsCorrectDlcActiveForCurrentSave(def)) return false;
			var state = PlanScreen.Instance.GetBuildableState(def);
			return state != PlanScreen.RequirementsState.Invalid && state != PlanScreen.RequirementsState.Tech;
		}

		private static bool AnyResearched(PlanScreen.PlanInfo planInfo) {
			foreach (var pair in planInfo.buildingAndSubcategoryData) {
				var def = Assets.GetBuildingDef(pair.Key);
				if (def == null || !def.IsAvailable() || !def.ShouldShowInBuildMenu()
					|| !Game.IsCorrectDlcActiveForCurrentSave(def)) continue;
				if (PlanScreen.Instance.GetBuildableState(def) != PlanScreen.RequirementsState.Tech) return true;
			}
			return false;
		}

		/// <summary>The category's name as the plan screen's toggle shows it.</summary>
		public static string CategoryName(HashedString category) {
			string key = HashCache.Get().Get(category).ToUpper();
			return STRINGS.UI.StripLinkFormatting(Strings.Get("STRINGS.UI.BUILDCATEGORIES." + key + ".NAME"));
		}

		/// <summary>The subcategory's title as the plan screen's list view shows it,
		/// else its key.</summary>
		public static string SubcategoryName(string key) =>
			Strings.TryGet("STRINGS.UI.NEWBUILDCATEGORIES." + key.ToUpper() + ".BUILDMENUTITLE", out var entry)
				? entry.String : key;

		/// <summary>The category a building is in, from the plan screen's own map.</summary>
		public static HashedString CategoryOf(BuildingDef def) =>
			PlanScreen.Instance.tagCategoryMap.TryGetValue(def.Tag, out var category) ? category : HashedString.Invalid;

		public static bool IsUtility(BuildingDef def) => def.isKAnimTile && def.isUtility;

		/// <summary>
		/// A building's line in the menu, read now: name; size (not for lines);
		/// cost; what it does; then, when it cannot be built, the game's reason
		/// (for missing materials, the game's heading and the cost, which is
		/// then not said twice).
		/// </summary>
		public static string Label(BuildingDef def) {
			var state = PlanScreen.Instance.GetBuildableState(def);
			var parts = new List<string> { def.Name };
			if (!IsUtility(def))
				parts.Add(string.Format(STRINGS.ONIACCESS.BUILD_MENU.SIZE, def.WidthInCells, def.HeightInCells));
			if (state != PlanScreen.RequirementsState.Materials) {
				string cost = Cost(def);
				if (cost != null) parts.Add(cost);
			}
			string effect = STRINGS.UI.StripLinkFormatting(def.Effect);
			if (!string.IsNullOrEmpty(effect)) parts.Add(effect);

			if (state == PlanScreen.RequirementsState.Materials) {
				parts.Add(string.Format(STRINGS.ONIACCESS.BUILD_MENU.MISSING_MATERIALS,
					(string)STRINGS.UI.PRODUCTINFO_MISSINGRESOURCES_HOVER, IngredientList(def.CraftRecipe.Ingredients)));
			} else if (state != PlanScreen.RequirementsState.Complete) {
				string reason = PlanScreen.GetTooltipForRequirementsState(def, state);
				if (!string.IsNullOrEmpty(reason)) parts.Add(reason);
			}
			return GraphAnnouncer.Join(parts);
		}

		private static string Cost(BuildingDef def) {
			var ingredients = def.CraftRecipe.Ingredients;
			return ingredients.Count == 0 ? null : IngredientList(ingredients);
		}

		/// <summary>"Copper Ore, Gold 400 kg" when every amount is the same, else
		/// "Iron 100 kg, Glass 50 kg".</summary>
		private static string IngredientList(IList<Recipe.Ingredient> ingredients) {
			bool same = true;
			for (int i = 1; i < ingredients.Count; i++)
				if (ingredients[i].amount != ingredients[0].amount) {
					same = false;
					break;
				}
			var sb = new StringBuilder();
			for (int i = 0; i < ingredients.Count; i++) {
				if (i > 0) sb.Append(", ");
				sb.Append(ingredients[i].tag.ProperName());
				if (!same) sb.Append(' ').Append(GameUtil.GetFormattedMass(ingredients[i].amount));
			}
			if (same && ingredients.Count > 0) sb.Append(' ').Append(GameUtil.GetFormattedMass(ingredients[0].amount));
			return sb.ToString();
		}

		/// <summary>
		/// Choose a building as a click on the plan screen would: the category's
		/// toggle opens the category (unless it is open already, which a click
		/// would close), then the building's toggle selects it, which runs the
		/// game's own chain: the product information, the automatic material
		/// choice, and the prebuild or build tool. False, with a warning in the
		/// log, when the game did not take the building.
		/// </summary>
		public static bool Choose(BuildingDef def) {
			var plan = PlanScreen.Instance;
			var category = CategoryOf(def);
			if (plan.ActiveCategoryToggleInfo == null || (HashedString)plan.ActiveCategoryToggleInfo.userData != category) {
				KIconToggleMenu.ToggleInfo categoryToggle = null;
				foreach (var entry in plan.toggleEntries)
					if (entry.planCategory == category) categoryToggle = entry.toggleInfo;
				if (categoryToggle == null || !Press.Click(categoryToggle.toggle)) {
					Log.Error("BuildMenu.Choose: the plan screen shows no toggle for the category of " + def.PrefabID);
					return false;
				}
				if (plan.ActiveCategoryToggleInfo != categoryToggle) {
					Log.Error("BuildMenu.Choose: the plan screen did not open the category of " + def.PrefabID);
					return false;
				}
			}
			if (!plan.activeCategoryBuildingToggles.TryGetValue(def, out var toggle)) {
				Log.Error("BuildMenu.Choose: the plan screen has no toggle for " + def.PrefabID);
				return false;
			}
			// A click on the building the plan screen already has selected closes
			// it (OnSelectBuilding calls CloseRecipe and the select tool). The
			// player is choosing it again, so it is not selected any more.
			if (plan.SelectedBuildingGameObject == toggle.gameObject) plan.SelectedBuildingGameObject = null;
			if (!Press.Click(toggle) || Placement.ActiveDef() != def) {
				Log.Error("BuildMenu.Choose: the plan screen did not take " + def.PrefabID);
				return false;
			}
			return true;
		}

		/// <summary>"Name", "Name, vertical" for a two-way building, "Name,
		/// facing up" for the rest.</summary>
		public static string NameWithOrientation(BuildingDef def, Orientation orientation) {
			if (def.PermittedRotations == PermittedRotations.Unrotatable) return def.Name;
			string direction = BuildingOrientation.GetOrientationName(orientation, def);
			if (def.PermittedRotations == PermittedRotations.R90)
				return string.Format(STRINGS.ONIACCESS.BUILD_MENU.NAME_AND_ORIENTATION, def.Name, direction);
			return string.Format(STRINGS.ONIACCESS.BUILD_MENU.NAME_AND_ORIENTATION, def.Name,
				string.Format(STRINGS.ONIACCESS.BUILD_MENU.FACING, direction));
		}

		/// <summary>
		/// Every material slot: "Iron, 100 kg, Glass, 100 kg, insufficient". Each
		/// slot is read from its own selector (the panel's own
		/// <c>CurrentSelectedElement</c> is only the first). A slot the game left
		/// unselected is named by its category. Sufficient is the game's own test
		/// on the chosen material's toggle: enough in the colony, or sandbox,
		/// instant build or the allow-insufficient setting.
		/// </summary>
		public static string MaterialSummary() {
			var panel = PlanScreen.Instance.ProductInfoScreen.materialSelectionPanel;
			// The game makes the panel the first time it shows a building; a build
			// tool turned on some other way has none to read.
			if (panel == null) return null;
			var parts = new List<string>();
			foreach (var selector in MaterialPanelNodes.Slots(panel)) {
				var chosen = selector.CurrentSelectedElement;
				string name = chosen.IsValid ? chosen.ProperName() : IngredientCategoryName(selector.activeIngredient.tag);
				bool enough = selector.selectedToggle != null
					&& selector.toggleRefs.TryGetValue(selector.selectedToggle, out var refs) && refs.enoughMass;
				parts.Add(string.Format(enough
					? STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_ENTRY
					: STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_INSUFFICIENT,
					name, GameUtil.GetFormattedMass(selector.activeMass)));
			}
			return parts.Count == 0 ? null : string.Join(", ", parts);
		}

		/// <summary>A recipe slot's category name; a compound tag such as
		/// "RefinedMetal&amp;Glass" reads "Refined Metal or Glass".</summary>
		public static string IngredientCategoryName(Tag tag) {
			string[] parts = tag.ToString().Split('&');
			var names = new string[parts.Length];
			for (int i = 0; i < parts.Length; i++)
				names[i] = parts[i].ToTag().ProperName();
			return string.Join(STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_OR, names);
		}
	}
}
