namespace STRINGS {
	public partial class ONIACCESS {
		// Colony setup / destination select screen
		public partial class COLONY_SETUP {
			// On the cluster line. {0} = how many world traits the cluster's worlds have,
			// {1} = the game's own "World Traits" (COLONYDESTINATIONSCREEN.TRAITS_HEADER)
			public static LocString TRAIT_COUNT = "{0} {1}";
			// On the cluster line. {0} = how many planetoids besides the start world
			public static LocString PLANETOID_COUNT = "{0} Planetoids";
		}

		// Panel/tab names announced when switching UI sections
		public partial class PANELS {
			public static LocString SEED = "World seed";
			public static LocString ACHIEVEMENTS = "Achievements";
			public static LocString VICTORY_CONDITIONS = "Victory conditions";
			public static LocString STATS = "Stats";
			public static LocString BUTTONS = "Buttons";
			public static LocString DLC = "DLC";
			public static LocString NEWS = "News";
			public static LocString NO_NEWS = "No news available";
			public static LocString COLONY_NAME = "Colony name";
			public static LocString RENAME = "Rename";
			public static LocString SHUFFLE_NAME = "Shuffle name";
		}

		// DLC ownership status labels
		public partial class DLC {
			public static LocString ACTIVE = "Active";
			public static LocString OWNED_NOT_ACTIVE = "Owned, not active";
			public static LocString NOT_OWNED = "Not owned";
		}

		// World generation progress screen
		public partial class WORLD_GEN {
			public static LocString COMPLETE = "World generation complete";
			// {0} = percentage complete (int, 0-100)
			public static LocString PERCENT = "{0} percent";
		}

		// Labels used in the duplicant selection and game setup screens
		public partial class INFO {
			public static LocString DIFFICULTY = "Difficulty";
			public static LocString STORY_TRAITS = "Story traits";
			// Fallback noun label for a game difficulty setting when its name is unavailable
			public static LocString SETTING = "setting";
			// Duplicant skill interest label
			public static LocString INTEREST = "Interest";
			public static LocString INTEREST_FILTER = "Interest filter";
			// Duplicant trait type labels
			public static LocString TRAIT = "Trait";
			public static LocString POSITIVE_TRAIT = "Positive trait";
			public static LocString NEGATIVE_TRAIT = "Negative trait";
			public static LocString BIONIC_UPGRADE = "Bionic upgrade";
			public static LocString BIONIC_BUG = "Bionic bug";
			// {0} = duplicant selection slot number (1-indexed int)
			public static LocString SLOT = "Slot {0}";
			// {0} = amount the colony already has (e.g. "200 kg")
			public static LocString COLONY_HAS = "Colony has: {0}";
			// {0} = mod-authored physical appearance description
			public static LocString DUPE_DESCRIPTION = "description: {0}";
			// {0} = mod-authored critter appearance description
			public static LocString CRITTER_DESCRIPTION = "description: {0}";
		}

		// Save/load screen labels
		public partial class SAVE_LOAD {
			public static LocString SAVE_INFO = "Save info";
			public static LocString CONVERT_ALL_TO_CLOUD = "Convert all to cloud";
			public static LocString CONVERT_ALL_TO_LOCAL = "Convert all to local";
			public static LocString DELETE = "Delete";
			// Tag appended to the most recent save file
			public static LocString NEWEST = "newest";
			// Tag appended to auto-save files
			public static LocString AUTO_SAVE = "auto-save";
		}

		public partial class VIDEO {
			public static LocString PLAYING = "Video playing";

