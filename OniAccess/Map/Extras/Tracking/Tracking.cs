using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Speech;
using UnityEngine;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// Duplicant and robot tracking: the bracket keys walk the living
	/// duplicants (or, with Shift, the bots) of the active world, and the
	/// Backslash keys act on the one last walked to: jump to it or open its
	/// details, follow it with the camera, or check whether it can reach the
	/// cursor.
	///
	/// The thing walked to is kept as a reference to the live object, so the
	/// walk goes on from it whatever the game does to the list. Everything
	/// spoken is read from the game when the key is pressed.
	/// </summary>
	internal static class Tracking {
		/// <summary>One of the two kinds of thing the keys walk.</summary>
		private sealed class Walk {
			/// <summary>The things, in the order they are walked.</summary>
			public readonly Func<List<GameObject>> List;
			/// <summary>What is said when there are none.</summary>
			public readonly Func<string> None;
			/// <summary>The thing last walked to.</summary>
			public GameObject Kept;

			public Walk(Func<List<GameObject>> list, Func<string> none) {
				List = list;
				None = none;
			}
		}

		private static readonly Walk _duplicants = new Walk(Duplicants, () => STRINGS.ONIACCESS.DUPES.NO_DUPLICANTS);
		private static readonly Walk _bots = new Walk(Bots, () => STRINGS.ONIACCESS.BOTS.NO_BOTS);

		// The walk the Backslash keys act on: the one last taken.
		private static Walk _walk = _duplicants;

		internal static void RegisterInput() {
			// [ and ] are the game's BuildingUtility2 and 3 in its building context, not on the map.
			InputManager.Register("map.duplicant_previous", () => STRINGS.ONIACCESS.DUPES.HELP_CYCLE, MapInput.Category, () => Cycle(_duplicants, -1))
				.AddBinding(KeyCode.LeftBracket);
			InputManager.Register("map.duplicant_next", () => STRINGS.ONIACCESS.DUPES.HELP_CYCLE, MapInput.Category, () => Cycle(_duplicants, 1))
				.AddBinding(KeyCode.RightBracket);
			InputManager.Register("map.bot_previous", () => STRINGS.ONIACCESS.BOTS.HELP_CYCLE, MapInput.Category, () => Cycle(_bots, -1))
				.AddBinding(KeyCode.LeftBracket, shift: true);
			InputManager.Register("map.bot_next", () => STRINGS.ONIACCESS.BOTS.HELP_CYCLE, MapInput.Category, () => Cycle(_bots, 1))
				.AddBinding(KeyCode.RightBracket, shift: true);
			// \ is the game's BuildingUtility1 in its building context, not on the map.
			InputManager.Register("map.tracked_jump", () => STRINGS.ONIACCESS.DUPES.HELP_JUMP, MapInput.Category, JumpOrSelect)
				.AddBinding(KeyCode.Backslash);
			// Ctrl+Shift+\ as well: 1Password on Windows takes Ctrl+\ for autofill.
			InputManager.Register("map.tracked_follow", () => STRINGS.ONIACCESS.DUPES.FOLLOW.HELP_FOLLOW, MapInput.Category, StartFollow)
				.AddBinding(KeyCode.Backslash, ctrl: true)
				.AddBinding(KeyCode.Backslash, ctrl: true, shift: true);
			InputManager.Register("map.tracked_path", () => STRINGS.ONIACCESS.DUPES.HELP_CHECK_PATH, MapInput.Category, CheckPath)
				.AddBinding(KeyCode.Backslash, shift: true);
		}

		// ---- the lists ----

		/// <summary>The living duplicants of the active world, in the game's order.</summary>
		private static List<GameObject> Duplicants() {
			var list = new List<GameObject>();
			foreach (var minion in Components.LiveMinionIdentities.GetWorldItems(ClusterManager.Instance.activeWorldId))
				list.Add(minion.gameObject);
			return list;
		}

		/// <summary>
		/// The bots of the active world: every brain tagged as a robot (Sweepy,
		/// the rovers, the Biobot, Flydo) and every Remote Worker out of its
		/// dock. In the order the game made them, so the walk and the numbers of
		/// same-named bots stay put.
		/// </summary>
		private static List<GameObject> Bots() {
			int worldId = ClusterManager.Instance.activeWorldId;
			var list = new List<GameObject>();
			foreach (var brain in Components.Brains.GetWorldItems(worldId))
				if (brain.HasTag(GameTags.Robot)) list.Add(brain.gameObject);
			foreach (var dock in Components.RemoteWorkerDocks.GetItems(worldId)) {
				var worker = dock.RemoteWorker;
				if (worker == null || worker.Docked) continue;
				if (!list.Contains(worker.gameObject)) list.Add(worker.gameObject);
			}
			list.Sort((a, b) => a.GetComponent<KPrefabID>().InstanceID.CompareTo(b.GetComponent<KPrefabID>().InstanceID));
			return list;
		}

		// ---- the keys ----

		private static void Cycle(Walk walk, int direction) {
			_walk = walk;
			var list = walk.List();
			if (list.Count == 0) {
				MapInput.Refuse(walk.None());
				return;
			}
			int index = walk.Kept == null ? -1 : list.IndexOf(walk.Kept);
			// From nothing (or from one that is gone) the walk starts at an end.
			index = index < 0
				? (direction > 0 ? 0 : list.Count - 1)
				: ((index + direction) % list.Count + list.Count) % list.Count;
			var next = list[index];
			walk.Kept = next;
			Tts.Speak(TrackedLines.Announcement(next, list, TileCursor.Cell), SpeechKind.KeyAnswer);
			// A follow the mod started moves to the new one, without a word of its
			// own: the line above says who it is.
			if (Following.IsModFollow) Following.Follow(next);
		}

		// The thing the Backslash keys act on: the one walked to while it is
		// still in the list, else the first. With none the key is refused.
		private static bool TryTarget(out GameObject target, out List<GameObject> list) {
			list = _walk.List();
			target = null;
			if (list.Count == 0) {
				MapInput.Refuse(_walk.None());
				return false;
			}
			target = _walk.Kept != null && list.Contains(_walk.Kept) ? _walk.Kept : list[0];
			return true;
		}

		private static void JumpOrSelect() {
			if (!TryTarget(out var target, out _)) {
				TileCursor.Stay(MoveCause.Jump);
				return;
			}
			int from = TileCursor.Cell;
			int cell = Grid.PosToCell(target);
			// On its cell: open its details. The return point stays where the
			// jump to it came from.
			if (cell == from) {
				Select(target);
				TileCursor.Stay(MoveCause.Jump);
				return;
			}
			// Armed whether or not the cursor moves, as the scanner's teleport is.
			// A cell outside the active world's bounds: the jump goes nowhere and says nothing.
			ReturnPoint.Arm(from);
			TileCursor.JumpTo(cell, MoveCause.Jump);
		}

		/// <summary>
		/// Select a thing and open its details. The select tool comes back first
		/// if another tool is active. Selecting nothing first makes the details
		/// screen open even when the thing was already selected.
		/// </summary>
		internal static void Select(GameObject target) {
			if (!(PlayerController.Instance.ActiveTool is SelectTool)) SelectTool.Instance.Activate();
			// SelectTool.Select is an allowed direct call: selecting an entity
			// from a mod list, where the game's own route is a click on the cell.
			SelectTool.Instance.Select(null);
			SelectTool.Instance.Select(target.GetComponent<KSelectable>());
		}

		private static void StartFollow() {
			if (!TryTarget(out var target, out var list)) return;
			Following.Follow(target);
			Tts.Speak(string.Format(STRINGS.ONIACCESS.DUPES.FOLLOW.FOLLOWING, TrackedLines.Name(target, list)), SpeechKind.KeyAnswer);
		}

		private static void CheckPath() {
			if (TryTarget(out var target, out _))
				Tts.Speak(PathCheck.Check(target, TileCursor.Cell), SpeechKind.KeyAnswer);
		}

		internal static void Reset() {
			_walk = _duplicants;
			_duplicants.Kept = null;
			_bots.Kept = null;
		}
	}
}
