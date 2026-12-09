# Parity: S3 Side screens three

S3 owns the typed sections for 38 side screen classes (rockets, cluster and launch, telescopes, artifacts, art, story buildings and the rest), the rocket module picker and rocket crew secondary screens, and the small generic reader for side screens added by Workshop mods. The per-class detail, including game fields, is in F2's `side-screens.md`; this list is what a player must still get.

## Configuration tab behaviour these screens relied on

The tab itself is K2's. These lines are here because S3's sections depend on them.

- Each active side screen is one section headed by the screen's `GetTitle()`. (legacy/OniAccess/Handlers/Screens/Details/ConfigSideTab.cs:32)
- A title starting "MISSING" is replaced by the screen's first visible LocText, then by the class name. (ConfigSideTab.cs:40, :53)
- A screen whose reader found nothing is left out silently. (ConfigSideTab.cs:48)
- Changes: sections come in `DetailsScreen.sideScreens` order, not the order the game shows (sorted by `GetSideScreenSortOrder()`, `DetailsScreen.cs:775`). For a rocket module the game shows view interior, module, destination, pilot and crew, summon crew, then the rest, with launch last. The end state reads the game's screen live ("A screen declares its contents fresh from the live game"), so sections follow the game's order. (ConfigSideTab.cs:63)
- A disabled button or toggle is listed with ", unavailable"; Enter on it plays the game's "Negative" sound and says "unavailable". (legacy/OniAccess/Widgets/WidgetOps.cs:16; legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs:156; changes.md Pre-release "Disabled buttons and toggles are now navigable")
- Changes: a disabled control also says why when the game gives a reason (end state "The interface": "A control that is disabled is still listed, and says why"). Most S3 screens put the reason in the disabled button's tooltip.
- The tooltip is spoken after the item unless the item suppresses it. (WidgetOps.cs:31)

## Keys inside S3 sections

- Up and Down move between items; Enter and Right open a group; Left goes back. (legacy/OniAccess/Handlers/NavTreeHandler.cs:63)
- Enter presses a button or flips a toggle, then the item is spoken again with its new state. (DetailsScreenHandler.cs:156)
- Left and Right cycle a dropdown or radio group and speak the new value; Enter on one cycles forward. Used by the landing pad, the flight utility duplicant, and rocket restriction. (DetailsScreenHandler.cs:194, :238, :289; README "Dropdowns and radio groups")
- Left and Right adjust a slider with Shift, Ctrl and Ctrl+Shift for larger steps, with a boundary sound at the ends. Used by the Interplanetary Launcher's launch mass. (DetailsScreenHandler.cs:246; README "Sliders")
- Enter on a number field starts editing; Enter again confirms. Used by the Interplanetary Launcher's mass field. (DetailsScreenHandler.cs:183)
- Type-ahead letters search the current level. (NavTreeHandler.cs:64)

## Rocket module (RocketModuleSideScreen)

- Order: module name, module description, Add module, Change module, the remove button, Move up, Move down. (legacy/OniAccess/Widgets/SideScreenOverrides.cs:1779)
- Name and description are read from the building (`ReorderableBuilding.GetProperName()`, `Building.Desc`), because the screen's own labels read blank. (SideScreenOverrides.cs:1785, :1792; commits a7fd026, 52d635b; changes.md Pre-release "rocket module side screen now speaks the module name and description")
- The remove button speaks the game's live label, which switches between deconstruct and cancel. (SideScreenOverrides.cs:1817)
- Move up and Move down are named with mod strings, since the buttons are icons. (SideScreenOverrides.cs:1829; commit 228adca)
- Add module and Change module open the module picker below.

## Launch, crew and destination

