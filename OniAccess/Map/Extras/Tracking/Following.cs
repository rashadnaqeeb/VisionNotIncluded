using System;
using OniAccess.Events;
using OniAccess.GameHelpers;
using OniAccess.UI.Controls;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// What the game's camera follows, and what is said about it while it does.
	///
	/// The game keeps one follow target (<c>CameraController.followTarget</c>),
	/// set by the mod's follow key or by the game's own Follow Cam button on a
	/// duplicant, critter or bot. Whatever set it, while there is one its
	/// status items coming and going and its new errands are events, and for
	/// a duplicant so is putting on or taking off a suit. The target is read
	/// every frame; the listeners move with it and are dropped when the follow
	/// ends (any move of the cursor snaps the camera, which ends it).
	/// </summary>
	internal static class Following {
		// The object the listeners are on, and whether the mod asked for it.
		private static GameObject _target;
		private static GameObject _requested;
		// The errand last said: the game can begin the same chore again, which
		// is not news. Another chore of the same kind (the next tile to dig) is.
		private static Chore _lastChore;
		private static bool _isDuplicant;
		private static readonly Action<StatusItemGroup.Entry, StatusItemCategory> OnStatusAdded = StatusAdded;
		private static readonly Action<StatusItemGroup.Entry, bool> OnStatusRemoved = StatusRemoved;
		private static readonly GameEventSubscription _errand = new GameEventSubscription();
		private static readonly GameEventSubscription _equipped = new GameEventSubscription();
		private static readonly GameEventSubscription _unequipped = new GameEventSubscription();

		/// <summary>Whether the camera follows what the mod's follow key (or a
		/// tracking key during a follow) asked it to.</summary>
		internal static bool IsModFollow => _target != null && _target == _requested;

		/// <summary>
		/// Make the camera follow a thing. With the thing selected, the game's
		/// own Follow Cam button is pressed. Otherwise there is no control to
		/// press, and the camera is told directly.
		/// </summary>
		internal static void Follow(GameObject target) {
			_requested = target;
			var camera = CameraController.Instance;
			if (camera.followTarget == target.transform) return; // the button would turn it off
			var button = FollowCamButton(target);
			if (button != null) {
				if (!Press.Click(button))
					Log.Error("Following: the Follow Cam button of " + target + " could not be pressed");
				return;
			}
			// CameraController.SetFollowTarget is an allowed direct call: the
			// Follow Cam button exists only while the thing is selected.
			camera.SetFollowTarget(target.transform);
		}

		// The user menu's Follow Cam button, while the menu shows the thing's buttons.
		private static KButton FollowCamButton(GameObject target) {
			var selected = SelectTool.Instance.selected;
			if (selected == null || selected.gameObject != target) return null;
			var menu = RootMenu.Instance.userMenu;
			if (menu.selected != target) return null;
			foreach (var info in menu.buttonInfos)
				if (info != null && info.iconName == "action_follow_cam" && info.buttonGo != null)
					return info.buttonGo.GetComponent<KButton>();
			return null;
		}

		/// <summary>Every frame: move the listeners to what the camera follows now.</summary>
		internal static void Tick() {
			var followed = CameraController.Instance.followTarget;
			var now = followed == null ? null : followed.gameObject;
			// By reference: a target destroyed while followed equals null to Unity.
			if (ReferenceEquals(now, _target)) return;
			Detach();
			if (now == null) {
				_requested = null;
				return;
			}
			Attach(now);
		}

		private static void Attach(GameObject target) {
			_target = target;
			_lastChore = null;
			_isDuplicant = target.GetComponent<MinionIdentity>() != null;
			var group = target.GetComponent<KSelectable>().GetStatusItemGroup();
			group.OnAddStatusItem += OnStatusAdded;
			group.OnRemoveStatusItem += OnStatusRemoved;
			_errand.Subscribe(target, (int)GameHashes.BeginChore, ErrandBegun);
			if (_isDuplicant) {
				_equipped.Subscribe(target, (int)GameHashes.EquippedItemEquipper, data => SuitChanged(data, true));
				_unequipped.Subscribe(target, (int)GameHashes.UnequippedItemEquipper, data => SuitChanged(data, false));
			}
		}

		private static void Detach() {
			if (_target is null) return;
			// A target destroyed while followed took its status group and its event system with it.
			if (_target != null) {
				var group = _target.GetComponent<KSelectable>().GetStatusItemGroup();
				group.OnAddStatusItem -= OnStatusAdded;
				group.OnRemoveStatusItem -= OnStatusRemoved;
			}
			_errand.Unsubscribe();
			_equipped.Unsubscribe();
			_unequipped.Unsubscribe();
			_target = null;
		}

		private static EventPlace Place() {
			int cell = Grid.PosToCell(_target);
			return new EventPlace(Grid.IsValidCell(cell) ? Grid.WorldIdx[cell] : ClusterManager.Instance.activeWorldId, cell);
		}

		// A duplicant's main status is its errand, which ErrandBegun says.
		private static bool Skipped(StatusItemCategory category) =>
			_isDuplicant && category == Db.Get().StatusItemCategories.Main;

		private static void StatusAdded(StatusItemGroup.Entry entry, StatusItemCategory category) {
			try {
				string name = entry.GetName();
				// A status the game shows with no name says nothing.
				if (Skipped(category) || string.IsNullOrWhiteSpace(name)) return;
				EventDispatcher.Raise(ExtrasEvents.FollowStatus, name, Place());
			} catch (Exception e) {
				Log.Error("Following: a status added to " + _target + " could not be announced: " + e);
			}
		}

		private static void StatusRemoved(StatusItemGroup.Entry entry, bool immediate) {
			try {
				string name = entry.GetName();
				if (Skipped(entry.category) || string.IsNullOrWhiteSpace(name)) return;
				EventDispatcher.Raise(ExtrasEvents.FollowStatus, string.Format(STRINGS.ONIACCESS.DUPES.FOLLOW.STATUS_ENDED, name), Place());
			} catch (Exception e) {
				Log.Error("Following: a status removed from " + _target + " could not be announced: " + e);
			}
		}

		private static void ErrandBegun(object data) {
			try {
				// Every errand begun is said, as 1.8.2 did ("idle" when there is
				// none), except the same chore beginning again.
				var driver = _target.GetComponent<ChoreDriver>();
				var chore = driver == null ? null : driver.GetCurrentChore();
				if (chore != null && chore == _lastChore) return;
				_lastChore = chore;
				EventDispatcher.Raise(ExtrasEvents.FollowErrand, TrackedLines.Errand(_target), Place());
			} catch (Exception e) {
				Log.Error("Following: the new errand of " + _target + " could not be announced: " + e);
			}
		}

		private static void SuitChanged(object data, bool on) {
			try {
				var prefab = data as KPrefabID;
				if (!WornSuit.IsSuit(prefab)) return;
				string name = prefab.GetComponent<Equippable>().def.Name;
				EventDispatcher.Raise(ExtrasEvents.FollowSuit, on ? name : string.Format(STRINGS.ONIACCESS.DUPES.FOLLOW.STATUS_ENDED, name), Place());
			} catch (Exception e) {
				Log.Error("Following: a suit change of " + _target + " could not be announced: " + e);
			}
		}

		internal static void Reset() {
			Detach();
			_requested = null;
			_lastChore = null;
		}
	}
}
