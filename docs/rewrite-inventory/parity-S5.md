# Parity: S5 Management screens

S5 owns the management screens: the priorities, consumables and vitals tables, the daily report, the colony summary (the game's retired colony screen, in game and from the main menu), the diagnostics browser, the resource browser with its instance list, and the schedule screen. All of them are rebuilt on the graph; the three tables today share `BaseTableHandler`, which the end state deletes, so its behaviour is recorded first.

Modifier notes that apply throughout: "Ctrl+Arrow" in these screens is the mod's Ctrl-or-Option key (Option on the Mac, `InputUtil.CtrlOptionHeld`); "Ctrl+R" on the priority table is the physical Control key on both platforms (`InputUtil.CtrlHeld`). (legacy/OniAccess/Input/InputUtil.cs:24-32; legacy/OniAccess/Handlers/BaseTableHandler.cs:537; legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:430)

## Shared table behaviour (priorities, consumables, vitals)

Dropped: `BaseTableHandler` itself (end state "Deleted"). Every behaviour below has to be rebuilt on the graph's table (`GraphSheet`, end state "Structure") or in an S5 helper.

### Rows

- Row kinds, top to bottom: an optional toolbar row (priorities only), the column header row, then for each discovered world with live duplicants (in `ClusterManager.GetWorldIDsSorted` order) a world divider and that world's duplicants, then a divider and the stored duplicants, then the "New Duplicants" default row (priorities and consumables only). (legacy/OniAccess/Handlers/BaseTableHandler.cs:17-24; legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:52-100; legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:113-146; legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:119-161)
- Worlds that are not discovered, or have no live duplicants, get no group. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:60-65)
- World dividers exist only with Spaced Out (`DlcManager.FeatureClusterSpaceEnabled`). They are never landed on. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:54,67-68; legacy/OniAccess/Handlers/BaseTableHandler.cs:86,347-370)
- Live duplicants are `Components.LiveMinionIdentities` whose `GetMyWorldId` matches the world. (legacy/OniAccess/Handlers/BaseTableHandler.cs:114-121)
- Stored duplicants come from every `MinionStorage`'s `GetStoredMinionInfo`, as `StoredMinionIdentity`; their group uses the fake world id 255 and is named "Stored". (legacy/OniAccess/Handlers/BaseTableHandler.cs:78-84,123-134)
- The default row's label is the game's `STRINGS.UI.JOBSCREEN_DEFAULT` ("New Duplicants"). (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:135-136; legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:177-178)
- The row list is rebuilt from the live game on every Up, Down, Home, End, sort and world switch. (legacy/OniAccess/Handlers/BaseTableHandler.cs:140-145,342,405,417,460)

### Opening

- Opening speaks the table's name (interrupting), then queues the first cell with its row label and column name. With Verbose on, the name ends with "table". (legacy/OniAccess/Handlers/BaseTableHandler.cs:216-234,304-308)
- The cursor starts on the first duplicant of the active world, falling back to the first duplicant of any world, in column 0. (legacy/OniAccess/Handlers/BaseTableHandler.cs:93-108,225-226)
- If duplicants live on more than one world, the world filter starts on the active world. (legacy/OniAccess/Handlers/BaseTableHandler.cs:219-224; changes.md "Table screens ... now start the cursor on the active world's duplicants")
- Sort is cleared on every open. (legacy/OniAccess/Handlers/BaseTableHandler.cs:218-219)
- Type-ahead is suppressed on the frame the screen opens, so the game hotkey that opened it is not typed. (legacy/OniAccess/Handlers/BaseTableHandler.cs:230,467-473)

### Keys

- Up and Down move one row and stop at the ends without wrapping; each move plays `HUD_Mouseover`. (legacy/OniAccess/Handlers/BaseTableHandler.cs:341-376)
- Crossing a world divider onto a duplicant row speaks the world name first, then the cell with full context. (legacy/OniAccess/Handlers/BaseTableHandler.cs:347-369; commit 20dfc20)
- Left and Right move one column and wrap at the ends on every row except the priorities toolbar; a wrap plays `HUD_Click`, a move `HUD_Mouseover`. On the toolbar they stop silently at the ends. (legacy/OniAccess/Handlers/BaseTableHandler.cs:378-402; legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:110)
- Moving to a row with fewer columns clamps the column. (legacy/OniAccess/Handlers/BaseTableHandler.cs:428-434)
- Home goes to the first duplicant row (never the toolbar or header); End goes to the last row that is not a divider (the default row where there is one). Both keep the column and play `HUD_Mouseover`. (legacy/OniAccess/Handlers/BaseTableHandler.cs:404-426)
- Enter on the header row cycles the sort of that column (vitals and priorities); Enter on another row runs the screen's own action. (legacy/OniAccess/Handlers/BaseTableHandler.cs:592-601)
- Sort cycle: first press sorts high to low ("{column}, sorted high to low"), second low to high ("{column}, sorted low to high"), third clears ("{column}, sort cleared"). A column that does not sort ignores Enter silently. Sorting applies within each world group; ties sort by name. (legacy/OniAccess/Handlers/BaseTableHandler.cs:440-461; commit b3d1758 "sort cycle to start with descending ... matching game behavior")
- Tab and Shift+Tab cycle the world filter through each world that has rows (the stored group counts as one) and then "All". With only one world they do nothing. The new filter speaks "{world name or All}, {cell with full context}" and moves to the first duplicant row. The toolbar, header and default rows are never filtered out. (legacy/OniAccess/Handlers/BaseTableHandler.cs:147-210,540-544; changes.md "Tab/Shift+Tab in table screens ... cycles through worlds")
- Letters A to Z, with no Ctrl or Alt, are type-ahead over the column names of the current row, and move the column. Any other key clears the buffer. (legacy/OniAccess/Handlers/BaseTableHandler.cs:471-510,546-550)
- Ctrl+Arrow is passed to the screen; a screen that has no use for it swallows it silently. (legacy/OniAccess/Handlers/BaseTableHandler.cs:552-583)
- Line review (Alt+Up and Alt+Down) gets the full cell: row label, column name, value, always all three. (legacy/OniAccess/Handlers/BaseTableHandler.cs:257-266)
- Help lists Arrows, Home/End, Tab/Shift+Tab (switch world), A-Z, line review, and Enter (sort) where it applies. (legacy/OniAccess/Handlers/BaseTableHandler.cs:516-525)

