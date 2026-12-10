namespace STRINGS {
	public partial class ONIACCESS {
		// Tool activation, selection feedback, and work order confirmations
		public partial class TOOLS {
			// Tool picker/filter panel names
			public static LocString PICKER_NAME = "tool menu";
			public static LocString FILTER_NAME = "tool filter";
			// Singular/plural for generic counted items in tool confirmations
			public static LocString ITEM_SINGULAR = "item";
			public static LocString ITEM_PLURAL = "items";
			// Announced when first rectangle corner is placed
			public static LocString CORNER_SET = "corner set";
			// Appended to the cursor readout while a rectangle is being dragged
			// out. {0} = width (int), {1} = height (int)
			public static LocString RECT_DIMENSIONS = "{0}x{1}";
			// {0} = width (int), {1} = height (int), {2} = valid cell count (int)
			public static LocString RECT_SUMMARY = "{0}x{1}, {2} valid";
			// {0} = width (int), {1} = height (int), {2} = valid cell count (int), {3} = invalid cell count (int)
			public static LocString RECT_SUMMARY_INVALID = "{0}x{1}, {2} valid, {3} invalid";
			// Hollow rectangle variants: only edge cells are counted
			// {0} = width (int), {1} = height (int), {2} = valid cell count (int)
			public static LocString RECT_SUMMARY_HOLLOW = "hollow {0}x{1}, {2} valid";
			// {0} = width (int), {1} = height (int), {2} = valid cell count (int), {3} = invalid cell count (int)
			public static LocString RECT_SUMMARY_HOLLOW_INVALID = "hollow {0}x{1}, {2} valid, {3} invalid";
			public static LocString CANCELED = "canceled";
			public static LocString NO_VALID_CELLS = "no valid cells";
			// Tool confirmation messages after applying a tool to a selection.
			// {0} = cell/item count (int), {1} = priority level (int), {2} = item type word (singular or plural)
			public static LocString CONFIRM_DIG = "marked {0} for digging at priority {1}";
			// Appended to the dig confirmation when the drag also marks plants
			// for uprooting (the dig tool's Plants filter is on). {0} = plant count
			public static LocString CONFIRM_DIG_UPROOT_ONE = "1 plant to uproot";
			public static LocString CONFIRM_DIG_UPROOT_MANY = "{0} plants to uproot";
			public static LocString CONFIRM_MOP = "marked {0} for mopping at priority {1}";
			// The disinfect tool takes no priority. {0} = count (int)
			public static LocString CONFIRM_DISINFECT_NO_PRIORITY = "marked {0} for disinfection";
			public static LocString CONFIRM_SWEEP = "marked {0} for sweeping at priority {1}";
			public static LocString CONFIRM_DECONSTRUCT = "marked {0} for deconstruction at priority {1}";
			// {0} = count (int), {2} = item type word (singular or plural). No {1} used.
			public static LocString CONFIRM_CANCEL = "cancelled {0} {2}";
			// {0} = filter name (e.g. "All", "Buildings")
			public static LocString CANCEL_ALL_MAP = "cancelled {0} on entire map";
			// {0} = count (int), {1} = priority level (int), {2} = item type word (singular or plural)
			public static LocString CONFIRM_PRIORITIZE = "updated {0} {2} to priority {1}";
			// {0} = plant count (int), {1} = priority level (int)
			public static LocString CONFIRM_HARVEST = "set harvest on {0} plants at priority {1}";
			// The same for a count of one
			public static LocString CONFIRM_HARVEST_ONE = "set harvest on 1 plant at priority {1}";
			// {0} = count (int), {1} = priority level (int)
			public static LocString CONFIRM_ATTACK = "marked {0} for attack at priority {1}";
			public static LocString CONFIRM_CAPTURE = "marked {0} for capture at priority {1}";
			public static LocString CONFIRM_EMPTY_PIPE = "marked {0} pipe cells for emptying at priority {1}";
			// The same for a count of one
			public static LocString CONFIRM_EMPTY_PIPE_ONE = "marked 1 pipe cell for emptying at priority {1}";
			// {0} = segment count (int)
			public static LocString CONFIRM_DISCONNECT = "disconnected {0} segments";
			// The same for a count of one
			public static LocString CONFIRM_DISCONNECT_ONE = "disconnected 1 segment";
			// Paste Blueprint tool. {0} = number of buildings or duplicants that took
			// the copied blueprint, {2} = "item" or "items"
			public static LocString CONFIRM_PASTE_BLUEPRINT = "blueprint applied to {0} {2}";
			// {0} = priority level (int)
			public static LocString PRIORITY_BASIC = "priority {0}";
			public static LocString PRIORITY_EMERGENCY = "emergency priority";
			// Tile cursor: existing work order labels.
			// {0} = priority level (int) when present
			public static LocString DIG_ORDER = "dig order";
			public static LocString DIG_ORDER_PRIORITY = "dig order, {0}";
			public static LocString MISSING_DIG_SKILL = "missing dig skill";
			public static LocString MOP_ORDER = "mop order";
			public static LocString MOP_ORDER_PRIORITY = "mop order, {0}";
			public static LocString MARKED_DISINFECT = "marked for disinfect";
			public static LocString MARKED_SWEEP = "marked for sweep";
			public static LocString MARKED_SWEEP_PRIORITY = "marked for sweep, {0}";
			public static LocString MARKED_ATTACK = "marked for attack";
			public static LocString MARKED_CAPTURE = "marked for capture";
			public static LocString MARKED_DECONSTRUCT = "marked for deconstruct";
			public static LocString MARKED_DECONSTRUCT_PRIORITY = "marked for deconstruct, {0}";
			// Disinfect tool: object with disease info.
			// {0} = object name, {1} = disease name, {2} = germ count as the game formats it ("5,000 germs")
			public static LocString DISINFECT_OBJECT = "{0}, {1}, {2}";
			// Empty pipe tool: pipe with no contents.
			// {0} = pipe type name (e.g. "liquid", "gas")
			public static LocString PIPE_EMPTY = "{0}, empty";
			// Empty pipe tool: pipe with contents.
			// {0} = pipe type name, {1} = element name, {2} = formatted mass
			public static LocString PIPE_CONTENTS = "{0}, {1}, {2}";
			public static LocString DISCONNECT_TOO_FAR = "adjacent cells only";
			// Filter state change announcements
			public static LocString FILTERED = "filtered";
			public static LocString FILTER_REMOVED = "filter removed";
			public static LocString SELECTION_CLEARED = "selection cleared";
			public static LocString RECT_CLEARED = "rectangle cleared";
			// Single-cell selection mode (Ctrl+G toggle, Shift+Space cell removal)
			public static LocString CELL_CLEARED = "cleared";
			public static LocString CELL_SELECTED = "selected";
			public static LocString SINGLE_MODE_ON = "single selection";
			public static LocString SINGLE_MODE_OFF = "rectangle selection";
			// Tool activation announcements.
			// {0} = tool name, {1} = filter or priority text, {2} = priority text
			public static LocString ACTIVATION_PLAIN = "{0}";
			public static LocString ACTIVATION = "{0}, {1}";
			public static LocString ACTIVATION_WITH_FILTER = "{0}, {1}, {2}";
			public static LocString FALLBACK_LABEL = "tool";
			// {0} = entity name being moved to
			public static LocString MOVE_TO_ACTIVATION = "move to, {0}";
			public static LocString MOVE_TO_CONFIRMED = "destination set";
			public static LocString MOVE_TO_UNREACHABLE = "unreachable";
			// The duplicant or object being relocated no longer exists
			public static LocString MOVE_TO_NO_TARGET = "target gone";
			// {0} = source building name
			public static LocString COPY_SETTINGS_ACTIVATION = "{0}, copy settings";
			public static LocString COPY_SETTINGS_NO_TARGET = "no matching building";
			// Spoken when copy-settings targets a farm tile but the plant could not
			// be changed (e.g. destination already has a different plant, or
			// something blocks placement)
			public static LocString COPY_SETTINGS_FAILED = "settings not applied";
			public static LocString COPY_SETTINGS_UNAVAILABLE = "no copyable settings";
			// {0} = item being placed
			public static LocString PLACE_ACTIVATION = "place, {0}";
			public static LocString PLACE_INVALID = "invalid location";
			public static LocString DONE = "done";
			// A key of the tool mode that has nothing to act on
			public static LocString NOT_SELECTED = "not selected";
			public static LocString NO_PRIORITY = "no priority";
			public static LocString CANCEL_ALL_ONLY = "cancel tool only";
		}

		// The game events the tools raise, as listed in the settings
		public partial class EVENTS {
			public static LocString SANDBOX_TOGGLED = "Sandbox mode switched";
		}

		// Sandbox tool mode
		public partial class SANDBOX {
			public static LocString TOOLS_ON = "sandbox tools on";
			public static LocString TOOLS_OFF = "sandbox tools off";
			public static LocString TOOLS_CATEGORY = "Sandbox Tools";
			public static LocString PARAM_MENU = "sandbox parameters";
			public static LocString SAMPLE = "sampled";
			// Sampling with a sandbox tool the game does not sample in
			public static LocString NO_SAMPLE = "no sampling";
			// The spawner took the entity on the cell. {0} = its name
			public static LocString SAMPLE_ENTITY = "sampled {0}";
			// The spawner's sample on a cell with nothing to take
			public static LocString NOTHING_TO_SAMPLE = "nothing to sample";
			// A sandbox slider's value and its unit. {0} = number, {1} = unit
			public static LocString SLIDER_VALUE = "{0} {1}";
			public static LocString TOOL_FALLBACK = "sandbox tool";
			// {0} = cell count (int)
			public static LocString APPLIED = "applied to {0} cells";
			public static LocString APPLIED_ONE = "applied";
			// Fill tool extent, appended last to the cursor readout like the build extent.
			// {0} = cell count (int), {1} = element name
			public static LocString FILL_PREVIEW = "fills {0} cells of {1}";
			// {0} = element name
			public static LocString FILL_PREVIEW_ONE = "fills 1 cell of {0}";

			public class HELP {
				public static LocString SET_CORNER = "Set rectangle corner or place";
				public static LocString CONFIRM = "Apply and dismiss";
				public static LocString OPEN_PARAMS = "Open parameter menu";
				public static LocString SAMPLE = "Sample cell under cursor";
			}
		}
	}
}
