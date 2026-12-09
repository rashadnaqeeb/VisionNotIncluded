# Parity: S2 Side screens two

S2 owns the typed sections for the storage, filter, receptacle, recipe, assignment, ownership and access control side screens (21 classes, listed per class in F2's `side-screens.md`), and the two secondary screens they open: the recipe queue (`SelectedRecipeQueueScreen`) and the equipment and amenity slot picker (`OwnablesSecondSideScreen`). K2 owns the details screen, its tabs, and how a secondary screen opens and returns; this list names those behaviours only where S2's screens depend on them.

## Shared behaviour these screens rely on (K2 owns the mechanism)

- A side screen section is headed by the game's `GetTitle()`; a title starting "MISSING" falls back to the screen's first visible LocText, then the class name. (legacy/OniAccess/Handlers/Screens/Details/ConfigSideTab.cs:31-61)
- At depth 1 or deeper, Enter on a toggle item presses it even when the item has children; Right drills into the children. This is how a storage filter category is both toggled and opened. (legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs:141-153)
- After Enter presses a button or toggle, the item is re-spoken on the next frame after a rebuild, so one-frame-late game updates are heard correctly. (DetailsScreenHandler.cs:166-175, 458-461)
- A control that is not interactable is spoken with ", unavailable" and Enter on it plays the Negative sound and says "unavailable". (legacy/OniAccess/Widgets/WidgetOps.cs:16-21; DetailsScreenHandler.cs:159-164; changes.md "disabled buttons and toggles navigable")
- Closing the recipe queue or the slot picker returns focus to the item that opened it, not the top of the details screen. (legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs:403-427; commit da59abd)
- Changes: focus follows the game object's identity, not the list position, so rows the game rebuilds (fabricator rows, assignable rows, access rows, mutation options) keep focus. (rewrite-end-state.md "The rules")

## Storage filters (TreeFilterableSideScreen)

- Reading order: nothing-discovered message if shown, All, Sweep Only if the storage allows it, Seasoned Food Only if the storage is a food storage, then one item per category. (legacy/OniAccess/Widgets/SideScreenOverrides.cs:274-392)
- With nothing discovered the game's no-discovered message is spoken and the three toggles are skipped. (SideScreenOverrides.cs:281-296; commit f18df78 "filter screens' nothing-discovered message")
- All: "{game label}, on|off|mixed", with its game tooltip spoken. (SideScreenOverrides.cs:298-321; commit 8582a94)
- Sweep Only and Seasoned Food Only: "{game label}, on|off", with the game tooltip spoken. (SideScreenOverrides.cs:323-367; commit 8582a94)
- Category: "{name}, on|off|mixed", state from the live filter (`TreeFilterableSideScreenRow.GetState()`), tooltip not spoken. Enter toggles the whole category; Right opens it. (SideScreenOverrides.cs:450-473)
- A category with nothing selected can still be opened to pick one resource, e.g. Clean Water under Liquids on a freshly placed bin. (SideScreenOverrides.cs:411-420; commit 7cb7ec7; changes.md "pick a specific resource in a storage building's filter")
- Element: "{name}, {mass stored}, on|off" on a storage building, mass read live; "{name}, on|off" otherwise. Enter toggles it. (SideScreenOverrides.cs:423-447)
- Changes: a category is opened by pressing its arrow toggle, not by calling `SetArrowToggleState`. (rewrite-end-state.md "The rules"; SideScreenOverrides.cs:420)
- Quirk: the All toggle and category checkboxes repaint one frame late in the game's `Update()`; read `GetAllCheckboxState()` and `GetState()`, not the MultiToggle state. (TreeFilterableSideScreen.Update)
- Quirk: a category checkbox does nothing while the search field holds text. (TreeFilterableSideScreenRow.OnPrefabInit)
- The search field is deactivated when the screen spawns, so type-ahead letters never land in it and hide rows; before this fix the hidden filter persisted across close and reopen until the save was reloaded. (legacy/OniAccess/Patches/SideScreenPatches.cs:18-40; commit e568a2d; changes.md "Type-ahead navigation in storage filter side screens")

## Storage Tile item (SingleItemSelectionSideScreen)

- With nothing discovered, only the game's "no discovered elements" message is spoken. (SideScreenOverrides.cs:2501-2513)
- Current item: "Storing: {item}", or "Storing: {game's no-item message}". (SideScreenOverrides.cs:2515-2536; commit b5287a8)
- None row: "selected, None" or "None". (SideScreenOverrides.cs:2538-2551)
- One item per visible category, "{category}, {n} items"; Right opens it; each entry "selected, {item}" or "{item}"; Enter chooses it. (SideScreenOverrides.cs:2553-2610; commit 29fe9f2; changes.md "Storage tile item selection side screen is now accessible")
- Quirk: every visible category is unfolded before reading, because an entry in a folded category has never spawned and its button does nothing. (SideScreenOverrides.cs:2553-2560)
- Changes: unfold by pressing the category's fold toggle, not `SetUnfoldedState`. (rewrite-end-state.md "The rules")
- The search bar is deactivated on spawn, as for storage filters. (SideScreenPatches.cs:42-65; commit e568a2d)
- The I key reads a Storage Tile as "filter {item}, Storing: {stored} / {capacity} {units}". Not S2's code, listed because it reads the same target. (legacy/OniAccess/Handlers/Tiles/BuildingSettings.cs:230-253; changes.md "I on a Storage Tile")

## Element filters and element sensors (FilterSideScreen)

- Reading order: the game's current selection line ("Filtered Gas Output: Oxygen", or "None"), the None row, then every element of every category as one alphabetical list. (SideScreenOverrides.cs:2387-2477; commit 4ab8f44; changes.md "flat alphabetical list")
- Each element "selected, {name}" or "{name}"; Enter chooses it. (SideScreenOverrides.cs:2463-2476)
- Quirk: every visible category is unfolded first so the element rows are spawned and clickable; without it no element could be chosen while no gas was selected. (SideScreenOverrides.cs:2431-2440; commit c62ecc6)
- Covers both prefabs of the class: conduit filters (and rocket port storage access, dev pump) and the logic element sensors. (FilterSideScreen.IsValidForTarget)
- The search bar is deactivated on spawn. (SideScreenPatches.cs:42-65)

## Flat tag filters and ammunition (FlatTagFilterSideScreen, MissileSelectionSideScreen)

- Read by the generic walker only: the header label as a line, then each row as "{name}, on|off". (legacy/OniAccess/Widgets/SideScreenWalker.cs:254-282)
- Meteor Blaster: the ammunition screen decides whether the target selection screen exists; changing ammunition rebuilds the details screen. (MissileSelectionSideScreen.Refresh; MissileLauncher.cs:179)

## Receptacles (ReceptacleSideScreen, PlanterSideScreen, IncubatorSideScreen, SpecialCargoBayClusterSideScreen)

- Each category is one item "{category}, {n} items"; Right opens it. (SideScreenWalker.cs:448-529; commit b569652)
- Quirk: the category's grid is forced active so entries can be reached and pressed; before this fix the Pedestal's categories could not be opened. (SideScreenWalker.cs:493-496; commit 3357337)
- Entry: "{name}, {n} available, selected, {description}", with "selected" only when chosen and the description taken from the second paragraph of the entry's tooltip. Enter chooses it. (SideScreenWalker.cs:141-161, 531-552)
- Quirk: the entry name is read from the label's `.text`, because `GetParsedText()` is empty while the label's mesh is stale. (SideScreenWalker.cs:147-148; commit 5b0c73c)
- Quirk: entry MultiToggle states are 0 can deposit, 1 selected, 2 cannot deposit, 3 selected and cannot deposit. (ReceptacleSideScreen.SetToggleState; legacy/OniAccess/Widgets/WidgetOps.cs:221-232)
- Subtitle, description, the request button (deposit, cancel, remove, cancel removal) and the occupant's name come through as plain lines and a button. (SideScreenWalker.cs:342-396)
- Planter extent: with an empty plot, no pending delivery and a seed chosen, "extends {n} up, {n} left, {n} right, clear" or "..., blocked", before the request button; directions flip for a ceiling plot; blocked is read live from the plot. (SideScreenOverrides.cs:2657-2747; commits c943762, ada1031, f34d930; changes.md "Farm tiles now announce plant extent")
- Quirk: the extent uses the seed's preview footprint, not the plant's, and adds one for the preview's offset from the plot. (commits ada1031, f34d930)
- Planter entry names are plant names; "(Original)" is stripped from plant and seed names once mutations exist. (PlanterSideScreen.GetEntityName; legacy/OniAccess/Speech/TextFilter.cs:58-91, 129-131; changes.md "Plant and seed names no longer say (Original)")
- Planter mutation options are read by the generic walker as "{name (count)}, selected|disabled|off". (SideScreenWalker.cs:254-282; WidgetOps.cs:221-232)
- Incubator continuous: "{game's CONTINUOUS}, on|off", read from the incubator's `autoReplaceEntity`, because the toggle's state 0 means on. (SideScreenOverrides.cs:1906-1938; commit 30e7ea8)
- The I key speaks the chosen seed or egg ("selected {name}"); an empty receptacle is left to the game's status item. Not S2's code. (BuildingSettings.cs:362-376)
- Changes: open a category by pressing its header toggle, not by `SetActive`. (rewrite-end-state.md "The rules"; SideScreenWalker.cs:496)
- Changes: a cannot-deposit entry is still listed and says why when the game gives a reason (wrong plot orientation, none available). Today only "0 available" is heard. (rewrite-end-state.md "The interface", disabled controls)

## Lure, dispenser and suit dock

- Lure: one item per bait, "selected, {element}" or "{element}", from the lure's active bait; Enter chooses it, and Enter on the chosen bait clears it. (SideScreenOverrides.cs:2146-2194; commit c934ee8; LureSideScreen.SelectToggle)
- Dispenser: the dispense button (its label switches to cancel while a dispense is ordered), then the items as lines, "selected, {name}" for the chosen one. The item rows cannot be pressed in the game either. (SideScreenOverrides.cs:1848-1904; commit 0851a1e; DispenserSideScreen.Refresh)
- Suit dock: the generic walker reads the visible panel's status line and its buttons, with their tooltips and ", unavailable" when disabled. (SideScreenWalker.cs:342-396; WidgetOps.cs:16-21)

## Fabricator recipe list (ComplexFabricatorSideScreen)

- Reading order: "Current order: ...", "Next order: ...", then either the game's no-recipes message alone or the subtitle with its discovery count, then one item per recipe. (SideScreenOverrides.cs:475-553; commit 0851a1e)
- Recipe: "{name}, continuous|not queued|{n} queued[, unavailable]". (SideScreenOverrides.cs:582-622)
- "unavailable" when research is required, otherwise when no variant has its ingredients; never said twice. (SideScreenOverrides.cs:611-618; commit 09fe370)
- Enter opens the recipe queue for that recipe. (ComplexFabricatorSideScreen.ToggleClicked)
- Changes: unavailability comes from the game's `HasAllRecipeRequirements`, not the label colour; queue state from `GetRecipeCategoryQueueCount`, not the row's labels. (rewrite-must-not-lose.md "Recipe unavailability"; ComplexFabricatorSideScreen.RefreshIngredientAvailabilityVis, RefreshQueueCountDisplay)

## Recipe queue (SelectedRecipeQueueScreen)

- Opens when a recipe is pressed and speaks its first line at once, interrupting. (legacy/OniAccess/Handlers/Screens/RecipeQueueHandler.cs:203-215; legacy/OniAccess/Patches/SecondarySideScreenPatches.cs:23-34)
- Top level, in order: recipe information, one item per ingredient slot, queue count, continuous toggle, OK. (RecipeQueueHandler.cs:108-131; README "Recipe queue")
- Recipe information: name, description, duration, each product, radbolts produced, radbolts required, then "Research Required" and "Undiscovered ingredients" when they apply. (RecipeQueueHandler.cs:221-270)
- Duration is the time in this building after support building modifiers; when a modifier applies it adds the game's faster or slower word and the base time with each modifier's source and percentage. (RecipeQueueHandler.cs:507-537; commit f18df78 "Recipe durations include support building speed modifiers")
- Ingredient slot: "Ingredient #{n}, {chosen material}, {n} other options". (RecipeQueueHandler.cs:272-291; commit a82e53c; changes.md "Recipe screen ingredient slots now show how many other material options")
- Right or Enter on a slot opens its materials; with no discovered material it plays the low boundary sound and says "Undiscovered ingredients". (RecipeQueueHandler.cs:116-119, 157-171, 422-426)
- Material: "{name}: {amount needed}, Available: {amount in the world}, selected". Only discovered materials are listed, in the game's order; instant build lists all. (RecipeQueueHandler.cs:317-382)
- Enter on a material chooses it and returns to its slot, which is spoken. (RecipeQueueHandler.cs:145-151)
- Queue count: "Queue: {n}" or "Queue: Forever". Left and Right change it by 1, Shift by 5, Ctrl by 10, Ctrl+Shift by 25, through the game's increment and decrement buttons; a step that crosses into or out of Forever plays the boundary sound, otherwise the slider move sound. (RecipeQueueHandler.cs:293-305, 388-415)
- Quirk: the game's count wraps: below 0 is Forever, above 99 is Forever, Forever plus one is 0, Forever minus one is 99. (ComplexFabricator.IncrementRecipeQueueCount, DecrementRecipeQueueCountInternal)
- Continuous: "Forever, on|off"; Enter presses the game's Forever button. (RecipeQueueHandler.cs:307-315, 417-420; commit bc1015a; changes.md "continuous toggle")
- OK and Escape close the queue and return to the recipe list. (RecipeQueueHandler.cs:189-197, 428-435)
- Tab and Shift+Tab move to the next or previous recipe and replace the queue screen in place; with a single recipe they play the low boundary sound. (RecipeQueueHandler.cs:177-183, 453-467; commits 09fe370, 9313615)
- Type-ahead searches the current level only. (RecipeQueueHandler.cs:69)
- Help lists the drill keys, Left/Right "Adjust value by 1 or 1 percent" and Tab/Shift+Tab "Cycle recipe". (RecipeQueueHandler.cs:71-77)
- Quirk: labels are built from the recipe and fabricator, not the screen's text, because the screen's labels are not filled when it opens and the screen instance is reused. (RecipeQueueHandler.cs:20-23)
- Quirk: closing resets the recipe list's selected toggle, so the next Enter on the same recipe opens the queue instead of silently deselecting it. (RecipeQueueHandler.cs:469-477; commit 9313615)
- Changes: Tab presses the screen's previous and next recipe buttons, the count steps press the increment and decrement toggles as real clicks, and closing presses the recipe's toggle the way the game closes it, instead of calling `CycleRecipe`, invoking `onClick` and writing private fields. (rewrite-end-state.md "The rules")
- Gap: the README says the queue count uses the slider step sizes; the code uses 1, 5, 10 and 25. One of them is wrong. (README "Recipe queue"; RecipeQueueHandler.cs:395)

## Assignment (AssignableSideScreen)

- One item per row in the game's order: "{name}, assigned|unassigned|{game's Disabled}|{item they already own}". Rows include Public and, when the room is wrong, the room. Enter assigns, or unassigns the current owner. (SideScreenOverrides.cs:968-1047; AssignableSideScreen.Refresh, OnRowClicked)