### Cell speech

- Order of parts: row label, column name, value, joined with ", ". The row label is spoken only when the row changed since the last cell; the column name only when the column changed. A full-context read (open, world switch, crossing a divider) speaks both. (legacy/OniAccess/Handlers/BaseTableHandler.cs:272-298)
- Verbose on: a data cell adds "row X of Y" when the row changed and "column X of Y" when the column changed (dividers do not count); a header cell adds "sort button" when its column sorts, and "column X of Y"; the toolbar adds nothing. (legacy/OniAccess/Handlers/BaseTableHandler.cs:316-335; legacy/OniAccess/Widgets/VerboseMeta.cs:45-63; changes.md 1.6.4 Verbose entry)
- Stored duplicant rows in consumables and vitals read the game's "N/A" and then the game's "information not available" tooltip with the storage reason. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:201-207; legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:213-219)
- Changes: focus is a row and column index today; the end state requires focus by identity (the duplicant, the chore group or consumable), so a duplicant dying or moving world keeps or reports focus. (end state "The rules"; legacy/OniAccess/Handlers/BaseTableHandler.cs:33,341-376; commit 8cc8f8a guarded a crash from this)

## Priority screen (`JobsTableScreen`)

### Shape

- Columns are the chore groups with `userPrioritizable`, in `Db.ChoreGroups` order, which is the order the game's screen uses. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:42-46)
- The toolbar row has two columns: Reset Priorities, then the proximity (advanced mode) toggle. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:106-108,142-150; README "Priority screen")
- Toolbar cells: "Reset Priorities" (game string `JOBSSCREEN.RESET_SETTINGS`); "Proximity, on" or "Proximity, off" followed by the game's advanced mode tooltip. The toolbar row label is "Toolbar". (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:129,144-150)
- Header cell: the column name, then the group's description, then "Affected errands: " and each errand name separated by ". " so line review steps one errand per line. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:152-162; commit 8d3a267)
- Duplicant cell: the priority name from the game's strings (Disabled, Very Low, Low, Standard, High, Very High), then "skill {n}" from `GetAssociatedSkillLevel`. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:164-175,255-265)
- A chore group a trait disables reads "Disabled, {trait name}". (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:167-170,267-278)
- Stored duplicant cell: priority name only, or "Disabled, disabled" when the group is disabled (no trait name is available). (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:177-185,273-277)
- Default row cell: the priority name from `Immigration.Instance`. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:187-190)
- Sort by a chore group: disabled duplicants last, then by priority, then by name. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:70-83)

### Keys