- Launch: the button speaks the game's live label and tooltip (launch, launch with warnings, launch requested, automation controlled), and the status line under it is read. (walker; LaunchButtonSideScreen.Refresh)
- Changes: the launch button's first press with warnings only acknowledges them and the label changes; the second press launches; a press while a launch is requested cancels. The new label must be spoken after each press (end state "Read live").
- Self-destruct: button and message; the first press asks for confirmation (label changes), the second fires. Same rule for speaking the new label. (walker; SelfDestructButtonSideScreen.TriggerDestruct)
- Pilot and crew: the info line names the pilot, "nobody", or robo-pilot only; when a robo-pilot and a duplicant pilot are both present it adds "Copilot: Robo-Pilot". (SideScreenOverrides.cs:2613; commit 3d81b38; changes.md Pre-release "Pilot and crew side screen now announces when a robo-pilot copilot is active")
- Pilot and crew: the edit crew button opens the crew assignment screen below; disabled without a passenger module.
- Summon crew: the state line (no crew found, no crew needed, public access, awaiting crew with boarded counts, ready) and the summon or cancel button. (walker)
- View interior or exterior: one button; pressing switches the active world and selects the control station, interior door or module. (walker)
- Rocket restriction: one cyclable item named by the screen title with the selected option and its tooltip; when a logic wire controls it, a line with the game's automation text and tooltip instead. (SideScreenOverrides.cs:2633; commit cb3c552; changes.md Pre-release "Rocket restriction side screen now speaks the automation tooltip" and "dropdown options ... now speak their tooltip when selected")
- Destination: the destination line, Change destination (enters the cluster map's destination mode, which S7 reads), Clear destination, the round trip line and button. (walker via SideScreenOverrides.cs:1461)
- Landing pad: one cyclable item. Options: "first available", then each pad for the destination. Speech is the game's landing platform line. (SideScreenOverrides.cs:1459; changes.md Pre-release "rocket landing pad dropdown no longer speaks the pad name twice")
- Landing pad: the separate landing platform label is not repeated. (SideScreenOverrides.cs:1463; commit 594919f)
- Changes: pads where the rocket can never land were left out of the cycle and their names and reasons appended as "Unavailable: name: reason" in hardcoded English (SideScreenOverrides.cs:1513). The game lists them as disabled rows with the reason as tooltip; the end state lists them disabled with the reason ("The interface"), and the word comes from a `LocString`.
- Changes: choosing a pad called `SetDestinationPad` directly. The end state opens the game's dropdown and presses the row (end state "The rules", "Press the game's controls").
- Rocket Platform: description, Start new rocket (opens the module picker), and for each rocket waiting to land its name and a Land or Cancel landing button, or the nothing-waiting line. (walker)
- Changes: tie each Land button to its rocket's name; the walker spoke them as separate items, so two waiting rockets gave two identical buttons.

## In flight

- Flight utility modules (rover, trailblazer, orbital cargo): one group per module, named by the module; duplicate names numbered "Name 1", "Name 2". (SideScreenOverrides.cs:1546, :1667; commit d7c3c51; changes.md Pre-release "duplicate module names are numbered")
- In each group: the action button with the game's live text; the repeat toggle (on or off from `AutoDeploy`) only when the module can repeat; Select target (spoken as the target's name once set) and Clear target (only while a target is set) only for modules that target; the duplicant choice only for modules that take one. (SideScreenOverrides.cs:1561 to :1656; commit 0851a1e)
- The duplicant choice cycles with Left and Right through "None" and the duplicants aboard, speaking the game's selected label. (SideScreenOverrides.cs:1623; changes.md Pre-release "duplicant dropdown is now cyclable")
- Changes: the duplicant was set by calling the dropdown's private callback. The game disables a duplicant already chosen by another module and disables the whole dropdown once the module is deployed; the old cycle ignored both. The end state presses the game's row.
- Cargo collectors (research module and similar): per module its name, the gathering state and the capacity text. (walker)
- Drillcone: module name, mining state and the diamond line. (walker)
- Temporal Tear: the state line and the button. (walker)
- Asteroid on the cluster map: the view world button, disabled for an undiscovered world. (walker)

## Base game rocket and launch conditions

- Command Capsule: each launch condition as "met" or "not met", then the condition text, then its tooltip. (SideScreenOverrides.cs:162; legacy/OniAccess/Widgets/SideScreenWalker.cs:410; commit ac54057)
- Command Capsule: the starmap button. (SideScreenOverrides.cs:165)
- Changes: a condition in the game's Warning state was read as "not met", because only Ready shows the check. Read `ProcessCondition.EvaluateCondition()` so warnings are told apart (end state "Read live").
- Dropped: the on or off state spoken on the starmap button; it is a button.

## Telescopes, research and space-facing buildings

- Telescope (base game): the analysis target line and the starmap button. (walker)
- Research station: the active research line with points per research type, and the research screen button. (walker)
- Starmap Location Sensor: the header, then empty space and each visible world as a toggle. (walker)
- Interplanetary Launcher: description, the launch mass slider, the launch mass field with its unit, and the radbolt cost line. Slider steps go through `onMove` so the launcher stores the value. (walker; DetailsScreenHandler.cs:256)
- Meteor Blaster during the Demolior event (base game): the impactor's health and the time until collision, each from the game's tooltip text. (SideScreenOverrides.cs:2343; commit 5bd415b)
- Changes: the game computes those two texts only when the screen opens, so they go stale; the end state formats the same game strings from the live impactor ("Read live").