## Equipment and amenities (OwnablesSidescreen, BionicSideScreen, OwnablesSecondSideScreen)

- Duplicant side screen: one item per category (Suits, Amenities); Right opens it; each slot "{slot}: {item}|Assign|Ineligible", plus ", locked" or ", assigned". Enter opens the slot picker. (SideScreenOverrides.cs:926-966, 1082-1099)
- Bionic slots: "locked", or "{booster}, {game's slot label}" when installed or assigned, or the slot label. Enter opens the slot picker. (SideScreenOverrides.cs:1049-1080)
- Slot picker opens speaking "{slot name}: {first item}". (legacy/OniAccess/Handlers/Screens/OwnablesSecondHandler.cs:165-183)
- Slot picker first item: "Clear", prefixed "selected" when the slot is empty; Enter presses it and unassigns. (OwnablesSecondHandler.cs:54-61, 104-107)
- Slot picker items: "selected, {item}, {description}, Assigned|Assigned to: {name}. {coordinates}", with "selected" for the slot's current item and coordinates relative to the Printing Pod. Enter assigns it, or unassigns it if it is already this slot's item. (OwnablesSecondHandler.cs:63-94, 108-114; commits 04a646a, 5954859; changes.md "assigned amenities list")
- Quirk: item data is read from the item, not the row labels, because the screen instance is reused and keeps stale row text. (commit 7094ca5)
- After Enter the list may shrink; focus is clamped to the last item. (OwnablesSecondHandler.cs:115-119)
- Escape closes the picker by clearing the parent screen's selected slot, so the parent row is no longer shown as open, and returns to the parent. (OwnablesSecondHandler.cs:126-159; commit a501d9c)
- Changes: items are pressed through their MultiToggle as real clicks, not by invoking `OnRowClicked`. (rewrite-end-state.md "The rules"; OwnablesSecondHandler.cs:106-113)
- Gap: the list follows the private `itemRows` list, reverse alphabetical, not the game's on-screen order (Clear, this slot's item, unassigned items A to Z, items assigned to others Z to A). (OwnablesSecondSideScreen.SortRows; OwnablesSecondHandler.cs:37-50)

