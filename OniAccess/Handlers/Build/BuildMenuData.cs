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

		public static string GetOrientationName(
				Orientation orientation, BuildingDef def) {
			if (def.BuildLocationRule == BuildLocationRule.HighWattBridgeTile)
				return orientation == Orientation.R90 || orientation == Orientation.R270
					? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_VERTICAL
					: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_HORIZONTAL;
			if (def.BuildingComplete.GetComponent<TravelTubeBridge>() != null)
				return orientation == Orientation.Neutral
					? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_HORIZONTAL
					: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_VERTICAL;
			bool isHorizontalFlow = IsHorizontalFlowBuilding(def);
			bool isReverseFlow = isHorizontalFlow
				&& def.UseHighEnergyParticleInputPort
				&& def.UseHighEnergyParticleOutputPort;
			return GetOrientationName(
				orientation, def.PermittedRotations,
				isHorizontalFlow, isReverseFlow);
		}

		internal static string GetOrientationName(
				Orientation orientation, PermittedRotations permitted,
				bool horizontalFlow = false, bool reverseFlow = false) {
			switch (permitted) {
				case PermittedRotations.R90:
					return orientation == Orientation.Neutral
						? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_VERTICAL
						: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_HORIZONTAL;
				case PermittedRotations.FlipH:
					return orientation == Orientation.FlipH
						? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_LEFT
						: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_RIGHT;
				case PermittedRotations.FlipV:
					return orientation == Orientation.FlipV
						? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_DOWN
						: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_UP;
				default:
					if (reverseFlow) {
						orientation = orientation switch {
							Orientation.R90 => Orientation.Neutral,
							Orientation.R180 => Orientation.R90,
							Orientation.R270 => Orientation.R180,
							_ => Orientation.R270,
						};
					} else if (horizontalFlow) {
						orientation = orientation switch {
							Orientation.R90 => Orientation.R180,
							Orientation.R180 => Orientation.R270,
							Orientation.R270 => Orientation.Neutral,
							_ => Orientation.R90,
						};
					}
					switch (orientation) {
						case Orientation.R90: return (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_RIGHT;
						case Orientation.R180: return (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_DOWN;
						case Orientation.R270: return (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_LEFT;
						default: return (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_UP;
					}
			}
		}

		/// <summary>
		/// Returns the placement offset with minimum x — the input end of a
		/// horizontal flow building at Neutral orientation.
		/// </summary>
		internal static CellOffset InputEndOffset(BuildingDef def) {
			int minX = int.MaxValue;
			CellOffset result = default;
			foreach (var offset in def.PlacementOffsets) {
				if (offset.x < minX) {
					minX = offset.x;
					result = offset;
				}
			}
			return result;
		}

		internal static bool IsHorizontalFlowBuilding(BuildingDef def) {
			if (def.ObjectLayer == ObjectLayer.LogicGate)
				return true;
			if (def.WidthInCells <= def.HeightInCells)
				return false;
			if (def.InputConduitType != ConduitType.None || def.OutputConduitType != ConduitType.None)
				return true;
			if (def.BuildLocationRule == BuildLocationRule.WireBridge
				|| def.BuildLocationRule == BuildLocationRule.HighWattBridgeTile)
				return true;
			if (def.UseHighEnergyParticleInputPort && def.UseHighEnergyParticleOutputPort)
				return true;
			return false;
		}

		/// <summary>
		/// A vertical flow-through building: taller than wide, fully
		/// rotatable, with conduit input and output at opposite ends.
		/// Matches the valve family (valves, limit valves, shutoffs)
		/// and no other game buildings.
		/// </summary>
		internal static bool IsVerticalFlowBuilding(BuildingDef def) {
			return def.WidthInCells < def.HeightInCells
				&& def.InputConduitType != ConduitType.None
				&& def.OutputConduitType != ConduitType.None
				&& def.PermittedRotations == PermittedRotations.R360;
		}

		/// <summary>
		/// Flow buildings anchor the cursor, extents, and port descriptions
		/// on their input-end cell instead of the bottom-left corner.
		/// </summary>
		internal static bool IsFlowBuilding(BuildingDef def) {
			return IsHorizontalFlowBuilding(def) || IsVerticalFlowBuilding(def);
		}

		/// <summary>
		/// Unrotated input-end cell of a flow building. Vertical flow
		/// buildings always declare their input via UtilityInputOffset;
		/// horizontal flow includes logic gates and wire bridges, which
		/// do not, so their input end is the leftmost placement offset.
		/// </summary>
		internal static CellOffset FlowInputOffset(BuildingDef def) {
			return IsVerticalFlowBuilding(def)
				? def.UtilityInputOffset
				: InputEndOffset(def);
		}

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
					var selector = GetMaterialSelector(i);
					var tag = selector.CurrentSelectedElement;
					string name = tag != null
						? tag.ProperName()
						: GetIngredientCategoryName(ingredient.tag);
					// The game's own test: sandbox mode and instant build
					// need no stock.
					bool sufficient = tag != null
						? selector.IsEnoughMass(tag)
						: MaterialSelector.AllowInsufficientMaterialBuild();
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
