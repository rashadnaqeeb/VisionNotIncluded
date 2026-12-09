# Parity: K2 Details framework

K2 owns the details screen: its open, close and target changes, its tabs and their contents, the section registry for side screens with its registration test, the user menu (the old Actions tab), the priority control on it, and the opening of and return from secondary side screens. The per-class side screen sections belong to S1 to S3; this file covers only the generic reading that surrounds them. Paths are under `legacy/OniAccess/` unless they start with `legacy/` or name a doc.

## Opening, closing and target changes

- The details screen is driven by a show patch on `DetailsScreen.OnShow(true)` and closed by a postfix on `DetailsScreen.OnCmpDisable`, because the game hides it with `SetActive(false)` from `RootMenu.CloseSubMenus`, bypassing `Show(false)`. (Patches/ScreenLifecyclePatches.cs:250-277)
- Changes: the end state finds screens through the screen manager reading the game's screen stack, not show patches. ("What WOTR does not solve as written", "Finding screens")
- On open of a new target, the first line is spoken with interrupt: the screen name, then the current tab name, as "{name}, {tab}" (`DETAILS.ENTITY_TAB`). (Handlers/Screens/DetailsScreenHandler.cs:50-77, 486)
- The name is `DebrisNameHelper.GetDisplayName(target)`, so loose and bottled debris get their prefix. (DetailsScreenHandler.cs:56)
- For a duplicant the name becomes "{name}, {hat skill name}, {skills subtitle}" when wearing a hat, else "{name}, {skills subtitle}". The hat name is the `Skill.Name` whose `hat` equals `MinionResume.CurrentHat`. (DetailsScreenHandler.cs:57-67; strings `DETAILS.DUPE_HAT_SUBTITLE`, `DETAILS.DUPE_SUBTITLE`)
- For other targets with an `InfoDescription.subtitle` (critters, plants), the name becomes "{name}, {subtitle}", filtered for speech. Targets with `UserNameable`, `CommandModule` or `ClustercraftExteriorDoor` get no subtitle, mirroring `DetailsScreen.UpdateTitle`. (DetailsScreenHandler.cs:68-71, 84-93)
- After the name, the first section of the tab is queued (see "First line of a tab"). (DetailsScreenHandler.cs:487, 767-810)
- With no target, the screen's name is "Entity details" (`HANDLERS.DETAILS_SCREEN`). (DetailsScreenHandler.cs:54-55)
- Speech on open is deferred until the game has filled the panels: `OnShow` fires before `DetailsScreen.Refresh(target)`, so nothing is spoken in activation; the per-frame tick speaks once the target changes or the sections are non-empty. (DetailsScreenHandler.cs:405-439, 472-513; commit 86ffe8a)
- Selecting a different object while the screen is open resets to the first tab (Status), rebuilds, and speaks the new name and first section with interrupt. (DetailsScreenHandler.cs:475-489)
- Reopening the same target keeps the current tab and rebuilds silently, resetting focus to the start of the tab. (DetailsScreenHandler.cs:413-418, 429-431, 490-496)
- After the Move To or Copy Settings tool ends, the details screen reopens silently (`SuppressNextActivation`). (DetailsScreenHandler.cs:390-395, 420-422; Handlers/Tools/MoveToLocationHandler.cs:105-109; Handlers/Tools/CopySettingsHandler.cs:127-131)
- After a secondary side screen closes, or after picking a cluster map destination from a side screen, the details screen restores the previous focus path and speaks the focused item (`PreserveNavigationOnReactivate`). (DetailsScreenHandler.cs:397-403, 426-428, 436-437, 497-504; callers in RecipeQueueHandler.cs:430, OwnablesSecondHandler.cs:137, AssignmentGroupControllerHandler.cs:161, SelectModuleHandler.cs:470, Patches/ScreenLifecyclePatches.cs:443)
- On a navigation-reset frame the tick returns without handling keys, so a held key is not applied to a list that was just rebuilt. (DetailsScreenHandler.cs:488-489, 494-495, 502-503, 510-511; commit 2e6fd9e)
- Escape (not editing, no type-ahead active) calls `DetailsScreen.DeselectAndClose`. The game's details screen has no Escape handler, so without this Escape reached `ManagementMenu`, which closed the cluster map under the details screen instead. (DetailsScreenHandler.cs:356-366; commit cdabcc8)
- Changes: "press the game's controls" suggests pressing the details screen's `CloseButton`, whose click is `DeselectAndClose` (game DetailsScreen.cs OnSpawn). Whether that button is live is a probe. (end state "The rules")

## Tabs

