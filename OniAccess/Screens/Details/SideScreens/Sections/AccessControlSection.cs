using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using ACCESS = STRINGS.ONIACCESS.ACCESS_CONTROL;
using GAME_ACCESS = STRINGS.UI.UISIDESCREENS.ACCESS_CONTROL_SIDE_SCREEN;
using Permission = AccessControl.Permission;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>AccessControlSideScreen</c> (a door's access permissions). A locked
	/// door says only that access control is off. Otherwise one group per
	/// category the game shows (standard duplicants, bionic duplicants, robots),
	/// named with the category's two default directions, "allowed" or
	/// "blocked". Inside: the two default direction switches, then one line per
	/// duplicant or robot, "name, Default Access" or "Custom Access"; Enter on
	/// it switches between them. A custom one is followed by its own two
	/// direction switches.
	///
	/// A category is open while the game shows its rows: Right or Enter clicks
	/// the category's collapse toggle, Left clicks it again. The game keeps
	/// robots closed until first opened and closes an empty duplicant category
	/// on every refresh. Rows are pooled and handed to other duplicants on each
	/// refresh, so a line's identity is the duplicant's proxy or the robot's
	/// tag. Every state is read from the door's permissions, which the toggles'
	/// pictures only mirror. On a door turned on its side, the game's left is
	/// passing upward and its right downward (<c>Grid.HasPermission</c>).
	///
	/// The tooltips are left out: they name the mouse ("Click to ...") and say
	/// "Left" and "Right" on a door turned on its side. The one thing in them
	/// that is not about the mouse, that the permissions apply only while the
	/// door is set to auto, is the first line, taken from the game's tooltip.
	/// </summary>
	internal sealed class AccessControlSection: SideScreenSection<AccessControlSideScreen> {
		protected override void Build(GraphBuilder b, AccessControlSideScreen screen, GameObject target) {
			var access = screen.target;
			if (access.overrideAccess == Door.ControlState.Locked) {
				b.Line("access locked", () => ACCESS.LOCKED);
				return;
			}
			b.Line("access auto only", () => LastParagraph(STRINGS.UI.UISIDESCREENS.ACCESS_CONTROL_SIDE_SCREEN.MINION_SELECT_TOOLTIP));
			var building = access.GetComponent<Building>();
			bool rotated = building != null && building.Orientation != Orientation.Neutral;

			// Which object each live row stands for. The rows of the last refresh
			// that were not handed out again are hidden.
			var owners = new Dictionary<GameObject, object>();
			foreach (var row in screen.minionIdentityRows) owners[row.Value] = row.Key;
			foreach (var row in screen.robotRows) owners[row.Value] = row.Key;

			Category(b, screen.standardMinionSectionHeader, screen.standardMinionSectionContent, GameTags.Minions.Models.Standard, access, rotated, owners);
			Category(b, screen.bionicMinionSectionHeader, screen.bionicMinionSectionContent, GameTags.Minions.Models.Bionic, access, rotated, owners);
			Category(b, screen.robotSectionHeader, screen.robotSectionContent, GameTags.Robot, access, rotated, owners);
		}

		/// <summary>The last paragraph of a text whose paragraphs are separated by
		/// a blank line: the game's note after the mouse instructions. The whole
		/// text where it has one paragraph.</summary>
		internal static string LastParagraph(string text) {
			int at = text.LastIndexOf("\n\n", System.StringComparison.Ordinal);
			return at < 0 ? text : text.Substring(at + 2);
		}

		private static void Category(GraphBuilder b, GameObject header, GameObject content, Tag category,
			AccessControl access, bool rotated, Dictionary<GameObject, object> owners) {
			if (header == null || !header.activeInHierarchy) return;
			var refs = header.GetComponent<HierarchyReferences>();
			var label = refs.GetReference<LocText>("CategoryLabel");
			var collapse = refs.GetReference<MultiToggle>("CollapseToggle");
			Permission Default() => access.GetDefaultPermission(category);

			var node = GraphNodes.Group(() => Spoken.Text(label))
				.WithValue(() => DirectionLabel(rotated, left: true, isDefault: false) + " " + AllowedWord(Default(), left: true)
					+ ", " + DirectionLabel(rotated, left: false, isDefault: false) + " " + AllowedWord(Default(), left: false));
			node.Target = collapse;
			// The game's own open state; its toggle switches it.
			node.OnExpand = () => { if (!content.activeSelf) Press.Click(collapse); };
			node.OnCollapse = () => { if (content.activeSelf) Press.Click(collapse); };
			b.BeginGroup(ControlId.ForObject(header), node, expanded: content.activeSelf);

			Direction(b, refs.GetReference<MultiToggle>("ToggleLeft"), ControlId.Structural(("access default left", category)),
				() => DirectionLabel(rotated, left: true, isDefault: true), () => AllowedWord(Default(), left: true));
			Direction(b, refs.GetReference<MultiToggle>("ToggleRight"), ControlId.Structural(("access default right", category)),
				() => DirectionLabel(rotated, left: false, isDefault: true), () => AllowedWord(Default(), left: false));

			var rows = content.transform;
			for (int i = 0; i < rows.childCount; i++) {
				var row = rows.GetChild(i).gameObject;
				if (!row.activeSelf) continue;
				if (owners.TryGetValue(row, out object owner)) Row(b, row, owner, access, rotated);
				// The game's "None available" line of an empty category.
				else b.Line(row.transform);
			}
			b.EndGroup();
		}

		private static void Row(GraphBuilder b, GameObject row, object owner, AccessControl access, bool rotated) {
			var refs = row.GetComponent<HierarchyReferences>();
			var minion = owner as MinionAssignablesProxy;
			var robot = minion == null ? (Tag)owner : Tag.Invalid;
			bool IsDefault() => minion != null ? access.IsDefaultPermission(minion) : access.IsDefaultPermission(robot);
			Permission Set() => minion != null ? access.GetSetPermission(minion) : access.GetSetPermission(robot);

			var useDefault = refs.GetReference<MultiToggle>("UseDefaultButton");
			System.Func<string> state = () => IsDefault() ? (string)GAME_ACCESS.USING_DEFAULT : (string)GAME_ACCESS.USING_CUSTOM;
			var node = GraphNodes.Switch(() => minion != null ? minion.GetProperName() : robot.ProperName(), state,
				() => Press.Click(useDefault), () => Press.Enabled(useDefault));
			node.Target = useDefault;
			b.AddItem(ControlId.Referenced(row, ("access row", owner)), node);

			if (!refs.GetReference<RectTransform>("DirectionToggles").gameObject.activeSelf) return;
			Direction(b, refs.GetReference<MultiToggle>("ToggleLeft"), ControlId.Structural(("access left", owner)),
				() => DirectionLabel(rotated, left: true, isDefault: false), () => AllowedWord(Set(), left: true));
			Direction(b, refs.GetReference<MultiToggle>("ToggleRight"), ControlId.Structural(("access right", owner)),
				() => DirectionLabel(rotated, left: false, isDefault: false), () => AllowedWord(Set(), left: false));
		}

		private static void Direction(GraphBuilder b, MultiToggle toggle, ControlId id, System.Func<string> label, System.Func<string> state) {
			if (!Press.Shown(toggle)) return;
			var node = GraphNodes.Switch(label, state, () => Press.Click(toggle), () => Press.Enabled(toggle));
			node.Target = toggle;
			b.AddItem(id, node);
		}

		/// <summary>Whether a permission lets an entity pass the door's way
		/// <paramref name="left"/> (the game's left toggle) or the other.</summary>
		internal static bool Allows(Permission permission, bool left) =>
			permission == Permission.Both || permission == (left ? Permission.GoLeft : Permission.GoRight);

		private static string AllowedWord(Permission permission, bool left) =>
			Allows(permission, left) ? (string)ACCESS.ALLOWED : (string)ACCESS.BLOCKED;

		/// <summary>The words for one of a door's two directions: the game's left
		/// is passing from right to left, or upward on a door turned on its side;
		/// its right is the other way.</summary>
		internal static string DirectionLabel(bool rotated, bool left, bool isDefault) {
			if (isDefault) {
				if (rotated) return left ? ACCESS.DEFAULT_PASS_UP : ACCESS.DEFAULT_PASS_DOWN;
				return left ? ACCESS.DEFAULT_PASS_LEFT : ACCESS.DEFAULT_PASS_RIGHT;
			}
			if (rotated) return left ? ACCESS.PASS_UP : ACCESS.PASS_DOWN;
			return left ? ACCESS.PASS_LEFT : ACCESS.PASS_RIGHT;
		}
	}
}