- 0 to 5 (main row or keypad) set the focused cell's priority, play `HUD_Click` and re-speak the cell. On a stored duplicant: `Negative` sound and the game's `CANNOT_ADJUST_PRIORITY` line with the storage reason. On a trait-disabled group: `Negative` and "Disabled, {trait}". Ignored on the toolbar and header. Works on the default row. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:284-313,438-447; changes.md 1.3 "Numpad number keys now work")
- Shift+0 to 5 set the whole column for every duplicant row and the default row, skipping stored duplicants and trait-disabled ones, and speak "{group}, column set to {priority}". (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:338-354)
- Shift+Up and Shift+Down raise or lower the focused cell by one, clamped to 0 and 5, with `HUD_Click` up and `HUD_Click_Deselect` down, and the same refusals as the digits. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:356-388,417-426; changes.md "Shift+Up/Down adjusts a single cell's priority")
- Ctrl+Left and Ctrl+Right lower or raise every enabled group in the row by one, clamped, and speak "row decreased" or "row increased". Ignored on stored duplicants. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:233-236,315-336)
- Ctrl+Down and Ctrl+Up lower or raise the whole column by one for duplicants and the default row, clamped, and speak "column decreased" or "column increased". (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:228-231,390-410)
- Ctrl+R resets all priorities from anywhere in the table, plays `HUD_Click_Open` and speaks the game's "Reset Priorities". (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:433-436,218-222; changes.md "Priority screen: Ctrl+R resets all priorities")
- Enter on toolbar column 0 resets; on column 1 flips proximity mode, plays `HUD_Click_Open` and speaks the new state. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:201-216)
- Enter on the header sorts; Enter on a duplicant row does nothing. (legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:26-27,201-204)
- Changes: the end state keeps the priority table's own keys (0 to 5, Shift+Up and Down, the row and column keys); 0 to 5 stay an allowed direct call ("Setting a personal priority with the 0 to 5 keys"). Reset and the proximity toggle must press the game's `resetSettingsButton` and `toggleAdvancedModeButton`: today reset calls `OnResetSettingsClicked` through `Traverse`, and proximity writes `Game.Instance.advancedPersonalPriorities` directly, so the game's toggle image is not updated. (end state "Where calling the game directly is allowed", "Screens"; legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:211,220)
- Changes to decide: the game's own cell click wraps 5 to 0 and its column header buttons set every row including disabled groups; the mod clamps and skips disabled. Ctrl+Left and Right match the game's row buttons, which clamp. (~/oni-rig/game-source/Assembly-CSharp/JobsTableScreen.cs:408-503; legacy/OniAccess/Handlers/Screens/PriorityScreenHandler.cs:325,343-345,385)
- Not documented in README: Ctrl+R and Enter on the header to sort. (README "Priority screen")

## Consumables screen (`ConsumablesTableScreen`)

### Shape

- Column 0 is the game's "Morale" expectations column (`VITALSSCREEN.QUALITYOFLIFE_EXPECTATIONS`). The rest are the game's consumables in the game's own order: all foods, medicine with `MedicinalPillWorkable`, and with the Bionic Booster pack the compatible, non-deprecated charged batteries and the symbolic oxygen canister; sorted by `MajorOrder` then `MinorOrder`; dropped unless `Display` and (outside instant-build debug mode) `RevealTest`. This copies the game's `OnActivate`. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:45-107; ~/oni-rig/game-source/Assembly-CSharp/ConsumablesTableScreen.cs:15-146)
- The column list is rebuilt with the rows, so a consumable discovered while the screen is open appears. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:113-114)
- Header cell: "{consumable}, {state}" where state is "all permitted", "all forbidden", "mixed", or "restricted" when every duplicant is diet restricted; it is computed over the duplicant rows currently listed. Column 0's header is its name only. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:191-194,223-243)
- Column 0 for a duplicant: the formatted morale value. Default row: empty. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:196-198,209-211,245-248)
- Duplicant cell for a food: "permitted" or "forbidden", then the game's food quality text, then "morale {+n}", then ". " and the food's description. Morale is computed from the food's quality plus the duplicant's food expectation through `Edible.GetEffectForFoodQuality`, summing that effect's morale modifiers. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:250-287)
- Duplicant cell for anything else: "permitted" or "forbidden". (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:261-264,286)
- Diet restricted cell: "restricted, " and the game's `FOOD_CANT_CONSUME` line. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:254-259)
- Default row cell: "permitted" or "forbidden" from `ConsumerManager.DefaultForbiddenTagsList`. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:289-295)
- No sort: Enter on the header toggles instead. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:34-37,350-359)

### Keys

- Enter on a duplicant cell toggles that permission, plays `HUD_Click` and re-speaks the cell. A diet restricted cell just re-speaks. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:301-333)
- Enter on the default row toggles the default for new duplicants. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:310-311,335-344)
- Enter on a stored duplicant re-speaks the cell. Enter in column 0 does nothing. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:302-316)
- Enter on a consumable's header permits it for every listed, unrestricted duplicant and the default row if any is forbidden, otherwise forbids it for all; speaks "all permitted" or "all forbidden". Nothing happens if every duplicant is restricted. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:361-403; commit d8a3814)
- Changes: the end state presses the game's controls on this screen ("Changed to press the game's controls: consumables"). Today every toggle writes `ConsumableConsumer.SetPermitted` and `DefaultForbiddenTagsList` directly. The game's header widget sets the default row and then cascades to every row by coroutine (`CascadeSetColumnCheckBoxes`). (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:330,336-341,385-397; ~/oni-rig/game-source/Assembly-CSharp/ConsumablesTableScreen.cs:319-461)
- Gap: the game has a per-row "all consumables" super checkbox column (`SuperCheckConsumable`); the mod does not list it. (~/oni-rig/game-source/Assembly-CSharp/ConsumablesTableScreen.cs:143-144; legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:45-107)
- Quirk of today: with the world filter on, the header toggle and the header state only cover the filtered world's duplicants, because they walk the filtered row list. The game's header covers all rows. (legacy/OniAccess/Handlers/Screens/ConsumablesScreenHandler.cs:228-229,370-371,392-393)

## Vitals screen (`VitalsTableScreen`)

### Shape