			/// Audio descriptions for tutorial and cinematic videos.
			/// Translators: these describe visual content in short videos that play
			/// during in-game tutorials and victory sequences. Each string is spoken
			/// at a specific timestamp. Comments note what is happening on screen.
			public class DESCRIPTIONS {
				/// Artifact collection victory cinematic (14s). A dupe uncovers
				/// the final artifact and completes the museum collection.
				public class ARTIFACT {
					// [00:00] Dupe operates analysis station
					public static LocString STATION = "A duplicant operates an Artifact Analysis Station. The machine whirs and clanks, stripping away a layer of neutronium to reveal a pristine Old Teapot artifact. The cheerful dupe eagerly snatches up their newly uncovered treasure.";
					// [00:03] Carrying teapot through museum
					public static LocString CARRYING = "The duplicant hurries through a museum room carrying the teapot. They scurry past several Pedestals, which are already proudly displaying a variety of other curious space artifacts.";
					// [00:05] Placing teapot on pedestal
					public static LocString DISPLAY = "They carefully place the Old Teapot onto an empty Pedestal and strike a triumphant pose. A fellow duplicant, looking official with a clipboard and a snazzy hat, nods in approval at the new addition.";
					// [00:08] Clipboard checklist
					public static LocString CHECKLIST = "The view switches to the official looking clipboard, which holds a checklist of various artifact icons. A hand reaches in with a thick red marker and eagerly checks off the final artifact on the grid.";
					// [00:12] Celebration
					public static LocString CELEBRATE = "With the collection finally complete, the two duplicants celebrate their grand success. They throw their hands in the air and jump for joy among their completed museum of shiny space junk.";
				}

				/// Artifact collection victory loop (12s). A quiet museum
				/// displaying recovered space artifacts on pedestals.
				public class ARTIFACT_LOOP {
					// [00:00] Museum overview
					public static LocString DISPLAY = "A quiet museum display showcases the hard won treasures of your colony's cosmic archeological efforts. Several terrestrial artifacts rest proudly on pristine white pedestals against a muted blue wall.";
					// [00:04] Pedestal details
					public static LocString PEDESTALS = "On the pedestals sit a vintage brick cell phone followed by a mesmerizing pink plasma globe. Beside the globe is a simple red teapot and finally a strange mechanical arm. The bright pink energy inside the glass globe arcs and dances continuously bringing a little spark of life to the serene room.";
					// [00:08] Corkboard and floor details
					public static LocString CORKBOARD = "Behind the collection hangs a messy corkboard covered in pinned notes photographs and a blueprint featuring the Gravitas corporation logo. A solitary clipboard with a red pen lies carelessly discarded on the floor beneath the displays.";
				}

				/// "Digging" tutorial video (40s). Dupes mine ore to build a
				/// Microbe Musher, then accidentally flood their workspace.
				public class DIGGING {
					// [00:00] Dupes greet and plan
					public static LocString GREETING = "A solitary duplicant stands in an empty blue void waving cheerfully to the player. He is soon joined by a fellow dupe who gestures towards a blueprint for a Microbe Musher, an early game cooking station.";
					// [00:07] Mining ore from ceiling
					public static LocString MINING = "Before they can cook they need building materials. A glowing dig command appears on the rocky ceiling overhead, and the first dupe eagerly fires up his mining laser to zap a chunk of raw ore loose.";
					// [00:13] Building the Musher
					public static LocString BUILDING = "Using her multi-tool, the second dupe blasts the materials together to construct the shiny new Microbe Musher. A red alert immediately pops up on the machine, indicating that it lacks the resources to operate.";
					// [00:21] Mining dirt for recipe
					public static LocString DIRT = "To whip up a batch of dubious survival food they need a lump of dirt. Another dig command marks a target overhead which is quickly lasered down and chucked straight into the Musher hopper.";
					// [00:30] Reckless ceiling mining
					public static LocString RECKLESS = "The recipe also calls for water, prompting a rather reckless row of dig commands across the entire ceiling. Our happy-go-lucky miner blasts away the rocky barrier, completely oblivious to what is resting directly on top of it.";
					// [00:35] Catastrophic flood
					public static LocString FLOOD = "A massive uncontained reservoir of water comes crashing down and instantly floods their little workspace. The soaking wet dupes stand bewildered in the dark as this lesson in fluid dynamics comes to a splashy end.";
				}