- Tab order: Status, Bio, Errands, Properties (the game's four `DetailTabHeader` tabs, ids SIMPLEINFO, PERSONALITY, BUILDINGCHORES, DETAILS), then the side screen tabs Config, Errands, Material, Blueprint, then Actions. (DetailsScreenHandler.cs:816-835)
- Tab names are the game's own strings: `UI.DETAILTABS.SIMPLEINFO.NAME` "Status", `PERSONALITY.NAME` "Bio", `BUILDING_CHORES.NAME` "Errands" (used for both the building chores tab and the duplicant errands side tab), `DETAILS.NAME` "Properties", `CONFIGURATION.NAME` "Config", `MATERIAL.NAME` "Material", `COSMETICS.NAME` "Blueprint". Actions is the mod string `DETAILS.ACTIONS_TAB`. (Details/*Tab.cs DisplayName lines)
- A main tab is present when the game's own tab toggle is active (`DetailTabHeader.tabs[id].gameObject.activeSelf`, set from `TargetPanel.IsValidForTarget`). (DetailsScreenHandler.cs:684-701)
- A side screen tab is present when the game's `SidescreenTab.IsVisible` is true: Config always, Errands for duplicants, Material when `Reconstructable.AllowReconstruct`, Blueprint for duplicants and buildings with a `BuildingFacade`. (Details/ConfigSideTab.cs:18-22, ErrandsSideTab.cs:13-17, MaterialTab.cs:13-17, BlueprintTab.cs:13-17; game DetailsScreen.InitiateSidescreenTabs)
- Actions is present whenever there is a target. (Details/ActionsTab.cs:21)
- Tabs form three groups for Ctrl+Tab: main tabs, side screen tabs, Actions. (DetailsScreenHandler.cs:705-725)
- Tab and Shift+Tab cycle within the current group, wrapping; nothing happens in a group of one tab. (DetailsScreenHandler.cs:555-582)
- Ctrl+Tab and Ctrl+Shift+Tab move to the first tab of the next or previous group, wrapping; nothing happens with one group. (DetailsScreenHandler.cs:521-524, 584-597)
- A tab switch plays `HUD_Click` when it wrapped and `HUD_Mouseover` otherwise, speaks the tab name with interrupt, then queues the first section, then queues "tab {n} of {count}" (`VERBOSE.TAB_OF`) only when the Verbose setting is on and the group holds more than one tab. (DetailsScreenHandler.cs:599-629; Verbosity.cs:40-44)
- For a side screen tab the rebuild and first section are spoken one frame later, because the tab body is filled after its toggle is clicked. (DetailsScreenHandler.cs:607-608, 464-470)
- Switching to a main tab calls `DetailTabHeader.ChangeTab(id)` through reflection; switching to a side screen tab clicks the game's tab `MultiToggle` (`SidescreenTab.tabInstance`). (DetailsScreenHandler.cs:733-749; ConfigSideTab.cs:24-29 and the same in the other side tabs)
- Changes: pressing the main tab's own `MultiToggle` (`DetailTabHeader.tabs[id]`, whose `onClick` is `ChangeTab`) replaces the reflective call. The game also offers `DetailsScreen.ShowDetailTab(id)`. (end state "The rules"; game DetailTabHeader.cs MakeTab)
- On selecting an object the game itself picks the Errands side tab for a duplicant and Config otherwise when the prefab changed, and keeps the previous side tab for the same prefab. The old mod does not follow this: it always starts on Status. (game DetailsScreen.OnSelectObject; DetailsScreenHandler.cs:416-417, 481)
- Changes: the end state lists the tabs as "status, properties, personality, chores, errands, material, blueprint, the user menu, configuration", each a Tab stop, and does not mention Ctrl+Tab groups. Whether the groups and the old order survive is an open question (see contradictions). ("Details and side screens")

## Navigation inside a tab

- Content is a tree: sections (level 0), items (level 1), and an item's children (level 2, storage group contents, receptacle and selection categories). (DetailsScreenHandler.cs:111-127)
- Status, Bio, Errands and Properties start at the section level. Config, the duplicant Errands side tab, Material, Blueprint and Actions start at the item level. (Details/*Tab.cs StartLevel)
- Up and Down move within the current level. At the item level they cross section boundaries; at level 2 they stay inside the current section. (DetailsScreenHandler.cs:40-44; Navigation/NavTree.cs:38-55)
- When a move enters a new section, the section header is spoken before the item as "{header}, {item}" (`DETAILS.PARENT_ITEM`). (DetailsScreenHandler.cs:132-135)
- Ctrl+Up and Ctrl+Down jump to the next or previous section's first item; at the section level they act as Up and Down. (Handlers/BaseMenuHandler.cs:343-352; Navigation/NavTree.cs:371-379)
- Home and End go to the first and last item at the level. (Handlers/BaseMenuHandler.cs:353-360)
- Moves play `HUD_Click` on wrap and `HUD_Mouseover` otherwise; drill and back are silent. (Handlers/NavTreeHandler.cs:209-216)
- Right drills into a section or an item with children. Left goes back a level; at the start level it does nothing. (Handlers/NavTreeHandler.cs:135-152)
- Type-ahead searches the current level only. (DetailsScreenHandler.cs:40)
- Alt+Up and Alt+Down review the focused line, rebuilt from live data first. (DetailsScreenHandler.cs:381-384; Handlers/BaseScreenHandler.cs:51-55)
- The focused item's tooltip is appended to its speech, unless the item suppresses it. A tooltip sentence that repeats a part of the label is dropped. (DetailsScreenHandler.cs:129-130; Widgets/WidgetOps.cs:30-54, 86-117)
- The content is rebuilt from the live game before every key: Up, Down, Left, Right, Enter, review, and speaking the current item. (DetailsScreenHandler.cs:141-145, 202-220, 226-228, 372-384)
- Focus survives a rebuild by key: each section and item carries a key (a game object instance id, a field name, a chore id or a tag), and the merge keeps matched items in their old order, inserts new ones next to their neighbours and drops gone ones. Items without a key fall back to matching by label. (Details/SectionMerger.cs:12-164; commit 849a183; changes.md "Details screen navigation is now stable when the game reorders widgets")
- Dropped: `SectionMerger` is in the end state's Deleted list. Identity comes from `ControlId` taken from the game object. ("Deleted"; "The rules", "Focus follows the thing")
- An item disabled by the game reads ", unavailable" (`FABRICATOR.UNAVAILABLE`) after its text; Enter on it plays `Negative` and speaks "unavailable" with interrupt. (Widgets/WidgetOps.cs:16-21; DetailsScreenHandler.cs:159-164; commit e7407d8)
- Disabled user menu buttons and non-interactable sliders are not listed at all. (Widgets/UserMenuButtonWidget.cs:17-20; Widgets/SliderWidget.cs:20-25)
- Changes: the end state lists every disabled control and says why when the game gives a reason. ("Menus": "A control that is disabled is still listed")
- The details screen does not move the OS mouse pointer to the focused item; that sync exists only in the old widget handler base. (Input/MousePointerSync.cs callers in Handlers/Screens/BaseWidgetHandler.cs only; changes.md 1.3.9 "The OS mouse pointer now follows the focused widget")

## First line of a tab

- At the section level the first section's header is queued, unless it equals the tab name, compared case-insensitively. (DetailsScreenHandler.cs:782-808; commits cab4418, 2ec44ab)
- At the item level "{header}, {first item}" is queued (`DETAILS.HEADER_ITEM`), or just the item when the header equals the tab name. The item carries its role and position like an ordinary move when Verbose is on. (DetailsScreenHandler.cs:789-805)
- A section with an empty header speaks nothing. (DetailsScreenHandler.cs:782-783)
- An empty Config tab queues the game's `UI.UISIDESCREENS.NOCONFIG.LABEL` ("There is no configuration available for this object."). An empty duplicant Errands side tab queues "No errands". An empty Actions tab queues "No actions". (DetailsScreenHandler.cs:768-780)

## Keys and their action by state

- Enter on a section, or on an item with children that is not a toggle: drills in. (DetailsScreenHandler.cs:149-152)
- Enter on a toggle below the section level: presses it even if it has children. (DetailsScreenHandler.cs:145-148)
- Enter on a button or toggle: presses it, then rebuilds and re-speaks the focused item on the next frame, after the game has applied the click. (DetailsScreenHandler.cs:166-176, 458-462; commit b52bac5)
- Enter on a slider: re-speaks it. (DetailsScreenHandler.cs:178-181)
- Enter on a text field: starts editing; Enter while editing confirms. The tab rebuilds when editing ends. (DetailsScreenHandler.cs:183-192)
- Enter on a dropdown or radio group: selects the next option, wrapping. (DetailsScreenHandler.cs:194-195)
- Left and Right on a slider: adjust by the step for the modifier, plain, Shift, Ctrl, Ctrl+Shift (whole-number sliders 1, 10, 100, 1000; fractional sliders 1, 10, 25, 50 percent of the range). (DetailsScreenHandler.cs:230-232; Widgets/SliderWidget.cs:33-50; README "Sliders")
- After a slider change the game's `KSlider.onMove` is invoked, because setting the value does not fire it; then the slider is re-read and spoken with interrupt. A sound plays: `Slider_Boundary_Low` or `Slider_Boundary_High` at an end, `Slider_Move` otherwise. (DetailsScreenHandler.cs:246-270; Widgets/SliderWidget.cs:56-66)
- Left and Right on the priority item: lower or raise priority (see "Priority"). (DetailsScreenHandler.cs:234-237)
- Left and Right on a dropdown or radio group: select the previous or next option, wrapping, and speak the result on the next frame. (DetailsScreenHandler.cs:238-241, 289-306; README "Dropdowns and radio groups")
- Left and Right elsewhere: back and drill. (DetailsScreenHandler.cs:243)
- Backslash (no modifier): starts Copy Settings with this object as the source. When the object has no `CopyBuildingSettings`, plays `Negative` and speaks "no copyable settings" (`TOOLS.COPY_SETTINGS_UNAVAILABLE`). (DetailsScreenHandler.cs:515-519, 529-542; changes.md pre-release "Pressing backslash on the details screen activates copy settings")
- The game binds Backslash to the same action (`BuildingUtility1`, the user menu's Copy Settings button shortcut), so the mod key duplicates a rebindable game key with a fixed key poll. (game Global.cs:149, CopyBuildingSettings.cs:26; docs/hotkey-reference.md "Details Screen")
- Changes: the end state makes copy settings part of M1's armed-tool mode and requires one registration per key; the old Backslash poll calls `CopySettingsTool.SetSourceObject` and `ActivateTool` directly instead of pressing the user menu's Copy Settings button. ("Building and tools"; "The rules")
- Escape: cancels text editing first, then clears an active type-ahead, then closes the details screen. (DetailsScreenHandler.cs:356-366)
- Help lists the tree keys (type-ahead, Up/Down, Ctrl+Up/Down, Home/End, Enter/Right, Left), "\\" copy settings, Tab/Shift+Tab "Switch panel", Ctrl+Tab/Ctrl+Shift+Tab "Switch section". (DetailsScreenHandler.cs:97-105; Handlers/NavTreeHandler.cs:63-70)

## Renaming

- When the title bar's input field becomes active (after pressing Rename in Actions), text editing starts on it automatically; the tab rebuilds when editing ends. (DetailsScreenHandler.cs:446-456, 544-549)

## Status tab

- Sections in this order, each only when its game panel is active and has items: process conditions, status items, space POI, starmap hex storage, hex cell inventory, rocket status, condition (vitals), fertility, moo fertility, description, requirements, effects, meteor showers, elements, geysers, world traits, biomes, life, storage, stress, movement. (Details/StatusTab.cs:23-54)
- Process conditions: rows under the container; a row without a "Box" reference is a header and starts a new section; each condition row is its label. (StatusTab.cs:436-496)
- Status items: header is the status panel's header label. An entry whose button is enabled is a button (Enter clicks it), otherwise a label. Text is read live. (StatusTab.cs:60-115)
- Collapsible panels: each active `DetailLabelWithButton` is a button reading "{label}, {label2}, {label3}" (empty parts skipped), each active non-empty `DetailLabel` is a label, and a `HierarchyReferences` row is a world row. Empty spacer labels are skipped. (StatusTab.cs:333-379, 223-232; commit 5495ca0)
- World rows read "{name}, {value}, {description}", each part only when its label is active and non-empty. (StatusTab.cs:595-628)
- Requirements and effects read the `DescriptorPanel` lines; a line starting with a space folds into the line before it, spoken as one item. (StatusTab.cs:385-430; Details/CollapsiblePanelReader.cs:48-95; commit 72b4eef)
- Vitals: amount and attribute lines as parsed text; checkbox lines as "met, {text}" or "not met, {text}" from the line's "Check" image and `label_text_func`. (StatusTab.cs:238-309; commit 85be25a)
- Hex cell inventory (Spaced Out starmap hexes): header is the game's `UI.CLUSTERMAP.HEXCELL_INVENTORY.UI_PANEL.TITLE`; items sorted by mass, largest first, as "{name}, {mass}", units for entities. (StatusTab.cs:502-536)
- Biomes are read from `WorldContainer.Biomes` and `STRINGS.SUBWORLDS.{BIOME}.NAME` and `.DESC` as "{name}, {description}", because the panel's label truncates the description. (StatusTab.cs:634-677; commit 61d7a4e)
- Storage: header is the panel header or `UI.DETAILTABS.DETAILS.GROUPNAME_CONTENTS`. Grouped items are a group line "{name}, {value}" with children; the group's expand callback is triggered so the children exist; the children's rows, which the game places as siblings, are not listed a second time. Each stored item is a button reading "{name}, {label2}, {label3}". (StatusTab.cs:121-232; commits 8920ff8, 21de828)
- The tab calls `SimpleInfoScreen.SetTarget(target)` when the panel is active, a no-op when the target is unchanged. (StatusTab.cs:30-31)

## Bio tab

- Sections from the personality panel's bio, traits, attributes, resume, amenities and equipment panels, read as collapsible panels with indent folding. (Details/PersonalityTab.cs:22-57; CollapsiblePanelReader.cs:18-41)
- A mod-written appearance description is added to the bio section as "description: {text}" (`INFO.DUPE_DESCRIPTION`), keyed by personality name from `DUPE_DESCRIPTIONS`. (PersonalityTab.cs:62-80; commit 1f8f5e1)

## Errands tab (buildings)

- One section per active chore entry; items are the duplicant rows, each a button (Enter presses the row's button, which the old comment says pans to the duplicant). (Details/ChoresTab.cs:63-105, 9-12)
- The section header is enriched from the live chore: "{chore name}: {item}" for a fetch chore, where the item is the picked-up item when a duplicant holds it and otherwise the requested tag (`tagsFirst`); "{chore name}: {recipe}" for other chores on a fabricator, taking the current or next order. (ChoresTab.cs:118-151; commit 797be08)
- The chores are collected in the panel's own order (the world's `choreWorldMap`, then its `fetchMap`) and paired with the active entries by index. (ChoresTab.cs:153-183)
- With no entries the tab shows one header-only section "No errands". (ChoresTab.cs:107-108, 185-189; commit b603579)
- Active entries are found by the container's active children, because the panel resets its active-entry counters to zero after each refresh. The panel is refreshed before reading. (ChoresTab.cs:34-37, 63-66; commit 232ef4b)
- Section keys are the entry's index (`chore_{n}`), so focus follows position here. (ChoresTab.cs:72)

## Properties tab

- Sections from the details, immune system, disease source, current germs, overview, generators, consumers and batteries panels, read with indent folding. (Details/PropertiesTab.cs:23-86)
- Mod lines added to the details section: pathing first, then for a duplicant the work reach explanation, for a critter the appearance description, sky visibility near the top, and the range at the end. When the game has no details section, the mod creates one with the hard-coded English header "Details" or "Range". (PropertiesTab.cs:88-216)
- Range: "Range: {bottom-left} to {top-right}" from `RangeVisualizer`, rotated with the building, in the mod's coordinates. (PropertiesTab.cs:97-136; commit d063f6f)
- Sky visibility for telescopes, space scanners and mission control: "Sky clear at height {y}", "Sky clear", "Blocked columns at height {y}: {x list}", or "Blocked: {coordinate list}". (PropertiesTab.cs:202-252; commits 77355ff, d598295)
- Pathing: "Pathing behaviour: {description}" from a table keyed by `Navigator.NavGridName`, with the swimming sentence added for duplicants with the CanSwim perk; an unknown grid reads "{name} (unknown)" and logs a warning. (PropertiesTab.cs:34-55, 254-268)
- Critter description: "description: {text}" from `CRITTER_DESCRIPTIONS.{PREFAB}`, falling back from a baby id to the adult's. (PropertiesTab.cs:154-182)
- Work reach for duplicants: the fixed `DETAILS.REACH` text. (PropertiesTab.cs:184-200)
- Auto-Sweeper "In Range" and support building "In Range" sections are appended last (see below). (PropertiesTab.cs:93-94)

## In Range lists (Properties tab)

- Auto-Sweeper: header "In Range"; every building the arm can service or collect from, nearest first by Chebyshev distance from the arm, ties by cell. "Nothing in range" when empty. (Details/SweeperRangeSection.cs:61-148; changes.md 1.6.8, 1.6.9)
- Each sweeper item reads "{name}, {priority}, {coordinates}", the name as "constructing {name}" for a construction site, then as applicable ", delivery cell out of reach", ", drops to {coordinates}" or ", drops to {coordinates}, out of reach", ", mining area overlaps" for a Robo-Miner, or the live chore type for a building listed only through a chore. (SweeperRangeSection.cs:405-449)
- Enter on an item selects that building, re-targeting the details screen, activating the select tool first if needed. (SweeperRangeSection.cs:131-137, 492-497)
- Membership and reach rules are in the must-not-lose list. (SweeperRangeSection.cs:9-38)
- Support building (Cooking Tools and the like): header "In Range"; every built compatible building in the game's own range test, nearest first from the support's point-of-view cell; "{name}, optimized" or "{name}, not optimized", then coordinates. Enter selects it. Not shown while the support building is under construction. (Details/SupportBuildingRangeSection.cs:22-81; changes.md 1.8.0)

## Config tab

- One section per active side screen in the Config tab; header is the screen's `GetTitle()`. A section with no items is left out. (Details/ConfigSideTab.cs:31-51)
- A title starting with "MISSING" (an unresolved key, as on `ProgressBarSideScreen`) is replaced by the screen's first visible text, or its class name. (ConfigSideTab.cs:39-41, 53-61; commit 7010884)
- Screens are taken in the order of the game's `sideScreens` list, filtered to the Config tab, instantiated and active. The game displays them sorted by `GetSideScreenSortOrder`, so the spoken order can differ from the visible order. (ConfigSideTab.cs:63-84; game DetailsScreen.Refresh)
- A screen with a registered override is read by it; any other by the generic walker. (Widgets/SideScreenWalker.cs:27-46)
- Changes: one typed section per side screen class, an offline registration test over every side screen class, and a small generic reader for Workshop side screens only, announced as unverified. ("Details and side screens")

## Generic side screen reading (the walker)

- Reads from `ContentContainer` when it is set and active, else the screen's root; then picks up controls outside the container, skipping children whose names contain Title, Header or CloseButton. (SideScreenWalker.cs:54-76, 786-792)
- Skips inactive children and mouse-only parts: names containing Scrollbar, Drag or Resize, or starting with increment, decrement, "Inc " or "Dec " (the threshold switch's step buttons). (SideScreenWalker.cs:105-116, 769-780)
- Per node, first match wins and children are not walked further: condition row, receptacle category, selection category, receptacle toggle, selection row, slider, `KToggle`, `MultiToggle`, number field, text field, button, text label. (SideScreenWalker.cs:105-399)
- A control's label is the first visible text among its children, then the nearest preceding then following sibling's own text, then the same around its parent. A text claimed as a label is removed from the plain labels. (SideScreenWalker.cs:206-208, 617-665, 78-83; commits ef3581f, d01947d)
- A control whose label is blank is dropped and logged as a warning. (SideScreenWalker.cs:136-139 and the same in each branch)
- "Blank" also covers text made only of whitespace, control, zero-width and other format characters, which TextMeshPro inserts. (SideScreenWalker.cs:594-606; commit 8ff4907)
- Slider: "{label}, {value}, slider"; the label is refreshed with `ForceMeshUpdate` first because it lags a frame. Value: whole number; percent when the minimum is at least 0 and the maximum is above 1 and at most 100; else one decimal. (SideScreenWalker.cs:203-225; WidgetOps.cs:246-258; commit f626dab)
- Toggle: "{label}, on" or "off", the state from `ImageToggleState` when present. (SideScreenWalker.cs:228-252, 714-718)
- `MultiToggle`: "{label}, {state}"; four-state toggles read selected, disabled, both, or off; others read off, on, or mixed. A `MultiToggle` is skipped when a sibling holds a `KToggle` or an earlier sibling holds a `MultiToggle` (expand arrows). (SideScreenWalker.cs:256-282, 564-585; WidgetOps.cs:221-240)
- Number field: "{label}, {value} {units}, input field", the units from a following sibling's text that is not another control's label. Text field: "{label}, {value}, input field". (SideScreenWalker.cs:285-340, 671-705)
- Button: its child text, else the side screen's title (icon-only buttons), else its object name. (SideScreenWalker.cs:368-379, 749-763)
- Condition row ("Label" and "Check" references): "met, {text}" or "not met, {text}". (SideScreenWalker.cs:410-442)
- Category containers (receptacle grids, selection lists) become one item "{header}, {n} items" whose children are the rows; the container is forced active so its rows can be clicked. (SideScreenWalker.cs:454-529; commit 3357337)
- Receptacle toggle: "{name}, {count} available, selected, {description}", the description from the tooltip's second paragraph; its own tooltip is suppressed. Selection row: "{name}, selected". (SideScreenWalker.cs:128-200, 536-552)
- Radio groups: two or more consecutive toggles under one parent with exactly one on become one dropdown named by the screen title, reading "{title}, {selected}, {description}", where the description is the first unclaimed text in the screen that is not inside a control and is not the title. Its tooltip is the selected member's. (SideScreenWalker.cs:803-922; WidgetOps.cs:34-46; commits 5b559ff, dd82a38; changes.md "Side screen dropdown options ... now speak their tooltip when selected")
- The active option of a group: by callback when given; by toggle state; on the alarm by matching `targetAlarm.notificationType`; else the `MultiToggle` in state 1. (DetailsScreenHandler.cs:313-350)
- Items without a key are keyed by their game object's instance id. (ConfigSideTab.cs:44-47)
- Dropped: `SideScreenWalker` and `SideScreenOverrides` are in the end state's Deleted list. ("Deleted")

## Errands side tab (duplicants)

- Sections: "Schedule" with the current shift line; "Current task" with the current entry; then one section per non-empty priority group headed by the group's title. (Details/ErrandsSideTab.cs:26-129)
- Each entry is a button (tooltip suppressed) reading "{label}, {sublabel}, {priority}, {more}." with the sublabel left out when the label already ends with it, then the tooltip from "Total Priority:" on. Null characters are stripped. (ErrandsSideTab.cs:131-169; commits 05e0ff7, d353076)
- The "Total Priority:" match is hard-coded English, so the tooltip part is silently lost in other languages. (ErrandsSideTab.cs:160)
- Entries are keyed by chore id. (ErrandsSideTab.cs:177-186)

## Material tab

- "Material" section: the current material name, its description, and the descriptor lines, without the effects header line. (Details/MaterialTab.cs:40-121)
- "Change material" section (`UI.DETAILTABS.MATERIAL.BUTTON_CHANGE_MATERIAL`): when the selection panel is open, one toggle per material of the first selector, "{name}, {mass on the active world and related worlds}, selected", then the order button if it can be pressed; otherwise the open button when active and pressable. (MaterialTab.cs:123-221)

## Blueprint tab

- Building: name, description when not empty, Drywall's Rotate button as "{label}, {current orientation}", the Copy blueprint button, then each facade "{name}, selected", the name from the first line of the toggle's tooltip. (Details/BlueprintTab.cs:47-151, 224-258, 362-447; changes.md 1.8.0 "Blueprints ... now read their name once")
- Printing Pod: a "Vistas" section with "No Vista" and each owned vista, "{name}, selected" for the chosen one; a missing picker or empty toggle list is an error. (BlueprintTab.cs:269-315)
- Duplicant: name, the outfit's items as a comma list, Edit button, Copy button, the outfit category toggles (Outfit, Atmo Suit, Jet Suit, "selected"), then a section headed by the selected category with its facades. (BlueprintTab.cs:78-107, 153-218, 317-360, 415-426)

## Actions tab (user menu)

- One section "Actions": the user menu's buttons in the game's order, then the priority item, then the Codex entry, Pin resource, Rename and Shuffle name buttons when active. (Details/ActionsTab.cs:25-39, 132-157)
- User menu buttons are read from `UserMenuScreen.buttonInfos`, and only when the menu's `selected` object is the details screen's target; otherwise none are listed, because the menu still holds the previous object's buttons. (ActionsTab.cs:47-74)
- A user menu button reads "{text}, {tooltip text}". (ActionsTab.cs:85-91; commit cb92585; changes.md "Action buttons now include their tooltip in speech")
- On a building with `DirectionControl`, the direction buttons (icon names starting "action_direction_") are prefixed "Current direction: {direction}.", the direction being both, left or right, because the game's button names the next state. (ActionsTab.cs:41-45, 99-112; commit 785b984)
- Enter on a user menu button plays `HUD_Click_Open` and calls the button's `onClick`; an exception is logged as a warning. (Widgets/UserMenuButtonWidget.cs:22-31; commit 4d4d93a)
- Changes: press the button's own `KButton` (`ButtonInfo.buttonGo`), which brings the game's sound and its disabled state. The menu destroys and rebuilds its button objects on every refresh, so identity comes from the button's text and icon. ("The rules"; game KIconButtonMenu.RefreshButtons)
- Codex entry button: label from its text, else "View full entry in database" (`UI.TOOLTIPS.OPEN_CODEX_ENTRY`); the game disables it when there is no entry. Pin resource: label from its text, else "Pin resource". Rename and Shuffle name from the title bar, fallbacks "Rename" and "Shuffle name". (ActionsTab.cs:132-173)
- Move To is a user menu button; it enters the Move To tool mode (M1), and the details screen reopens silently when the tool ends. (README "Move-to-location"; Handlers/Tools/MoveToLocationHandler.cs:8-17, 105-109)

## Priority

- The priority item is listed when the target has a `Prioritizable` that `IsPrioritizable()`. It reads "Priority, priority {n}" or "Priority, emergency priority". (ActionsTab.cs:120-130; Widgets/PriorityWidget.cs:37-42, 69-74)
- Left and Right step through 1 to 9 and then emergency, without wrapping; at an end nothing happens. A priority not in that list (the high class) is treated as 5 and logged. (PriorityWidget.cs:12-22, 44-67)
- On a change the game's priority confirm sound plays for the new value and the item is re-read with interrupt. (DetailsScreenHandler.cs:272-287; commit 4d4d93a)
- Changes: the user menu holds the game's own `PriorityScreen` with buttons 1 to 9 and emergency; pressing them sets the priority and plays the confirm sound through `PriorityButton`. The old code called `Prioritizable.SetMasterPriority` and played the sound itself. ("The rules"; game UserMenuScreen.cs, PriorityScreen.InstantiateButtons, PriorityButton.OnClick)
- `PriorityWidget.FormatPriority` is also used by tile readouts and tool sections. (Handlers/Tiles/Sections/OrderSection.cs:224 and six ToolProfiles sections)

## Secondary side screens

- Four secondary screens get their own handler when the game opens them: the recipe queue, the ownables slot list (also opened from the bionic upgrades screen), the crew assignment, and the module picker. (Patches/SecondarySideScreenPatches.cs:23-50)
- Cycling recipes or modules replaces the handler instead of stacking a new one. (SecondarySideScreenPatches.cs:29-44)
- The game clears the secondary screen at the start of every open, so while the recipe queue cycles recipes the pop on clear is suppressed. (SecondarySideScreenPatches.cs:52-68; RecipeQueueHandler.cs:453-467; commit 09fe370)
- The pop on clear is skipped while the details screen is not active, so teardown goes through the normal close. (SecondarySideScreenPatches.cs:58-59; commit 09fe370)
- On return focus goes back to the control that opened it (see "Opening, closing and target changes"). (commit da59abd)

## Earcons and sounds

- `HUD_Click` (wrap) and `HUD_Mouseover` (move) for list moves and tab switches; `Negative` for refusals; `Slider_Boundary_Low`, `Slider_Boundary_High`, `Slider_Move` for sliders; `HUD_Click_Open` for user menu buttons; the game's `Priority_Tool_Confirm` with the priority parameter. No mod earcons. (DetailsScreenHandler.cs:160, 262, 276-277, 535, 602-603; UserMenuButtonWidget.cs:24; Handlers/NavTreeHandler.cs:211)

## Settings read

- Verbose: role words, positions and the "tab {n} of {count}" line. (DetailsScreenHandler.cs:623-629, 799-802)
- No other setting is read by the details screen. The Auto-Sweeper activity readout setting belongs to the sweeper narration, not to this screen. (changes.md 1.7.0)

## Mod strings used

- `HANDLERS.DETAILS_SCREEN`; `DETAILS.*` (ACTIONS_TAB, NO_ACTIONS, NO_ERRANDS, SCHEDULE, CURRENT_TASK, PRIORITY, PIN_RESOURCE, DIRECTION_BOTH, CURRENT_DIRECTION, DUPE_HAT_SUBTITLE, DUPE_SUBTITLE, ENTITY_SUBTITLE, ENTITY_TAB, PARENT_ITEM, HEADER_ITEM, RANGE, SKY_*, PATHING, PATHING_UNKNOWN, PATHING_DESC.*, REACH, IN_RANGE, NOTHING_IN_RANGE, DROPS_TO, DROPS_TO_BLOCKED, DELIVERY_OUT_OF_REACH, MINING_OVERLAP, SUPPORT_OPTIMIZED, SUPPORT_NOT_OPTIMIZED, VISTAS, BLUEPRINT_ROTATION); `HELP.COPY_SETTINGS`, `HELP.SWITCH_PANEL`, `HELP.SWITCH_SECTION`; `FABRICATOR.UNAVAILABLE`; `TOOLS.COPY_SETTINGS_UNAVAILABLE`, `TOOLS.PRIORITY_BASIC`, `TOOLS.PRIORITY_EMERGENCY`; `PANELS.RENAME`, `PANELS.SHUFFLE_NAME`; `INFO.CRITTER_DESCRIPTION`, `INFO.DUPE_DESCRIPTION`, `CRITTER_DESCRIPTIONS.*`, `DUPE_DESCRIPTIONS.*`; `STATES.*` (ON, OFF, MIXED, SELECTED, DISABLED, AVAILABLE, SLIDER, INPUT_FIELD, CONDITION_MET, CONDITION_NOT_MET); `RECEPTACLE.ITEM_COUNT`; `VERBOSE.TAB_OF`; `GLANCE.UNDER_CONSTRUCTION`; `SCANNER.DIRECTION_LEFT`, `SCANNER.DIRECTION_RIGHT`. (legacy/OniAccess/OniAccessStrings.cs)
