using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// Live data for the resource browser and the pinned resources key, read from the active
	/// world's inventory on every call. <c>ResourceCategoryScreen</c> is not used: it exists
	/// only while the sidebar panel is shown.
	/// </summary>
	internal static class ResourceHelper {

		/// <summary>
		/// Builds a speech label for a category at level 0.
		/// Format: "{name}: {total}[, rising/falling]"
		/// </summary>
		internal static string BuildCategoryLabel(Tag categoryTag) {
			var measure = GetMeasure(categoryTag);
			var worldInventory = ClusterManager.Instance.activeWorld.worldInventory;
			// Food totals through the ration tracker, as the game's own food readouts do.
			float total = measure == GameUtil.MeasureUnit.kcal
				? WorldResourceAmountTracker<RationTracker>.Get().CountAmount(null, worldInventory)
				: worldInventory.GetTotalAmount(categoryTag, false);
			string label = categoryTag.ProperNameStripLink() + ": " + FormatAmount(total, measure);
			string trend = GetTrendWord(categoryTag);
			return trend != null ? label + ", " + trend : label;
		}

		/// <summary>
		/// Builds a speech label for a resource at level 1.
		/// Shows total, reserved (if any), available/overdrawn, and trend.
		/// Format: "{name}: {total}[, {reserved} reserved, {available} available][, trend]"
		///
		/// Calorie amounts are converted via CaloriesPerUnit, matching the
		/// game's ResourceEntry.GetAmounts conversion.
		/// </summary>
		internal static string BuildResourceLabel(Tag resourceTag, GameUtil.MeasureUnit measure) {
			string name = resourceTag.ProperNameStripLink();
			var worldInventory = ClusterManager.Instance.activeWorld.worldInventory;

			float total;
			float reserved;
			if (measure == GameUtil.MeasureUnit.kcal) {
				var foodInfo = EdiblesManager.GetFoodInfo(resourceTag.Name);
				float calsPerUnit = foodInfo != null ? foodInfo.CaloriesPerUnit : 1f;
				total = worldInventory.GetTotalAmount(resourceTag, false) * calsPerUnit;
				reserved = MaterialNeeds.GetAmount(resourceTag,
					ClusterManager.Instance.activeWorld.id, false) * calsPerUnit;
			} else {
				total = worldInventory.GetTotalAmount(resourceTag, false);
				reserved = MaterialNeeds.GetAmount(resourceTag,
					ClusterManager.Instance.activeWorld.id, false);
			}

			string label = name + ": " + FormatAmount(total, measure);
			if (reserved > 0f) {
				label += ", " + FormatAmount(reserved, measure) + " " +
					(string)STRINGS.ONIACCESS.RESOURCES.RESERVED;
				float available = total - reserved;
				string word = available < 0f
					? (string)STRINGS.ONIACCESS.RESOURCES.OVERDRAWN
					: (string)STRINGS.ONIACCESS.RESOURCES.AVAILABLE;
				label += ", " + FormatAmount(available, measure) + " " + word;
			}

			string trend = GetTrendWord(resourceTag);
			if (trend != null)
				label += ", " + trend;

			return label;
		}

		/// <summary>
		/// Format a float amount according to measure unit.
		/// </summary>
		internal static string FormatAmount(float amount, GameUtil.MeasureUnit measure) {
			switch (measure) {
				case GameUtil.MeasureUnit.mass:
					return GameUtil.GetFormattedMass(amount);
				case GameUtil.MeasureUnit.kcal:
					return GameUtil.GetFormattedCalories(amount);
				case GameUtil.MeasureUnit.quantity:
					return GameUtil.GetFormattedUnits(amount);
				default:
					return amount.ToString();
			}
		}

		/// <summary>
		/// Returns "rising", "falling", or null (stable/insufficient data).
		///
		/// Avoids Tracker.GetDelta which has a -1 sentinel that produces
		/// bogus positive deltas when the tracker lacks 150s of history.
		/// Instead compares recent average (last 30s) to longer-term
		/// average (last 150s). A meaningful divergence indicates a trend.
		/// </summary>
		internal static string GetTrendWord(Tag tag) {
			var tracker = TrackerTool.Instance.GetResourceStatistic(
				ClusterManager.Instance.activeWorldId, tag);
			if (tracker == null) return null;

			float recent = tracker.GetAverageValue(30f);
			float longer = tracker.GetAverageValue(150f);
			float diff = recent - longer;

			// Ignore differences smaller than 1% of the longer-term average,
			// with a floor of 0.5 to filter noise on small amounts.
			float threshold = Mathf.Max(0.5f, Mathf.Abs(longer) * 0.01f);
			if (diff > threshold) return (string)STRINGS.ONIACCESS.RESOURCES.RISING;
			if (diff < -threshold) return (string)STRINGS.ONIACCESS.RESOURCES.FALLING;
			return null;
		}

		/// <summary>
		/// Returns the measure unit for a category tag using the same
		/// tag sets the game uses (GameTags.DisplayAsCalories, DisplayAsUnits).
		/// </summary>
		internal static GameUtil.MeasureUnit GetMeasure(Tag categoryTag) {
			if (GameTags.DisplayAsCalories.Contains(categoryTag))
				return GameUtil.MeasureUnit.kcal;
			if (GameTags.DisplayAsUnits.Contains(categoryTag))
				return GameUtil.MeasureUnit.quantity;
			return GameUtil.MeasureUnit.mass;
		}

		/// <summary>
		/// Builds a speech block for reading pinned resources.
		/// Returns NO_PINNED message if no resources are pinned.
		/// </summary>
		internal static string BuildPinnedSpeech() {
			var worldInventory = ClusterManager.Instance.activeWorld.worldInventory;
			if (worldInventory.pinnedResources.Count == 0)
				return (string)STRINGS.ONIACCESS.RESOURCES.NO_PINNED;

			var sb = new System.Text.StringBuilder();
			foreach (var tag in worldInventory.pinnedResources) {
				if (sb.Length > 0) sb.Append(". ");
				string name = tag.ProperNameStripLink();
				var measure = GetMeasureForResource(tag);
				float amount;
				if (measure == GameUtil.MeasureUnit.kcal) {
					amount = WorldResourceAmountTracker<RationTracker>.Get()
						.CountAmountForItemWithID(tag.Name, worldInventory);
				} else {
					amount = worldInventory.GetTotalAmount(tag, false);
				}
				sb.Append(name).Append(": ").Append(FormatAmount(amount, measure));
			}
			return sb.ToString();
		}

		/// <summary>The unit the game's resource screen shows a resource in, from the
		/// category it lists the resource under.</summary>
		internal static GameUtil.MeasureUnit GetMeasureForResource(Tag resourceTag) =>
			AllResourcesScreen.Instance.units.TryGetValue(resourceTag, out var unit) ? unit : GameUtil.MeasureUnit.mass;

		/// <summary>
		/// Returns the current pinned resources sorted alphabetically.
		/// </summary>
		internal static List<Tag> GetPinnedResources() {
			var pinned = ClusterManager.Instance.activeWorld.worldInventory.pinnedResources;
			var result = new List<Tag>(pinned);
			result.Sort((a, b) =>
				a.ProperNameStripLink().CompareTo(b.ProperNameStripLink()));
			return result;
		}

		/// <summary>
		/// Collects pickupable instances for a resource tag, deduplicated by cell.
		/// Excludes StoredPrivate items and items on other worlds. Largest first.
		/// </summary>
		internal static List<InstanceEntry> GetInstances(Tag resourceTag) {
			var result = new List<InstanceEntry>();
			var worldInventory = ClusterManager.Instance.activeWorld.worldInventory;
			var pickupables = worldInventory.GetPickupables(resourceTag);
			if (pickupables == null) return result;

			var food = EdiblesManager.GetFoodInfo(resourceTag.Name);
			float calories = food != null && GetMeasureForResource(resourceTag) == GameUtil.MeasureUnit.kcal ? food.CaloriesPerUnit : 1f;
			var cellMap = new Dictionary<int, InstanceEntry>();
			int worldId = ClusterManager.Instance.activeWorld.id;

			foreach (var p in pickupables) {
				if (p.KPrefabID.HasTag(GameTags.StoredPrivate)) continue;
				if (p.GetMyWorldId() != worldId) continue;

				int cell = Grid.PosToCell(p.transform.GetPosition());
				if (!Grid.IsValidCell(cell)) continue;

				if (!cellMap.TryGetValue(cell, out var entry)) {
					GameObject building = null;
					if (p.storage != null)
						building = p.storage.gameObject;
					entry = new InstanceEntry(cell, 0f, building);
					cellMap[cell] = entry;
				}
				// A food is counted in calories, as its resource row is: units times calories per unit.
				entry.Amount += p.TotalAmount * calories;
			}

			result.AddRange(cellMap.Values);
			result.Sort((a, b) => b.Amount.CompareTo(a.Amount));
			return result;
		}

		internal class InstanceEntry {
			internal int Cell;
			internal float Amount;
			internal GameObject Building;

			internal InstanceEntry(int cell, float amount, GameObject building) {
				Cell = cell;
				Amount = amount;
				Building = building;
			}
		}
	}
}