				/// Geothermal victory intro cinematic (9s). The Geothermal
				/// Plant activates and dupes celebrate.
				public class GEOTHERMAL {
					// [00:00] Machine lid pops
					public static LocString LID = "The top of a massive metallic machine sits quietly within a bare tiled room. Suddenly the pressure releases and the heavy lid pops up with a visible hiss of steam.";
					// [00:02] Full plant revealed, dupes cheer
					public static LocString PLANT = "The camera snaps back to reveal the fully operational Geothermal Plant as its giant accordion-like bellow pumps forcefully up and down. Two duplicants stand on either side of the massive structure and cheer wildly at their monumental achievement.";
					// [00:06] Celebration, fade out
					public static LocString CELEBRATE = "The duplicants throw their hands in the air to celebrate their hard-earned victory as the plant efficiently cycles energy. With geothermal power finally flowing steadily, the scene slowly fades away.";
				}

				/// "Insulation" tutorial video (67s). Heat destroys crops, an Ice
				/// Fan fails, then Insulated Tiles save the day.
				public class INSULATION {
					// [00:00] Peaceful colony scene
					public static LocString PEACEFUL = "A cheerful duplicant waves playfully while standing next to a healthy row of blooming Bristle Blossoms. A ceiling light shines down, and everything seems perfectly peaceful in the colony.";
					// [00:04] Plants wilt from heat
					public static LocString WILT = "Suddenly, the Bristle Blossoms completely wither and close up. The duplicant begins to sweat profusely, tugging uncomfortably at her collar as the area becomes dangerously sweltering.";
					// [00:13] Temperature overlay shows heat
					public static LocString OVERLAY = "The Temperature Overlay activates on the screen, painting the room in harsh shades of orange and yellow. This reveals that intense environmental heat is leaking in, baking both the delicate plants and the poor duplicant.";
					// [00:21] Ice Fan cools temporarily
					public static LocString ICE_FAN = "An Ice Fan is constructed beside the crops, and our sweaty duplicant starts furiously cranking its handle. Cool blue arrows of chilling air flow out of the machine, slowly dropping the temperature and turning the room a more pleasant green.";
					// [00:29] Heat seeps back in
					public static LocString HEAT_RETURNS = "Unfortunately, glowing orange arrows indicate that the surrounding environmental heat is forcefully seeping right back into the area. Exhausted from fighting an unwinnable battle against the relentless warmth, the duplicant collapses onto the machine.";
					// [00:37] Second dupe has an idea
					public static LocString IDEA = "Another duplicant arrives and crosses her arms at the pitiful display. She taps her chin in thought, then snaps her fingers as a brilliant engineering idea strikes her.";
					// [00:45] Insulated Tiles built
					public static LocString INSULATED_WALLS = "In a poof of construction dust, a thick continuous border of Insulated Tiles is built. It completely encloses the planted crops and the Ice Fan, creating a sealed, heat-resistant greenhouse.";
					// [00:51] Cooling stays trapped inside
					public static LocString COOLING = "With the revived duplicant back to cranking the fan, the cool blue air now bounces safely off the insulated interior walls. The chilling effect remains perfectly trapped inside their new enclosed room.";
					// [00:57] Heat blocked outside
					public static LocString HEAT_BLOCKED = "Meanwhile, scorching orange arrows of heat from the outside environment bounce harmlessly off the exterior of the new structure. The Insulated Tiles successfully block the sweltering temperatures from ruining their cooling efforts.";
					// [01:02] Room freezes, dupes shiver
					public static LocString FREEZE = "The sealed room quickly drops to a crisp, icy temperature. The two duplicants flash a triumphant thumbs-up to celebrate their survival, but immediately hug themselves and chatter their teeth as they start to freeze across the room.";
				}