## Row pickers

- Geotuner: the "nothing" row and each geyser, with "selected" and "N tuners". (SideScreenOverrides.cs:2104; mod string GEOTUNER.TUNER_COUNT; commit 6274db3)
- Changes: the old code suppressed the rows' tooltips, so unstudied geysers and the five-tuner limit were never heard and pressing such a row did nothing silently. The end state says why ("The interface").
- Remote Controller: "nothing selected" and each dock, with "selected". (SideScreenOverrides.cs:1966)
- Geothermal Heat Pump related buildings: each entry's name and its main status; pressing selects that entity. (SideScreenOverrides.cs:2064)
- Botanical Analyzer: the message line, then each seed as a toggle with its allowed, forbidden or no-mutants text. (SideScreenOverrides.cs:1999)
- Artifact Analysis Station: each analysed artifact as a button that opens the game's artifact popup, or the "no artifacts" row. (walker)
- Dropped: double-clicking a geotuner or remote controller row moves the camera to the geyser or dock. Neither the old code nor the end state has a key for it; the mod's own cursor keys reach the building.

## Art and decor

- Artwork: one toggle per available style, "selected" for the marked one, then the decor as "+N Decor"; then Apply and Clear. (SideScreenOverrides.cs:1101, :1149)
- Artwork: Apply is named with the game's "Apply" string from the graphics options, Clear with its own label. (SideScreenOverrides.cs:1160; commits 0080990, 6e40493)
- Artwork: picking a style only marks it; Apply and Clear close the details screen (the game deselects the building). (ArtableSelectionSideScreen.OnSpawn)
- Great Monument: one button per style with "selected" on the current one, then the flip button. (SideScreenOverrides.cs:1183)
- Pixel Pack: a "color palette, N colors" group with each swatch named, plus "selected" and "in use"; an "active colors" group and a "standby colors" group, each "pixel N, colour"; then the copy and swap buttons. (SideScreenOverrides.cs:53; commit b4b6af6)
- Pixel Pack: colour names are the mod's own strings for the game's exact swatch colours. (legacy/OniAccess/Widgets/ColorNameUtil.cs)
- Changes: three pastel swatches (RGB 184,248,216; 0,252,252; 216,216,216) have no name in `ColorNameUtil` and were spoken by their object name; the rewrite names all 55 distinct colours with new `LocString`s.

## Story, printing pod and single-button buildings

- Printing Pod: the view duplicants button, the colony summary button with "new achievements" when the badge shows, the skills button with "skill points available" when the badge shows. (SideScreenOverrides.cs:1311; commit e99492b)
- Printing Pod: victory conditions as groups by achievement, each requirement "met" or "not met" and its label, with progress in the tooltip. (SideScreenOverrides.cs:1398)
- Changes: the time until the next printing was never spoken. The override reads a field `timeLabel` the game class does not have (SideScreenOverrides.cs:1326). The game writes the time onto the view duplicants button, which is disabled while waiting. The end state reads that button's live text.
- Changes: the research button on the Printing Pod screen was not read; the end state lists it.
- Printerceptor: print and intercept buttons, charge meter, databank count, or the locked text. (walker)
- Neural Vacillator, Teleporter Transmitter, sealed doors, lore objects: the state line and their buttons. (walker)

## Rocket module picker (secondary screen, SelectModuleSideScreen)

Opened by Add module or Change module on a rocket module, or Start new rocket on a Rocket Platform.

