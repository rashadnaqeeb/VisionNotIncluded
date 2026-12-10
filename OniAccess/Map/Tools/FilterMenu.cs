using System.Collections.Generic;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// The open state of the tool's filter menu. The menu is the game's own
	/// parameter menu beside the toolbar (<c>ToolMenu.toolParameterMenu</c>),
	/// shown while a tool with filters or modes is active; the mod lists its
	/// toggles and clicks the one the player picks.
	/// </summary>
	internal static class FilterMenu {
		/// <summary>Whether the player has the menu open: the mod's own state.</summary>
		public static bool IsOpen { get; private set; }

		/// <summary>The menu was opened to pick the tool's mode before the tool is
		/// used (harvest from the action menu): the pick says the tool's line,
		/// and leaving the menu without one leaves the tool.</summary>
		public static bool PickingMode { get; private set; }

		public static void Open() {
			IsOpen = true;
			PickingMode = false;
			MapInput.PlaySound("HUD_Click_Open");
		}

		public static void OpenToPickMode() {
			IsOpen = true;
			PickingMode = true;
			MapInput.PlaySound("HUD_Click_Open");
		}

		public static void Close() {
			IsOpen = false;
			MapInput.PlaySound("HUD_Click_Close");
		}

		/// <summary>The menu left the stack, by <see cref="Close"/> or because the tool ended.</summary>
		public static void Closed() {
			IsOpen = false;
			PickingMode = false;
		}
	}

	/// <summary>
	/// The tool's filters, one line each, in the game's order, the one that is
	/// on first in focus. A menu of one-of-several filters is radio buttons:
	/// Enter clicks the game's toggle, says the filter and closes the menu. The
	/// dig tool's menu is check boxes: Enter clicks one and the menu stays open.
	/// A filter the game has disabled (a utility overlay chose the filter) is
	/// left out. Choosing a filter clears the selection, which is said.
	/// </summary>
	internal sealed class FilterMenuScreen: Screen {
		public override string Key => "ToolFilter";
		public override string ScreenName => STRINGS.ONIACCESS.TOOLS.FILTER_NAME;
		public override int Layer => Layers.Mod;

		public override bool IsActive() =>
			FilterMenu.IsOpen && DragToolMode.Active != null && DragToolMode.HasFilters;

		public override void OnPop() => FilterMenu.Closed();

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Back);
		}

		private static void Back() {
			bool picking = FilterMenu.PickingMode;
			FilterMenu.Close();
			Tts.Speak(STRINGS.ONIACCESS.TOOLTIP.CLOSED, SpeechKind.KeyAnswer);
			if (picking) ToolModes.Leave();
		}

		public override void Build(GraphBuilder b) {
			var menu = ToolMenu.Instance.toolParameterMenu;
			foreach (var toggle in menu.currentTogglesData) {
				if (toggle.state == ToolParameterMenu.ToggleState.Disabled) continue;
				var data = toggle;
				string name = data.name;
				var id = ControlId.Structural("filter:" + name);
				var widget = menu.widgets[name].gameObject.GetComponentInChildren<MultiToggle>();
				NodeVtable node;
				if (data.isToggleInclusive)
					node = GraphNodes.Toggle(() => DragToolMode.FilterName(name), () => data.IsOn, () => PressCheckBox(widget));
				else {
					// The pick's line is the press's answer: without one the navigator
					// would say what the press changed on the line ("selected").
					node = GraphNodes.ChoiceOption(() => DragToolMode.FilterName(name), () => data.IsOn, () => PressRadio(widget, name));
					node.StateText = TakeAnswer;
				}
				node.Target = widget;
				b.AddItem(id, node);
				if (data.IsOn && !data.isToggleInclusive) b.SetStart(id);
			}
		}

		private static void Click(MultiToggle widget) {
			if (!Press.Click(widget))
				Log.Error("FilterMenuScreen: the game's filter toggle " + widget.name + " is not showing");
		}

		// The new state is spoken by the line itself.
		private static void PressCheckBox(MultiToggle widget) {
			Click(widget);
			if (DragToolMode.Active.ClearSelectionForFilter())
				Tts.Speak(STRINGS.ONIACCESS.TOOLS.SELECTION_CLEARED, SpeechKind.LiveChange);
		}

		private static void PressRadio(MultiToggle widget, string name) {
			Click(widget);
			var mode = DragToolMode.Active;
			bool hadSelection = mode.ClearSelectionForFilter();
			bool picking = FilterMenu.PickingMode;
			FilterMenu.Close();
			// When the mode was picked first, the tool has not been named yet. Otherwise
			// the tool's line is said again when the menu has closed.
			string line = picking ? mode.Announcement() : DragToolMode.FilterName(name);
			if (hadSelection) line += ", " + (string)STRINGS.ONIACCESS.TOOLS.SELECTION_CLEARED;
			_answer = line;
		}

		// The line of the pick just made, said once by the navigator as the answer to Enter.
		private static string _answer;

		private static string TakeAnswer() {
			string answer = _answer;
			_answer = null;
			return answer;
		}
	}
}