				/// Large Impactor defeated cinematic (10s). Rockets destroy the
				/// asteroid threat and dupes celebrate.
				public class LARGE_IMPACTOR_DEFEATED {
					// [00:00] Asteroid floating, rockets strike
					public static LocString ASTEROID = "A massive rocky asteroid floats menacingly against a starry blue space background. This is the Large Impactor, threatening the very existence of your colony before glowing rockets strike it from all sides.";
					// [00:02] Explosion shatters asteroid
					public static LocString EXPLOSION = "A brilliant white explosion rocks the screen, expanding outward with bright yellow energy rings. As the flash fades, the Large Impactor is revealed to be completely shattered into harmless chunks of space rock.";
					// [00:04] Fireworks over debris
					public static LocString FIREWORKS = "Dazzling fireworks burst around the floating debris, marking the glorious destruction of the planetary threat. The remnants drift peacefully through the cosmos.";
					// [00:06] Dupes watching on monitor
					public static LocString WATCHING = "Back inside the base, three duplicants are gathered around a clunky monitor watching the spectacular event. Two joyful dupes leap into a celebratory hug as colorful confetti rains from the ceiling.";
					// [00:08] Third dupe sheds a tear
					public static LocString RELIEF = "The third duplicant sheds a single, dramatic tear of absolute relief. The colony is completely saved, and another catastrophic existential crisis has been successfully averted.";
				}

				/// Large Impactor victory loop (10s). Shattered asteroid
				/// fragments drift through space.
				public class LARGE_IMPACTOR_SPACE_POI {
					// [00:00] Debris field in space
					public static LocString DEBRIS = "A quiet scene unfolds in deep space, showing a scattering of jagged asteroid fragments drifting slowly against a backdrop of blue nebulae and twinkling stars. The shattered remains of the large impactor tumble gently through the void.";
					// [00:05] Surface details on fragments
					public static LocString DETAILS = "Some of the larger chunks of space rock show distinct surface details or exposed colorful ores on their broken edges. The debris field continues its peaceful, endless orbit as the dust settles on a hard fought victory.";
				}

				/// Temporal Tear victory cinematic (10s). A rocket enters
				/// the Temporal Tear while mission control watches.
				public class LEAVE {
					// [00:00] Rocket approaches Temporal Tear
					public static LocString APPROACH = "A swirling, vividly colored portal called the Temporal Tear ripples through the dark expanse of space. A multi stage rocket cruises past floating asteroids, heading straight for the glowing anomaly.";
					// [00:02] Pilot enters, ship plunges in
					public static LocString ENTRY = "Inside the spacecraft, a cheerful duplicant pilot grips the steering controls with a determined little smile. On the outside, the ship plunges directly into the bright white center of the portal.";
					// [00:04] Mission control operator salutes
					public static LocString MISSION_CONTROL = "Down at Mission Control, a headset wearing operator looks anxious as she tracks the flight. She punches a large green button on her terminal, then breaks into a proud smile and delivers a crisp salute while the rest of the crew cheers.";
					// [00:08] Pilot crosses through
					public static LocString CROSSING = "Back in the cockpit, the pilot's momentary confusion quickly melts into an eager grin as the intense light of the Temporal Tear washes over her. Her joyful, starry eyed face flashes across a blinding white screen as she embarks on the colony's ultimate journey.";
				}

				/// Temporal Tear victory loop (12s). The Temporal Tear
				/// pulses in space surrounded by asteroids.
				public class LEAVE_LOOP {
					// [00:00] Glowing vortex
					public static LocString VORTEX = "A vibrant glowing vortex swirls continuously in the dark expanse of space. At its center shines a brilliant white light surrounded by undulating rings of soft teal and deep purple.";
					// [00:05] Asteroids in foreground
					public static LocString ASTEROIDS = "Several jagged asteroids float silently in the foreground around the massive anomaly. The distant starry background remains still while the colorful cosmic whirlpool slowly ripples.";
					// [00:08] Looping context
					public static LocString CONTEXT = "This serene looping view of the Temporal Tear plays endlessly on the victory screen. Our intrepid duplicants have finally escaped through the tear into the great unknown.";
				}