- Columns: Stress, Morale (expectations), Power Banks (Bionic Booster pack only), Fullness, Health, Sickness; the game's column headings. No default row. (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:51-113)
- Header cell: "{column}, {description}". Descriptions come from the game's `Amounts.Stress`, `Attributes.QualityOfLife`, `Amounts.BionicInternalBattery` and `Amounts.HitPoints` descriptions; Fullness and Sickness use mod strings "Calories remaining before starvation" and "Current diseases and time remaining". (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:55-108,202-208)
- Stress and Health cells: the value string, ". change: {delta per cycle}", then ". {modifier description}: {formatted modifier}" for each delta modifier. (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:251-274,329-332)
- Morale cell: the formatted morale value, then ". {source}: {value}" for each morale modifier that formats. (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:276-289; changes.md "Alt+Up and Alt+Down ... the Vitals morale column")
- Power Banks cell: "N/A" for a non-bionic duplicant; otherwise the internal battery value, the game's current wattage line, and the name of each wattage modifier whose value is not zero. (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:291-311)
- Fullness cell: the calories value, the change and modifiers as for stress, then ". eaten today: {kcal}" from `RationMonitor`. "N/A" if the duplicant has no calories amount. (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:313-327)
- Sickness cell: the game's own summary line (no sicknesses; one sickness with time remaining; or several with the shortest time), radiation sickness included when radiation is on; then ". " and the details: radiation status tooltip and each sickness name with its status tooltip, joined by ", ". (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:334-412)
- Radiation sickness name: minor, major or extreme from the effect present (bionic variants map to the same names), falling back to the game's deadly exposure name. (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:354-372)
- Sort keys: stress value, morale expectation (as the game's screen sorts it), battery value with non-bionic as -1, calories, hit points. Sickness does not sort in the mod, though the game's column does. (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:58-111,226-230; ~/oni-rig/game-source/Assembly-CSharp/VitalsTableScreen.cs:22,29,160-179; changes.md "Fixed Vitals screen column sorting going the opposite direction")

### Keys

- Enter on a duplicant row selects and focuses the duplicant (`SelectTool.SelectAndFocus` with an 8-unit x offset), jumps the tile cursor to the duplicant's cell and speaks "focused". (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:236-245; changes.md "Activating a notification or a Vitals row now moves the cursor")
- Enter on the header sorts. (legacy/OniAccess/Handlers/Screens/VitalsScreenHandler.cs:40-43)
- Changes: the game's name column has its own select-and-focus action (`SelectAndFocusMinion`); pressing it is the end state's way. (~/oni-rig/game-source/Assembly-CSharp/VitalsTableScreen.cs:14-20)

## Daily report (`ReportScreen`)

- Opening speaks "Daily report", then queues the cycle title, then the current item. It opens on today's report, on the stat level of the first section. (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:44,59-66)
- Cycle title uses the game's strings: today, yesterday, or "Cycle {n}". (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:210-217)
- Level 0: one node per section header in `ReportManager.ReportGroups` (the group's `isHeader` entries, in dictionary order), then "Colony summary". (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:77-96,131-143)
- Level 1: the section's stats that have a non-zero accumulate or `reportIfZero`, as the game shows them. (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:103-116,145-159)
- Stat label: "{name}, net {x}, added {y}, removed {z}" only when the entry has both positive and negative values; otherwise "{name}, {net}". (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:246-301; commit d782085)
- Stats with a group formatter divide by the game's denominators: the context entry count when there are context entries, otherwise the count of positive notes, negative notes, or both, at least 1. This mirrors `ReportScreenEntryRow.SetLine`. (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:259-277)
- A group with no formatter prints the plain number. (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:242-244; commit f7f00d1)
- Level 2: one node per context entry ("{context}, net {x}", then "added" and "removed" when non-zero, then each note as "{note} {value}"), or, when there are no context entries, one node per note, sorted by the game's `ReportEntry.Sort` with the group's `posNoteOrder`. (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:121-125,161-178,303-333; commit 405a629)
- Level 2 items are announced with the stat's name as their parent, not the section. (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:155-156; commit 10110ca)
- Type-ahead always searches the stat level (fixed depth 1), from anywhere. (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:46-47; end state "Search scopes from NavTree: ... fixed depth")
- Tab and Shift+Tab move to the next and previous cycle, play `HUD_Mouseover`, speak the new cycle title and queue the current item; the cursor is clamped into the new tree. At the ends they speak "Latest cycle" or "Earliest cycle". (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:184-208)
- Enter on "Colony summary" opens the colony summary for the current colony through `MainMenu.ActivateRetiredColoniesScreenFromData`; on failure it logs an error and plays `Negative`. (legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:223-232)
- Other keys are the tree keys: Up and Down, Ctrl+Up and Down for groups, Home and End, Enter or Right to open, Left to go back. (legacy/OniAccess/Handlers/NavTreeHandler.cs:63-70,135-152)
- Changes: the report screen has `prevButton`, `nextButton` and `summaryButton`; the end state presses them. Today the mod keeps its own day number and never changes the game's screen. The game's previous button is interactable only above day 1; the mod's bound is "no report for the day before". (~/oni-rig/game-source/Assembly-CSharp/ReportScreen.cs:54-66,111-114; legacy/OniAccess/Handlers/Screens/ReportScreenHandler.cs:25,184-201)

## Colony summary (`RetiredColonyInfoScreen`)

- Opened in game (from the report, the pause menu or an achievement notification) it starts in the current colony's detail view; opened from the main menu it starts in the explorer. In-game is detected by `SaveGame.Instance != null`. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:107-122; commit 55d533d)
- Opening queues the first item after the screen name. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:124-126)
- Explorer view, two sections cycled by Tab: the retired colonies ("{name}, {cycle count}, {date}", date left out when empty), and achievements. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:26-28,222-229,339-345)
- Detail view, four sections cycled by Tab: Duplicants, Buildings, Stats, Achievements. Tab speaks the section name and queues its first item; wrapping plays `HUD_Click`. Section names: the game's Duplicants and Buildings titles, the mod's "Stats" and "Achievements". (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:30-34,648-687)
- Duplicant item: "{name}, {age}, {skill level}" in the game's formats. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:231-239,347-353)
- Building item: "{building name}, {count}", sorted by count descending, on a copy of the game's list; buildings whose prefab no longer exists are skipped. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:241-255,355-362; commits a7fd4cc, 41f340f)
- Stat item: "{stat}, last cycle {latest} {unit}, peak {peak} {unit}"; peak only when above the latest value and above 0; unit only when the stat has one; "{stat}, None" when the series is empty. Numbers formatted with no decimals. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:257-265,368-387; commit abccfb6)
- Achievement item: "{status}, {name}, {description}". Victory conditions are preceded by a "Victory conditions" item and have each victory requirement's description (or name) appended. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:267-305,389-413)
- Achievements listed: only those for subscribed DLC; in game also only those for the save's DLC and valid for the save. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:278-283; commit c2429f5)
- Achievement status: in game "met", "failed" or "not met" from `ColonyAchievementTracker`; for a retired colony "met", "met by past colony" or "not met"; in the explorer "met" if any retired colony met it. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:415-456; commit ad4ccdb)
- In game, an achievement also speaks its live per-requirement progress lines, read at speech time from the game's `AchievementWidget`. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:462-519; commit a7fd4cc)
- In game, the detail data is re-read from `RetireColonyUtility.GetCurrentColonyRetiredColonyData` every time. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:693-698)
- Buttons at the end of each list, only when the game shows them: "View other colonies" (detail view, main menu only), close (the game's "Return to game" in game, its close tooltip text otherwise), and the game's "Quit to main menu". (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:307-333)
- Enter on a colony opens its detail: it clicks the matching button in the game's explorer grid, speaks "{colony}, {cycles}, Duplicants" and queues the first item. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:540-582)
- Enter on a button clicks the game's button. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:584-598)
- Escape in a retired colony's detail view goes back to the explorer by clicking "View other colonies", speaks the screen name and queues the first colony. In game, Escape goes to the game and closes the screen. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:610-642; commit e341507)
- Achievements earned from a notification: the names handed over by the notification activator are spoken one by one, the first after 1.5 seconds and each next 2 seconds later, timed to the game's flourish, as "achievement earned: {name}". The timer stops when the screen closes. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:128-147,179-188; commit 6b5318a; changes.md "Activating an achievement notification announces ...")
- Changes: those achievement lines are started by the game, not by a key, so under the end state's speech rule they queue; today they interrupt. (end state "Speech, events, settings"; legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:185)
- Changes: the screen's buttons and grid are read with `Traverse` by name today; they become typed reads of the publicized fields. (legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:149-177,475-476,493-494)

## Diagnostics browser (`AllDiagnosticsScreen`)

- Opened from the map with Shift+D (a map key, not S5's). (legacy/OniAccess/Handlers/Tiles/TileCursorHandler.cs:504-507,881-884)
- Opening plays `HUD_Click_Open`, deactivates the game's search field so typed letters reach type-ahead, speaks "Diagnostics" and queues the first item. (legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:38-52; commit 2358814)
- Level 0: the active world's diagnostics, excluding work time and chore group diagnostics as the game does, sorted by name with link formatting stripped. (legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:60-84)
- Diagnostic label: "{name}, {message or opinion word}, {presented value}, {pin state}". The opinion words are the mod's (critical, bad, warning, concern, suggestion, normal, good); the value is what the sidebar shows (current or averaged, per the diagnostic's presentation setting). (legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:123-140; legacy/OniAccess/Util/DiagnosticText.cs; commit b797f14)
- Pin states: "always", "alert only", "never", or "tutorial disabled". (legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:151-167)
- Level 1: the diagnostic's criteria, "{criterion}, enabled" or "disabled". (legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:112-121,142-149)
- Type-ahead searches diagnostic names only. (legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:30)
- Space on a diagnostic cycles its pin state the game's way, always to never to alert only to always; a tutorial-disabled diagnostic is first cleared. Plays `HUD_Click`, speaks the new state, refreshes the sidebar. (legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:173-209)
- Space on a criterion toggles it, plays `HUD_Click`, speaks "enabled" or "disabled", refreshes the sidebar. (legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:211-235)
- Space with any modifier is not taken. (legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:174-175)
- Escape plays `HUD_Click_Close` and hides the screen. (legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:241-255)
- Changes: the end state presses the game's controls here. The game has a `PinToggle` on each row (with the same cycle) and on each criterion row, and a `SubrowToggle` that opens a row's criteria. Today the mod writes `diagnosticDisplaySettings` and `SetCriteriaEnabled` itself. (~/oni-rig/game-source/Assembly-CSharp/AllDiagnosticsScreen.cs:206-262; legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:190-222)
- Not S5: D on the map reads the pinned diagnostics worst first, and worsening diagnostics are announced by a patch. README documents both under this browser. (legacy/OniAccess/Handlers/Tiles/TileCursorHandler.cs:836-879; legacy/OniAccess/Patches/DiagnosticPatches.cs; README "Resource and diagnostics browsers")

## Resource browser (`AllResourcesScreen`)

### Tree

- Opened from the map with Shift+I (a map key, not S5's). (legacy/OniAccess/Handlers/Tiles/TileCursorHandler.cs:474-478,826-829)
- Opening plays `HUD_Click_Open`, deactivates the game's search field, speaks "Resources" and queues the first item. (legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs:35-49)
- All data comes from `DiscoveredResources` and the active world's `WorldInventory`, never from `ResourceCategoryScreen`. (legacy/OniAccess/Handlers/Resources/ResourceHelper.cs:5-12; commit 3e5a094)
- Level 0: a "pinned" category first when anything is pinned on the active world, then the discovered categories from the calorie, unit and material category sets, sorted by name. (legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs:62-87; legacy/OniAccess/Handlers/Resources/ResourceHelper.cs:30-58)
- A resource discovered under several categories is listed once, under the first of calorie, unit, material; names that repeat within a category are listed once. (legacy/OniAccess/Handlers/Resources/ResourceHelper.cs:66-103)
- Category label: "{name}: {total}" and ", rising" or ", falling" when trending. Food categories total through the game's `RationTracker`; others sum the resources. (legacy/OniAccess/Handlers/Resources/ResourceHelper.cs:109-133)
- Resource label: "{name}: {total}", then when anything is reserved ", {reserved} reserved, {total minus reserved} available" (or "overdrawn" when negative), then the trend. Food amounts are multiplied by the food's calories per unit. (legacy/OniAccess/Handlers/Resources/ResourceHelper.cs:143-177; commit 77264b8)
- Units: kcal for calorie categories, units for unit categories, mass otherwise, formatted by the game's `GameUtil`. (legacy/OniAccess/Handlers/Resources/ResourceHelper.cs:182-193,224-230)
- Trend: compares the tracker's 30-second average with its 150-second average; "rising" or "falling" only when they differ by more than 1 percent of the longer average and at least 0.5. (legacy/OniAccess/Handlers/Resources/ResourceHelper.cs:203-218; commit 3e5a094)
- Pinned category: the pinned resources sorted by name, each read like a resource. (legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs:89-102; legacy/OniAccess/Handlers/Resources/ResourceHelper.cs:269-275)
- Type-ahead searches resources across all categories, excluding the copies in the pinned category. (legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs:21-24)

### Keys

- Space on a resource pins or unpins it on the active world: "pinned" with `HUD_Click`, or "unpinned" with `HUD_Click_Deselect`. Unpinning inside the pinned category queues the item that is now focused; when the last one goes, focus returns to level 0. Space on a category does nothing. (legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs:133-198; commits 77264b8, 63ec722)
- Shift+C unpins everything on the active world, plays `HUD_Click_Deselect` and speaks "all unpinned"; silent when nothing is pinned. (legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs:139-143,200-222; commit 4a31e61)
- Enter on a resource opens its instance list, with `HUD_Click_Open`; with no instances it plays `Negative` and speaks "none available". (legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs:118-127; commit 198e1fc)
- Escape plays `HUD_Click_Close` and hides the screen. (legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs:228-242)
- Changes: the game's pin control is a `PinToggle` on each resource row; pinning through it also clears the resource's "new" mark. The game's "clear all" is on the pinned resources panel (`clearAllButton`, which unpins all and clears new marks). Today the mod edits `pinnedResources` directly and never clears new marks. (~/oni-rig/game-source/Assembly-CSharp/AllResourcesScreen.cs:313-332; ~/oni-rig/game-source/Assembly-CSharp/PinnedResourcesPanel.cs:100-105; legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs:167-205)
- Gap: each resource row also has a notify toggle (`NotificationToggle`); the mod does not expose it. (~/oni-rig/game-source/Assembly-CSharp/AllResourcesScreen.cs:333-347)
- Changes: the cursor fix-ups when the pinned category appears or disappears exist only because focus is a position; focus by identity replaces them. (legacy/OniAccess/Handlers/Resources/ResourceBrowserHandler.cs:174-197,210-221)

### Instance list

- Title: the resource name. Items: the active world's pickupables of that resource, grouped by cell, skipping `StoredPrivate` items and items on other worlds, sorted by amount, largest first. (legacy/OniAccess/Handlers/Resources/ResourceInstanceHandler.cs:29; legacy/OniAccess/Handlers/Resources/ResourceHelper.cs:281-311; commit 198e1fc)
- Item: "{amount} in {building} at {coordinates}" when stored in a building, otherwise "{amount} at {coordinates}". (legacy/OniAccess/Handlers/Resources/ResourceInstanceHandler.cs:96-111)
- Enter closes the resource screen, jumps the tile cursor to the cell, speaks the cursor's readout, and plays the cell's earcons and sonification. (legacy/OniAccess/Handlers/Resources/ResourceInstanceHandler.cs:62-86)
- Escape returns to the browser. Up, Down, Home, End and type-ahead are the menu keys. (legacy/OniAccess/Handlers/Resources/ResourceInstanceHandler.cs:31-36,88-94)
- Changes: in the end state the cursor jump raises the "moved" event and earcons hang off it, instead of this screen calling four audio players. (end state "The map"; legacy/OniAccess/Handlers/Resources/ResourceInstanceHandler.cs:74-85)

### Map keys that read S5 data (not S5's keys)

- Shift+P reads every pinned resource of the active world as "{name}: {amount}" joined by ". ", or "no pinned resources". Food amounts use `RationTracker.CountAmountForItemWithID`. (legacy/OniAccess/Handlers/Tiles/TileCursorHandler.cs:483-487,831-834; legacy/OniAccess/Handlers/Resources/ResourceHelper.cs:236-256)

## Schedule screen (`ScheduleScreen`)

### Tabs

- Two tabs, Schedules then Duplicants, switched by Tab and Shift+Tab; wrapping plays `HUD_Click`, a move `HUD_Mouseover`; the tab name is spoken, with Verbose its position. The screen opens on Schedules. (legacy/OniAccess/Handlers/Screens/ScheduleScreenHandler.cs:35-41; legacy/OniAccess/Handlers/Screens/TabbedScreenHandler.cs:111-147; README "Schedule screen")
- Changes: the Duplicants tab is a mod invention. The game assigns schedules through each duplicant widget's dropdown in a schedule entry (`ScheduleMinionWidget`). (~/oni-rig/game-source/Assembly-CSharp/ScheduleMinionWidget.cs:30-35,69,96-99)

### Schedules grid

- Rows: every timetable row of every schedule in order (24 blocks each), then an "Add new schedule" row. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:62-111; legacy/OniAccess/Handlers/Screens/Schedule/ScheduleHelper.cs:69-71)
- Opening: the cursor goes to the first row at the current hour (`ScheduleManager.GetCurrentHour`); the brush is the game's selected paint if it is one of the four, otherwise Work. Speaks "Schedules" (with Verbose ", grid") and queues "{schedule}[, row n]. {cell}. {warnings}. Brush: {group}". (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:117-153)
- Cell: "{group}, block {hour}", then ", morning" for hours below the game's early bird block (5) or ", night" from hour 21. (legacy/OniAccess/Handlers/Screens/Schedule/ScheduleHelper.cs:38-48; commit 19dcdb1)
- Warnings: one game `NOTIME` line per block type with no time in the schedule, joined by ". ", after every cell. (legacy/OniAccess/Handlers/Screens/Schedule/ScheduleHelper.cs:50-67; legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:713-716)
- The schedule name is spoken when entering a different schedule ("{schedule}, row {n}" when it has several rows); within the same schedule Up and Down speak "row {n}" if it has several rows; Left, Right, Home, End and rotation speak the cell only. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:689-719; commit e79ea5c)
- Up and Down move one row, stop at the ends, play `HUD_Mouseover`. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:454-463)
- Left and Right move one block and wrap 23 to 0 with `HUD_Click`; ignored on the add row. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:465-482)
- Home and End go to block 0 and 23. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:413-422)
- 1, 2, 3, 4 (main row or keypad) choose the brush Work, Hygiene, Recreation, Sleep (game ids `Worktime`, `Hygene`, `Recreation`, `Sleep`), speak the group name and set the game's selected paint so its paint buttons match. (legacy/OniAccess/Handlers/Screens/Schedule/ScheduleHelper.cs:7-12; legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:488-505)
- Space paints the focused block: speaks "{group}, block {n}" with the game's `ScheduleMenu_Select` sound; if the block already has that group it plays `ScheduleMenu_Select_none` and speaks "block {n}, already {group}". (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:511-533; legacy/OniAccess/Handlers/Screens/Schedule/ScheduleHelper.cs:106-128)
- Shift+Left and Shift+Right move one block (wrapping) and paint it, speaking "{group}, block {n}". Consecutive presses raise the sound's `Drag_Count`, like the game's drag; any other move or a plain paint resets it. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:535-557,460,468,530)
- Shift+Home and Shift+End paint from the cursor to block 0 or 23 and speak "Painted {group}, blocks {a} through {b}". (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:559-578)
- Ctrl+Left and Ctrl+Right rotate the row's blocks left or right and speak the block now under the cursor. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:641-648)
- Shift+Up and Shift+Down move the timetable row within its schedule, follow it, play the game's alternating shift sounds, and speak "row {n}". Silent at the ends or with one row. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:622-639; legacy/OniAccess/Handlers/Screens/Schedule/ScheduleHelper.cs:130-148; README "Schedules tab")
- Ctrl+Up and Ctrl+Down move the whole schedule up or down the list, follow it, play `HUD_Click`, and speak "{schedule}, moved up" or "moved down". (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:584-620)
- Enter on the add row adds a schedule the game's way (no alarm, the game's "new" name), moves to it and speaks its name and first cell. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:654-666)
- Enter on a schedule row opens the options: Rename, the alarm (spoken with the game's alarm on or off title), Duplicate schedule, Delete schedule, Add timetable row, and Delete timetable row (only with several rows). The alarm is a toggle, the rest buttons. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:222-241,430-445)
- Options: Up and Down move and wrap (`HUD_Click` on wrap), Enter runs, Left or Escape close and re-speak the cell; other keys are swallowed. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:175-215,243-260)
- Rename edits the game's own title field of that schedule entry with the mod's text editing, starting from the current name, and returns to the cell. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:281-290; legacy/OniAccess/Handlers/Screens/Schedule/ScheduleHelper.cs:85-96)
- Alarm flips the alarm and speaks the new title. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:292-299)
- Duplicate moves to the copy and speaks its name and cell. (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:301-317)
- Delete schedule speaks "Schedule deleted" and returns to the first row; with one schedule it speaks "Cannot delete last schedule". (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:319-335)
- Add timetable row inserts a copy of the current row below it, moves there, speaks "Row added". (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:337-355)
- Delete timetable row removes the current row, speaks "Row deleted"; with one row "Cannot delete last row". (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:357-371)
- Line review reads "{schedule}[, row n]. {cell}. {warnings}" or "Add new schedule". (legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:78-85)
- Changes: painting stays an allowed direct call (`Schedule.SetBlockGroup`). Reordering schedules is a mod invention the owner kept as an allowed bypass. The rest must press the game's controls: `addScheduleButton`, each entry's duplicate, delete and alarm buttons, and each timetable row's `DuplicateButton`, `DeleteButton`, `RotateLeftButton`, `RotateRightButton`, `ShiftUpButton`, `ShiftDownButton`. Today all of these call `Schedule` and `ScheduleManager` directly. (end state "Where calling the game directly is allowed", "Decisions from the owner", "Screens"; ~/oni-rig/game-source/Assembly-CSharp/ScheduleScreenEntry.cs:84-100,180-224; legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:292-371,622-666)
- Changes: the brush can press the entry's paint buttons, which set the same `SelectedPaint`. (~/oni-rig/game-source/Assembly-CSharp/ScheduleScreenEntry.cs:391-403)
- Hotkey reference says brush keys are 0 to 9; the code takes 1 to 4. (docs/hotkey-reference.md "Schedule Screen"; legacy/OniAccess/Handlers/Screens/Schedule/SchedulesTab.cs:490)