## Access control (AccessControlSideScreen)

- A locked door speaks only "Door locked, access control disabled". (SideScreenOverrides.cs:722-729)
- Sections in order: standard duplicants, bionic duplicants (Bionic Booster Pack saves only), robots. (SideScreenOverrides.cs:735-749)
- Section: "{category}, passing from right to left allowed|blocked, passing from left to right allowed|blocked". Right opens it. (SideScreenOverrides.cs:838-855; commit cb92585; changes.md "passing from right to left")
- Inside a section: the two default toggles ("default, passing from right to left, allowed|blocked"), then each duplicant or robot. (SideScreenOverrides.cs:786-836)
- Entity: "{name}, Using default|Using custom"; Enter switches. When custom, two toggles follow: "passing from right to left, allowed|blocked" and "passing from left to right, ...". (SideScreenOverrides.cs:858-913)
- A rotated door says "passing from bottom to top" for left and "passing from top to bottom" for right. (SideScreenOverrides.cs:731-733, 773-784; commit 634ccbe)
- The robots section can be opened although the game keeps it closed until first clicked. (SideScreenOverrides.cs:816-823; commit 7cb7ec7; changes.md "set per-robot access")
- Changes: sections are opened by pressing their collapse toggle, not by `SetActive`. (rewrite-end-state.md "The rules")

