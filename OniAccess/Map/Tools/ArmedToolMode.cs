using System.Collections.Generic;
using HarmonyLib;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Speech;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// The mode of a tool the game arms from a selected object: copy settings
	/// (a building's), move to (a duplicant's or a movable's) and place (a
	/// rocket's cargo lander). Space applies the tool at the cursor, Enter
	/// applies it and leaves; for move to and place the two are the same,
	/// because the game ends those tools on success.
	///
	/// Each acts through the game's own click at the cursor, which is where
	/// the mouse is locked; what is said is read from the game after it acted.
	/// </summary>
	internal sealed class ArmedToolMode: ToolMode {
		public static readonly InputCategory Keys = new InputCategory("armed_tool", () => STRINGS.ONIACCESS.KEY_CATEGORIES.ARMED_TOOL, inMenus: false);
		private static readonly InputCategory[] KeysOnly = { Keys };

		public ArmedToolMode(InterfaceTool tool) : base(tool) { }

		// Copy settings' source, kept from the start: the game forgets it as the
		// tool turns off.
		private GameObject _copySource;

		public override void Started() {
			if (Tool is CopySettingsTool copy) _copySource = copy.sourceGameObject;
		}

		public static ArmedToolMode Active => ToolModes.Current as ArmedToolMode;

		public override IReadOnlyList<InputCategory> Categories => KeysOnly;

		// The place tool plays its own sound when it turns off.
		public override bool GameSoundsOnCancel => Tool is PlaceTool || FromToolbar;

		public override string Announcement() {
			switch (Tool) {
				case CopySettingsTool copy:
					string source = NameOf(copy.sourceGameObject);
					return source == null
						? (string)STRINGS.UI.USERMENUACTIONS.COPY_BUILDING_SETTINGS.NAME
						: string.Format(STRINGS.ONIACCESS.TOOLS.COPY_SETTINGS_ACTIVATION, source);
				case MoveToLocationTool move:
					string target = NameOf(MoveTarget(move));
					return target == null
						? (string)STRINGS.UI.TOOLS.MOVETOLOCATION.TOOLNAME
						: string.Format(STRINGS.ONIACCESS.TOOLS.MOVE_TO_ACTIVATION, target);
				case PlaceTool place:
					string placed = place.source == null ? null : NameOf(place.source.gameObject);
					return placed == null
						? (string)STRINGS.UI.TOOLS.PLACE.TOOLNAME
						: string.Format(STRINGS.ONIACCESS.TOOLS.PLACE_ACTIVATION, placed);
				default:
					return STRINGS.ONIACCESS.TOOLS.FALLBACK_LABEL;
			}
		}

		// A destroyed object keeps its managed wrapper, and component lookups on
		// it throw: Unity's null test comes first.
		private static string NameOf(GameObject go) {
			if (go == null) return null;
			string name = go.GetComponent<KSelectable>()?.GetName();
			return string.IsNullOrEmpty(name) ? null : name;
		}

		/// <summary>Space.</summary>
		public void Apply() {
			switch (Tool) {
				case CopySettingsTool copy: CopySettings(copy, leave: false); break;
				case MoveToLocationTool move: MoveTo(move); break;
				case PlaceTool place: Place(place); break;
			}
		}

		/// <summary>Enter.</summary>
		public void Confirm() {
			if (Tool is CopySettingsTool copy) CopySettings(copy, leave: true);
			else Apply();
		}

		// ---- copy settings ----

		// One cell at a time: a drag of the game's tool over the cursor cell
		// (CopySettingsTool.OnDragTool finds the target, OnDragComplete applies),
		// with the game's sound and its "Settings Applied" pop-up.
		private static void CopySettings(CopySettingsTool tool, bool leave) {
			int cell = TileCursor.Cell;
			var source = tool.sourceGameObject;
			if (!Fog.IsRevealed(cell)) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
				return;
			}
			// The game's own test of a target, asked first so that a cell with
			// nothing to copy to gets no confirm sound.
			var target = source == null ? null : CopyBuildingSettings.ResolveTarget(CopyBuildingSettings.ResolveLayer(source), cell);
			if (target == null || target.gameObject == source) {
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.COPY_SETTINGS_NO_TARGET);
				if (leave) {
					Tts.Speak(STRINGS.ONIACCESS.TOOLS.DONE, SpeechKind.LiveChange);
					Leave();
				}
				return;
			}
			var pos = Grid.CellToPosCCC(cell, Grid.SceneLayer.Move);
			CopyBuildingSettings_ApplyCopy_Patch.Applied.Clear();
			CopyBuildingSettings_ApplyCopy_Patch.Recording = true;
			try {
				tool.OnLeftClickDown(pos);
				tool.OnLeftClickUp(pos);
			} finally {
				CopyBuildingSettings_ApplyCopy_Patch.Recording = false;
			}
			bool applied = CopyBuildingSettings_ApplyCopy_Patch.Applied.Contains(target.gameObject);
			if (!applied) {
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.COPY_SETTINGS_NO_TARGET);
			} else if (FarmCopyFailed(source, target.gameObject)) {
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.COPY_SETTINGS_FAILED);
			} else {
				string name = NameOf(target.gameObject);
				Tts.Speak(name != null ? name + ", " + (string)STRINGS.UI.COPIED_SETTINGS : (string)STRINGS.UI.COPIED_SETTINGS,
					SpeechKind.KeyAnswer);
			}
			if (leave) {
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.DONE, SpeechKind.LiveChange);
				Leave();
			}
		}

		// A farm tile can take the settings and keep its plant: the seeds are
		// compared after the copy.
		private static bool FarmCopyFailed(GameObject source, GameObject target) {
			var destPlot = target.GetComponent<PlantablePlot>();
			var sourcePlot = source.GetComponent<PlantablePlot>();
			if (destPlot == null || sourcePlot == null) return false;
			return EffectiveSeed(sourcePlot) != EffectiveSeed(destPlot);
		}

		private static Tag EffectiveSeed(PlantablePlot plot) {
			if (plot.Occupant != null) {
				var seedProducer = plot.Occupant.GetComponent<SeedProducer>();
				if (seedProducer != null) return TagManager.Create(seedProducer.seedInfo.seedId);
			}
			return plot.requestedEntityTag;
		}

		// ---- move to ----

		private static GameObject MoveTarget(MoveToLocationTool tool) {
			if (tool.targetNavigator != null) return tool.targetNavigator.gameObject;
			if (tool.targetMovable != null) return tool.targetMovable.gameObject;
			return null;
		}

		// The game's click (MoveToLocationTool.OnLeftClickDown) acts on the mouse
		// cell, where the cursor holds the mouse: it plays its sound, sends the
		// target, and turns the tool off, or refuses with its sound. It does nothing
		// for a target that is gone, so that is checked first.
		private static void MoveTo(MoveToLocationTool tool) {
			if (MoveTarget(tool) == null) {
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.MOVE_TO_NO_TARGET);
				return;
			}
			int cell = TileCursor.Cell;
			int mouseCell = DebugHandler.GetMouseCell();
			if (mouseCell != cell) {
				Log.Error("ArmedToolMode: the mouse is on cell " + mouseCell + ", not the cursor's " + cell + "; move to was not sent");
				return;
			}
			ToolModes.Acting(() => tool.OnLeftClickDown(Grid.CellToPosCCC(cell, Grid.SceneLayer.Move)));
			if (ReferenceEquals(PlayerController.Instance.ActiveTool, tool)) {
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.MOVE_TO_UNREACHABLE, SpeechKind.KeyAnswer);
				return;
			}
			Tts.Speak(STRINGS.ONIACCESS.TOOLS.MOVE_TO_CONFIRMED, SpeechKind.KeyAnswer);
			Leave();
		}

		// ---- place ----

		// The place tool places through its owner's callback and turns itself
		// off when the cell is valid (PlaceTool.OnDragTool); "placed" is said
		// once it has.
		private static void Place(PlaceTool tool) {
			int cell = TileCursor.Cell;
			var source = tool.source;
			if (!source.IsValidPlaceLocation(cell, out string reason)) {
				MapInput.Refuse(string.IsNullOrEmpty(reason) ? (string)STRINGS.ONIACCESS.TOOLS.PLACE_INVALID : reason);
				return;
			}
			var pos = Grid.CellToPosCCC(cell, Grid.SceneLayer.Move);
			// The owner's callback may move the game to another tool.
			ToolModes.Acting(() => {
				tool.OnLeftClickDown(pos);
				tool.OnLeftClickUp(pos);
			});
			// The tool turns itself off (PlaceTool.active) but stays the active tool
			// until the game's callback moves on, so the game is left to do that.
			if (tool.active) {
				Log.Error("ArmedToolMode: the place tool accepted cell " + cell + " but did not place");
				MapInput.Refuse(STRINGS.ONIACCESS.TOOLS.PLACE_INVALID);
				return;
			}
			Tts.Speak(STRINGS.ONIACCESS.BUILD_MENU.PLACED, SpeechKind.KeyAnswer);
			ToolModes.Finished();
		}

		private static void Leave() => ToolModes.Leave();

		// Copy settings and move to are armed from the details screen, which the
		// game brings back when the tool ends. However it ended, the mode has said
		// so ("canceled", "done", "destination set").
		//
		// Move to selects its duplicant again by itself
		// (MoveToLocationTool.OnDeactivateTool). Copy settings selects nothing, so
		// its source is selected again the same way, unless another tool has
		// taken over.
		public override void Stopped() {
			if (Tool is PlaceTool) return;
			Screens.Details.DetailsReturn.Quietly();
			var active = PlayerController.Instance.ActiveTool;
			bool backToSelect = active is SelectTool || ReferenceEquals(active, Tool);
			if (Tool is CopySettingsTool && backToSelect && _copySource != null) {
				var selectable = _copySource.GetComponent<KSelectable>();
				if (selectable != null) SelectTool.Instance.SelectNextFrame(selectable, skipSound: true);
			}
		}
	}

	/// <summary>Records which targets the game's copy settings applied to,
	/// while the mode drags the tool.</summary>
	[HarmonyPatch(typeof(CopyBuildingSettings), nameof(CopyBuildingSettings.ApplyCopy))]
	internal static class CopyBuildingSettings_ApplyCopy_Patch {
		internal static bool Recording;
		internal static readonly HashSet<GameObject> Applied = new HashSet<GameObject>();

		private static void Postfix(KPrefabID other_id, bool __result) {
			if (Recording && __result) Applied.Add(other_id.gameObject);
		}
	}
}
