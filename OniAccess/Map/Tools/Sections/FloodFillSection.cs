using System.Collections.Generic;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>
	/// The extent of the sandbox fill tool, last in the readout: how many
	/// connected cells share the cursor cell's element, and which element, as
	/// the highlight a sighted player sees before clicking. The element is named
	/// because the readout leaves it out under a tile, and a fill started on a
	/// tile replaces every connected tile of that material.
	/// </summary>
	public sealed class FloodFillSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			if (PlayerController.Instance.ActiveTool is SandboxFloodTool tool) into.Add(Describe(tool, cell));
		}

		/// <summary>
		/// The cells a fill started at the cell would replace. Moves the tool's
		/// mouse cell there first: its flood compares against the last mouse
		/// position, and the cursor's mouse lock reaches the tool a frame later.
		/// </summary>
		internal static int FillCount(SandboxFloodTool tool, int cell) {
			tool.OnMouseMove(Grid.CellToPosCCC(cell, Grid.SceneLayer.Move));
			return tool.Flood(cell).Count;
		}

		internal static string Describe(SandboxFloodTool tool, int cell) {
			int count = FillCount(tool, cell);
			string element = Grid.Element[cell].name;
			return count == 1
				? string.Format(STRINGS.ONIACCESS.SANDBOX.FILL_PREVIEW_ONE, element)
				: string.Format(STRINGS.ONIACCESS.SANDBOX.FILL_PREVIEW, count, element);
		}
	}
}
