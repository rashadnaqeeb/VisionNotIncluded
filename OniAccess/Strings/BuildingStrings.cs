namespace STRINGS {
	public partial class ONIACCESS {
		// Building placement and build menu
		public partial class BUILD_MENU {
			public static LocString ACTION_MENU = "action menu";
			public static LocString TOOLS_CATEGORY = "Tools";
			// Confirmation after placing a building or object (build tool, place tool)
			public static LocString PLACED = "placed";
			public static LocString PLACED_NO_MATERIAL = "placed, no material available";
			public static LocString NOT_ROTATABLE = "not rotatable";
			public static LocString NOT_BUILDABLE = "not buildable";
			public static LocString CANCELED = "canceled";
			public static LocString CANCEL_CONSTRUCTION = "canceled";
			public static LocString NO_CONSTRUCTION = "nothing to cancel";
			public static LocString MUST_BE_STRAIGHT = "must be a straight line";
			public static LocString INVALID_LINE = "invalid";
			// {0} = number of cells in the line segment (int)
			public static LocString LINE_CELLS = "{0} cells";
			// Wire/pipe start point or pathfinder start set
			public static LocString START_SET = "start set";
			public static LocString START_CLEARED = "start cleared";
			public static LocString INFO_PANEL = "info";
			public static LocString OBSTRUCTED = "obstructed";
			// Material picker entries and the build tool's material summary.
			// {0} = material name, {1} = available quantity (picker) or required mass (summary)
			public static LocString MATERIAL_ENTRY = "{0}, {1}";
			public static LocString MATERIAL_INSUFFICIENT = "{0}, {1}, insufficient";
			// Building footprint extent. {0} = tile count from center (int)
			public static LocString EXTENT_LEFT = "{0} left";
			public static LocString EXTENT_RIGHT = "{0} right";
			public static LocString EXTENT_UP = "{0} up";
			public static LocString EXTENT_DOWN = "{0} down";
			// Placing a support building: the built buildings in its range it would
			// speed up. {0} = comma-separated building names
			public static LocString SUPPORT_OPTIMIZES = "optimizes {0}";
			// Placing a building a support building can speed up: the support
			// buildings whose range covers it. {0} = comma-separated building names
			public static LocString SUPPORT_OPTIMIZED_BY = "optimized by {0}";
			// {0} = direction name (up/down/left/right)
			public static LocString FACING = "facing {0}";
			// Building orientation direction names
			public static LocString ORIENT_UP = "up";
			public static LocString ORIENT_RIGHT = "right";
			public static LocString ORIENT_DOWN = "down";
			public static LocString ORIENT_LEFT = "left";
			public static LocString ORIENT_VERTICAL = "vertical";
			public static LocString ORIENT_HORIZONTAL = "horizontal";
			// Info panel section headers
			public static LocString EFFECTS = "effects";
			public static LocString REQUIREMENTS = "requirements";
			// Material slot summary. {0} = material category, {1} = selected material name, {2} = available quantity
			public static LocString MATERIAL_SLOT = "{0}: {1}, {2}";
			public static LocString MATERIAL_SLOT_INSUFFICIENT = "{0}: {1}, {2}, insufficient";
			// {0} = comma-joined extent directions (e.g. "2 left, 3 up")
			public static LocString EXTENT_FORMAT = "extends {0}";
			// Help entries
			public static LocString HELP_PLACE = "Place building or set start";
			public static LocString HELP_PLACE_AND_EXIT = "Place building and exit";
			public static LocString HELP_ROTATE = "Rotate building";
			public static LocString HELP_ROTATE_REVERSE = "Rotate building backward";
			public static LocString HELP_BUILDING_LIST = "Return to building list";
			public static LocString HELP_INFO = "Open info panel";
			public static LocString HELP_CANCEL_CONSTRUCTION = "Cancel construction at cursor";
			public static LocString HELP_OPEN_ACTION_MENU = "Open action menu";
			// Separator between alternative materials (e.g. "Copper or Gold")
			public static LocString MATERIAL_OR = " or ";
			// Info panel detail lines. {0} = comma-joined attribute name-value pairs
			public static LocString ATTRIBUTES_FMT = "attributes: {0}";
			// {0} = comma-joined attribute modifiers from chosen material
			public static LocString MATERIAL_EFFECTS_FMT = "material effects: {0}";
			// {0} = facade/skin name
			public static LocString FACADE_FMT = "facade: {0}";
			// {0} = comma-joined room category labels this building contributes to
			public static LocString CATEGORY_FMT = "category: {0}";
			// {0} = building description text
			public static LocString DESCRIPTION_FMT = "description: {0}";
			// {0} = descriptor type label, {1} = comma-joined descriptor values
			public static LocString DESCRIPTOR_FMT = "{0}: {1}";
			// {0} = building announcement, {1} = pre-build error description
			public static LocString PREBUILD_ERROR = "{0}, {1}";
			// Attribute display. {0} = attribute name, {1} = value
			public static LocString ATTR_VALUE = "{0} {1}";
			// Material attribute modifier. {0} = attribute name, {1} = sign ("+" or ""), {2} = modifier value
			public static LocString ATTR_MODIFIER = "{0} {1}{2}";
			public static LocString FACADE_DEFAULT = "default";
			public static LocString HELP_PORTS = "ports";
			public static LocString NO_PORTS = "no ports";
			// {0} = port name, {1} = offset description
			public static LocString PORT_AT = "{0}, {1}";
			public static LocString RECT_MODE_ON = "rectangle mode";
			public static LocString RECT_MODE_HOLLOW = "hollow rectangle mode";
			public static LocString RECT_MODE_OFF = "single mode";
			public static LocString RECT_MODE_UNAVAILABLE = "rectangle mode not available";
			// {0} = number placed (int), {1} = priority level (int or "emergency")
			public static LocString CONFIRM_BUILD_RECT = "placed {0}, priority {1}";
			public static LocString HELP_RECT_MODE = "cycle rectangle mode";
			// {0} = number placed (int), {1} = priority level (int or "emergency priority")
			public static LocString CONFIRM_BUILD_RECT_NO_MATERIAL = "placed {0}, priority {1}, no material available";
			// A line laid with the utility tools. {0} = cells the game laid (int)
			public static LocString LINE_PLACED = "{0} cells, placed";
			public static LocString LINE_PLACED_NO_MATERIAL = "{0} cells, placed, no material available";
			// The line ran over existing lines only: the game laid nothing new
			public static LocString NOTHING_PLACED = "nothing placed";
			// Building size in the build menu. {0} = width, {1} = height (cells)
			public static LocString SIZE = "{0}x{1}";
			// Build menu, a building the colony lacks materials for. {0} = the game's "Missing resources" heading, {1} = the cost
			public static LocString MISSING_MATERIALS = "{0}: {1}";
			// {0} = building name, {1} = orientation ("vertical", "facing up")
			public static LocString NAME_AND_ORIENTATION = "{0}, {1}";
		}
	}
}
