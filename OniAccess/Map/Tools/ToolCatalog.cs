using System;
using System.Collections.Generic;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// What the mod knows about one of the game's drag tools that the game does
	/// not say itself: the spoken name, the confirmation line, how its targets
	/// are counted, and whether it acts along a line. Whether a tool takes a
	/// priority or has filters is read from the game's tool menu while it is
	/// active, not kept here.
	/// </summary>
	public sealed class ModToolInfo {
		public Type ToolType { get; }
		public Func<string> Label { get; }
		public Func<string> ConfirmFormat { get; }
		/// <summary>The confirmation for a count of one, where the plural reads
		/// wrong for one; null where the plural line reads right.</summary>
		public Func<string> ConfirmFormatOne { get; }
		/// <summary>The tool's targets on one cell: 0 when the cell is not one it acts on.</summary>
		public Func<int, int> CountTargets { get; }
		/// <summary>The targets over all selected cells at once, for a tool whose
		/// targets span several cells and must be counted once each. Used in
		/// place of <see cref="CountTargets"/> when set.</summary>
		public Func<HashSet<int>, int> CountTargetsInCells { get; }
		/// <summary>A tool that acts between two neighbouring cells (disconnect).</summary>
		public bool IsLineMode { get; }
		/// <summary>The tool's mode is chosen before it is used (harvest).</summary>
		public bool RequiresModeFirst { get; }

		public ModToolInfo(Type toolType, Func<string> label, Func<string> confirmFormat,
			Func<int, int> countTargets = null, Func<HashSet<int>, int> countTargetsInCells = null,
			bool isLineMode = false, bool requiresModeFirst = false, Func<string> confirmFormatOne = null) {
			ToolType = toolType;
			Label = label;
			ConfirmFormat = confirmFormat;
			ConfirmFormatOne = confirmFormatOne;
			CountTargets = countTargets;
			CountTargetsInCells = countTargetsInCells;
			IsLineMode = isLineMode;
			RequiresModeFirst = requiresModeFirst;
		}
	}

	/// <summary>The drag tools the mod names and counts, in the game's toolbar order.</summary>
	public static class ToolCatalog {
		/// <summary>The twelve tools of the game's toolbar, in its order.</summary>
		public static readonly IReadOnlyList<ModToolInfo> Toolbar = new[] {
			new ModToolInfo(typeof(DigTool), () => STRINGS.UI.TOOLS.DIG.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_DIG, ToolCounts.Dig),
			new ModToolInfo(typeof(CancelTool), () => STRINGS.UI.TOOLS.CANCEL.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_CANCEL, ToolCounts.Cancel),
			new ModToolInfo(typeof(DeconstructTool), () => STRINGS.UI.TOOLS.DECONSTRUCT.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_DECONSTRUCT, ToolCounts.Deconstruct),
			new ModToolInfo(typeof(PrioritizeTool), () => STRINGS.UI.TOOLS.PRIORITIZE.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_PRIORITIZE, ToolCounts.Prioritize),
			new ModToolInfo(typeof(DisinfectTool), () => STRINGS.UI.TOOLS.DISINFECT.TOOLNAME,
				// The game makes disinfect errands at priority 5 and shows no
				// priority for the tool, so the line has none.
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_DISINFECT_NO_PRIORITY, ToolCounts.Disinfect),
			new ModToolInfo(typeof(ClearTool), () => STRINGS.UI.TOOLS.MARKFORSTORAGE.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_SWEEP, ToolCounts.Sweep),
			new ModToolInfo(typeof(AttackTool), () => STRINGS.UI.TOOLS.ATTACK.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_ATTACK, ToolCounts.Attack),
			new ModToolInfo(typeof(MopTool), () => STRINGS.UI.TOOLS.MOP.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_MOP, ToolCounts.Mop),
			new ModToolInfo(typeof(CaptureTool), () => STRINGS.UI.TOOLS.CAPTURE.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_CAPTURE, ToolCounts.Capture),
			new ModToolInfo(typeof(HarvestTool), () => STRINGS.UI.TOOLS.HARVEST.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_HARVEST, countTargetsInCells: ToolCounts.Harvest, requiresModeFirst: true,
				confirmFormatOne: () => STRINGS.ONIACCESS.TOOLS.CONFIRM_HARVEST_ONE),
			new ModToolInfo(typeof(EmptyPipeTool), () => STRINGS.UI.TOOLS.EMPTY_PIPE.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_EMPTY_PIPE, ToolCounts.EmptyPipe,
				confirmFormatOne: () => STRINGS.ONIACCESS.TOOLS.CONFIRM_EMPTY_PIPE_ONE),
			new ModToolInfo(typeof(DisconnectTool), () => STRINGS.UI.TOOLS.DISCONNECT.TOOLNAME,
				() => STRINGS.ONIACCESS.TOOLS.CONFIRM_DISCONNECT, ToolCounts.Disconnect, isLineMode: true,
				confirmFormatOne: () => STRINGS.ONIACCESS.TOOLS.CONFIRM_DISCONNECT_ONE),
		};

		// Drag tools the game arms from a selected object rather than the
		// toolbar, so they are not in the action menu.
		private static readonly ModToolInfo PasteBlueprint = new ModToolInfo(typeof(CopyCosmeticsTool),
			() => STRINGS.UI.TOOLS.COPYCOSMETICS.TOOLNAME, () => STRINGS.ONIACCESS.TOOLS.CONFIRM_PASTE_BLUEPRINT,
			countTargetsInCells: ToolCounts.PasteBlueprint);

		/// <summary>The entry for a tool, or null for a drag tool the mod does not
		/// know (the game's debug tool), which is spoken as "tool" and counts
		/// every revealed cell.</summary>
		public static ModToolInfo Find(InterfaceTool tool) {
			var type = tool.GetType();
			for (int i = 0; i < Toolbar.Count; i++)
				if (Toolbar[i].ToolType == type) return Toolbar[i];
			return type == PasteBlueprint.ToolType ? PasteBlueprint : null;
		}
	}
}