				/// "Locomotion" tutorial video (40s). A Duplicant demonstrates
				/// movement rules: gap jumping, wall climbing, ceiling clearance,
				/// and a friendly encounter with a Shine Bug.
				public class LOCOMOTION {
					// [00:00] Dupe waves from a platform
					public static LocString WAVE = "A smiling duplicant stands on a suspended platform, happily waving hello. This little clone is ready to demonstrate the basics of colony navigation.";
					// [00:04] Two-tile gap is too wide
					public static LocString GAP_BLOCKED = "The duplicant approaches a two-tile-wide gap. An overlay featuring a red X indicates that gaps wider than one tile are too far to jump across, leaving the dupe looking quite dejected.";
					// [00:09] Single-tile gap is jumpable
					public static LocString GAP_JUMP = "The gap closes to a single tile. A green checkmark overlay shows this is a manageable distance, and the duplicant cheerfully leaps across the small chasm.";
					// [00:13] Three-tile wall too high
					public static LocString WALL_BLOCKED = "Next up is a steep vertical wall. A red X overlay demonstrates that a three-tile-high ledge is unfortunately just out of reach for a jumping duplicant.";
					// [00:17] Two-tile wall is climbable
					public static LocString WALL_CLIMB = "When the ledge is suddenly lowered to a two-tile height, a reassuring green checkmark appears. Our determined friend easily clambers up the shorter wall.";
					// [00:21] Shine Bug floats down
					public static LocString SHINE_BUG = "A glowing Shine Bug gracefully floats down from above. The duplicant smiles broadly and reaches out, eager to greet the friendly critter.";
					// [00:24] Two-tile corridor is passable
					public static LocString CORRIDOR = "The duplicant heads toward a narrow corridor. A green checkmark overlay confirms that dupes require a passage at least two tiles high to walk through safely.";
					// [00:28] Dupe smacks into low ceiling
					public static LocString COLLISION = "Sprinting after the Shine Bug, the overly eager dupe smacks face-first into a low-hanging ceiling. They fall backward and hit the ground, rubbing their head in a dizzy daze.";
					// [00:31] One-tile gap is impassable
					public static LocString STUCK = "A red X overlay confirms that duplicants simply cannot squeeze through a tight one-tile-high gap. The poor dupe cowers in fear, feeling completely trapped and alone.";
					// [00:36] Shine Bug reunites with dupe
					public static LocString REUNION = "Fortunately, the floating Shine Bug has no such movement restrictions. The glowing bug easily glides through the tiny gap to reunite with the duplicant, who celebrates the moment with a joyful and much-needed hug.";
				}

				/// "Morale" tutorial video (75s). A dupe learns skills at a
				/// Neural Vacillator, gets stressed, and finds ways to restore morale.
				public class MORALE {
					// [00:00] Dupe at Neural Vacillator
					public static LocString INTRO = "A cheerful duplicant stands beside a towering Neural Vacillator. A meter above his head shows one green and one red block, indicating his morale is balanced. He gives a double thumbs-up.";
					// [00:10] Brain scan grants first skill
					public static LocString SKILL = "He hops inside, and a mechanical scanner lowers over his head. A stylized animation shows his brain glowing as it receives a new skill, represented by a pair of spinning gears.";
					// [00:18] Dupe is miserable
					public static LocString MISERABLE = "Back outside, the duplicant is now slumped over and absolutely miserable. Another duplicant walks by, notices his distress, and strokes her chin thoughtfully.";
					// [00:30] Food cheers him up
					public static LocString FOOD = "She excitedly tosses a Mush Bar, followed by a spiky Bristle Berry, straight into his face. He happily munches the snacks, his spirits instantly restored as he cheers.";
					// [00:40] Second skill granted
					public static LocString SECOND_SKILL = "The Vacillator unexpectedly springs to life and scans him again. A third red gear drops into the mental display, granting his brain an advanced skill.";
					// [00:48] Stress increases
					public static LocString STRESS = "This upgrade increases his demands, dropping a second red block onto his morale meter. He slumps over from the stress, prompting his companion to roll her eyes.";
					// [00:54] Arcade Cabinet
					public static LocString ARCADE = "She marches toward an Arcade Cabinet, plucking him out of the scanner and hurling him at the controls. They aggressively mash the buttons, adding three green morale blocks to his meter, but he soon starts pouting again.";
					// [01:07] Comfy Bed restores balance
					public static LocString BED = "Out of patience, she hurls him across the base into a Comfy Bed surrounded by paintings. He smiles as he settles into the blankets, gaining one final green block to perfectly balance his morale.";
				}

