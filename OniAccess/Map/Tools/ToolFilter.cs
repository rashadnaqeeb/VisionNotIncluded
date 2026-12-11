using UnityEngine;

namespace OniAccess.Map.Tools {
	/// <summary>The active tool's filters, by the tool's own tests. A tool with
	/// none allows everything.</summary>
	internal static class ToolFilter {
		private static FilteredDragTool Tool => PlayerController.Instance.ActiveTool as FilteredDragTool;

		public static bool Allows(GameObject go) {
			var tool = Tool;
			return tool == null || tool.IsActiveLayer(tool.GetFilterLayerFromGameObject(go));
		}

		public static bool Allows(ObjectLayer layer) => Tool?.IsActiveLayer(layer) ?? true;

		/// <param name="filter">One of <c>ToolParameterMenu.FILTERLAYERS</c>.</param>
		public static bool Allows(string filter) => Tool?.IsActiveLayer(filter) ?? true;
	}
}
