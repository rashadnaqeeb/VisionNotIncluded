using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// Live data for the resource browser and the pinned resources key, read from the active
	/// world's inventory on every call. <c>ResourceCategoryScreen</c> is not used: it exists
	/// only while the sidebar panel is shown.
	/// </summary>
	internal static class ResourceHelper {
		/// <summary>A category: "name: total[, rising or falling]".</summary>
		internal static string BuildCategoryLabel(Tag categoryTag) {
			var measure = GameTags.DisplayAsCalories.Contains(categoryTag) ? GameUtil.MeasureUnit.kcal
				: GameTags.DisplayAsUnits.Contains(categoryTag) ? GameUtil.MeasureUnit.quantity
				: GameUtil.MeasureUnit.mass;
			var worldInventory = ClusterManager.Instance.activeWorld.worldInventory;
			// Food totals through the ration tracker, as the game's own food readouts do.
			float total = measure == GameUtil.MeasureUnit.kcal
				? WorldResourceAmountTracker<RationTracker>.Get().CountAmount(null, worldInventory)
				: worldInventory.GetTotalAmount(categoryTag, false);
			string label = categoryTag.ProperNameStripLink() + ": " + FormatAmount(total, measure);
			string trend = GetTrendWord(categoryTag);
			return trend != null ? label + ", " + trend : label;
		}

		/// <summary>A resource: "name: total[, reserved, available or overdrawn][, rising or
		/// falling]".</summary>
		internal static string BuildResourceLabel(Tag resourceTag) {
			var world = ClusterManager.Instance.activeWorld;
			var measure = GetMeasure(resourceTag);
			float perUnit = PerUnit(resourceTag, measure);
			float total = world.worldInventory.GetTotalAmount(resourceTag, false) * perUnit;
			float reserved = MaterialNeeds.GetAmount(resourceTag, world.id, false) * perUnit;

			string label = resourceTag.ProperNameStripLink() + ": " + FormatAmount(total, measure);
			if (reserved > 0f) {
				label += ", " + string.Format(STRINGS.ONIACCESS.RESOURCES.RESERVED_AMOUNT, FormatAmount(reserved, measure));
				float available = total - reserved;
				label += ", " + string.Format(available < 0f
					? STRINGS.ONIACCESS.RESOURCES.OVERDRAWN_AMOUNT
					: STRINGS.ONIACCESS.RESOURCES.AVAILABLE_AMOUNT, FormatAmount(available, measure));
			}

			string trend = GetTrendWord(resourceTag);
			return trend != null ? label + ", " + trend : label;
		}

		// A food counted in calories is so many calories a unit, as the game's
		// ResourceEntry.GetAmounts converts it.
		private static float PerUnit(Tag resourceTag, GameUtil.MeasureUnit measure) =>
			measure == GameUtil.MeasureUnit.kcal ? EdiblesManager.GetFoodInfo(resourceTag.Name)?.CaloriesPerUnit ?? 1f : 1f;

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
		/// "rising", "falling", or null for neither: the average of the last 30 seconds
		/// against that of the last 150. <c>Tracker.GetDelta</c> is not used: its -1 for
		/// a tracker that lacks 150 seconds of history makes a false rise.
		/// </summary>
		private static string GetTrendWord(Tag tag) {
			var tracker = TrackerTool.Instance.GetResourceStatistic(ClusterManager.Instance.activeWorldId, tag);
			if (tracker == null) return null;

			float longer = tracker.GetAverageValue(150f);
			float diff = tracker.GetAverageValue(30f) - longer;
			// A difference under 1% of the longer average, or under 0.5, is noise.
			float threshold = Mathf.Max(0.5f, Mathf.Abs(longer) * 0.01f);
			if (diff > threshold) return STRINGS.ONIACCESS.RESOURCES.RISING;
			if (diff < -threshold) return STRINGS.ONIACCESS.RESOURCES.FALLING;
			return null;
		}

		/// <summary>The pinned resources with their amounts, or that there are none.</summary>
		internal static string BuildPinnedSpeech() {
			var worldInventory = ClusterManager.Instance.activeWorld.worldInventory;
			if (worldInventory.pinnedResources.Count == 0)
				return STRINGS.ONIACCESS.RESOURCES.NO_PINNED;

			var parts = new List<string>();
			foreach (var tag in worldInventory.pinnedResources) {
				var measure = GetMeasure(tag);
				float amount = measure == GameUtil.MeasureUnit.kcal
					? WorldResourceAmountTracker<RationTracker>.Get().CountAmountForItemWithID(tag.Name, worldInventory)
					: worldInventory.GetTotalAmount(tag, false);
				parts.Add(tag.ProperNameStripLink() + ": " + FormatAmount(amount, measure));
			}
			return string.Join(". ", parts);
		}

		/// <summary>The unit the game's resource screen shows a resource in, from the
		/// category it lists the resource under.</summary>
		internal static GameUtil.MeasureUnit GetMeasure(Tag resourceTag) =>
			AllResourcesScreen.Instance.units.TryGetValue(resourceTag, out var unit) ? unit : GameUtil.MeasureUnit.mass;

		/// <summary>Where a resource lies on the active world, one entry per cell, largest
		/// first. What the game keeps in private storage is left out.</summary>
		internal static List<InstanceEntry> GetInstances(Tag resourceTag) {
			var result = new List<InstanceEntry>();
			var worldInventory = ClusterManager.Instance.activeWorld.worldInventory;
			var pickupables = worldInventory.GetPickupables(resourceTag);
			if (pickupables == null) return result;

			float perUnit = PerUnit(resourceTag, GetMeasure(resourceTag));
			var cellMap = new Dictionary<int, InstanceEntry>();
			int worldId = ClusterManager.Instance.activeWorld.id;

			foreach (var p in pickupables) {
				if (p.KPrefabID.HasTag(GameTags.StoredPrivate)) continue;
				if (p.GetMyWorldId() != worldId) continue;

				int cell = Grid.PosToCell(p.transform.GetPosition());
				if (!Grid.IsValidCell(cell)) continue;

				if (!cellMap.TryGetValue(cell, out var entry)) {
					entry = new InstanceEntry { Cell = cell, Building = p.storage != null ? p.storage.gameObject : null };
					cellMap[cell] = entry;
				}
				entry.Amount += p.TotalAmount * perUnit;
			}

			result.AddRange(cellMap.Values);
			result.Sort((a, b) => b.Amount.CompareTo(a.Amount));
			return result;
		}

		internal sealed class InstanceEntry {
			internal int Cell;
			internal float Amount;
			/// <summary>What holds it, or null for one lying loose.</summary>
			internal GameObject Building;
		}
	}
}
