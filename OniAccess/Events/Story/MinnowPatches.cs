using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Events.Story {
	/// <summary>
	/// The Minnow quest's completion sequence (Aquatic pack). Acknowledging a
	/// completed site drops its rewards there and, for any but the last site,
	/// reveals the next one and pans the camera to it while the player's input
	/// is locked. Both are seen only.
	/// </summary>
	[HarmonyPatch(typeof(MinnowImperativePOIStates), nameof(MinnowImperativePOIStates.SpawnReward))]
	internal static class MinnowImperativePOIStates_SpawnReward_Patch {
		private static void Prefix(MinnowImperativePOIStates.Instance smi, out HashSet<int> __state) {
			var before = new HashSet<int>();
			foreach (int cell in RewardCells(smi))
				Pickupables(cell, go => before.Add(go.GetInstanceID()));
			__state = before;
		}

		private static void Postfix(MinnowImperativePOIStates.Instance smi, HashSet<int> __state) {
			Game.Instance.StartCoroutine(AnnounceAfterSpawn(smi, __state));
		}

		// The rewards register on the grid in their OnSpawn, a frame after
		// SpawnReward makes them, so the difference is taken a frame later.
		private static IEnumerator AnnounceAfterSpawn(MinnowImperativePOIStates.Instance smi, HashSet<int> before) {
			yield return null;
			var counts = new Dictionary<string, int>();
			var order = new List<string>();
			foreach (int cell in RewardCells(smi))
				Pickupables(cell, go => {
					if (before.Contains(go.GetInstanceID())) return;
					string name = DebrisNameHelper.GetDisplayName(go);
					if (!counts.TryGetValue(name, out int n)) order.Add(name);
					counts[name] = n + 1;
				});
			if (order.Count == 0) {
				// The player hears nothing of the rewards.
				Log.Error("Minnow quest: no reward was found at the site a frame after SpawnReward");
				yield break;
			}
			var parts = new List<string>();
			foreach (string name in order)
				parts.Add(counts[name] > 1 ? string.Format(STRINGS.ONIACCESS.MINNOW.REWARD_COUNT, counts[name], name) : name);
			int site = Grid.PosToCell(smi.gameObject);
			EventDispatcher.Raise(GameEvents.MinnowRewards,
				string.Format(STRINGS.ONIACCESS.MINNOW.REWARDS, string.Join(", ", parts)),
				new EventPlace(smi.gameObject.GetMyWorldId(), site));
		}

		// SpawnReward drops the items on the site's cell and one cell to each side.
		private static int[] RewardCells(MinnowImperativePOIStates.Instance smi) {
			int cell = Grid.PosToCell(smi.gameObject);
			return new[] { cell, Grid.CellLeft(cell), Grid.CellRight(cell) };
		}

		private static void Pickupables(int cell, System.Action<GameObject> visit) {
			if (!Grid.IsValidCell(cell)) return;
			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (go == null) return;
			var item = go.GetComponent<Pickupable>().objectLayerListItem;
			while (item != null) {
				var itemGo = item.gameObject;
				item = item.nextItem;
				if (itemGo != null) visit(itemGo);
			}
		}
	}

	/// <summary>The next quest site, revealed: its name and its distance from
	/// the cursor. The three sites share one name, so the first site's string
	/// names the next one before it exists.</summary>
	[HarmonyPatch(typeof(MinnowImperativePOIStates.Instance), nameof(MinnowImperativePOIStates.Instance.FindNextUncompletedPOIPosition))]
	internal static class MinnowImperativePOIStates_FindNextUncompletedPOIPosition_Patch {
		private static void Postfix(bool __result, Vector3 position) {
			if (!__result) return;
			int cell = Grid.PosToCell(position);
			string distance = GridDistance.FormatDistance(TileCursor.Cell, cell);
			EventDispatcher.Raise(GameEvents.MinnowNextSite,
				string.Format(STRINGS.ONIACCESS.MINNOW.NEXT_SITE, STRINGS.BUILDINGS.PREFABS.MINNOW_IMPERATIVE_POI_A.NAME, distance),
				new EventPlace(Grid.WorldIdx[cell], cell));
		}
	}
}
