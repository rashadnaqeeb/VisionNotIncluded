namespace STRINGS {
	// Translation notes:
	// - These strings are spoken by a screen reader, not displayed visually.
	// - Game terms (Duplicant, Cycle, Block, Morale, Decor, Errand, Chore)
	//   must match the base game's official translation for the target language.
	// - Consult the game's .po translation files for canonical term translations.
	public partial class ONIACCESS {
		// Spoken descriptions of sprite/icon overlays
		public partial class SPRITES {
			// Replacement text for warning icon sprites in game text. Followed by the warning detail
			public static LocString WARNING = "warning:";
			// Automation wire signal states
			public static LocString LOGIC_GREEN = "green signal";
			public static LocString LOGIC_RED = "red signal";
		}

		// System-level speech announcements
		public partial class SPEECH {
			// {0} = mod version string (e.g. "1.2.3")
			public static LocString MOD_LOADED = "Vision Not Included version {0} loaded";
			public static LocString MOD_ON = "Vision Not Included on";
			public static LocString MOD_OFF = "Vision Not Included off";
			// Spoken once at the main menu when a newer release is out. "The
			// installer" is the mod manager the player installs and updates the
			// mod with; keep it generic, it may carry another name.
			public static LocString MOD_OUT_OF_DATE = "Your mod is out of date. Please run the installer.";
			public static LocString NO_COMMANDS = "No commands available in this context";
			// {0} = screen handler display name (e.g. "Key Bindings", "Minion Select")
			public static LocString HANDLER_FAILED = "Error, {0} failed";
			// {0} = Duplicant proper name
			public static LocString DUPE_TRAPPED = "{0} is trapped";
			// {0} = Duplicant proper name
			public static LocString DUPE_UNTRAPPED = "{0} no longer trapped";
		}

		// Type-ahead search feedback
		public partial class SEARCH {
			public static LocString CLEARED = "Search cleared";
			// {0} = the user's search query text
			public static LocString NO_MATCH = "No match for {0}";
		}

		// Screen handler display names, announced when a screen opens
		public partial class HANDLERS {
			public static LocString LOADING = "Loading";
			public static LocString HELP = "Help";
			public static LocString MAIN_MENU = "Main menu";
			public static LocString PAUSE_MENU = "Pause menu";
			public static LocString AUDIO_OPTIONS = "Audio options";
			public static LocString GRAPHICS_OPTIONS = "Graphics options";
			public static LocString GAME_OPTIONS = "Game options";
			public static LocString COLONY_SUMMARY = "Colony summary";
			public static LocString WORLD_GEN = "Generating world";
			public static LocString MINION_SELECT = "Select duplicants";
			public static LocString SAVE_LOAD = "Save and load";
			public static LocString MODS = "Mods";
			public static LocString TRANSLATIONS = "Translations";
			public static LocString DATA_OPTIONS = "Data options";
			public static LocString FEEDBACK = "Feedback";
			public static LocString KEY_BINDINGS = "Key bindings";
			public static LocString SUPPLY_CLOSET = "Supply closet";
			public static LocString INVENTORY = "Inventory";
			public static LocString WARDROBE = "Wardrobe";
			public static LocString OUTFIT_DESIGNER = "Outfit designer";
			public static LocString DUPLICANT_BROWSER = "Duplicants";
			public static LocString ITEM_DROP = "Claim blueprints";
			public static LocString WELCOME_MESSAGE = "Welcome message";
			public static LocString STORY_MESSAGE = "Story message";
			public static LocString EVENT_INFO = "Event";
			public static LocString VIDEO = "Video";
			public static LocString COLONY_VIEW = "Colony View";
			public static LocString ENTITY_PICKER = "object selection";
			public static LocString DETAILS_SCREEN = "Entity details";
			public static LocString PRINTING_POD = "Printing pod";
			public static LocString PRINTERCEPTOR = "Choose blueprint";
			public static LocString ERROR_SCREEN = "Error";
			public static LocString DIAGNOSTICS = "Diagnostics";
			public static LocString WORLD_SELECTOR = "World list";
			public static LocString DISINFECT_SETTINGS = "disinfect settings";
			public static LocString CONFIG = "Settings";
			public static LocString VOICE_PICKER = "Voices";
			public static LocString JOY_RESPONSE_DESIGNER = "Overjoyed response designer";
			public static LocString FAST_TRAVEL = "Fast travel";
		}

		// Help overlay key descriptions
		public partial class HELP {
			public static LocString NAVIGATE = "Step through help entries";
			public static LocString CLOSE = "Close";
			public static LocString NAVIGATE_ITEMS = "Navigate items";
			public static LocString JUMP_FIRST_LAST = "Jump to first or last";
			public static LocString SELECT_ITEM = "Activate selected item";
			public static LocString ADJUST_VALUE = "Adjust value by 1 or 1 percent";
			public static LocString ADJUST_VALUE_LARGE = "Adjust value by 10 or 10 percent";
			public static LocString ADJUST_VALUE_LARGER = "Adjust value by 100 or 25 percent";
			public static LocString ADJUST_VALUE_LARGEST = "Adjust value by 1000 or 50 percent";
			public static LocString TYPE_SEARCH = "Type-ahead search";
			public static LocString REVIEW_LINES = "Review current item line by line";
			public static LocString NOTHING_TO_REVIEW = "Nothing to review";
			// Modifier names spoken on macOS, where the mod reads Option for Ctrl and Command for Alt
			public static LocString MAC_OPTION = "Option";
			public static LocString MAC_COMMAND = "Command";
			public static LocString SWITCH_PANEL = "Switch panel";
			public static LocString SWITCH_SECTION = "Switch section";
			public static LocString COPY_SETTINGS = "Copy settings";
			public static LocString SWITCH_DUPE_SLOT = "Switch duplicant slot";
			public static LocString SWITCH_OPTION = "Switch option";
			public static LocString MOVE_CURSOR = "Move tile cursor";
			public static LocString READ_COORDS = "Read coordinates";
			public static LocString CYCLE_COORD_MODE = "Cycle coordinate display";
			public static LocString READ_TOOLTIP_SUMMARY = "Read tooltip summary at cursor";
			public static LocString READ_TILE_DETAILS = "Read tile environment details";
			public static LocString CYCLE_GAME_SPEED = "Cycle game speed";
			public static LocString SELECT_ENTITY = "Select object at cursor";
			public static LocString OPEN_GROUP = "Open group";
			public static LocString GO_BACK = "Go back";
			public static LocString JUMP_GROUP = "Jump to next or previous group";
			public static LocString CYCLE_RECIPE = "Cycle recipe";
			public static LocString TOGGLE_OPTION = "Toggle option";
			public static LocString OPEN_CONFIG = "Open settings";
			public static LocString OPEN_FILTER = "Open filter";
			public static LocString TREE_UP_DOWN = "Navigate to prerequisite or dependent";
			public static LocString TREE_LEFT_RIGHT = "Cycle siblings";

			// Help entries for tool-specific keys
			public class TOOLS_HELP {

				public static LocString SET_CORNER = "Set rectangle corner";
				public static LocString CLEAR_RECT = "Clear rectangle at cursor";
				public static LocString CLEAR_CELL = "Clear cell at cursor";
				public static LocString SELECT_CELL = "Select cell";
				public static LocString TOGGLE_MODE = "Toggle selection mode";
				public static LocString CONFIRM_TOOL = "Apply tool at cursor and dismiss";
				public static LocString APPLY_SETTINGS = "Apply settings";
				public static LocString APPLY_AND_EXIT = "Apply settings and exit";
				public static LocString CANCEL_TOOL = "Cancel tool";
				public static LocString SET_PRIORITY = "Set priority";
				public static LocString OPEN_FILTER = "Change filter";
				public static LocString CANCEL_ALL = "Cancel all on map";
			}
		}

		// Text input field feedback
		public partial class TEXT_EDIT {
			// Announced when entering text edit mode
			public static LocString EDITING = "Editing";
			public static LocString CANCELLED = "Cancelled";
			public static LocString COPIED = "Copied";
			public static LocString PASTED = "Pasted";
			// Spoken when the caret is at the end of the text or the field is empty
			public static LocString BLANK = "blank";
			// Spoken when the character at the caret is a literal space
			public static LocString SPACE = "space";
			// Help lines for the keys of a text field being edited
			public static LocString HELP_CONFIRM = "Confirm text";
			public static LocString HELP_CANCEL = "Cancel and restore text";
			public static LocString HELP_READ = "Read text";
			public static LocString HELP_COPY = "Copy selection or all text";
			public static LocString HELP_PASTE = "Replace text with clipboard";
		}

		// Standalone state labels appended to item names.
		// These are single words/phrases spoken after an item name
		// to describe its current state (e.g. "Algae Distiller, selected").
		public partial class STATES {
			// Spoken after an item to indicate it is the current selection (tools, buildings, etc.)
			public static LocString SELECTED = "selected";
			// World trait is guaranteed to appear on the asteroid
			public static LocString GUARANTEED = "present";
			// World trait is excluded from the asteroid
			public static LocString FORBIDDEN = "not present";
			public static LocString ON = "on";
			public static LocString OFF = "off";
			// Checkbox with mixed state (some children on, some off)
			public static LocString MIXED = "mixed";
			// Toggle state: feature/criterion is active (diagnostics, settings, etc.)
			public static LocString ENABLED = "enabled";
			public static LocString DISABLED = "disabled";
			// Filter dropdown: no filter applied
			public static LocString ANY = "Any";
			// Filter dropdown: nothing selected
			public static LocString NONE = "None";
			// Victory/achievement condition status
			public static LocString CONDITION_MET = "met";
			public static LocString CONDITION_MET_OTHER = "met by past colony";
			public static LocString CONDITION_NOT_MET = "not met";
			public static LocString CONDITION_FAILED = "failed";
			// Widget type labels announced for focus context
			public static LocString INPUT_FIELD = "input field";
			public static LocString SLIDER = "slider";
			// Item availability (e.g. blueprint available to claim)
			public static LocString AVAILABLE = "available";
			public static LocString LOCKED = "locked";
			public static LocString ASSIGNED = "assigned";
			public static LocString UNASSIGNED = "unassigned";
			public static LocString QUEUED = "queued";
			// Critter has fully grown scales and can be sheared at a Shearing Station
			public static LocString READY_TO_SHEAR = "shearable";
		}

		// Button labels for actions not covered by game strings
		public partial class BUTTONS {
			public static LocString ACCEPT = "Accept";
			public static LocString MANAGE = "Manage";
			public static LocString VIEW_OTHER_COLONIES = "View other colonies";
			public static LocString TOGGLE_ALL = "Toggle all";
			public static LocString MOVE_UP = "Move up";
			public static LocString MOVE_DOWN = "Move down";
		}

		// Key bindings screen
		public partial class KEY_BINDINGS {
			// Announced when a key action has no binding
			public static LocString UNBOUND = "Unbound";
			// {0} = action name being rebound (e.g. "Move cursor left")
			public static LocString PRESS_KEY_FOR = "Press a key for {0}";
			public static LocString RESET_ALL = "Reset all to defaults";
			public static LocString BINDINGS_RESET = "All bindings reset to defaults";
		}

		// Tooltip summary readout at cursor
		public partial class TOOLTIP {
			public static LocString NO_TOOLTIP = "no tooltip";
			public static LocString CLOSED = "closed";
			public static LocString CANNOT_CONTINUE = "cannot continue";
			public static LocString CONTINUING = "continuing";
		}

		// Table-based screens (priorities, vitals, consumables)
		public partial class TABLE {
			// {0} = column name
			public static LocString SORT_DESC_FMT = "{0}, sorted high to low";
			public static LocString SORT_ASC_FMT = "{0}, sorted low to high";
			public static LocString SORT_CLEARED_FMT = "{0}, sort cleared";
			// The same for a column of names. {0} = column name
			public static LocString SORT_AZ_FMT = "{0}, sorted A to Z";
			public static LocString SORT_ZA_FMT = "{0}, sorted Z to A";
			// Help entries for table navigation
			public static LocString NAVIGATE_TABLE = "Navigate rows and columns";
			public static LocString JUMP_FIRST_LAST = "Jump to first or last row";
			public static LocString SORT_COLUMN = "Sort by column on header row";
			// Resource storage column header
			public static LocString STORED = "Stored";
			// World filter
			public static LocString ALL_WORLDS = "All";
			public static LocString SWITCH_WORLD = "Switch between worlds";
		}

		// Verbose-interface metadata. Spoken only when the Verbose interface setting
		// is on, always appended at the END of an announcement so the leading
		// distinguishing word is never delayed. Control roles follow screen-reader
		// convention; ONI dropdowns are presented as left/right pickers, so the
		// dropdown role is spoken as "picker", never "combo box".
		public partial class VERBOSE {
			public static LocString ROLE_BUTTON = "button";
			public static LocString ROLE_PICKER = "picker";
			public static LocString ROLE_SLIDER = "slider";
			// Spoken for on/off toggles. The control is a checkbox, but the value
			// (on/off) is already spoken, so "toggle" reads better than "checkbox".
			public static LocString ROLE_TOGGLE = "toggle";
			// Spoken for a one-of-several selection (e.g. radio-style tool filters).
			public static LocString ROLE_RADIO = "radio button";
			// Appended to a drillable item (one that opens a sub-list on Enter).
			public static LocString SUBMENU = "submenu";
			// Header-row affordance: this column header sorts the table on Enter.
			public static LocString SORT_BUTTON = "sort button";
			// {0} = 1-based position, {1} = total count.
			public static LocString POSITION = "{0} of {1}";
			public static LocString ROW_OF = "row {0} of {1}";
			public static LocString COLUMN_OF = "column {0} of {1}";
			// Spoken at the end of a tab switch.
			public static LocString TAB_OF = "tab {0} of {1}";
			// Suffix on a table/grid screen or tab name.
			public static LocString TABLE = "table";
			public static LocString GRID = "grid";
		}

		/// Physical appearance descriptions for each duplicant personality.
		/// Translators: these describe what each duplicant looks like visually
		/// (skin tone, hair, clothing, expression, posture). They are the only
		/// way a blind player can know what a duplicant looks like, so keep
		/// them vivid and descriptive.
		public partial class DUPE_DESCRIPTIONS {
			public static LocString ABE = "Brown skin with a shock of spiky white hair swept dramatically backward, like he styled it in a wind tunnel and committed to the results. Big round eyes and a small, contented smile. He wears a blue jumpsuit with gold trim and a matching belt, giving him the look of a tiny, well-dressed dandelion.";
			public static LocString ADA = "Dark brown skin framed by a magnificent cloud of curly brown hair that doubles the apparent size of her head. Her brow is furrowed and her mouth is set in a flat line that says she has already judged you and found you lacking. She wears a red-and-black jumpsuit with a yellow belt, arms hanging at her sides like she can't be bothered to do anything with them.";
			public static LocString AMARI = "Dark brown skin and short dark locs that stick out in every direction like a crown of small antennae. He's got a warm, easygoing smile and stands with his hands on his hips in a pose that radiates \"I've got this.\" Yellow-green top, black pants, and a belt that's doing its best to hold the whole outfit together.";
			public static LocString ARI = "Pale skin and a dark mohawk that stands at attention like it has somewhere important to be. Their eyes are permanently narrowed into a skeptical squint, paired with thick eyebrows and a mouth that can't quite decide between a smirk and a scowl. They wear a yellow-and-orange striped top with black pants, looking like a very small, very suspicious bumblebee.";
			public static LocString ASHKAN = "Light-medium skin with dark hair slicked neatly to one side. His eyes are squeezed shut in a beaming smile so wide it takes up most of his face, like someone just told a joke only he heard. He wears a teal top with yellow shoulder accents and black pants, looking pleasantly overdressed for asteroid life.";
			public static LocString BANHI = "Dark brown skin and dark hair pulled into two neat buns perched on top of her head. Her eyes are half-lidded and her mouth is set in a slight frown, the universal expression of someone who is too cool to be here. She wears a dark top splashed with a bold orange pattern and black pants, arms hanging at her sides like she can't be bothered to do anything with them either.";
			public static LocString BUBBLES = "Light skin and lavender hair twisted into two buns that sit atop her head like a pair of angry little cinnamon rolls. Her brow is furrowed and her mouth is clenched in a grimace that suggests she is about three seconds from headbutting someone. She wears a blue top with yellow accents and black pants, fists balled at her sides. Everything about her posture says the name \"Bubbles\" was not her choice.";
			public static LocString BURT = "Dark brown skin with dark hair gathered into a tidy bun on top of his head. He sports a wide, toothy grin that takes up roughly a third of his face and suggests he just remembered something wonderful. He wears a red top with a gold collar and black pants, arms slightly outstretched like he's about to offer you a hug whether you want one or not.";
			public static LocString CAMILLE = "Medium-dark skin and a swooping bob of auburn hair that falls across one side of her face. Her expression sits in the narrow zone between wistful and mildly unimpressed, brow slightly furrowed like she's remembering something from a long time ago and isn't sure she likes it. Blue top with yellow accents and black pants.";
			public static LocString CATALINA = "Light skin and a blonde bob that bounces with the force of her enthusiasm. Her eyes are squeezed shut and her grin is enormous, showing every tooth she owns, like someone who has decided that smiling hard enough counts as a personality. She's caught mid-stride in a maroon top with gold accents and black pants, one arm flung out, running full tilt toward something the rest of us can't see.";
			public static LocString DEVON = "Pale skin and a mop of wavy brown hair that flops to one side like it gave up halfway through styling itself. Wide eyes and a tiny mouth frozen in a look of mild surprise, as though they just walked into a room and forgot why. They wear an orange patterned top and black pants, standing with their hands clasped together in a posture that suggests they would very much like to be somewhere else but are too polite to leave.";
			public static LocString ELLIE = "Olive skin and a cascade of wavy blonde hair that frames her face like a set of curtains she refuses to tie back. She has a big toothy smile and bright, eager eyes that are practically vibrating with excitement about something she hasn't told you yet. She wears a blue-and-orange striped top with black pants.";
			public static LocString FRANKIE = "Tan skin topped by a sweep of dark hair and, more importantly, two of the most commanding eyebrows ever printed by a Printing Pod. They sit above a flat, no-nonsense expression like a pair of caterpillars that have achieved self-actualization. The rest of Frankie is there too, wearing a blue-and-gold top with black pants, but honestly the eyebrows are doing all the heavy lifting.";
			public static LocString GOSSMANN = "Pale skin and blonde hair pulled back into a little flip at the side. Her eyes are scrunched shut and she's wearing a lopsided grin, leaning slightly to one side like she just told a joke and is already laughing at it before anyone else can react. Gold top with dark accents and black pants. Her whole posture radiates the energy of someone who is absolutely about to do something silly.";
			public static LocString HAROLD = "Medium-brown skin and a generous halo of dark curly hair that adds considerable volume to an otherwise unremarkable silhouette. His eyes droop slightly and his mouth is set in a flat line, the face of a man who is present and accounted for and not much else. Teal-and-yellow striped top, black pants. Harold is here.";
			public static LocString HASSAN = "Tan skin and brown hair swept loosely to one side. His eyes are cast downward and slightly to the left, as though he's trying very hard not to make eye contact with whoever is looking at him right now. Arms crossed over an orange top with teal accents and black pants. His whole posture is a polite request to not be perceived.";
			public static LocString JEAN = "Pale skin and dark hair pulled into a small topknot, giving their head the silhouette of an apple with a stem. Their eyes are wide and slightly unfocused, paired with a faint smile that suggests the lights are on but the occupant has stepped out briefly. Teal top with gold accents and black pants, arms out at their sides as though they forgot they had them.";
			public static LocString JOSHUA = "Dark brown skin and short dark hair. His eyes are closed and he wears a soft, blissful smile, balanced on one foot with his arms stretched wide like a child pretending to be an airplane. Blue top with orange accents and black pants. He has the round, gentle face and carefree posture of a duplicant who has never once been startled by anything.";
			public static LocString LEIRA = "Medium-brown skin and a big, buoyant puff of curly brown hair that looks like it could cushion a fall from any height. She has bright eyes and a wide, toothy smile, hands clasped together in front of her in the universal gesture of someone who is genuinely delighted to see you. Yellow top with black trim and black pants.";
			public static LocString LIAM = "Pale skin topped with a fluffy mop of bright blue curls that look like someone glued a cloud to his head and dyed it. His eyes are wide and his mouth is stretched into a huge grin, arms thrown wide open as though he's about to embrace the entire asteroid. Teal top with gold accents and black pants. He radiates the unhinged enthusiasm of someone who has not yet realized what he's gotten himself into.";
			public static LocString LINDSAY = "Medium-brown skin and a neat brown bob that swoops across her forehead. Her eyes are closed in a composed, pleasant smile, the kind that says everything is fine and will remain fine as long as nobody does anything stupid. Yellow top with lighter accents and black pants. She stands with an easy, relaxed posture that somehow still communicates she could ruin your day if provoked.";
			public static LocString MAE = "Light skin and a bold blonde pompadour swept back with dark sides, the kind of hairstyle that requires more confidence than most people have. She wears a steady, knowing look with a slight upturn at the corners of her mouth. Red-orange patterned top and black pants. She stands with her weight settled and her chin up, a person who has already decided how this is going to go.";
			public static LocString MARIE = "Pale skin and a heap of golden-yellow curls piled on top of her head like a fancy dessert. She has a faint, suspicious glow about her and a wobbly little grimace that suggests she knows exactly why she's glowing and has decided not to address it. Orange-gold top and black pants. She stands with a stiff uncertainty, like someone posing for a photo they didn't agree to.";
			public static LocString MAX = "Tan skin and a tuft of curly brown hair that sits on their head like a concerned shrub. Their brow is creased and their eyes are wide, staring slightly off to one side at something only they can see and clearly wish they couldn't. Blue top with orange accents, black pants, arms hanging limply at their sides.";
			public static LocString MEEP = "Light skin and a flat brown haircut with a little tuft on top, like someone started styling it and gave up. A thick, unbroken unibrow sits above wide, eager eyes, and enormous buck teeth jut out proudly from a permanent grin. Gold top, black pants, caught mid-bounce on one foot with his arms out, looking like a wind-up toy that someone forgot to aim in a useful direction.";
			public static LocString MI_MA = "Pale skin and a big puff of grey curly hair, the kind that has seen decades and is not impressed by any of them. Her eyes are narrowed into a permanent squint and her mouth is a thin, flat line of judgment. Blue top with gold accents, black pants. She has the posture and expression of a grandmother who has already decided you're not dressed warmly enough.";
			public static LocString NAILS = "Tan skin and sandy hair held back by a purple headband. Their eyes are closed and they're wearing a soft, contented smile, standing in a relaxed slouch with one arm tucked behind their back. Teal top with yellow accents and black pants. They look like they just had a really good stretch and are still enjoying it.";
			public static LocString NIKOLA = "Pale skin and a wild explosion of spiky blonde hair that shoots upward and outward, as though he recently stuck a fork in something electrical and has no regrets about it. His expression is flat and unreadable, mouth set in a straight line, eyes staring forward with the quiet intensity of a man doing calculations you didn't ask for. Gold-yellow top, black pants.";
			public static LocString NISBET = "Pale skin and a shaggy mane of reddish-brown hair that sweeps across her face. She has big green eyes and a small, tight-lipped expression, hands clasped in front of her in a way that could be read as shy if you didn't know better. Dark top with a bold orange pattern and black pants. She's compact and unassuming, with the tightly coiled posture of someone who takes up less space than she needs to.";
			public static LocString OTTO = "Tan skin and a head of tight blonde curls. Their eyes are wide and their mouth is doing a nervous little squiggle, a face permanently braced for impact. Teal top with orange accents and black pants, standing with a stiff, uncertain posture like someone who just heard a loud noise and hasn't located the source.";
			public static LocString PEI = "Pale skin and light blue hair swept up into a high bun with wispy bangs framing her face. She has big dark eyes and a perky little smile, fists raised in a peppy, can-do pose that suggests boundless enthusiasm and not necessarily a plan. Green top with darker accents and black pants.";
			public static LocString QUINN = "Light skin and a bright orange bowl cut with straight-across bangs, the kind of haircut that commits fully and asks no questions. They have big dark eyes and a cheerful little smile, standing with their arms out in a relaxed, open posture. Red top with yellow accents and black pants. They look like the friendliest person at a party you didn't know you were attending.";
			public static LocString REN = "Pale skin and dark hair that juts upward in stiff, uneven spikes. His brow is slightly furrowed and his mouth is a small, flat line, eyes fixed on a point well past the camera. Maroon top with gold accents, black pants. He has the thousand-yard stare of a very small, very spiky statue.";
			public static LocString ROWAN = "Light skin and a mop of curly auburn hair. His eyes are squeezed shut and his mouth is stretched into a colossal grin showing every available tooth, arms flung wide, balanced on one foot like he's about to launch into either a hug or a musical number. Teal top with yellow accents and black pants. Every part of him is at maximum extension.";
			public static LocString RUBY = "Dark brown skin and a close-cropped brown buzz cut. Their eyes are slightly narrowed and their mouth curls into a subtle smirk, the look of someone who already knows the answer to the question they just asked you. Dark top with a bold orange pattern and black pants, hands tucked behind their back in a pose that's equal parts casual and vaguely threatening.";
			public static LocString STEVE = "Dark brown skin and a neat dark flat-top haircut with sharply defined edges. He has a knowing smile and stands with his fists on his hips in a classic superhero pose, radiating a confidence that may or may not be backed up by anything. Blue top with an orange belt and black pants. He looks like a man who is absolutely certain about things.";
			public static LocString STINKY = "Pale skin and shaggy brown hair that sticks out in clumps, looking like it hasn't been introduced to a comb in its entire existence. A white headband stretches across his forehead, and below it he wears a big, oblivious grin. A ragged animal pelt is draped over his shoulders on top of a yellow shirt, black pants. Faint green wavy lines emanate from his general vicinity. He is completely unbothered by this.";
			public static LocString TRAVALDO = "Dark brown skin and short dark hair with a sharp part on one side. His face is completely, aggressively neutral, mouth a straight horizontal line, eyes level and unblinking. Yellow top with black trim and black pants. He stands with his arms slightly out, palms open, projecting all the emotional range of a filing cabinet.";
			public static LocString FREYJA = "Pale skin and a flowing mane of silver-white hair that sweeps around her face and past her shoulders, shimmering with a faint icy blue tint. She has big dark eyes and a small, self-satisfied smirk, the face of someone who knows something you don't and is enjoying it. Blue top with gold accents and black pants, fists at her sides. She looks like winter personified and slightly up to no good.";
			public static LocString HIGBY = "Pale skin and dark hair slicked back, with what appears to be a bone or feather tucked behind one ear as an accessory. He has big dark eyes and a wide, toothy grin, fists up in an enthusiastic stride like a man who is going somewhere and is thrilled about it. Gold-yellow top with a darker belt and black pants. He looks like the most upbeat caveman you've ever met.";
			public static LocString MAYA = "Tan skin and brown hair pulled back in a loose braid, streaked through with a bold band of grey that she clearly did not earn from relaxation. She has big dark eyes and a warm smile, one hand raised in an easy wave. Teal top with gold accents and black pants. She has the relaxed, unfazed look of someone who has seen some things and waved hello to all of them.";
			public static LocString SENA = "Dark brown skin and dark hair swept up into an elegant updo, pinned with a gold flower that matches the gold earring dangling from one ear. She has big dark eyes and a composed, satisfied smile. She wears a lavender top with bold gold stripes and matching gold cuffs, looking significantly more put-together than anyone on an asteroid has any right to be. Black pants, standing with her arms at her sides, radiating the energy of a woman who accessorized on purpose.";
			public static LocString JORGE = "Dark brown skin almost entirely hidden beneath layers of ragged wraps and bandages. A massive tangle of dark olive-green hair spills over his face and down past his shoulders, obscuring everything but a pair of eyes peeking out from the undergrowth. A thick scarf covers his lower face. He wears rough, hand-wound cloth instead of the standard jumpsuit, looking like a man who has been alone on an asteroid for a very long time and has dressed accordingly.";
			public static LocString TURNER = "Pale skin and light brown hair swept to one side. They're wearing a wide, toothy grin that's trying very hard to look natural and not quite getting there, eyes bright and slightly too open. Blue top with gold accents and black pants, caught mid-step with their arms out, the body language of someone who is acutely aware that they are being perceived and cannot decide what to do about it.";
			public static LocString CHIP = "Dark brown skin with the left half of their face replaced by a silver metal plate, one organic eye and one dark cybernetic lens. A row of golden, kernel-shaped LED bumps runs across the top of their head in place of hair. They wear a purple top with glowing cyan trim and black pants, with mechanical arms that end in chunky teal-jointed fists. Despite being roughly forty percent replacement parts, they're wearing a cheerful little smile.";
			public static LocString EDWIREDO = "Pale skin with an enormous dark cybernetic lens covering most of the right side of his face, filled with a teal grid pattern. His remaining eye is a small dot above a content little smile, giving the impression that losing half his face to machinery hasn't dampened his mood. A teal fin crests the top of his head and mechanical ports stud the side of his skull. Purple top with glowing cyan trim, black pants, one hand raised in a friendly wave.";
			public static LocString GIZMO = "Tan skin with a mechanical monocle bolted over his left eye, its lens glinting with magnification rings. His head is ringed by a halo of circuit boards and metal components arranged like a tech-scrap crown, where hair would normally be. He has one small organic eye and a pleased little smile beneath the monocle, looking like the happiest thing in the room and also the most heavily accessorized. Purple top with cyan accents, black pants, one hand up in a wave.";
			public static LocString SONYAR = "Dark brown skin with silver metal plating covering the left side of her face. A spray of rainbow-colored streaks, pink, blue, green, and yellow, erupts from the top of her head like a neon mohawk that refused to pick just one color. She has one organic eye and a confident little smirk. Purple top with glowing cyan trim, mechanical arms with teal joints, black pants. She stands with her fists at her sides, looking like the kind of upgrade that voids the warranty.";
			public static LocString STEELA = "Pale skin and an enormous puff of metallic silver curls that look like they were wound from actual steel wool. A dark visor band runs across her eyes, behind which two round white lenses glow like headlights. She wears a small, composed smile beneath the visor, the expression of someone who has processed the situation and found it mildly amusing. Purple top with cyan trim, mechanical fists, black pants.";
			public static LocString ULTI = "Tan skin with the right side of their head encased in silver plating, housing a large circular teal lens where an eye used to be. A swept-back fin of lavender-pink hair crowns the top of their head. Their remaining organic eye is small and cheerful, paired with a pleased little smile. Purple top with glowing cyan trim, black pants with teal-accented joints, one hand raised in a casual wave. They look like someone who is fifty percent machine and one hundred percent fine with it.";
			public static LocString KAI = "Tan skin and a shaggy golden-blonde bob that falls around their face in loose beachy waves, like they just wandered up from the surf and shook dry. Their expression is calm and unbothered, small dark eyes and a relaxed little smile. They wear a deep red top over black pants patterned with fish scales like a wetsuit, with gold trim at the cuffs and belt. The whole outfit says lifeguard; the face says nap.";
			public static LocString MINNOW = "Pale porcelain skin and a tumble of pearlescent hair that fades from pinkish white at the crown through lavender to purple at the tips, with bright blue and pink streaks tucked underneath and choppy bangs sweeping across her forehead. A sprinkle of small blue dots marks her cheeks, like freckles that decided to be sea spray instead. She has big round dark eyes and a gentle, contented smile. She wears a lavender top with a high aqua collar and a wide aqua band around the middle, black fish-scale-patterned pants, sky-blue gloves, and pale blue boots.";
			public static LocString ZOE = "Tan skin with a scatter of brown freckles across her nose and cheeks. Her bright violet hair is swept up and back into a tall wave that trails off into a long shaggy tail behind her, with one curly strand springing up from her forehead like an antenna, and the side of her head buzzed short to a pale lavender stubble. Big dark eyes and a huge open-mouthed laugh full of gappy teeth. She wears a pale blue button-front tunic with a blue scarf knotted at her neck, a dark grey belt, chunky brown gloves, and brown boots, and stands with her fists planted on her hips like she is about to announce something tremendous.";
		}
	}
}
