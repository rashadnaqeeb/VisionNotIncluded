using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace OniAccess.Handlers.Build {
	/// <summary>
	/// Static helpers for querying PlanScreen categories, buildings,
	/// materials, and programmatically selecting buildings in the game.
	/// All methods re-query live game data on every call.
	/// </summary>
	public static class BuildMenuData {
		internal const string DefaultFacadeId = "DEFAULT_FACADE";
		internal static bool _selectBuildingInProgress;

		private static PropertyInfo _selectedBuildingGameObject;
		private static PropertyInfo SelectedBuildingGameObject =>
			_selectedBuildingGameObject ??= AccessTools.Property(
				typeof(PlanScreen), "SelectedBuildingGameObject");

		private static FieldInfo _materialSelectors;
		private static FieldInfo MaterialSelectors =>
			_materialSelectors ??= AccessTools.Field(
				typeof(MaterialSelectionPanel), "materialSelectors");

		public struct CategoryEntry {
			public HashedString Category;
			public string DisplayName;
		}

		public struct BuildingEntry {
			public BuildingDef Def;
			public PlanScreen.RequirementsState State;
			public string Label;
		}

		public class SubcategoryGroup {
			public string Name;
			public List<BuildingEntry> Buildings;
		}

		public struct CategoryGroup {
			public HashedString Category;
			public string DisplayName;
			public List<SubcategoryGroup> Subcategories;
		}

		/// <summary>
		/// Returns visible categories from TUNING.BUILDINGS.PLANORDER.
		/// Categories with hideIfNotResearched are hidden when no building
		/// in the category has been researched, matching the sighted UI.
		/// </summary>
		public static List<CategoryEntry> GetVisibleCategories() {
			var result = new List<CategoryEntry>();
			foreach (var planInfo in TUNING.BUILDINGS.PLANORDER) {
				if (!Game.IsCorrectDlcActiveForCurrentSave(planInfo))
					continue;
				if (planInfo.hideIfNotResearched && !HasAnyResearchedBuilding(planInfo))
					continue;
				string name = GetCategoryDisplayName(planInfo.category);
				result.Add(new CategoryEntry {
					Category = planInfo.category,
					DisplayName = name
				});
			}
			return result;
		}

		/// <summary>
		/// Returns buildings grouped by subcategory. Each group has the
		/// subcategory display name from STRINGS.UI.NEWBUILDCATEGORIES and
		/// a list of visible buildings.
		///
		public static List<SubcategoryGroup> GetGroupedBuildings(HashedString category) {
			var result = new List<SubcategoryGroup>();
			PlanScreen.PlanInfo? found = null;
			foreach (var planInfo in TUNING.BUILDINGS.PLANORDER) {
				if (planInfo.category == category) {
					found = planInfo;
					break;
				}
			}
			if (found == null) return result;

			var planInfoVal = found.Value;
			// Preserve game ordering: iterate buildingAndSubcategoryData in order,
			// group buildings by their subcategory value.
			var groupMap = new Dictionary<string, SubcategoryGroup>();
			foreach (var kv in planInfoVal.buildingAndSubcategoryData) {
				var def = Assets.GetBuildingDef(kv.Key);
				if (def == null) continue;
				if (!def.IsAvailable() || !def.ShouldShowInBuildMenu()
					|| !Game.IsCorrectDlcActiveForCurrentSave(def)) continue;

				var state = PlanScreen.Instance.GetBuildableState(def);
				if (state == PlanScreen.RequirementsState.Invalid) continue;
				if (state == PlanScreen.RequirementsState.Tech) continue;

				string subcatKey = kv.Value;
				if (!groupMap.TryGetValue(subcatKey, out var group)) {
					group = new SubcategoryGroup {
						Name = GetSubcategoryDisplayName(subcatKey),
						Buildings = new List<BuildingEntry>()
					};
					groupMap[subcatKey] = group;
					result.Add(group);
				}
				string label = BuildLabel(def, state);
				group.Buildings.Add(new BuildingEntry { Def = def, State = state, Label = label });
			}

			return result;
		}

		/// <summary>
		/// Returns the full 3-level build tree: categories → subcategories → buildings.
		/// Same visibility filters as GetVisibleCategories and GetGroupedBuildings.
		/// Categories with no visible buildings are excluded.
		/// </summary>
		public static List<CategoryGroup> GetFullBuildTree() {
			var result = new List<CategoryGroup>();
			foreach (var planInfo in TUNING.BUILDINGS.PLANORDER) {
				if (!Game.IsCorrectDlcActiveForCurrentSave(planInfo))
					continue;
				if (planInfo.hideIfNotResearched && !HasAnyResearchedBuilding(planInfo))
					continue;
				var subcategories = GetGroupedBuildings(planInfo.category);
				if (subcategories.Count == 0) continue;
				string name = GetCategoryDisplayName(planInfo.category);
				result.Add(new CategoryGroup {
					Category = planInfo.category,
					DisplayName = name,
					Subcategories = subcategories
				});
			}
			return result;
		}

		/// <summary>
		/// Programmatically select a building in PlanScreen, triggering the
		/// full game chain: ProductInfoScreen configuration, material
		/// auto-selection, and build tool activation.
		/// </summary>
		public static bool SelectBuilding(BuildingDef def, HashedString category) {
			try {
				string categoryName = HashCache.Get().Get(category);
				_selectBuildingInProgress = true;
				try {
					PlanScreen.Instance.OpenCategoryByName(categoryName);
				} finally {
					_selectBuildingInProgress = false;
				}
				if (!PlanScreen.Instance.activeCategoryBuildingToggles.TryGetValue(def, out var toggle)) {
					Util.Log.Warn($"BuildMenuData.SelectBuilding: no toggle for {def.PrefabID}");
					return false;
				}
				SelectedBuildingGameObject.SetValue(PlanScreen.Instance, null);
				PlanScreen.Instance.OnSelectBuilding(toggle.gameObject, def);
				return true;
			} catch (System.Exception ex) {
				Util.Log.Error($"BuildMenuData.SelectBuilding: {ex}");
				return false;
			}
		}

		public static bool IsUtilityBuilding(BuildingDef def) {
			return def.isKAnimTile && def.isUtility;
		}

		// The orientation and flow helpers are in OniAccess/Game/BuildingOrientation.cs.

		/// <summary>
		/// The build panel's material selector for one recipe ingredient slot,
		/// or null past the panel's selectors. Read directly because the panel's
		/// GetSelectedElementAsList Debug.Asserts that every active selector has
		/// a selection, and ONI treats the assertion as a crash.
		/// </summary>
		internal static MaterialSelector GetMaterialSelector(int index) {
			var panel = PlanScreen.Instance.ProductInfoScreen.materialSelectionPanel;
			var selectors = (List<MaterialSelector>)MaterialSelectors.GetValue(panel);
			return index < selectors.Count ? selectors[index] : null;
		}

		/// <summary>
		/// Brief summary of every material slot, e.g. "Iron, 100 kg, Glass,
		/// 100 kg, insufficient". A slot the game left unselected (nothing in
		/// stock covers it) is named by its category.
		/// </summary>
		public static string GetMaterialSummary(BuildingDef def) {
			var recipe = def.CraftRecipe;
			if (recipe == null) return null;
			try {
				var parts = new List<string>();
				for (int i = 0; i < recipe.Ingredients.Count; i++) {
					var ingredient = recipe.Ingredients[i];
					var tag = GetMaterialSelector(i).CurrentSelectedElement;
					string name = tag != null
						? tag.ProperName()
						: GetIngredientCategoryName(ingredient.tag);
					bool sufficient = MaterialSelector.AllowInsufficientMaterialBuild()
						|| (tag != null && ClusterManager.Instance.activeWorld.worldInventory
							.GetAmount(tag, includeRelatedWorlds: true) >= ingredient.amount);
					parts.Add(string.Format(
						sufficient
							? (string)STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_ENTRY
							: (string)STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_INSUFFICIENT,
						name, GameUtil.GetFormattedMass(ingredient.amount)));
				}
				return string.Join(", ", parts.ToArray());
			} catch (System.Exception ex) {
				Util.Log.Error($"BuildMenuData.GetMaterialSummary: {ex}");
				return null;
			}
		}

		/// <summary>
		/// A recipe ingredient's category name; a compound tag such as
		/// "RefinedMetal&amp;Glass" reads as "Refined Metal or Glass".
		/// </summary>
		internal static string GetIngredientCategoryName(Tag tag) {
			string[] parts = tag.ToString().Split('&');
			var names = new string[parts.Length];
			for (int i = 0; i < parts.Length; i++)
				names[i] = parts[i].ToTag().ProperName();
			return string.Join((string)STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_OR, names);
		}

		/// <summary>
		/// Returns the building name and facing direction (no material).
		/// Used for the immediate interrupt announcement; material is queued
		/// separately so the selection panel has time to initialize.
		/// </summary>
		public static string BuildNameAnnouncement(BuildingDef def) {
			string name = def.Name;
			if (def.PermittedRotations == PermittedRotations.Unrotatable)
				return name;
			string dir = GetOrientationName(GetCurrentOrientation(), def);
			if (def.PermittedRotations == PermittedRotations.R90)
				return name + ", " + dir;
			return name + ", " + string.Format(
				(string)STRINGS.ONIACCESS.BUILD_MENU.FACING, dir);
		}

		/// <summary>
		/// Reads the current build tool orientation from the visualizer.
		/// </summary>
		public static Orientation GetCurrentOrientation() {
			if (BuildTool.Instance != null && BuildTool.Instance.visualizer != null) {
				var rot = BuildTool.Instance.visualizer.GetComponent<Rotatable>();
				if (rot != null) return rot.GetOrientation();
			}
			return Orientation.Neutral;
		}

		private static bool HasAnyResearchedBuilding(PlanScreen.PlanInfo planInfo) {
			foreach (var kv in planInfo.buildingAndSubcategoryData) {
				var def = Assets.GetBuildingDef(kv.Key);
				if (def == null) continue;
				if (!def.IsAvailable() || !def.ShouldShowInBuildMenu()
					|| !Game.IsCorrectDlcActiveForCurrentSave(def)) continue;
				var state = PlanScreen.Instance.GetBuildableState(def);
				if (state != PlanScreen.RequirementsState.Tech)
					return true;
			}
			return false;
		}

		private static string GetSubcategoryDisplayName(string subcategoryKey) {
			StringEntry entry;
			if (Strings.TryGet("STRINGS.UI.NEWBUILDCATEGORIES." + subcategoryKey.ToUpper() + ".BUILDMENUTITLE", out entry))
				return entry.String;
			return subcategoryKey;
		}

		private static string GetCategoryDisplayName(HashedString category) {
			string text = HashCache.Get().Get(category).ToUpper();
			string name = Strings.Get("STRINGS.UI.BUILDCATEGORIES." + text + ".NAME");
			return STRINGS.UI.StripLinkFormatting(name);
		}

		private static string BuildLabel(BuildingDef def, PlanScreen.RequirementsState state) {
			string name = def.Name;
			if (!IsUtilityBuilding(def))
				name += ", " + def.WidthInCells + "x" + def.HeightInCells;

			string cost = state != PlanScreen.RequirementsState.Materials
				? FormatCost(def) : null;
			string effect = STRINGS.UI.StripLinkFormatting(def.Effect);

			var sb = new System.Text.StringBuilder(name);
			if (cost != null)
				sb.Append(", ").Append(cost);
			if (!string.IsNullOrEmpty(effect))
				sb.Append(", ").Append(effect);

			if (state == PlanScreen.RequirementsState.Complete)
				return sb.ToString();
			if (state == PlanScreen.RequirementsState.Materials)
				return sb.Append(", ").Append(FormatMissingMaterials(def)).ToString();
			string reason = PlanScreen.GetTooltipForRequirementsState(def, state);
			if (string.IsNullOrEmpty(reason))
				return sb.ToString();
			return sb.Append(", ").Append(reason).ToString();
		}

		private static string FormatCost(BuildingDef def) {
			var ingredients = def.CraftRecipe.Ingredients;
			if (ingredients.Count == 0) return null;
			return FormatIngredientList(ingredients);
		}

		private static string FormatMissingMaterials(BuildingDef def) {
			return (string)STRINGS.UI.PRODUCTINFO_MISSINGRESOURCES_HOVER
				+ ": " + FormatIngredientList(def.CraftRecipe.Ingredients);
		}

		private static string FormatIngredientList(
				System.Collections.Generic.IList<Recipe.Ingredient> ingredients) {
			bool allSameAmount = true;
			float sharedAmount = ingredients.Count > 0 ? ingredients[0].amount : 0f;
			for (int i = 1; i < ingredients.Count; i++) {
				if (ingredients[i].amount != sharedAmount) {
					allSameAmount = false;
					break;
				}
			}

			var sb = new System.Text.StringBuilder();
			for (int i = 0; i < ingredients.Count; i++) {
				if (i > 0) sb.Append(", ");
				sb.Append(ingredients[i].tag.ProperName());
				if (!allSameAmount) {
					sb.Append(' ');
					sb.Append(GameUtil.GetFormattedMass(ingredients[i].amount));
				}
			}
			if (allSameAmount && ingredients.Count > 0) {
				sb.Append(' ');
				sb.Append(GameUtil.GetFormattedMass(sharedAmount));
			}
			return sb.ToString();
		}
	}
}
