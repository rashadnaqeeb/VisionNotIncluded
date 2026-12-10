using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>Each pipe or rail on the cell the empty pipe tool's filters
	/// allow, with what is in it: "liquid, empty" or "liquid, Water, 10 kg".</summary>
	public sealed class EmptyPipeToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var tool = PlayerController.Instance.ActiveTool as FilteredDragTool;
			foreach (var network in UtilityNetworks.Conduits) {
				if (tool != null && !tool.IsActiveLayer(network.LineLayer)) continue;
				if (!DisconnectToolSection.HasConduit(network, cell)) continue;
				string typeName = DisconnectToolSection.ConduitName(network.ConduitType);
				string mass;
				string contents = network.SolidFlow != null
					? RailContents(network.SolidFlow, cell, out mass)
					: PipeContents(network.FluidFlow, cell, out mass);
				into.Add(contents == null
					? string.Format(STRINGS.ONIACCESS.TOOLS.PIPE_EMPTY, typeName)
					: string.Format(STRINGS.ONIACCESS.TOOLS.PIPE_CONTENTS, typeName, contents, mass));
			}
		}

		// The element in a pipe and its mass, or null when it is empty.
		private static string PipeContents(ConduitFlow flow, int cell, out string mass) {
			var contents = flow.GetContents(cell);
			mass = null;
			if (contents.mass <= 0f) return null;
			mass = ElementFormat.FormatGlanceMass(contents.mass);
			var element = ElementLoader.FindElementByHash(contents.element);
			return element != null ? element.name : (string)STRINGS.ONIACCESS.GLANCE.UNKNOWN_ELEMENT;
		}

		// The item on a rail and its mass, or null when it is empty.
		private static string RailContents(SolidConduitFlow rails, int cell, out string mass) {
			var item = rails.GetPickupable(rails.GetContents(cell).pickupableHandle);
			mass = null;
			if (item == null) return null;
			mass = ElementFormat.FormatGlanceMass(item.PrimaryElement.Mass);
			return item.GetProperName();
		}
	}
}