## Errands (MinionTodoSideScreen)

- Read as the Errands tab, not a configuration side screen: K2's tab. Listed here only because the class falls in S2's family. (legacy/OniAccess/Handlers/Screens/Details/ErrandsSideTab.cs)

## Never shown (TagFilterScreen, RoleStationSideScreen)

- Dropped: nothing reads them, because the game never shows them; the side screen registration test still needs a section for each. (SideScreenOverrides.cs:272-273; RoleStationSideScreen.IsValidForTarget; rewrite-end-state.md "Details and side screens")

## Mod strings used

- `STRINGS.ONIACCESS.FABRICATOR`: `CONTINUOUS`, `NOT_QUEUED`, `QUEUED`, `UNAVAILABLE` (the last is also the shared ", unavailable").
- `STRINGS.ONIACCESS.RECIPE`: `QUEUE_COUNT`, `OTHER_OPTIONS`.
- `STRINGS.ONIACCESS.RECEPTACLE`: `ITEM_COUNT`, `EXTENT_CLEAR`, `EXTENT_BLOCKED`; with `STRINGS.ONIACCESS.BUILD_MENU.EXTENT_UP|DOWN|LEFT|RIGHT`.
- `STRINGS.ONIACCESS.ACCESS_CONTROL`: `ALLOWED`, `BLOCKED`, `LOCKED`, `PASS_LEFT|RIGHT|UP|DOWN`, `DEFAULT_PASS_LEFT|RIGHT|UP|DOWN`.
- `STRINGS.ONIACCESS.SIDESCREENS.STORING`.
- `STRINGS.ONIACCESS.STATES`: `SELECTED`, `ON`, `OFF`, `MIXED`, `DISABLED`, `AVAILABLE`, `LOCKED`, `ASSIGNED`, `UNASSIGNED`.
- `STRINGS.ONIACCESS.HELP`: `ADJUST_VALUE`, `CYCLE_RECIPE`.
