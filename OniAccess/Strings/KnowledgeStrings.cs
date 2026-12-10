namespace STRINGS {
	public partial class ONIACCESS {
		// Research screen (browse, queue, and tree tabs)
		public partial class RESEARCH {
			public static LocString HANDLER_NAME = "Research";
			public static LocString BROWSE_TAB = "Browse";
			public static LocString QUEUE_TAB = "Queue";
			// Tab name shared by research and skills tree views
			public static LocString TREE_TAB = "Tree";
			// Tech status labels
			public static LocString AVAILABLE = "available";
			public static LocString LOCKED = "locked";
			public static LocString COMPLETED = "completed";
			public static LocString ACTIVE = "active";
			// {0} = comma-joined prerequisite names (research techs or skills)
			public static LocString NEEDS_FMT = "needs {0}";
			// {0} = comma-joined names of buildings/items unlocked
			public static LocString UNLOCKS_FMT = "unlocks {0}";
			// {0} = prerequisite tech name (appended to mark it complete)
			public static LocString PREREQ_COMPLETED = "{0} completed";
			// {0} = comma-joined research point values with type (e.g. "100 Science, 50 Engineering")
			public static LocString BANKED_POINTS_FMT = "banked research points: {0}";
			// {0} = tech name
			public static LocString QUEUED = "{0} queued";
			// {0} = tech name
			public static LocString CANCELED = "{0} canceled";
			// {0} = tech name; the game's cancel clears the whole queue
			public static LocString CANCELED_QUEUE_CLEARED = "{0} canceled, queue cleared";
			public static LocString QUEUE_EMPTY = "no research queued";
			public static LocString NO_BANKED_POINTS = "no banked research points";
			public static LocString DEAD_END = "no further techs";
			// Spoken at the top of a tech or skill tree (no parent nodes)
			public static LocString ROOT_NODE = "no prerequisites";
			// Browse tab bucket/section headers (shared by research and skills screens)
			public static LocString BUCKET_AVAILABLE = "Available";
			public static LocString BUCKET_LOCKED = "Locked";
			public static LocString BUCKET_COMPLETED = "Completed";
			// Help entries
			public static LocString JUMP_TO_TREE_HELP = "Jump to tech in tree view";
			public static LocString QUEUE_CANCEL_HELP = "Select or cancel research";
			public static LocString CANCEL_HELP = "Cancel selected research";
			// {0} = current points (float), {1} = required points (float), {2} = research type name
			public static LocString PROGRESS_ENTRY = "{0} of {1} {2}";
			// {0} = research points (whole number), {1} = research type name: "15 Novice Research"
			public static LocString POINTS_ENTRY = "{0} {1}";
			// Tree grid. {0} = tier number (int); techs of tier 1 need no other tech
			public static LocString TIER_FMT = "Tier {0}";
			// {0} = comma-joined names of the techs or skills this one leads to
			public static LocString LEADS_TO_FMT = "leads to {0}";
			// Title of the list of prerequisites to go to, when there are several
			public static LocString PREREQUISITES = "Prerequisites";
			// Title of the list of techs or skills this one leads to, when there are several
			public static LocString LEADS_TO = "Leads to";
			public static LocString HELP_PREREQUISITES = "Go to a prerequisite";
			public static LocString HELP_LEADS_TO = "Go to what this leads to";
		}

		// Skills screen (duplicant skills, hats, boosters)
		public partial class SKILLS {
			public static LocString HANDLER_NAME = "Skills";
			// Tab name shared by skills and schedule screens
			public static LocString DUPES_TAB = "Duplicants";
			public static LocString SKILLS_TAB = "Skills";

			// {0} = number of available skill points (int)
			public static LocString POINTS = "{0} points";
			// {0} = current morale (float), {1} = morale expectation (float)
			public static LocString MORALE_OF = "morale {0} of {1}";
			// {0} = hat/role name or NO_HAT
			public static LocString HAT_LABEL = "hat: {0}";
			public static LocString NO_HAT = "no hat";
			// {0} = comma-joined skill group interest names
			public static LocString INTERESTS = "interests: {0}";
			public static LocString NO_INTERESTS = "no interests";
			// {0} = current XP toward next point (float), {1} = XP needed for next point (float)
			public static LocString XP_PROGRESS = "{0} of {1} experience to next point";
			// {0} = hat/role name
			public static LocString HAT_QUEUED = "{0} queued";

			// Browse tab section headers
			public static LocString BUCKET_DUPE_INFO = "Dupe Info";
			public static LocString BUCKET_MASTERED = "Mastered";
			public static LocString BUCKET_BOOSTERS = "Boosters";

			// Skill status labels
			public static LocString AVAILABLE = "available";
			public static LocString MASTERED = "mastered";
			public static LocString LOCKED = "locked";
			// Skill was granted automatically (not learned)
			public static LocString GRANTED = "granted";
			public static LocString MORALE_DEFICIT = "morale deficit";
			// Duplicant has an interest in this skill's group
			public static LocString INTERESTED = "interested";
			public static LocString NO_SKILL_POINTS = "no skill points";
			// {0} = skill name, {1} = status text (mastered/available/locked reason)
			public static LocString NAME_STATUS = "{0}, {1}";
			// Attribute modifier line. {0} = modifier description, {1} = sign ("+" or ""), {2} = value (float)
			public static LocString MODIFIER_LINE = "{0} {1}{2}";
			// Attribute total. {0} = attribute name, {1} = total value (float)
			public static LocString HEADER_TOTAL = "{0} {1}";
			// {0} = duplicant name (in Duplicants tab, marked as stored/available)
			public static LocString NAME_STORED = "{0}, stored";
			// {0} = duplicant name, {1} = formatted points string (from POINTS)
			public static LocString NAME_POINTS = "{0}, {1}";
			// {0} = trait name that blocks learning this skill
			public static LocString BLOCKED_BY = "blocked by {0}";
			// {0} = morale cost (int)
			public static LocString MORALE_NEED = "{0} morale need";
			// {0} = number of duplicants who mastered this skill (int)
			public static LocString MASTERED_BY = "mastered by {0}";
			// {0} = skill name
			public static LocString LEARNED = "{0} learned";
			public static LocString CANNOT_LEARN = "cannot learn";
			public static LocString DEAD_END = "no further skills";

			// Booster slot management
			// {0} = assigned slot count (int), {1} = unlocked slot count (int)
			public static LocString BOOSTER_SLOTS = "{0} of {1} booster slots used";
			// {0} = count (int). Used for boosters assigned and crew member counts
			public static LocString ASSIGNED = "{0} assigned";
			// {0} = number of unassigned boosters available (int)
			public static LocString BOOSTER_AVAILABLE = "{0} available";
			public static LocString BOOSTER_HINT = "use plus to assign, minus to unassign";
			public static LocString BOOSTER_ASSIGNED = "booster assigned";
			public static LocString BOOSTER_UNASSIGNED = "booster unassigned";
			public static LocString NO_BOOSTERS_AVAILABLE = "no boosters available";
			public static LocString NONE_ASSIGNED = "none assigned";
			public static LocString NO_EMPTY_SLOTS = "no empty slots";

			// {0} = hat/role name
			public static LocString HAT_SELECTED = "{0} selected";

			// Help entries
			public static LocString JUMP_TO_TREE_HELP = "Jump to skill in tree view";
			public static LocString LEARN_HELP = "Learn skill or select hat";
			public static LocString BOOSTER_HELP = "Assign or unassign boosters with +/-";
			// The two buttons on a booster row
			public static LocString BOOSTER_ASSIGN = "Assign";
			public static LocString BOOSTER_UNASSIGN = "Unassign";
		}

		// In-game encyclopedia (Codex) browser
		public partial class CODEX {
			public static LocString CATEGORIES_TAB = "Categories";
			public static LocString CONTENT_TAB = "Content";
			public static LocString NO_ARTICLE = "no article selected";
			// Announced for codex entries that haven't been unlocked yet
			public static LocString LOCKED_CONTENT = "locked content";
			// {0} = a recipe's ingredients, "name, amount" joined by "; " (e.g. "requires Dirt, 75 kg; Water, 75 kg")
			public static LocString REQUIRES_FMT = "requires {0}";
			// {0} = what a recipe or a conversion makes, "name, amount" (e.g. "produces Mush Bar, 800 kcal")
			public static LocString PRODUCES_FMT = "produces {0}";
			// {0} = a recipe's duration (e.g. "time: 40s")
			public static LocString TIME_FMT = "time: {0}";
			// {0} = the fabricator, {1} = a recipe's duration (e.g. "made in Rock Crusher, time: 40s")
			public static LocString MADE_IN_TIME_FMT = "made in {0}, time: {1}";
			// {0} = number of hyperlinks in the article (int)
			public static LocString LINK_MENU = "{0} links";
			// Help entries
			public static LocString FOLLOW_LINK_HELP = "Follow link";
			public static LocString NO_BACK = "nothing to go back to";
			public static LocString NO_FORWARD = "nothing to go forward to";
			public static LocString HISTORY_FORWARD_HELP = "Go forward";
			// {0} = comma-separated names of an article's sub-entries (e.g. "entries: Sweetle, Grubgrub")
			public static LocString SUBENTRIES_FMT = "entries: {0}";
			// {0} = a converter's inputs, "name, rate" (e.g. "takes Salt Water, 5 kg/s").
			// Full line: "takes Salt Water, 5 kg/s. produces Water, 4.65 kg/s, input temperature"
			public static LocString TAKES_FMT = "takes {0}";
			// Output temperature mode: element is emitted at the same temperature as the input
			// Example: "produces Water, 4.65 kg/s, input temperature"
			public static LocString INPUT_TEMPERATURE = "input temperature";
			// Output temperature mode: element is emitted at the building's own temperature
			// Example: "produces Oxygen, 0.5 kg/s, building temperature"
			public static LocString BUILDING_TEMPERATURE = "building temperature";
			// Output temperature mode: element is emitted at least at a fixed temperature.
			// {0} = formatted temperature value (e.g. "40 °C")
			// Example: "produces Water, 5 kg/s, minimum 40 °C"
			public static LocString MINIMUM_TEMPERATURE = "minimum {0}";
		}
	}
}