				/// "Piping" tutorial video (35s). A dupe builds pipes to connect
				/// a pump to an Espresso Machine, learning input/output ports.
				public class PIPING {
					// [00:00] Miserable caffeine-deprived dupe
					public static LocString MISERABLE = "A duplicant stands alone, looking completely miserable. Searching for a solution to his caffeine deprivation, he sighs heavily and points downward.";
					// [00:06] Pump and Espresso Machine revealed
					public static LocString OVERVIEW = "The view expands to reveal a Liquid Pump submerged in a pool of water below him. On the platform next to the duplicant sits an un-plumbed Espresso Machine.";
					// [00:10] Plumbing overlay shows ports
					public static LocString OVERLAY = "The plumbing overlay activates, displaying a green output arrow on the pump and a white input arrow on the Espresso Machine. An animated line demonstrates that liquids must flow from a green output to a white input.";
					// [00:16] Pipe built, water flows
					public static LocString PIPE_BUILT = "The duplicant whips out his tools and quickly builds a Liquid Pipe connecting the two ports. Once finished, blue spheres of fresh water automatically begin traveling through the pipes and into the machine's intake.";
					// [00:26] Output dumps on second dupe
					public static LocString SPLASH = "A second duplicant wanders by just as the machine begins running. Unfortunately, the Espresso Machine's green output port is piped directly over his head, dumping a steaming splash of polluted water onto him.";
					// [00:30] Lesson on input/output icons
					public static LocString LESSON = "The drenched duplicant groans in disgust. The video freezes to highlight the golden rule of plumbing: a white box with a downward arrow marks an input, while a green box with an upward arrow marks an output.";
				}

				/// "Power" tutorial video (30s). A dupe overloads a circuit
				/// then reorganizes it into two balanced circuits.
				public class POWER {
					// [00:00] Dupe waves in front of blueprint backdrop
					public static LocString INTRO = "A duplicant with a stylish pompadour stands proudly in front of a blue blueprint backdrop, waving cheerfully. He's ready to learn a little something about power management.";
					// [00:04] Building a Jumbo Battery
					public static LocString BATTERY = "Armed with a trusty sci-fi blowtorch, the dupe eagerly constructs a brand new Jumbo Battery. It hooks right up to an existing electrical wire, ready to store some serious juice.";
					// [00:08] Wire overloads
					public static LocString OVERLOAD = "Suddenly, the battery sparks wildly and belches smoke with a loud pop! A broken connection icon pops up as the attached wire turns an angry red, buckling under the excessive electrical strain.";
					// [00:13] Power Overlay shows overloaded circuit
					public static LocString OVERLAY = "The view shifts into the Power Overlay, revealing a disastrously long line of buildings all crammed onto one single wire. The overloaded circuit pulses bright red as power shuts down across the entire room.";
					// [00:19] Dupe has an idea
					public static LocString IDEA = "Our dupe pauses, tapping his chin in deep thought before raising a finger with a brilliant idea! He whips out a fresh blueprint and gets straight to work fixing the mess.";
					// [00:22] Dust cloud rebuild
					public static LocString REBUILD = "A massive cartoon dust cloud erupts across the screen. Inside the chaos, the dupe rapidly deconstructs and reorganizes the colony's electrical grid.";
					// [00:26] Two balanced circuits
					public static LocString RESULT = "The dust clears to reveal a much smarter setup. The machines are now cleanly divided into two separate, perfectly functioning green power circuits, and our dupe celebrates a job well done!";
				}

