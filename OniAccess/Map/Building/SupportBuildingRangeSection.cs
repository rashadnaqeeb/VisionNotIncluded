using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Screens.Details;
using OniAccess.UI;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Map.Building {
	/// <summary>
	/// The details screen's Properties section for a support building
	/// (Cooking Tools and the like): every built building in range that the
	/// boost works on, nearest first, whether this support building is
	/// optimizing it, and where it is. Enter selects the building. The range
	/// is the game's own test (see <see cref="SupportBuildingRange"/>), so the
	/// list matches what the game highlights when the support building is
	/// selected, plus the compatible buildings it is not optimizing: those
	/// optimized already by a support building whose boost cannot stack, or
	/// every one while it is inactive.
	/// </summary>
	public static class SupportBuildingRangeSection {
		/// <summary>Declare the section for the selected object. Nothing for an
		/// object that is not a built support building.</summary>
		public static void Declare(TabWriter w, GameObject target) {
			var support = target.GetComponent<SupportBuilding>();
			if (support == null || target.GetComponent<Constructable>() != null) return;

			int origin = Grid.PosToCell(support);
			Grid.CellToXY(SupportBuildingRange.PovCell(support, origin), out int px, out int py);
			var receptors = SupportBuildingRange.CompatibleReceptors(support, origin);
			receptors.Sort((a, c) => {
				int byDistance = Distance(a, px, py).CompareTo(Distance(c, px, py));
				return byDistance != 0 ? byDistance : Grid.PosToCell(a).CompareTo(Grid.PosToCell(c));
			});

			w.Section(ControlId.Structural("supportRange"), () => STRINGS.ONIACCESS.DETAILS.IN_RANGE);
			foreach (var receptor in receptors) {
				var go = receptor.gameObject;
				var node = GraphNodes.Button(() => Line(receptor, support), () => Select(go));
				node.SearchText = () => receptor.GetComponent<KSelectable>().GetName();
				w.Line(DetailsIds.For(go, "supportRange"), node);
			}
			if (receptors.Count == 0)
				w.Text(ControlId.Structural("supportRangeEmpty"), () => STRINGS.ONIACCESS.DETAILS.NOTHING_IN_RANGE);
			w.EndSection();
		}

		private static string Line(SupportBuildingReceptor receptor, SupportBuilding support) =>
			string.Join(", ", new[] {
				receptor.GetComponent<KSelectable>().GetName(),
				(string)(receptor.HasABoostAppliedBySupportBuilding(support)
					? STRINGS.ONIACCESS.DETAILS.SUPPORT_OPTIMIZED
					: STRINGS.ONIACCESS.DETAILS.SUPPORT_NOT_OPTIMIZED),
				GridCoordinates.Format(Grid.PosToCell(receptor)),
			});

		private static int Distance(SupportBuildingReceptor receptor, int px, int py) {
			Grid.CellToXY(Grid.PosToCell(receptor), out int x, out int y);
			return Mathf.Max(Mathf.Abs(x - px), Mathf.Abs(y - py));
		}

		// Selecting from a list the mod shows: the allowed direct call
		// (SelectTool.Select), as a click on the building would select it.
		private static void Select(GameObject go) {
			if (!(PlayerController.Instance.ActiveTool is SelectTool)) SelectTool.Instance.Activate();
			SelectTool.Instance.Select(go.GetComponent<KSelectable>());
		}
	}
}
