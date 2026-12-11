namespace STRINGS {
	public partial class ONIACCESS {
		// Crew assignment screen labels
		public partial class CREW_SCREEN {
			public static LocString AVAILABLE = "Available";
			// {0} = total assigned count after toggle (int)
			public static LocString TOTAL_FORMAT = "{0} total";
		}

		// Recipe queue screen labels
		public partial class RECIPE {
			// {0} = queue count number or "Forever"
			public static LocString QUEUE_COUNT = "Queue: {0}";
			// {0} = number of other material options
			public static LocString OTHER_OPTIONS = "{0} other options";
			// The singular of OTHER_OPTIONS
			public static LocString OTHER_OPTIONS_ONE = "1 other option";
		}

		// Select module side screen section headers
		public partial class MODULE_SCREEN {
			public static LocString MODULES = "Select module";
			public static LocString MATERIALS = "Select material";
			public static LocString FACADE = "Select skin";
		}

		// Receptacle (e.g. Display Shelf, Flower Pot) side screen
		public partial class RECEPTACLE {
			// {0} = number of depositable items (int)
			public static LocString ITEM_COUNT = "{0} items";
			// The singular of ITEM_COUNT
			public static LocString ITEM_COUNT_ONE = "1 item";
			// {0} = how many of an item the colony has for a receptacle (a number)
			public static LocString AMOUNT_AVAILABLE = "{0} available";
			// {0} = comma-separated extent directions from BUILD_MENU.EXTENT_* (e.g. "2 up, 1 right")
			// Spoken when selecting a multi-cell plant in a farm tile
			public static LocString EXTENT_CLEAR = "extends {0}, clear";
			public static LocString EXTENT_BLOCKED = "extends {0}, blocked";
		}

		// Fabricator (e.g. Rock Crusher, Kiln) side screen
		public partial class FABRICATOR {
			// {0} = queue count from the fabricator's UI label (int)
			public static LocString QUEUED = "{0} queued";
			public static LocString CONTINUOUS = "continuous";
			public static LocString NOT_QUEUED = "not queued";
			// Recipe cannot be fabricated (missing materials or research)
			public static LocString UNAVAILABLE = "unavailable";
		}

		public partial class GEOTUNER {
			// {0} = number of geotuners targeting this geyser
			public static LocString TUNER_COUNT = "{0} tuners";
			// The singular of TUNER_COUNT
			public static LocString TUNER_COUNT_ONE = "1 tuner";
		}

		// Color names for the Pixel Pack building's decorative color picker.
		// These are approximate labels, not precise color specifications.
		// Translate to the closest natural color word in the target language.
		public partial class COLORS {
			public static LocString DARK_GRAY = "dark gray";
			public static LocString BLUE = "blue";
			public static LocString DARK_BLUE = "dark blue";
			public static LocString INDIGO = "indigo";
			public static LocString PURPLE = "purple";
			public static LocString MAROON = "maroon";
			public static LocString DARK_RED = "dark red";
			public static LocString BROWN = "brown";
			public static LocString DARK_OLIVE = "dark olive";
			public static LocString DARK_GREEN = "dark green";
			public static LocString FOREST_GREEN = "forest green";
			public static LocString DEEP_GREEN = "deep green";
			public static LocString DARK_TEAL = "dark teal";
			public static LocString BLACK = "black";
			public static LocString GRAY = "gray";
			public static LocString DODGER_BLUE = "dodger blue";
			public static LocString ROYAL_BLUE = "royal blue";
			public static LocString BLUE_VIOLET = "blue violet";
			public static LocString MAGENTA = "magenta";
			public static LocString CRIMSON = "crimson";
			public static LocString RED_ORANGE = "red orange";
			public static LocString ORANGE = "orange";
			public static LocString DARK_GOLD = "dark gold";
			public static LocString GREEN = "green";
			public static LocString MEDIUM_GREEN = "medium green";
			public static LocString SEA_GREEN = "sea green";
			public static LocString TEAL = "teal";
			public static LocString WHITE = "white";
			public static LocString SKY_BLUE = "sky blue";
			public static LocString CORNFLOWER = "cornflower";
			public static LocString VIOLET = "violet";
			public static LocString ORCHID = "orchid";
			public static LocString HOT_PINK = "hot pink";
			public static LocString SALMON = "salmon";
			public static LocString TANGERINE = "tangerine";
			public static LocString GOLD = "gold";
			public static LocString CHARTREUSE = "chartreuse";
			public static LocString BRIGHT_GREEN = "bright green";
			public static LocString SPRING_GREEN = "spring green";
			public static LocString CYAN = "cyan";
			public static LocString MEDIUM_GRAY = "medium gray";
			public static LocString OFF_WHITE = "off-white";
			public static LocString LIGHT_BLUE = "light blue";
			public static LocString LAVENDER = "lavender";
			public static LocString LIGHT_PURPLE = "light purple";
			public static LocString LIGHT_PINK = "light pink";
			public static LocString LIGHT_ROSE = "light rose";
			public static LocString BEIGE = "beige";
			public static LocString CREAM = "cream";
			public static LocString LIGHT_GOLD = "light gold";
			public static LocString LIGHT_LIME = "light lime";
			public static LocString PALE_GREEN = "pale green";
			// RGB 184, 248, 216
			public static LocString MINT = "mint";
			// RGB 0, 252, 252
			public static LocString AQUA = "aqua";
			// RGB 216, 216, 216
			public static LocString LIGHT_GRAY = "light gray";
		}

		// Pixel Pack building side screen and cursor announcement
		public partial class PIXEL_PACK {
			public static LocString ACTIVE = "active";
			public static LocString STANDBY = "standby";
			public static LocString PALETTE = "color palette";
			public static LocString ACTIVE_COLORS = "active colors";
			public static LocString STANDBY_COLORS = "standby colors";
			// {0} = pixel slot number (1-indexed int)
			public static LocString PIXEL_SLOT = "pixel {0}";
			public static LocString IN_USE = "in use";
			// {0} = number of colors in palette (int)
			public static LocString PALETTE_COUNT = "{0} colors";
			// The singular of PALETTE_COUNT
			public static LocString PALETTE_COUNT_ONE = "1 color";
			// The Pixel Pack's three buttons, which are pictures with no text or tooltip
			public static LocString COPY_ACTIVE_TO_STANDBY = "Copy active colors to standby";
			public static LocString COPY_STANDBY_TO_ACTIVE = "Copy standby colors to active";
			public static LocString SWAP_COLORS = "Swap active and standby colors";
		}

		// Telepad (Printing Pod) side screen badge notifications
		public partial class TELEPAD {
			public static LocString NEW_ACHIEVEMENTS = "new achievements";
			public static LocString SKILL_POINTS = "skill points available";
		}

		// Door/checkpoint access control side screen
		public partial class ACCESS_CONTROL {
			public static LocString ALLOWED = "allowed";
			public static LocString BLOCKED = "blocked";
			public static LocString LOCKED = "Door locked, access control disabled";
			// Traversal direction labels: named by travel direction
			public static LocString PASS_LEFT = "passing from right to left";
			public static LocString PASS_RIGHT = "passing from left to right";
			public static LocString PASS_UP = "passing from bottom to top";
			public static LocString PASS_DOWN = "passing from top to bottom";
			public static LocString DEFAULT_PASS_LEFT = "default, passing from right to left";
			public static LocString DEFAULT_PASS_RIGHT = "default, passing from left to right";
			public static LocString DEFAULT_PASS_UP = "default, passing from bottom to top";
			public static LocString DEFAULT_PASS_DOWN = "default, passing from top to bottom";
			// A door's default permissions for a category, on the category's line.
			// {0} and {2} = a direction (PASS_LEFT, PASS_UP ...), {1} and {3} = ALLOWED or BLOCKED
			public static LocString DEFAULT_PERMISSIONS = "{0} {1}, {2} {3}";
		}

		// Entity details screen (inspecting a selected building, duplicant, or item)
		public partial class DETAILS {
			public static LocString NO_ERRANDS = "No errands";
			public static LocString SCHEDULE = "Schedule";
			public static LocString CURRENT_TASK = "Current task";
			public static LocString ACTIONS_TAB = "Actions";
			public static LocString NO_ACTIONS = "No actions";
			// Help line of the key that starts building a copy of the selected building
			public static LocString COPY_BUILDING = "Copy building";
			// Spoken when that key is pressed on something the game cannot copy
			// (not a building, or a building the build menu does not offer)
			public static LocString COPY_BUILDING_UNAVAILABLE = "cannot be copied";
			// The header of one errand of a building. {0} = the errand's name as the game
			// gives it, {1} = the item being delivered, or the recipe being made
			public static LocString ERRAND_DETAIL = "{0}: {1}";
			// "both" as in "both directions" (left and right); used in
			// CURRENT_DIRECTION to describe a building that accepts
			// duplicants from either side (e.g. "Current direction: both.")
			public static LocString DIRECTION_BOTH = "both";
			// {0} = direction word (e.g. "both", "left", "right")
			public static LocString CURRENT_DIRECTION = "Current direction: {0}.";
			// A building's direction button. {0} = CURRENT_DIRECTION filled in,
			// {1} = the button's own text, which names the next direction
			public static LocString DIRECTION_BUTTON = "{0} {1}";
			public static LocString PRIORITY = "Priority";
			public static LocString PIN_RESOURCE = "Pin resource";
			// {0} = duplicant name, {1} = hat/role name, {2} = skills subtitle
			public static LocString DUPE_HAT_SUBTITLE = "{0}, {1}, {2}";
			// {0} = duplicant name, {1} = skills subtitle
			public static LocString DUPE_SUBTITLE = "{0}, {1}";
			// {0} = critter or plant name, {1} = the game's subtitle (e.g. "Wood-Molting Critter")
			public static LocString ENTITY_SUBTITLE = "{0}, {1}";
			// {0} = entity name, {1} = tab display name
			public static LocString ENTITY_TAB = "{0}, {1}";
			// {0} = bottom-left coordinates, {1} = top-right coordinates
			public static LocString RANGE = "Range: {0} to {1}";
			// Sky visibility for buildings that scan at a fixed height (telescopes, mission control).
			// {0} = relative Y coordinate of the scan row (integer)
			public static LocString SKY_CLEAR_AT_HEIGHT = "Sky clear at height {0}";
			// Sky visibility for buildings with diagonal scan patterns (space scanner)
			// where there is no single scan height to report
			public static LocString SKY_CLEAR = "Sky clear";
			// {0} = relative Y coordinate of the scan row (integer),
			// {1} = comma-separated list of relative X positions of blocked columns
			public static LocString SKY_BLOCKED_AT_HEIGHT = "Blocked columns at height {0}: {1}";
			// {0} = semicolon-separated coordinate pairs (e.g. "3, 45; 7, 48")
			// for diagonal scan patterns where each blocked column is at a different height
			public static LocString SKY_BLOCKED = "Blocked: {0}";
			// {0} = pathing description
			public static LocString PATHING = "Pathing behaviour: {0}";
			// Synthetic details-screen entry explaining duplicant work reach mechanics
			public static LocString REACH = "Work reach: A duplicant can work on targets up to 2 tiles above their head, 3 tiles below their feet, and 2 tiles to either side. Storage tasks are an exception, reaching 3 tiles to either side instead of 2. When a target is at a diagonal, digging and tile construction can reach through that corner even if both tiles are solid. Other tasks require at least one of those corner tiles to be open. Otherwise, solid tiles always block work reach. The game recalculates valid work positions whenever terrain changes, for example from digging or construction.";
			// {0} = raw NavGrid name for unmapped grids
			public static LocString PATHING_UNKNOWN = "{0} (unknown)";
			// Auto-Sweeper and support building section header: buildings the
			// arm can service, or the support building can optimize
			public static LocString IN_RANGE = "In Range";
			// Spoken as the only item when the section has no buildings
			public static LocString NOTHING_IN_RANGE = "Nothing in range";
			// Appended to an In Range item whose output lands on a different
			// cell (conveyor chutes, dispensers, fabricator products).
			// {0} = coordinates of the landing cell
			public static LocString DROPS_TO = "drops to {0}";
			// DROPS_TO variant when the landing cell is not reachable by the
			// sweeper: it can deliver to this building but not collect the
			// output. {0} = coordinates of the landing cell
			public static LocString DROPS_TO_BLOCKED = "drops to {0}, out of reach";
			// Appended when a building's delivery cell (its pivot) is not
			// reachable but its output landing is: the sweeper can collect
			// products but cannot deliver ingredients
			public static LocString DELIVERY_OUT_OF_REACH = "delivery cell out of reach";
			// Appended to a Robo-Miner item: its dig area overlaps the
			// sweeper's range, so mined debris lands where the sweeper works
			public static LocString MINING_OVERLAP = "mining area overlaps";
			// Support building In Range items: whether this support building is
			// currently speeding up the listed building
			public static LocString SUPPORT_OPTIMIZED = "optimized";
			public static LocString SUPPORT_NOT_OPTIMIZED = "not optimized";
			// Printing Pod Blueprints tab: header over the vista choices, the
			// scenic backdrops its projector can show
			public static LocString VISTAS = "Vistas";
			// Drywall's Rotate button in the Blueprints tab. {0} = the button's
			// label, {1} = the wall's current orientation (e.g. "facing up")
			public static LocString BLUEPRINT_ROTATION = "{0}, {1}";
			// Spoken each time the open Auto-Sweeper's arm finishes a pickup.
			// {0} = item and amount, {1} = the building it came out of, or the
			// coordinates it was lying at when it was loose debris
			public static LocString SWEEPER_PICKED_UP = "Picked up {0}, from {1}";
			// Spoken each time the open Auto-Sweeper's arm finishes a delivery.
			// {0} = item and amount, {1} = destination building
			public static LocString SWEEPER_DROPPED = "Dropped {0}, to {1}";

			public class PATHING_DESC {
				public static LocString DUPLICANT = "Is 1 wide by 2 tall. Walks on solid ground and can travel vertically or horizontally on ladders. Can climb ledges up to 2 tiles tall, jump over gaps 1 tile wide, and drop down ledges up to 2 tiles tall. Can also reach a platform 2 tiles away horizontally and 1 tile up, or 1 tile away and 2 tiles up. Falls through larger drops, though will attempt to avoid this.";
				// Appended to DUPLICANT when the duplicant has the CanSwim perk
				public static LocString DUPLICANT_SWIM = "Can also swim through liquid in any direction, dive in from ledges up to 2 tiles above the water, climb out onto ledges up to 2 tiles above the surface, and grab ladders and fire poles directly from the water. Swimming in an atmo suit, jet suit, or lead suit is much slower.";
				public static LocString WALKER_1X1 = "Occupies 1 tile. Walks on solid ground. Can climb ledges up to 2 tiles tall, cross gaps 1 tile wide, and drop down ledges up to 2 tiles tall.";
				public static LocString WALKER_BABY = "Occupies 1 tile. Walks on solid ground but can only move horizontally on flat surfaces. Cannot climb, jump, or cross gaps, unlike an adult.";
				public static LocString WALKER_1X1_NOJUMP = "Occupies 1 tile. Walks on solid ground. Can climb or descend ledges 1 tile tall, but cannot cross gaps or climb taller ledges, unlike most walkers.";
				public static LocString WALKER_1X2 = "Occupies 1 wide by 2 tall. Walks on solid ground. Can climb ledges up to 2 tiles tall, cross gaps 1 tile wide, and drop down ledges up to 2 tiles tall. Needs more vertical clearance than smaller walkers due to its height.";
				public static LocString WALKER_2X2 = "Occupies 2 wide by 2 tall. Walks on solid ground. Can climb or descend 1-tile ledges over a 2-tile horizontal distance, but cannot climb steeper ledges. Needs more clearance than smaller creatures due to its size.";
				public static LocString SURFACE_CLIMBER = "Occupies 1 tile. Walks on solid ground, climbs walls, and walks upside-down on ceilings, transitioning freely around corners between all four surfaces. On the floor, can climb ledges up to 2 tiles tall, cross gaps 1 tile wide, and reach platforms up to 2 tiles away horizontally and 2 tiles up.";
				public static LocString SURFACE_CLIMBER_BABY = "Occupies 1 tile. Walks on solid ground, climbs walls, and walks upside-down on ceilings, transitioning freely around corners between all four surfaces. Cannot climb ledges, jump gaps, or cross drops on the floor, unlike an adult.";
				public static LocString TREE_CLIMBER = "Occupies 1 tile. Walks on solid ground, climbs walls, and walks upside-down on ceilings, transitioning freely around corners between all four surfaces. On the floor, can climb ledges up to 2 tiles tall, cross gaps 1 tile wide, and drop down ledges up to 2 tiles tall.";
				public static LocString FLOATER = "Occupies 1 tile. Hovers 1 tile above the nearest solid surface or liquid below it, following the terrain contour from above. If submerged by rising liquid, can swim to escape.";
				public static LocString FLYER_1X1 = "Occupies 1 tile. Flies freely through open air in any direction. If submerged by rising liquid, can swim to escape.";
				public static LocString FLYER_1X2 = "Occupies 1 wide by 2 tall. Flies freely through open air in any direction. If submerged by rising liquid, can swim to escape. Needs more vertical clearance than smaller flyers.";
				public static LocString FLYER_2X2 = "Occupies 2 wide by 2 tall. Flies freely through open air in any direction. If submerged by rising liquid, can swim to escape. Needs significant clearance to navigate.";
				public static LocString SWIMMER_1X1 = "Occupies 1 tile. Swims through liquid in any direction. On dry land, flops around searching for nearby liquid but cannot walk.";
				public static LocString SWIMMER_1X2 = "Occupies 1 wide by 2 tall. Swims through liquid in any direction. On dry land, flops around searching for nearby liquid but cannot walk. Needs deeper liquid than 1-tile swimmers due to its height.";
				public static LocString SWIMMER_2X2 = "Occupies 2 wide by 2 tall. Swims through liquid in any direction. On dry land, flops around searching for nearby liquid but cannot walk. Needs deeper and wider liquid than smaller swimmers due to its size.";
				public static LocString DIGGER = "Occupies 1 tile. Walks on solid ground, climbs walls, and walks upside-down on ceilings, transitioning freely around corners between all four surfaces. Can also burrow into soft natural tiles and tunnel through solid material, emerging back onto any surface. Cannot dig through very hard materials or refined metals.";
				public static LocString ROBOT = "Is 1 wide by 2 tall. Walks on solid ground and can travel vertically or horizontally on ladders. Can climb ledges up to 2 tiles tall, jump over gaps 1 tile wide, and drop down ledges up to 2 tiles tall. Can also reach a platform 2 tiles away horizontally and 1 tile up, or 1 tile away and 2 tiles up. Cannot use transit tubes or fire poles.";
				public static LocString ROBOT_FLYER = "Occupies 1 tile. Flies freely through open air in any direction. Can pass through doors. If submerged by rising liquid, can swim to escape.";
			}
		}

		// Side screen spoken labels
		public partial class SIDESCREENS {
			// Appended to rocket pilot info when an auto-pilot module is active
			public static LocString COPILOT_ROBO = "Copilot: Robo-Pilot";
			// Spice Grinder recipe dropdown label
			public static LocString SELECT_SPICE = "Select spice";
			// Storage tile current selection: {0} = item name or "None"
			public static LocString STORING = "Storing: {0}";
			// A Signal Counter's count and maximum, which the game shows side by side.
			// {0} = the game's count text, which ends in its own space ("3 of ",
			// "3 % " in advanced mode), {1} = the maximum
			public static LocString COUNTER_COUNT = "{0}{1}";
			// The diamond a Drillcone holds, as the game's bar shows it.
			// {0} = the element's name (Diamond), {1} = the mass held
			public static LocString HARVEST_STORED = "{0}: {1}";
		}

		// Rockets in flight
		public partial class SPACE_SIDESCREENS {
			// A rocket module's name numbered among modules of the same name: {0} the name, {1} the number.
			public static LocString NUMBERED_NAME = "{0} {1}";
		}

		public partial class OTHER_SIDESCREENS {
			// The art style screen's clear button, a picture with only a tooltip
			public static LocString CLEAR_ARTWORK = "Clear";
		}

		// A side screen added by a Workshop mod
		public partial class WORKSHOP_SIDESCREEN {
			// Its first line
			public static LocString UNVERIFIED = "unverified mod screen";
		}

		public partial class CRITTER_DESCRIPTIONS {
			public static LocString HATCH = "A round, low-slung critter with a large domed shell in muted purple, marked with darker purple spots. Most of its front is taken up by a wide, gaping mouth lined with uneven yellow teeth. It has four short grey legs and small dark eyes set near the top of its shell.";
			public static LocString HATCHHARD = "A Hatch variant built like a rough boulder with legs. Its entire body is angular grey rock, with a flat, slab-like head that juts forward over a broad jaw with a visible underbite. Darker cracks and faceted edges run across its surface, and its legs are thick and dark grey.";
			public static LocString HATCHVEGGIE = "A Hatch variant covered in long, shaggy dark-green fronds that sweep back from its head and drape over its body like unkempt foliage. Its mouth is wide open, showing pale teeth against a yellow interior. A curled, fern-like tail extends from its back end. The overall silhouette is wilder and shaggier than the base Hatch.";
			public static LocString HATCHMETAL = "A sleek Hatch variant in deep cobalt blue with a smooth, helmet-shaped shell that curves down over its face like a visor. Instead of the stubby legs of other Hatches, it has long, curved dark claws that extend forward. Its teeth are visible in a thin line beneath the shell's edge, and the overall shape is more streamlined and compact.";
			public static LocString LIGHTBUG = "A small, teardrop-shaped bug with a pale yellow glowing body that tapers to a point at the bottom. It has two large round black eyes near the top and a pair of tiny translucent wings that spin like a helicopter rotor above its head. No visible legs — it hovers in the air.";
			public static LocString LIGHTBUGORANGE = "A Shine Bug with the same teardrop shape and spinning rotor wings, but with a warm peach-orange glow instead of yellow. Its two large black eyes sit near the top of its body, and its underside tapers to a soft point.";
			public static LocString LIGHTBUGPURPLE = "A rich purple version of the Shine Bug with the same teardrop body and helicopter-rotor wings. Its body glows violet, and it has the same two round black eyes. The wings above its head have a slight purple tint as well.";
			public static LocString LIGHTBUGPINK = "A pink Shine Bug with a soft magenta glow and faint horizontal stripes across its teardrop body. Same hovering posture and spinning rotor wings as the other Shine Bugs, with two round black eyes near the top.";
			public static LocString LIGHTBUGBLUE = "A sky-blue Shine Bug with a bright cyan glow. Its translucent body has a slight aqua sheen, and its spinning rotor wings are tinted light blue. Same teardrop shape and two round black eyes as the rest of the family.";
			public static LocString LIGHTBUGBLACK = "A dark, almost black Shine Bug with a deep indigo body that barely glows. Its silhouette is the same teardrop shape, but the dark coloring makes it look like a shadow with two pale eyes. The rotor wings above are dark grey.";
			public static LocString LIGHTBUGCRYSTAL = "A white Shine Bug with a brilliant cyan-white glow that radiates outward from its body. Its teardrop shape is almost washed out by the intense light. Faint turquoise highlights outline its eyes and the edges of its rotor wings.";
			public static LocString SQUIRREL = "A small, round critter covered in spiky olive-green quills that fan out in all directions like a tiny hedgehog-cactus. It has a pale yellow face with two large dark eyes, a small nose, and a wide toothy grin. Its short brown feet poke out from underneath the quills.";
			public static LocString SQUIRRELHUG = "A fluffy, round critter covered in soft pink-lavender fur instead of quills. It has two large upright ears tipped in purple and a pair of stubby purple arm-wings spread to the sides. Its face is pale pink with big dark eyes and a small toothy smile, giving it a cuddly stuffed-animal look.";
			public static LocString SQUIRRELAQUATIC = "A Pip morph made over into a little sea creature, bright aquamarine from head to tail. Instead of quills it has webbed fins: a large pair fanning out from its sides like wings, and three smaller ones rising from its head like ears and a crest, every fin tipped in coral red. Its face has two big dark eyes, a tiny pink nose, and a pair of long white buckteeth above a pale bib on its chest. The lower half of its body is covered in overlapping teal scales and ends in a fish tail, with two small red feet tucked underneath.";
			public static LocString DRECKO = "A low, lizard-like critter with a flat brown head and half-closed sleepy eyes. Its body is almost entirely hidden under a massive mound of puffy, cloud-like grey-white wool that billows out above and behind it. Short stubby legs are barely visible beneath the wool.";
			public static LocString DRECKOPLASTIC = "A Drecko variant covered in rows of large, overlapping blue-grey scales instead of wool, running from its head to its tail like shingles. Its face is steel blue with a visible underbite showing two front teeth. The scales have a polished, metallic sheen compared to the base Drecko's fluffy coat.";
			public static LocString CRAB = "A stout, crab-like critter with a large cracked pink shell covering its back. Two tall eyestalks with round black eyes extend upward from the top of its head. Its face is pink and flat, and it stands on short dark legs. The shell has visible fracture lines and angular plates, giving it a rough, weathered look.";
			public static LocString CRABWOOD = "A dark green-grey Pokeshell variant whose shell resembles rough tree bark or petrified wood. Its eyestalks are the same dark grey-green, and its face and legs are a muted teal. The shell has vertical ridges and a woody, organic texture instead of the base Pokeshell's cracked plates.";
			public static LocString CRABFRESHWATER = "A bright blue Pokeshell variant with a smooth, clean-looking shell. Its eyestalks are topped with golden-yellow bulbs, and it has a small blue crest or fin on the back of its shell. Its face and legs are a cheerful blue, and the overall appearance is shinier and tidier than the base Pokeshell.";
			public static LocString PUFT = "A round, bloated flying critter with a golden-yellow body marked by darker horizontal stripes. It has two large bulging eyes that point in different directions and a huge wide-open mouth taking up most of its front. A small dark tail trails behind it. It floats in the air like an overstuffed balloon.";
			public static LocString PUFTALPHA = "A sickly yellow-green Puft with a droopy, grumpy expression. It has half-lidded eyes and the same gaping mouth, but its body has small spiky protrusions along the top and darker green shading. Short stubby legs dangle below, and its overall look is more irritable than the base Puft.";
			public static LocString PUFTOXYLITE = "A teal-blue Puft covered in chunky, rock-like bumps across its surface, making it look heavier and more solid than other Pufts. It has the same wide mouth and bulging eyes, but its body is studded with irregular dark teal nodules. Short dark legs dangle beneath its lumpy frame.";
			public static LocString PUFTBLEACHSTONE = "A bright green Puft with a fuzzy, mossy texture. Its body is rounder and puffier than other Pufts, with tufts of green fluff around its face. It has wide yellow-green eyes and the same open mouth, but the overall look is softer and more plush compared to its relatives.";
			public static LocString PACU = "A small angular fish with a pale green body and a single large yellow eye with a slit pupil. It has sharp, blade-like fins that sweep back from its head and tail, giving it a sleek, aggressive profile. Its mouth is a thin line at the front of its pointed face.";
			public static LocString PACUTROPICAL = "A colorful Pacu variant with a bright pink-orange body rimmed with frilly, leaf-shaped green fins. It has the same single large eye, but in a warmer orange tone. The fins are wider and more ornamental than the base Pacu's, giving it a tropical reef-fish appearance.";
			public static LocString PACUCLEANER = "A round, plump cyan-blue fish with a coiled, snail-like body shape. Its single large eye has a darker ring around it. Unlike the angular base Pacu, the Gulp Fish is rounder and more compact, with small curved fins. Its body curls slightly inward, giving it a swollen, well-fed look.";
			public static LocString OILFLOATER = "A flat, ray-like critter with a wide, dark purple body that spreads out like a pancake. It has two small pointed horns on top of its head and a simple face with small dot eyes and a faint smile. Its body tapers to a thin tail at the back, and it glides through the air like a manta ray.";
			public static LocString OILFLOATERHIGHTEMP = "A dark crimson-red Slickster with the same flat, ray-like shape. Its body looks like it's made of cooling lava, with a deep maroon surface and slightly glowing red edges. Its horns and features are the same as the base Slickster, but the overall color suggests intense heat.";
			public static LocString OILFLOATERDECOR = "A Slickster with the same flat, ray-like body shape, but in a lighter blue-purple tone. It has tufts of shaggy blue-green hair or fur growing from the top of its head, flopping forward over its face. The same small horns poke up through the hair, and its expression is the same simple smile.";
			public static LocString MOLE = "A chunky, mole-like critter with a segmented purple-mauve body covered in round darker spots. It has a flat, pointed snout with a large yellow eye and a grey band around its neck. Its body is divided into visible segments like an armadillo, and it has four small grey legs. Short and barrel-shaped overall.";
			public static LocString MOLEDELICACY = "A Shove Vole variant with the same barrel-shaped body, but in warm tan and pink tones. Its segments are lined with rows of golden-yellow spiky studs that jut out along its back and sides. It has a rosy pink face with a large teal eye and a small snout. The gold spikes give it a more armored, decorative look.";
			public static LocString MOO = "A large, floating cow-like critter with a round teal-green body and a flat, droopy face. It has a wide grey-green muzzle, small dark eyes, and a shaggy tuft of pale hair on top of its head. Its underside is slightly darker and ragged-looking. It hovers in the air despite its bulky, lumbering appearance.";
			public static LocString DIESELMOO = "A shaggier, darker version of the Gassy Moo covered in thick grey-brown fur with darker spots. It has a prominent pink-grey snout and small dark eyes peering out from under a spiky dark mane. Its fur hangs down in heavy clumps, making it look like a woolly mammoth crossed with a floating cow.";
			public static LocString GLOM = "A small, dark teal blob-creature with a single enormous yellow eye that dominates its face. It has a hooded, cloak-like shape with a rounded top and three stubby tentacle-legs at the bottom. Dark spots dot its body, and the overall look is somewhere between a germ and a tiny hooded figure.";
			public static LocString STATERPILLAR = "A fat, leaf-shaped slug with a dark teal body covered in overlapping rounded segments like a caterpillar. It has two thin antennae poking up from its head and a small pale face at the front. Tiny nub-like feet run along its underside. Its body tapers to a point at the tail end.";
			public static LocString STATERPILLARLIQUID = "A paler, mint-green version of the Plug Slug with the same leaf-shaped body and antennae. Its segments are lighter and more washed out, with a grey-green stripe pattern across its back. Its face is small and pale, and its overall color is softer and more muted than the base Plug Slug.";
			public static LocString STATERPILLARGAS = "A muddy yellow-brown Plug Slug variant with a lumpy, warty texture. Its antennae are thicker and stubbier, and its body has a heavier, more bloated look. The color is a dull mustard-olive, and its face has a grumpy, squinting expression. It looks dirtier and more sluggish than the other Plug Slug variants.";
			public static LocString DIVERGENTBEETLE = "A round beetle-like critter with a large dark blue domed shell that covers most of its body like a helmet. Underneath, a small grumpy face peeks out with squinting yellow-green eyes. Its legs are tucked under the shell, and the overall shape is a smooth, compact dome sitting close to the ground.";
			public static LocString DIVERGENTWORM = "A large green grub with a thick, segmented body and several curved green horn-like protrusions rising from its back. It has a wide head with visible pale teeth in a broad grin. Its body is a muted olive-green with darker green accents, and it looks like a chunky caterpillar crossed with a cactus.";
			public static LocString BEE = "A stout bee-like critter with a round brown-orange body, small translucent wings, and two green antennae. It has a large green eye or visor on the front of its face and a pointed stinger-like snout. Its body has darker brown stripes and it stands on short legs, looking like a compact, armored bumblebee.";
			public static LocString WOODDEER = "A fox-like critter with a fluffy teal-green body and a long curling tail. It has a narrow white face with a wide open mouth showing teeth, and tall dark antler-like branches growing from the back of its head. Its body is covered in soft fur and it stands on four short legs, giving it a woodland creature look.";
			public static LocString GLASSDEER = "A deep purple version of the Flox with icy blue crystal formations replacing the antler-like branches on its head. Its fur is dark violet with lighter purple accents, and its curling tail has a frostbitten look. The ice-crystal antlers glow pale blue, giving it a frozen, wintry appearance.";
			public static LocString ICEBELLY = "A large, woolly mammoth-like critter covered in thick, layered white fur arranged in overlapping scallops. It has a pink face partially hidden under the fur, two tall pink ears, a bushy white mustache, and a pair of small curved tusks. Its body is wide and round beneath all that fluffy white wool.";
			public static LocString GOLDBELLY = "A majestic variant of the Bammoth with deep purple-violet wool instead of white. It wears a golden crown-like crest on its head and has larger, more prominent curved tusks. Its face is pink-purple with a thick white beard, and the layered purple fur gives it a royal, regal bearing.";
			public static LocString SEAL = "A round, blob-shaped seal with a smooth teal body and a single large purple eye. A pointed horn or spigot juts forward from its nose like a narwhal tusk. It has a few small spots on its body, tiny flippers, and a content expression. Its shape is simple and blobby, like a water balloon with a horn.";
			public static LocString STEGO = "A stout, dinosaur-like critter with a round red-orange body and a row of broad green leaf-shaped plates running along its back like a stegosaurus. It has a small pointed head with a stubby snout, four short red legs, and a thick tail. The green leaf-plates give it a plant-dinosaur hybrid look.";
			public static LocString ALGAESTEGO = "An all-green version of the Lumb with a rounder, more bloated body. Instead of distinct leaf-plates, it has a large sail-like green fin running along its back. Its entire body is a uniform yellow-green, including its legs and head, and it has a sleepier, more docile expression than the base Lumb.";
			public static LocString BUTTERFLY = "A butterfly-like critter with large teal-green wings that spread wide and have pointed tips like leaves. Its small yellow-green body hangs between the wings with tiny legs dangling below. The wings have darker green vein-like patterns running through them, making the whole creature look like a pair of floating leaves.";
			public static LocString RAPTOR = "A small bird-dinosaur hybrid with a bright yellow head and a large crest of blue-teal feathers fanning up and back from its head like a mohawk. Its body is covered in layered blue feathers that fade to green at the tail. It stands upright on two legs with a short beak and an alert, energetic posture.";
			public static LocString CHAMELEON = "A squat, triceratops-like critter with a teal-green body covered in dark bumps and warts. It has a pointed horn on its nose, a bony frill at the back of its head, and a wide, flat face with a grumpy expression. Its four thick legs and low-slung body give it a stubborn, tank-like stance.";
			public static LocString PREHISTORICPACU = "A large, deep blue predatory fish with a massive hinged jaw lined with jagged yellow teeth. Its body is dark navy with scattered orange and blue spots, and it has a curved blue fin sweeping back from the top of its head. Small fins and a thick tail propel it through the water, and its overall silhouette is dominated by that enormous underbite.";
			public static LocString MOSQUITO = "A dark blue-black mosquito-like insect with two huge round reflective eyes that take up most of its head. It has a long, sharp proboscis pointing forward, thin antennae, and translucent wings. Its body is small and segmented behind the oversized head, with spindly legs. It looks like an oversized gnat with an attitude.";
			public static LocString SNAIL = "A snail almost entirely hidden beneath a huge cone-shaped spiral shell in pale pink and cream, carried on its back with the pointed tip angled up and behind it. Soft ridged bands wrap around the shell's curve. A small beige body pokes out from the wide opening at the front: a wedge-shaped head with two ear-like stubs, dark dot eyes, and a pointed little snout, like a tiny mouse peeking out from under its house. It rides on a flat skirt-like foot that hugs the ground.";
			public static LocString SNAILIRON = "A Slogo variant that traded the soft pink shell for full battle armor. Its shell is deep plum-black, bristling with tall dark-crimson spikes and dotted with oval golden studs between them. The body underneath is dark maroon, nearly black, with two glowing white dot eyes and a few small spikes of its own. The whole package looks less like a snail and more like a spiked mace someone left on the beach.";
			public static LocString SEAHORSE = "A seahorse with a deep blue-violet body speckled in tiny white dots, like a piece of night sky bent into an S-curve. A fan of magenta-pink spiny fins crests the back of its head, with a matching smaller fan on its back. Its segmented belly is pale pink, its snout is a long upturned tube, and it has a large dark eye and two small antenna stubs on top of its head. It floats upright with its tail curled beneath it.";
			public static LocString SQUID = "An upright squid wearing its deep crimson mantle like a drooping nightcap, swept back to a point, with two ear-like fins at the crown. The mantle is dusted with darker speckles that light up in pinks and blues when it glows. Beneath it, a thick beard of wavy orange tentacles hangs down like a mop, with two longer, thinner arms dangling at the sides, and a pale face peeking out between hood and beard.";
			public static LocString SEATURTLE = "A sea turtle with a pale green body and a low, dark green domed shell crowned by a cluster of tall sky-blue crystal shards, like a walking mineral deposit. Its head sports two big googly white eyes set close together above a small snout. Sturdy flippers stick out from under the shell, and a forked fish-tail fin trails behind.";
			public static LocString PARROTFISH = "A stubby fish that looks assembled from overlapping purple fans, each pleated segment trimmed in gold where it meets the next. Its oversized head is a smooth purple plate ending in a sharp parrot-like beak with a dark zigzag mouth line, and it has a round cream-gold eye. The tail flares out in a bat-wing-shaped fluke. The overall effect is somewhere between a fish and an art deco lamp.";
			public static LocString PUFFERFISH = "A plump fish with a turquoise back smudged with orange-brown patches and dashed with short dark spines lying flat, over a cream-yellow belly. Three googly eyes with yellow pupils cluster above an enormous flat orange bill. Its fins and broad tail are striped in tan and cream. It can puff up into a near-perfect spiked ball, teal on top and cream underneath.";
			public static LocString SEAFAIRY = "A critter that looks exactly like a swimming kelp leaf. Its head is a smooth green teardrop with a round yellow eye and a tiny open mouth at the tip, and its body trails behind as a long leaf-blade tail in layered greens with darker veins. Only the eye gives it away as an animal rather than a piece of drifting seaweed.";
		}
	}
}