				/// Spaced Out intro cinematic (108s). A Temporal Tear accident
				/// shatters a planet and strands dupes on an asteroid fragment.
				public class SPACED_OUT_INTRO {
					// [00:00] Rocky asteroid in space
					public static LocString ASTEROID = "A small, rocky asteroid floats peacefully through the cosmos. Tiny, cute buildings are nestled into its craters.";
					// [00:03] Control room, portal on screen
					public static LocString CONTROL_ROOM = "Inside a bustling control room, a cheerful duplicant monitors a screen. A vibrant portal swirls safely on the display.";
					// [00:08] Rocket emerges, screen glitches
					public static LocString ROCKET = "The duplicant cheers as a rocket ship boldly emerges from the portal. But then, the screen violently glitches.";
					// [00:13] Shattered planet on display
					public static LocString SHATTERED = "The display now shows a shattered planet. The controller gasps in horror as an animation shows a rocket diving into a swirling blue wormhole.";
					// [00:23] Rockets soaring through cosmos
					public static LocString ROCKETS = "We see the actual rockets soaring through the cosmos. Inside one, a duplicant waves cheerfully, completely oblivious to any impending doom.";
					// [00:31] Crew watches in panic
					public static LocString PANIC = "Back in the control room, the rest of the crew watches with growing panic. On screen, a swarm of rockets frantically orbits the completely fractured planet.";
					// [00:42] Wireframe around planet
					public static LocString WIREFRAME = "A glowing blue wireframe appears around the planet, attempting to hold the crumbling pieces together. The wireframe suddenly snaps and vanishes.";
					// [00:49] Planet splits in two
					public static LocString SPLIT = "The giant planet splits violently in two. It radiates a volatile blue energy from its exposed core.";
					// [00:58] Planet materializes near asteroid
					public static LocString COLLISION = "The massive, broken planet abruptly materializes right next to the peaceful little asteroid. The control room erupts in wildly flailing chaos.";
					// [01:05] Asteroid struck, alien flashes
					public static LocString STRUCK = "The asteroid is struck and sent hurtling off course. Glitches suddenly flash across the view, showing bizarre, large-eyed alien critters.";
					// [01:11] Blinding flash, asteroid shatters
					public static LocString FLASH = "With a blinding flash of white light, the entire asteroid is shattered into jagged pieces.";
					// [01:18] Dupes fall into cavern
					public static LocString CAVERN = "A rocky ceiling crumbles, and three soot-covered duplicants plummet down. They crash onto the floor in a tangled, groaning heap.";
					// [01:29] Hatch opens on surface
					public static LocString HATCH = "Out in the cold void, a metal hatch slowly creaks open on a barren surface. A solitary duplicant in a round space helmet cautiously peeks out.";
					// [01:38] More dupes peek out
					public static LocString PEEK = "Two more helmeted dupes awkwardly squeeze their heads out beside her. The view slowly pans out to reveal their new, very permanent predicament.";
					// [01:43] Trio stranded in space
					public static LocString STRANDED = "They are stranded on a critically tiny fragment of rock. The oblivious trio stares blankly into space, entirely surrounded by floating space debris.";
				}

