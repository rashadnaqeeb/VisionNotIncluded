using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each pipe on the cell the empty pipe tool's filters allow, with
	/// what is in it: "liquid, empty" or "liquid, Water, 10 kg".</summary>
	public sealed class EmptyPipeToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var tool = PlayerController.Instance.ActiveTool as FilteredDragTool;
			ReadConduit(cell, ConduitType.Liquid, ObjectLayer.LiquidConduit, tool, into);
			ReadConduit(cell, ConduitType.Gas, ObjectLayer.GasConduit, tool, into);
			ReadConduit(cell, ConduitType.Solid, ObjectLayer.SolidConduit, tool, into);
		}

		private static void ReadConduit(int cell, ConduitType type, ObjectLayer layer, FilteredDragTool tool, List<string> into) {
			if (tool != null && !tool.IsActiveLayer(layer)) return;
			string typeName = DisconnectToolSection.ConduitName(type);
			if (type == ConduitType.Solid) {
				var rails = Game.Instance.solidConduitFlow;
				if (!rails.HasConduit(cell)) return;
				var item = rails.GetPickupable(rails.GetContents(cell).pickupableHandle);
				if (item == null) into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.PIPE_EMPTY, typeName));
				else into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.PIPE_CONTENTS, typeName, item.GetProperName(),
					ElementFormat.FormatGlanceMass(item.PrimaryElement.Mass)));
				return;
			}
			var flow = Conduit.GetFlowManager(type);
			if (!flow.HasConduit(cell)) return;
			var contents = flow.GetContents(cell);
			if (contents.mass <= 0f) {
				into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.PIPE_EMPTY, typeName));
				return;
			}
			var element = ElementLoader.FindElementByHash(contents.element);
			string elementName = element != null ? element.name : (string)STRINGS.ONIACCESS.GLANCE.UNKNOWN_ELEMENT;
			into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.PIPE_CONTENTS, typeName, elementName, ElementFormat.FormatGlanceMass(contents.mass)));
		}
	}
}