- Opening speaks the game's title, then the first section composed as usual. (legacy/OniAccess/Handlers/Screens/SelectModuleHandler.cs:282)
- Sections in order: modules ("Select module", plus the selected module's name), materials ("Select material", only once a module is selected), skin ("Select skin", only when the module has skins), Build. (SelectModuleHandler.cs:130, :300)
- Modules are listed in the game's `moduleButtonSortOrder`, only those the game shows (researched). (SelectModuleHandler.cs:115)
- A module speaks its name, "not buildable" and the game's reasons when it cannot be built, "selected", the description and the effect. (SelectModuleHandler.cs:324; changes.md 1.4.5, 1.2.0 "Rocket module selection now reads module descriptions and effects")
- The reasons come from the game's private `GetErrorTooltips`, the same text as the tooltip. (SelectModuleHandler.cs:89; commit 5d6f07f)
- A material slot speaks the required mass and material type, then the chosen material. (SelectModuleHandler.cs:347)
- A material speaks its name, the amount available in the active world including related worlds, and "selected". (SelectModuleHandler.cs:375; changes.md 1.2.0 "Material selection in the rocket module screen is now a navigable list")
- Choosing a material the colony lacks enough of: the game refuses, so the mod plays "Negative" and repeats the material. (SelectModuleHandler.cs:437; commit f18df78; changes.md 1.8.0)
- Skins: the default skin first, named after the module; then the others sorted, with "selected". (SelectModuleHandler.cs:389)
- After a module, material or skin is chosen, focus goes back to the section list and the section is spoken. (SelectModuleHandler.cs:252)
- Build speaks ", disabled" when the game's button is not interactable. Enter on it then plays "Slider_Boundary_Low" and says "disabled" plus the reasons. (SelectModuleHandler.cs:313, :456; changes.md 1.4.5)
- After Build the game selects the new module and reopens the picker on the next frame; the screen is replaced, not stacked. (legacy/OniAccess/Patches/SecondarySideScreenPatches.cs:39; SelectModuleSideScreen.SelectNextFrame)
- Type-ahead searches module names only. (SelectModuleHandler.cs:57)
- Escape closes the picker and returns to the details screen where the player was. (SelectModuleHandler.cs:263, :469)
- Changes: choosing a module called `SelectModule`, a material `TrySelectMaterial`, a skin by setting `SelectedFacade`. The end state presses the module's `MultiToggle`, the material's toggle and the skin's toggle (end state "The rules").

## Rocket crew assignment (secondary screen, AssignmentGroupControllerSideScreen)

Opened by the pilot and crew screen's edit crew button.

- Opening speaks the game's title, "N assigned", then the first item. (legacy/OniAccess/Handlers/Screens/AssignmentGroupControllerHandler.cs:175)
- Two groups: "Available" (mod string) and the game's off-world heading, the second only when there are off-world duplicants. (AssignmentGroupControllerHandler.cs:84)
- A row speaks the duplicant's name, the game's pilot designation (not repeated for off-world rows), and "assigned" or "unassigned". (AssignmentGroupControllerHandler.cs:134)
- Enter toggles the row and speaks "assigned" or "unassigned" and "N total". (AssignmentGroupControllerHandler.cs:112)
- Escape closes the screen and returns to the details screen where the player was. (AssignmentGroupControllerHandler.cs:150, :160)
- Changes: off-world rows were found by comparing the designation text to the game's string, and rows were captured once with their names. The game reuses rows by index and re-sorts them; the end state takes each row's identity from the duplicant (`MinionAssignablesProxy`, via the row's `CrewPortrait.identityObject`) and reads membership from `AssignmentGroupController.CheckMinionIsMember` ("Focus follows the thing").
- Dropped: pressing the toggle by calling `onClick` directly (AssignmentGroupControllerHandler.cs:113); the end state clicks the `MultiToggle`.

## Generic reader for Workshop side screens

- The old walker read every side screen without an override by guessing labels for sliders, toggles, buttons, fields and text (SideScreenWalker.cs:122). F2's `side-screens.md` describes each branch.
- Changes: the end state uses a small generic reader only for side screen classes not in the game's assembly, and says the screen is unverified (end state "Details and side screens"). Every game class has a typed section; the never-shown classes (`NoConfigSideScreen`, `ConditionListSideScreen`, `HabitatModuleSideScreen`) still need an entry for the registration test.
- Dropped: the radio collapse that turned any group of toggles with one on into a dropdown named by the screen title (SideScreenWalker.cs:803). Typed sections name their groups.

## Mod strings used

- `STATES.SELECTED`, `ON`, `OFF`, `DISABLED`, `CONDITION_MET`, `CONDITION_NOT_MET`, `ASSIGNED`, `UNASSIGNED`
- `FABRICATOR.UNAVAILABLE` (the "unavailable" suffix and refusal)
- `BUTTONS.MOVE_UP`, `BUTTONS.MOVE_DOWN`
- `SIDESCREENS.COPILOT_ROBO`
- `GEOTUNER.TUNER_COUNT`
- `TELEPAD.NEW_ACHIEVEMENTS`, `TELEPAD.SKILL_POINTS`
- `PIXEL_PACK.PALETTE`, `PALETTE_COUNT`, `ACTIVE_COLORS`, `STANDBY_COLORS`, `PIXEL_SLOT`, `IN_USE`, and `COLORS.*`
- `MODULE_SCREEN.MODULES`, `MATERIALS`, `FACADE`; `BUILD_MENU.NOT_BUILDABLE`
- `CREW_SCREEN.AVAILABLE`, `CREW_SCREEN.TOTAL_FORMAT`; `SKILLS.ASSIGNED`