				/// Thriving victory cinematic (10s). Dupes throw a confetti
				/// party celebrating colony sustainability.
				public class STAY {
					// [00:00] Close-up, dupe cheers
					public static LocString CHEER = "A close-up shows a duplicant peacefully closing their eyes, then throwing their hands in the air with a massive joyful cheer. Colorful square confetti begins raining down from above.";
					// [00:02] More dupes join celebration
					public static LocString JOINING = "The camera pulls back to reveal more duplicants joining the celebration. One cheers in a full atmo suit while another wearing a gas mask happily hoists a giant jar of pickled mealwood.";
					// [00:04] Full room party
					public static LocString PARTY = "The view zooms out further to show a group of duplicants dancing, hugging, and tossing supplies in a pristine plastic-tiled room. Confetti continues to fall as the colony celebrates reaching true sustainability.";
					// [00:08] Scene fades
					public static LocString FADE = "The joyous scene rapidly shrinks into the distance before fading entirely into black.";
				}

				/// Thriving victory loop (10s). The messy aftermath of a
				/// colony celebration in a neglected room.
				public class STAY_LOOP {
					// [00:00] Empty room after party
					public static LocString ROOM = "The screen displays an empty room inside the asteroid colony in the quiet aftermath of a massive celebration. This is the continuous background loop of the victory screen playing after your duplicants have successfully established a thriving colony and decided to stay.";
					// [00:04] Floor littered with party remnants
					public static LocString DEBRIS = "The floor is heavily littered with the colorful remnants of a party including scattered confetti and a few overturned drinking cups. A large bright puddle of questionable green sludge stains the floorboards with a stray drinking straw sticking haphazardly out of it.";
					// [00:07] Bubble, pipes, and ladder
					public static LocString DETAILS = "A single delicate bubble floats gently near the left wall under the rough and uneven rocky ceiling above. Rusty metallic pipes snake along the back wall near an old wooden ladder that stands completely unused in the quiet room.";
				}

				/// Geothermal victory loop (10s). The Geothermal Plant pumps
				/// rhythmically while dupes celebrate.
				public class GEOTHERMAL_LOOP {
					// [00:00] Machine in metal room
					public static LocString MACHINE = "A massive piece of industrial machinery sits in the center of a metal paneled room flanked by tall ladders. This is the background for the Geothermal Plant victory screen which loops continuously to celebrate your colony's success.";
					// [00:03] Bellows pumping, left dupe dances
					public static LocString PUMPING = "The machine rhythmically pumps upwards to reveal a large purple bellows expanding in its midsection before compressing back down. On the left side of the room a duplicant dances joyfully while waving a wrench in the air.";
					// [00:06] Right dupe taps along
					public static LocString DANCING = "Over on the right a second duplicant in a yellow hard hat taps their foot and nods along rhythmically while holding a clipboard. The entire scene continues to bounce along in a lively endless loop of geothermal triumph.";
				}

				/// Finding Minnow victory loop (20s). A fish visits the empty
				/// chair at Minnow's abandoned underwater camp.
				public class AQUATIC_LOOP {
					// [00:00] Flooded biome, empty chair
					public static LocString CHAIR = "Sunlight filters down through the rippling waves of a tranquil, flooded biome. A wooden chair adorned with a starfish sits empty among the colorful anemones and marine vines.";
					// [00:06] Fish settles onto the chair
					public static LocString FISH = "A cute, puffed-up fish with bright orange and pink scales and little green fins swims into view. Finding the cozy spot vacant, it flutters over and settles comfortably onto the seat of the abandoned chair.";
					// [00:12] Fish rests, then swims away
					public static LocString REST = "The round little critter rests peacefully for a moment, blinking its large, expressive eyes. Perhaps realizing there are no duplicants around to share a breath of air with, it floats back up and leisurely swims away.";
					// [00:19] Empty camp sways in the current
					public static LocString CAMP = "The empty aquatic camp continues to gently sway with the water's current. With the mysterious survivor Minnow officially recruited, her former underwater outpost is left behind as a serene monument to your diplomatic victory.";
				}
			}
		}

		// Group A: colony setup and world generation
		public partial class EVENTS {
			// Settings menu: the group of game events heard while a new game is set up and generated
			public static LocString GROUP_NEW_GAME = "New game";
		}
	}
}