### Duplicants tab

- A list of all live duplicants; item "{name}, {Night Owl or Early Bird trait name if any}, {schedule}". Type-ahead matches the name. Opening the tab speaks its name and queues the first duplicant. (legacy/OniAccess/Handlers/Screens/Schedule/DupesTab.cs:31-80,109-116; legacy/OniAccess/Handlers/Screens/Schedule/ScheduleHelper.cs:14-31)
- Left and Right move the duplicant to the previous or next schedule (wrapping), play `HUD_Mouseover`, speak the schedule name. Silent with one schedule. (legacy/OniAccess/Handlers/Screens/Schedule/DupesTab.cs:82-103)

## Not S5, recorded for the owner thread

- The game's management screen hotkeys (Priorities, Consumables, Vitals, Research, Schedule, Skills, Report, Database, Starmap) are the game's and pass through; the map help lists them. (README "Management screens"; docs/hotkey-reference.md "Management Screen Hotkeys")
- Every one of these screens is shown and hidden by `Show`, not by activation; see the must-not-lose proposals for the screen manager. (legacy/OniAccess/Patches/ScreenLifecyclePatches.cs:238-367)

## Mod strings used

- `STRINGS.ONIACCESS.TABLE`, `PRIORITY_SCREEN`, `CONSUMABLES_SCREEN`, `VITALS_SCREEN`, `REPORT`, `COLONY_STATS`, `SCHEDULE`, `RESOURCES`, `DIAGNOSTICS` are S5's. (legacy/OniAccess/OniAccessStrings.cs)
- Shared keys S5 also uses: `SKILLS.DUPES_TAB` (the Duplicants tab name), `HANDLERS.COLONY_SUMMARY`, `HANDLERS.DIAGNOSTICS`, `PANELS.STATS`, `PANELS.ACHIEVEMENTS`, `PANELS.VICTORY_CONDITIONS`, `STATES.CONDITION_*`, `STATES.ENABLED`, `STATES.DISABLED`, `STATES.NONE`, `BUTTONS.VIEW_OTHER_COLONIES`, `NOTIFICATIONS.ACHIEVEMENT_EARNED`, `VERBOSE.TABLE`, `VERBOSE.GRID`. (legacy/OniAccess/Handlers/Screens/Schedule/DupesTab.cs:18; legacy/OniAccess/Handlers/Screens/ColonySummaryHandler.cs:78,184,289,313,419-454,676-683; legacy/OniAccess/Handlers/Screens/DiagnosticBrowserHandler.cs:27,146-147)
