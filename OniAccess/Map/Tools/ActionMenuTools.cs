using System;
using System.Collections.Generic;
using OniAccess.UI.Controls;
using OniAccess.Util;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// The tools as items of the action menu, which is the building area's
	/// screen: the toolbar's tools, then, while sandbox mode is on, the
	/// sandbox tools. Choosing one clicks its button on the game's toolbar; the
	/// tool's mode follows the game's tool from there.
	/// </summary>
	internal static class ActionMenuTools {
		/// <summary>One tool as the action menu lists it.</summary>
		internal readonly struct Item {
			public readonly string Key;
			public readonly Func<string> Label;
			public readonly System.Action Choose;

			public Item(string key, Func<string> label, System.Action choose) {
				Key = key;
				Label = label;
				Choose = choose;
			}
		}

		internal static void Register() {
#if ACTION_MENU
			// The action menu is the building area's (M2), not yet merged. These two
			// calls are this area's whole use of it; define ACTION_MENU, or drop the
			// #if, once Map/Building/ActionMenu.cs is in the build.
			Building.ActionMenu.RegisterGroup("tools", () => STRINGS.ONIACCESS.BUILD_MENU.TOOLS_CATEGORY,
				() => Convert(ToolbarItems()));
			Building.ActionMenu.RegisterGroup("sandbox", () => STRINGS.ONIACCESS.SANDBOX.TOOLS_CATEGORY,
				() => Convert(SandboxItems()));
#endif
		}

#if ACTION_MENU
		private static IEnumerable<Building.ActionMenuItem> Convert(IEnumerable<Item> items) {
			foreach (var item in items) yield return new Building.ActionMenuItem(item.Key, item.Label, item.Choose);
		}
#endif

		/// <summary>The toolbar's twelve tools, in its order.</summary>
		internal static IEnumerable<Item> ToolbarItems() {
			foreach (var info in ToolCatalog.Toolbar) {
				var tool = info;
				string name = tool.ToolType.Name;
				yield return new Item(name, tool.Label, () => {
					// Harvest's mode is picked before the tool is named.
					if (tool.RequiresModeFirst) ToolModes.PickModeFirst(tool.ToolType);
					Choose(ToolMenu.Instance.basicTools, name);
				});
			}
		}

		/// <summary>The sandbox toolbar's tools while sandbox mode is on, by the
		/// game's names, sample left out (Ctrl+Space samples in every sandbox tool).</summary>
		internal static IEnumerable<Item> SandboxItems() {
			if (!Game.Instance.SandboxModeActive) yield break;
			foreach (var collection in ToolMenu.Instance.sandboxTools) {
				var info = collection.tools[0];
				string name = info.toolName;
				if (name == nameof(SandboxSampleTool)) continue;
				yield return new Item(name, () => info.text, () => Choose(ToolMenu.Instance.sandboxTools, name));
			}
		}

		// A click on the tool's button on the game's toolbar (its
		// ToolCollection's toggle: each of these collections holds one tool).
		private static void Choose(List<ToolMenu.ToolCollection> row, string toolName) {
			foreach (var collection in row) {
				if (collection.tools[0].toolName != toolName) continue;
				if (!Press.Click(collection.toggle.GetComponent<KToggle>()))
					Log.Error("ActionMenuTools: the toolbar button of " + toolName + " is not showing");
				return;
			}
			Log.Error("ActionMenuTools: the game's toolbar has no " + toolName);
		}
	}
}
