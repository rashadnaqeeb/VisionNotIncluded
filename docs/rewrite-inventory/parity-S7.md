# Parity: S7 Space and cosmetics

S7 owns the base game starmap (`StarmapScreen`), the Spaced Out cluster map (`ClusterMapScreen`) with its hex cursor, hex scanner and pathfinder, and the cosmetic screens: the Supply Closet hub (`LockerMenuScreen`), the blueprint gallery (`KleiInventoryScreen`) and its barter dialog, the wardrobe (`OutfitBrowserScreen`), the outfit designer, the Duplicants browser (`MinionBrowserScreen`), the overjoyed response designer, item drops (`KleiItemDropScreen`) and the Hijacked Headquarters printerceptor (`PrinterceptorScreen`). Paths below are under `legacy/OniAccess/` unless they start with `legacy/`.

## Cluster map: opening and leaving

- The handler starts when `ClusterMapScreen.OnShow(true)` fires and ends on `OnShow(false)`. (legacy/OniAccess/Patches/ScreenLifecyclePatches.cs:425-430; legacy/OniAccess/Handlers/ContextDetector.cs:337-341)
- On first open in normal mode it speaks "Starmap" (interrupt), then queues the readout of the cursor hex. (legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterMapHandler.cs:100-117; legacy/OniAccess/Handlers/BaseScreenHandler.cs:73-75)
- On first open in destination-select mode it speaks "select destination" (interrupt) instead of "Starmap", then queues the hex readout. (ClusterMapHandler.cs:105-108)
- The cursor starts on the active world's location through `ClusterManager.Instance.activeWorld.GetMyWorldLocation()`, which covers asteroids, rocket interiors and rocket modules; on an exception it logs a warning and falls back to hex 0,0. (ClusterMapHandler.cs:504-515)
- When the map regains focus after a details screen or the entity picker closes, it speaks "Starmap" and the current hex, and keeps the cursor where it was. The cursor resets only when the map itself is closed and reopened. (ClusterMapHandler.cs:100-121; legacy/OniAccess/Handlers/HandlerStack.cs:11-12; changes.md "Fix: cluster map cursor no longer resets to the active world when returning from a details screen or entity picker")
- Escape in normal mode is left to the game, which closes the map. (ClusterMapHandler.cs:333-336)
- While the map is open every game key except Escape, the mouse buttons and zoom is swallowed, so the game's management hotkeys, including the one that toggles the starmap, do nothing. Several hex keys share physical keys with default game bindings (the Database, Skills, Priorities and Schedule screens, Rotate, the Wrangle tool). (legacy/OniAccess/Input/ModInputRouter.cs:91-93, 174-179; docs/hotkey-reference.md "Cluster Map")
- Opening the map from a notification focuses the game's camera on the entity (`SetTargetFocusPosition`), but the mod's cursor still starts on the active world. (legacy/OniAccess/Handlers/Notifications/NotificationActivator.cs:88-93; ClusterMapHandler.cs:103)

## Cluster map: hex cursor movement

- U, O, J, L, N and Period move northwest, northeast, west, east, southwest and southeast. Each fires only with no modifier held. (ClusterMapHandler.cs:129-158; README "Cluster map (Spaced Out DLC)")
- Left and Right always move west and east. Up and Down alternate diagonals by the column parity of the axial q coordinate: on even q Up is northeast and Down southeast, on odd q Up is northwest and Down southwest, so repeated Up zigzags north and Down retraces the same hexes. (legacy/OniAccess/Handlers/Screens/ClusterMap/HexCursor.cs:26-40; ClusterMapHandler.cs:161-184)
- A move onto a cell that `ClusterGrid.IsValidCell` rejects plays the game's "Negative" sound and does not move or speak. (HexCursor.cs:11-14; ClusterMapHandler.cs:344-352)
- A successful move speaks the new hex readout (interrupt). (ClusterMapHandler.cs:346-348)
- H (no modifier) jumps the cursor back to the active world's location and speaks the hex. (ClusterMapHandler.cs:187-193; changes.md "Cluster map: H key jumps cursor to the active world's hex location")

## Cluster map: hex readout

- Hidden hex: "unexplored". (legacy/OniAccess/Handlers/Screens/ClusterMap/HexAnnouncer.cs:13-17; changes.md "hidden and peeked hexes now announce \"unexplored\" or \"unseen\"")
- Peeked hex that holds a visible entity whose `IsVisibleInFOW` is Peeked: the game's `UI.CLUSTERMAP.TOOLTIP_PEEKED_HEX_WITH_OBJECT` ("UNKNOWN OBJECT DETECTED!"). Peeked hex with no such entity: "unseen". An invalid peeked cell reads "unexplored". (HexAnnouncer.cs:40-48, 109-119)
- Visible hex: the names of the visible entities, joined with ", ". An entity is skipped when `IsVisible` is false or when it has a `KSelectable` with `IsSelectable` false; this hides empty harvestable resource containers (`StarmapHexCellInventory`). (HexAnnouncer.cs:50-64; commit 470ba9d; changes.md "Starmap no longer announces, selects, or scans empty harvestable resource containers on hex cells")
- A visible hex with nothing left after filtering reads the game's `UI.CLUSTERMAP.TOOLTIP_EMPTY_HEX` ("EMPTY SPACE"). (HexAnnouncer.cs:52-62)
- The readout is taken live from `ClusterGrid` on each call. (HexAnnouncer.cs:5-7)

## Cluster map: information keys

- I (no modifier) reads each listed entity's name followed by the names of its status items (`KSelectable.GetStatusItemGroup`), parts joined with ", " and entities with ". ". Hidden and peeked hexes read as in the normal readout. The README says this only gives more than the name on rockets and meteor showers. (HexAnnouncer.cs:28-38, 66-103; README "Cluster map (Spaced Out DLC)")
- K (no modifier) reads hex distance and compass direction from the start world's asteroid (`ClusterManager.GetStartWorld()`), not from the asteroid the map opened on. Format "{distance} {direction}", for example "5 northeast"; the same hex reads "here". (ClusterMapHandler.cs:458-462, 520-532; legacy/OniAccess/Handlers/Screens/ClusterMap/HexCoordinates.cs:22-30)
- Compass direction is one of eight, from the angle between the two hexes' world positions (`AxialUtil.AxialToWorld`), north at the top, each bucket 45 degrees wide. (HexCoordinates.cs:36-51)

## Cluster map: selecting

- Enter in normal mode: no visible selectable entity at the hex speaks "nothing to select". Exactly one plays "Select_empty" and selects it with `ClusterMapSelectTool.Instance.Select`, which opens its details screen. More than one opens the entity picker. (ClusterMapHandler.cs:358-393)
- The "Select_empty" sound is played by the mod because `ClusterMapSelectTool.Select` plays none, unlike `SelectTool.Select`. (ClusterMapHandler.cs:387; commit 53360bc)
- The entity picker speaks "select object", then the first entity's name. It plays "HUD_Click_Open" on open and "HUD_Click_Close" on close. Up and Down move, type-ahead works, Enter selects with `ClusterMapSelectTool`, Escape speaks "closed" and returns to the map. (legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterEntityPickerHandler.cs:26-70)
- Ctrl+Enter switches the active world to the asteroid at the cursor through `CameraController.Instance.ActiveWorldStarWipe`. A hex with no asteroid world plays "Negative". The world name is spoken by the world-switch patch, not by the map. (ClusterMapHandler.cs:196-199, 440-452; legacy/OniAccess/Patches/WorldPatches.cs:9-42; changes.md "Switching worlds now announces the destination world name, whether via the world list, number hotkeys, or starmap")

## Cluster map: destination mode

- The map is in destination mode when a rocket's or other selector's side screen calls `ClusterMapScreen.ShowInSelectDestinationMode`. (legacy/OniAccess/Patches/ScreenLifecyclePatches.cs:433-462)
- If the map was not open, the game opens it and sets `m_closeOnSelect`; the mod speaks "select destination". (ScreenLifecyclePatches.cs:445-449; game `ClusterMapScreen.ShowInSelectDestinationMode`)
- If the map was already open, the game fires no `OnShow` and leaves `m_closeOnSelect` false. The mod sets `m_closeOnSelect` to true itself, so the map closes after the pick and the player lands back on the side screen, and restarts its handler. (ScreenLifecyclePatches.cs:451-461; commit 8d66ed7)
- Entering destination mode also tells the details screen to keep its place when the player returns. (ScreenLifecyclePatches.cs:443)
- Enter in destination mode computes `ClusterGrid.GetPath` from the selector's own location to the cursor. No path, or no selector, speaks "no path". (ClusterMapHandler.cs:395-413)
- With a path, the mod repeats the game's `SelectHex` steps itself: mode FinishingSelectDestination, `selector.SetDestination(cursor)`, then `ManagementMenu.CloseAll()` if `m_closeOnSelect` else mode Default. It then speaks "destination set, {N} hexes". (ClusterMapHandler.cs:415-432)
- Changes: the pick goes through the game's own `ClusterMapScreen.SelectHex` (with `GetClusterMapHexAtLocation`), and when there is no path the game's reason is spoken, from `ClusterGrid.GetPath(..., out fail_reason)` as the game's hover status uses it (for example `TOOLTIP_INVALID_DESTINATION_NO_PATH`, `..._FOG_OF_WAR`, `..._REQUIRE_ASTEROID`). Today the line is the bare "no path". (rewrite-end-state.md "Screens"; game `ClusterMapScreen.UpdatePaths`)
- Escape in destination mode is consumed. If `m_closeOnSelect` is true the mod sets mode Default, triggers the selector's cancel event (hash 94158097) and calls `ManagementMenu.CloseAll()`, because the game's `TryHandleCancel` returns false in that case and left the mode stuck. Otherwise it calls `ClusterMapScreen.TryHandleCancel()`. Both speak "destination cancelled". (ClusterMapHandler.cs:299-332; commit 8d66ed7)

## Cluster map: pathfinder

- Space (no modifier) stores the cursor as the path start and speaks "start set". (ClusterMapHandler.cs:221-225, 468-473; README "Pathfinder")
- D (no modifier) without a start speaks "set start with space". (ClusterMapHandler.cs:475-480)
- D runs two breadth-first searches from start to cursor over `AxialI.DIRECTIONS`: one through visible cells only, one also through fog. Visible asteroids block a path except at the start and end. (legacy/OniAccess/Handlers/Screens/ClusterMap/HexPathfinder.cs:21-34, 66-95)
- Result lines: "path: {N}" when only the visible path exists or the fog path is not shorter; "path: {N}, {F} through fog" when only a fog path exists; "path: {N}, {F} through fog. Without scanner: {V}" when the fog path is shorter than the visible one; "no path" when neither exists. F counts the fogged hexes on one shortest fog path. (HexPathfinder.cs:39-64, 97-130; README "Pathfinder")
- The pathfinder is the mod's own and does not consult a rocket's `canNavigateFogOfWar`, range or the game's hidden-asteroid rule (`ClusterGrid.GetPath`'s `dodgeHiddenAsteroids`). (HexPathfinder.cs:66-95; game `ClusterGrid.cs:421`)

## Cluster map: scanner

- Same keys as the tile scanner: End rescans ("scanned", or "no results" when nothing is found), Ctrl+PageUp and Ctrl+PageDown cycle categories, PageUp and PageDown items, Alt+PageUp and Alt+PageDown instances, Home moves the cursor to the current entry and speaks the hex, Backspace returns to where Home was pressed (once), Shift+Home speaks "{distance direction}, {item name}" from the cursor, Shift+End toggles "auto-move on" and "auto-move off", Ctrl+F opens search. (ClusterMapHandler.cs:232-294; legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterScanNavigator.cs:34-48, 135-166; README "Scanner" under the cluster map)
- There is no subcategory level. Shift+PageUp and Shift+PageDown act as plain PageUp and PageDown. (ClusterMapHandler.cs:275-294)
- Categories in order: All, Asteroids, Rockets, Points of interest, Meteor showers, Unknown. Empty categories are left out. All holds every item from the others. (legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterMapTaxonomy.cs:12-19; legacy/OniAccess/Handlers/Screens/ClusterMap/ClusterScanSnapshot.cs:44-103)
- Entity layers map to categories: Asteroid to Asteroids, Craft and Payload to Rockets, POI and Debri to Points of interest, Meteor to Meteor showers; other layers are dropped. Debri is what makes non-empty harvestable resource containers findable. (ClusterScanNavigator.cs:227-243; commit 470ba9d; changes.md "Starmap scanner now finds non-empty harvestable resource containers under POIs")
- Hidden cells are skipped. A peeked cell holding a peeked entity becomes one "UNKNOWN OBJECT DETECTED!" entry under Unknown. Visible cells add each visible, selectable entity by name. (ClusterScanNavigator.cs:172-225)
- Items group entities by name. Instances are sorted by hex distance from where the scan ran; items by entity layer, then by nearest instance. (ClusterScanSnapshot.cs:51-111)
- Item line: "{name}, {distance direction}" for a single instance, "{name}, {distance direction}, {i} of {n}" for several. The "i of n" counts copies of the entity on the map. (ClusterScanNavigator.cs:276-292)
- Category change speaks the category name (interrupt), then queues the first item. Item and instance changes speak the item line. Wrapping in any of the three plays "HUD_Click". (ClusterScanNavigator.cs:83-133, 316-322)
- With auto-move on, cycling moves the cursor silently to the entry, and distances are measured from where the scan ran instead of from the cursor. (ClusterMapHandler.cs:282-293, 489-494; ClusterScanNavigator.cs:282-283)
- The first cycle key with no scan yet runs a scan and only speaks "scanned"; the scan is otherwise a snapshot until End or a search. (ClusterScanNavigator.cs:249-253)
- Search: Ctrl+F (Command+F on the Mac) opens the shared search prompt. Matches use the tile scanner's `ScannerSearch.NameMatcher` on entity names; results go into one category named "Search" with no All category. It speaks the query, then the first item. No match speaks "No match for {query}". (ClusterMapHandler.cs:233-238; ClusterScanNavigator.cs:50-81; changes.md "Cluster map scanner now supports Ctrl+F search to filter entities by name")
- A scan that throws logs an error and leaves the list empty. (ClusterScanNavigator.cs:221-223)
- Changes: the tile scanner becomes always current and loses its manual rescan key if timing allows. The end state does not say whether the cluster map scanner follows; its grid is small, so the same rule costs little. (rewrite-end-state.md "The scanner")

## Base game starmap

- The handler starts on `StarmapScreen.OnShow`. Three tabs: Rockets, Destinations, Destination details. Tab and Shift+Tab cycle with the usual tab sounds. (legacy/OniAccess/Handlers/Screens/StarmapScreenHandler.cs:16-31; ScreenLifecyclePatches.cs:418-423)
- On open, if the selected object has a `CommandModule` and `LaunchConditionManager`, its spacecraft becomes the active rocket and its current destination the selected destination. (StarmapScreenHandler.cs:86-108)
- If no destination was found that way, the telescope's current analysis target becomes the selected destination. (StarmapScreenHandler.cs:110-122; commit 887c361)
- With a selected destination and no active rocket, the screen opens on Destination details; otherwise on Rockets. The tab name is not spoken on open, only "Starmap" and the first item. (StarmapScreenHandler.cs:44-60)
- The Rockets tab's activation sets the active rocket to the rocket under the cursor, which after the reset is the first rocket, so a pre-selected rocket that is not first is replaced. (legacy/OniAccess/Handlers/Screens/Starmap/RocketsTab.cs:40-53)

### Rockets tab

- Tree: rockets, then detail categories, then lines. Type-ahead searches the rocket list from any depth. Empty list speaks "no rockets". (RocketsTab.cs:26-28, 40-52, 77-108)
- Enter on a rocket makes it the active rocket and drills in. Moving with Up and Down does not change the active rocket. (RocketsTab.cs:110-119)
- Rocket line when grounded: "{name}, {status}". In flight: "{name}, {status}, {boost prefix}{cycles} remaining, {percent} complete", where the boost prefix is the game's `BOOSTED_TIME_MODIFIER` while the control station buff runs and status is `StarmapScreen.GetTextForState` filtered for speech. (legacy/OniAccess/Handlers/Screens/Starmap/StarmapHelper.cs:77-104)
- Categories, each only when it has lines, with the game's list titles: Mission status ("Status: X", and in flight "Time Remaining: {cycles}, {percent} complete"); Launch checklist; Max range (total oxidizable fuel, engine efficiency, oxidizer efficiency, solid booster only when nonzero, total thrust, total range); Mass (dry, wet, total, in tonnes); Fuel (each fuel tank: "{module} ({element}): {mass}"); Oxidizer (each oxidizer above zero); Storage (each cargo bay: "{module}: {used} / {capacity}"); Passengers (count); Modules (names). (StarmapHelper.cs:115-267)
- Checklist lines are "ready: ", "warning: " or "not ready: " followed by the condition's tooltip, or its status message when the tooltip is empty, because the game's messages are identical across states and only a coloured dot differs. (StarmapHelper.cs:137-157; commit 346f02b)
- Space on the Rockets tab, at any depth, tries to launch the active rocket: "no rocket selected"; "rocket not grounded"; the game's `DESTINATIONSELECTION.NOTSELECTED` when it has no destination; else every failing launch condition as "{message}: {tooltip}" joined with ", "; else `LaunchConditionManager.Launch`, "HUD_Click" and "{name} launched". Warnings do not block, so a one-way-fuel launch goes ahead. (RocketsTab.cs:59-66; StarmapHelper.cs:437-470; commit 7f107d7)
- Changes: launch presses the game's `StarmapScreen.launchButton` (a `MultiToggle`) or the rocket row's "LaunchRocketButton", and "launched" is spoken only when the spacecraft's state has left Grounded. Today the pre-check reads only the RocketPrep and RocketStorage conditions, while `Launch` also requires `CheckAbleToFly` (RocketFlight conditions), so `Launch` can refuse silently after the mod has said "launched". (rewrite-end-state.md "Screens"; game `LaunchConditionManager.cs:89-112`, `StarmapScreen.cs:284-295, 694-704`)

### Destinations tab

- Tab name "Destinations", or "assigning to {rocket}" when the active rocket is grounded. Empty list speaks "no destinations". (legacy/OniAccess/Handlers/Screens/Starmap/DestinationsTab.cs:22-51; commit 7f107d7)
- Tree: distance tiers that have destinations, sorted, each labelled "{distance} km" (one-based distance times 10,000), then destinations. (DestinationsTab.cs:69-90; StarmapHelper.cs:30-54, 546-548)
- Destination label: its type name when analysis is complete; the game's `ANALYSIS_AMOUNT` with the percent when discovered; else the game's `UNKNOWN_DESTINATION`. (StarmapHelper.cs:56-67)
- Enter selects the destination. If the active rocket is grounded it is assigned with `SpacecraftManager.SetSpacecraftDestination` and "{destination} assigned to {rocket}" is spoken; otherwise the destination name. Then the Destination details tab opens with "HUD_Mouseover" and its name. (DestinationsTab.cs:92-114; StarmapScreenHandler.cs:66-72)

### Destination details tab

- Empty speaks "no destination selected". Type-ahead searches the section list. (legacy/OniAccess/Handlers/Screens/Starmap/DestinationDetailsTab.cs:29-47)
- Sections in order: a header named after the destination (or the unknown-destination name) holding the distance, the description when analysed, and the game's `LOCKEDIN` when the active rocket is in flight to it; Analysis (the game's `ANALYSIS_AMOUNT` percent or `ANALYSIS_COMPLETE`, plus "telescope analyzing" when it is the telescope's target); then only when analysed: Research ("complete: " or "incomplete: ", "rare " when a rare resource is discovered, "{description}, {points} points"), Mass (current, maximum, minimum, replenish rate), World composition, Resources, Artifacts ("{tier}: {drop percent}"). The last row is the analyse action. (StarmapHelper.cs:278-423; commit 22d9d0a)
- World composition lines are "{element}: {percent}", with the game's `COMPOSITION_SMALL_AMOUNT` at 1 percent or less, and elements with no name skipped. Undiscovered rare resources add the game's undiscovered line. (StarmapHelper.cs:357-384; commit 346f02b)
- With a grounded active rocket, composition and resource lines end in "(can carry)" or "(needs: {cargo bay name})", by matching cargo bay type (gas, liquid, solid, entities). (StarmapHelper.cs:373-392, 476-540)
- The analyse row reads the game's `ANALYSIS_COMPLETE`, `SUSPEND_DESTINATION_ANALYSIS` or `ANALYZE_DESTINATION` ("ANALYSIS COMPLETE", "PAUSE ANALYSIS", "ANALYZE OBJECT"). Enter on it, or on any line inside a section (Enter on a section itself drills in), toggles analysis: complete speaks the game's `ANALYSIS_COMPLETE`; current target speaks "analysis suspended"; else "analysis started". Both changes play "HUD_Click". (DestinationDetailsTab.cs:69-125; StarmapHelper.cs:425-431)
- Changes: analysis presses the game's `StarmapScreen.analyzeButton` instead of calling `SetStarmapAnalysisDestinationID`; destination choice may still call the game directly, as the end state allows. (rewrite-end-state.md "Screens" and "Where calling the game directly is allowed")
- The game's `StarmapScreen.SelectDestination` assigns the destination whenever a launch condition manager is current; the mod assigns only to a grounded active rocket. (DestinationsTab.cs:99-104; game `StarmapScreen.cs:946-958`)

## Supply Closet hub

- The handler starts on `LockerMenuScreen.Show(true)`, because `OnActivate` calls `Show(false)` during prefab init. (legacy/OniAccess/Handlers/Screens/LockerMenuHandler.cs:13-16; ScreenLifecyclePatches.cs:113-118)
- Speaks "Supply closet". Buttons: Inventory, Duplicants, Wardrobe, Claim blueprints (each only when active), labelled from their `LocText` with the game's button names as fallback, and the close button. The tooltip line for each is the game's `LOCKER_MENU` description. (LockerMenuHandler.cs:22-86)
- Claim blueprints reads "{label}, No items to claim" when the toggle is in its empty state, and its description switches between the game's claim and claim-none texts. (LockerMenuHandler.cs:53-70)
- On open, "Not connected to server" is queued when the game's no-connection icon is showing. (LockerMenuHandler.cs:108-122)
- While a sub-screen (the `LockerNavigator`) is open, the hub takes no keys. (LockerMenuHandler.cs:124-140)
- The cosmetic DLC logo buttons on the hub (store links) are not exposed. (game `LockerMenuScreen.CreateDLCLogos`)

## Blueprint gallery (inventory)

- `KleiInventoryScreen` is shown first through `OnShow`, but re-opens come through `LockerNavigator` calling `SetActive`, so the mod also starts on `OnCmpEnable` (when the screen is already active) and stops on `OnCmpDisable`. (ScreenLifecyclePatches.cs:127-158; commit e879f80)
- On open it deactivates the game's search field so it does not capture keys, calls `InventoryOrganization.Initialize()`, speaks "Inventory" and the first item. (legacy/OniAccess/Handlers/Screens/Inventory/InventoryScreenHandler.cs:37-58)
- Gallery tab tree: categories in the order tops, bottoms, gloves, shoes, atmo suits, jet suits, buildings, wallpapers, artwork, overjoyed responses, named by `InventoryOrganization`; subcategories; blueprints. Categories and subcategories with nothing passing the filter are hidden. Type-ahead matches blueprint names. (legacy/OniAccess/Handlers/Screens/Inventory/GalleryTab.cs:106-146; legacy/OniAccess/Handlers/Screens/Inventory/InventoryHelper.cs:17-20)
- Blueprint line: "{name}, {rarity}, owned {n}" or "{name}, {rarity}, unowned"; blueprints not ownable on the server read "{name}, {rarity}". (InventoryHelper.cs:93-107)
- Ctrl+F (Command+F on the Mac) enters filter mode: Up and Down choose between "Ownership: all / owned only / doubles only" and "Collection: all / {DLC title}", Left and Right cycle the value with "HUD_Click", Escape leaves filter mode and keeps the cursor inside the shrunken tree. The DLC list is the active DLCs. (GalleryTab.cs:66-246; InventoryHelper.cs:122-182)
- Changes: the gallery and its filters are the mod's own tree over `InventoryOrganization`; the rewrite reads and sets the game screen's own filter and selection state where it has one. (rewrite-end-state.md "The rules")
- Enter on a blueprint plays "HUD_Click_Open" and opens the Details tab. Tab or Escape from Details returns to the gallery on the same blueprint. Escape in the gallery closes the screen through `LockerNavigator.PopScreen()`, keeping the game's navigation history. (GalleryTab.cs:148-151; InventoryScreenHandler.cs:64-119)
- Details tab lines: name; description unless it is the placeholder "n/a"; the DLC title, or the rarity; the game's "facade for" text when present; "owned {n}" when ownable; "Filaments: {n}" when online; the buy line; the sell line. The lines are built when the blueprint is opened, not at speech time. (legacy/OniAccess/Handlers/Screens/Inventory/DetailTab.cs:57-113)
- Buy line: "Not connected to server", "not for sale", "not yet available" (price zero on a rarity other than universal, universal-locked, loyalty or unknown), "already owned", "too expensive, {price} filaments", or "Buy for {price} filaments". Sell line: offline, "not for sale", "Sell, none owned", or "Sell for {price} filaments". (InventoryHelper.cs:188-241)
- Enter on an available buy or sell line instantiates the game's barter confirmation prefab under the `LockerNavigator` and calls `Present`, with "HUD_Click_Open". (DetailTab.cs:134-167)
- Changes: barter presses the game's `barterBuyButton` and `barterSellButton` after the gallery's selection is set, so the game's own refusal tooltips (`TOOLTIP_UNBUYABLE`, `TOOLTIP_BUY_CANT_AFFORD` and the rest) replace the mod's re-derived lines. (rewrite-end-state.md "Screens"; game `KleiInventoryScreen.RefreshBarterPanel`)

## Barter confirmation

- Starts on `BarterConfirmationScreen.OnActivate`, since the dialog is instantiated rather than pushed. (ScreenLifecyclePatches.cs:160-168)
- On open it speaks the header, item name, transaction description and cost label, joined with ", ". (legacy/OniAccess/Handlers/Screens/Inventory/BarterConfirmationHandler.cs:28-48)
- Enter (or keypad Enter) clicks the confirm button and speaks "Processing". Escape clicks the cancel button. (BarterConfirmationHandler.cs:50-89)
- When the game shows its result panel the mod speaks "Transaction complete" or "Transaction failed". (BarterConfirmationHandler.cs:94-102; ScreenLifecyclePatches.cs:170-180)

## Wardrobe (outfit browser)

- `OutfitBrowserScreen`, `MinionBrowserScreen`, `OutfitDesignerScreen` and `JoyResponseDesignerScreen` are `KMonoBehaviour`s inside the `LockerNavigator`, not `KScreen`s. The mod starts them on `OnCmpEnable` once `Config.isValid`, ignores the disable-enable pair that `Configure` causes on re-open, and stops them on `OnCmpDisable`. (ScreenLifecyclePatches.cs:466-558)
- On open it deactivates the game's search field, speaks "Wardrobe", and if the browser was opened for one outfit type, starts on that type. (legacy/OniAccess/Handlers/Screens/Outfits/OutfitBrowserHandler.cs:43-71)
- Outfits tab is a list: first a type row "Type: Clothing / Atmo Suit / Jet Suit" that Left and Right cycle (with "HUD_Click"); then, when picking for a duplicant, the game's none-outfit name; then the templates of that type in the game's order; last the game's `BUTTON_ADD_OUTFIT` ("New Outfit"). (legacy/OniAccess/Handlers/Screens/Outfits/OutfitGalleryTab.cs:96-171; legacy/OniAccess/Handlers/Screens/Outfits/OutfitHelper.cs:36-40, 123-129; changes.md "Wardrobe type filter now says \"Type: Clothing\"")
- Outfit line: its name, plus "contains unowned items" when `DoesContainLockedItems`. (OutfitHelper.cs:135-140)
- Enter on an outfit sets the game browser's `state.SelectedOutfitOpt` and opens Details. Enter on the none row clears it and opens Details for "none". Enter on "New outfit" invokes the game's add-outfit toggle, falling back to opening the designer with a new template config. (OutfitGalleryTab.cs:133-160; OutfitBrowserHandler.cs:115-184; changes.md "wardrobe now includes a \"None\" option")
- Details lines: outfit name; one "{slot}: {item}, {description}" line per slot of the outfit type, with the game's default item name for an empty slot; then Pick (only when picking for a duplicant), Edit, Rename (only when `CanWriteName`), Delete (only when `CanDelete`). Button labels come from the live buttons, with the game's rename and delete tooltip strings as fallback because those buttons are icon-only. (legacy/OniAccess/Handlers/Screens/Outfits/OutfitDetailTab.cs:80-122, 179-187; OutfitHelper.cs:170-201; commits b51d3a6, 8aad51c; changes.md "empty slots now say the default item name")
- Details for "none": the none-outfit name and Pick. (OutfitDetailTab.cs:83-91)
- Enter on a button clicks the game's button with "HUD_Click". (OutfitDetailTab.cs:143-177)
- Changes: buttons that are not interactable are dropped today; the end state lists them and speaks the game's reason. (OutfitDetailTab.cs:181; rewrite-end-state.md "Menus")
- Tab or Escape from Details returns to the list on the same outfit, or clamps when it was deleted. Escape in the list pops the `LockerNavigator` only when it is active, because `PopScreen` with an empty history throws. (OutfitBrowserHandler.cs:77-105, 147-153; OutfitGalleryTab.cs:76-90)

## Outfit designer

- Speaks "Outfit designer" and the first row. Tree: one row per slot of the outfit type, "{slot}: {current item or default name}"; then the primary and secondary buttons when active ("Apply to {duplicant}" and "Apply to template" when editing a duplicant, else "Save" and "Copy", from the game's strings). (legacy/OniAccess/Handlers/Screens/Outfits/OutfitDesignerHandler.cs:51-79, 104-112, 156-172, 215-224)
- Inside a slot: the default item name (clears the slot), then every clothing item of that slot and outfit type except `visonly_` ids. Item line: "{name}, {rarity}", "unowned" when ownable and not owned, the description unless "n/a", and "selected" on the current one. (OutfitDesignerHandler.cs:81-120; OutfitHelper.cs:211-251)
- Type-ahead searches clothing items by name, grouped by slot, and skips the default and button rows. (OutfitDesignerHandler.cs:29-45)
- Enter on an item calls `SelectCategory` and `SelectPermit`; on the default row it sets the slot to none in `outfitState` and calls `SelectPermit(null)`. Both play "HUD_Click" and re-read the row. (OutfitDesignerHandler.cs:122-135)
- Enter on a disabled Save or Copy plays "Negative" and speaks the button's tooltip (locked items, read-only outfit), or "unavailable". (OutfitDesignerHandler.cs:174-197; commit 3830d30)
- Escape pops the `LockerNavigator`; the game's `preventScreenPop` handles unsaved changes. (OutfitDesignerHandler.cs:141-150; game `LockerNavigator.PopScreen`)

## Duplicants browser

- Speaks "Duplicants". List tab, named by the game's `MINION_BROWSER_SCREEN.CATEGORY_HEADER`, lists `Config.items`. (legacy/OniAccess/Handlers/Screens/Outfits/MinionBrowserHandler.cs:41-49; legacy/OniAccess/Handlers/Screens/Outfits/MinionDupeListTab.cs:21, 73-80)
- Duplicant line: name, "{name} ({personality})" when renamed, then the mod's appearance description (looked up by key `STRINGS.ONIACCESS.DUPE_DESCRIPTIONS.<personality name>`), then the game's personality description. (MinionDupeListTab.cs:100-123; commits c977fe8, 1f8f5e1; changes.md "Duplicant physical appearance descriptions now appear in ... supply closet duplicant list")
- Enter opens Details and calls the game's `SelectMinion` so the preview follows. (MinionDupeListTab.cs:90-94; legacy/OniAccess/Handlers/Screens/Outfits/MinionDetailTab.cs:60-77)
- Details lines: a type row "Type: Clothing / Overjoyed Response / Atmo Suit / Jet Suit" (role dropdown); the outfit name and description from the game's `OutfitDescriptionPanel` (not for overjoyed response); the slot lines (for overjoyed response, one line with the balloon artist facade or the default); the edit button (always listed); the change-outfit button (not for overjoyed response, only when active). (MinionDetailTab.cs:91-127, 187-241; OutfitHelper.cs:94-113)
- Left and Right on the type row call the game's `Cycler.GoTo` first and change the mod's state only if that worked; the order of types must match the game's enum because the cycler indexes by it. (MinionDetailTab.cs:162-181; OutfitHelper.cs:44-52)
- Enter on a disabled button plays "Negative" and speaks its tooltip. (MinionDetailTab.cs:243-267)
- Tab or Escape from Details returns to the list on the same duplicant; Escape in the list pops the `LockerNavigator`. (MinionBrowserHandler.cs:55-110)

## Overjoyed response designer

- Speaks "Overjoyed response designer", lands on the config's initially selected item, and lists the balloon artist facades then the Apply button. (legacy/OniAccess/Handlers/Screens/Outfits/JoyResponseDesignerHandler.cs:43-122)
- Facade line: name, rarity, "unowned" when ownable and not owned, description unless "n/a", "selected" on the selected one. (JoyResponseDesignerHandler.cs:79-113; commit 981e020)
- Enter on a facade calls `SelectGalleryItem` with "HUD_Click" and re-reads it. Enter on a disabled Apply speaks its tooltip; otherwise it clicks. Escape pops the `LockerNavigator`. (JoyResponseDesignerHandler.cs:134-180)

## Item drops (claim blueprints)

- Starts on `KleiItemDropScreen.Show(true)`. `PresentItem` and `PresentNoItemAvailablePrompt` fire inside `Show` before the handler exists, so the patches park the first item, or the no-item flag, in static fields that the handler reads on start. (legacy/OniAccess/Handlers/Screens/KleiItemDropHandler.cs:16-24, 46-96; ScreenLifecyclePatches.cs:182-222)
- On start with an item it speaks the unopened item count label; with none, the game's user message. (KleiItemDropHandler.cs:69-93)
- Buttons: Accept while waiting or when no item is left, the acknowledge button (game's OK fallback) after a reveal, and the close button only when it has a text label. The list is rebuilt every frame while the reveal animation runs. (KleiItemDropHandler.cs:98-148)
- When the server confirms a reveal the mod speaks at once, without waiting for the animation: "{rarity}, {category}, {name}, {description}". Mystery boxes use the loyalty rarity and the box's name and description. Building blueprints name the building, artwork the art piece's building, balloon artist facades "{overjoyed response}: {balloon artist}". A failed reveal speaks the game's error label. (KleiItemDropHandler.cs:166-248; commit 180ddc9; changes.md "Supply Closet item reveals now announce immediately when the server confirms")
- Running out of items speaks the game's user message. (KleiItemDropHandler.cs:189-197)

## Printerceptor (Hijacked Headquarters)

- Starts on `PrinterceptorScreen.Show(true)`, since `OnActivate` calls `Show(false)` during init. Speaks "Choose blueprint". (legacy/OniAccess/Handlers/Screens/PrinterceptorScreenHandler.cs:11-44; ScreenLifecyclePatches.cs:285-295; changes.md "Add Hijacked Headquarters \"Choose Blueprint\" catalog screen")
- Catalog tab: two groups, the game's codex names for Critters and Plants. Critters are the base-morph eggs from `EggCrackerConfig.EggsBySpecies` plus the BeeBaby, named after the creature that hatches; plants are seeds (Seed and CropSeed tags) named after the plant they grow. Entries for the wrong DLC or deprecated content are skipped. Each group is sorted alphabetically. Type-ahead matches entries only. (legacy/OniAccess/Handlers/Screens/PrinterceptorCatalogTab.cs:37-41, 121-270)
- The catalog is built once per handler. (PrinterceptorCatalogTab.cs:62-66, 163-166)
- Enter on an entry, or Tab on an entry, opens Details for it. Tab or Escape from Details returns to the catalog on the same entry. (PrinterceptorScreenHandler.cs:50-100; PrinterceptorCatalogTab.cs:145-149; commit 4c10008)
- Details lines, rebuilt each time the tab opens: name; the prefab's `InfoDescription`; the game's "databanks cost" with the cost for the next print (scaling with `printCounts`); the game's "databanks available" with the headquarters' storage; then "{Print}. {tooltip}" using the game's print tooltip, or its disabled tooltip when the wallet is short. (legacy/OniAccess/Handlers/Screens/PrinterceptorDetailsTab.cs:150-237)
- Enter on Print with too few databanks plays "Negative" and speaks the disabled tooltip. Otherwise it sets the screen's `selectedEntityTag` directly and clicks the game's print button. (PrinterceptorDetailsTab.cs:107-144; commit 9605e6d)
- Changes: the rewrite reads the game's own `optionButtons` and presses the entry's `MultiToggle`, which runs `SelectEntity` and so also sets the print button's interactable state. Today the tag is set without `SelectEntity`, so the print button keeps the interactable state of the previous selection and `KButton.SignalClick` drops the click silently when that one was unaffordable. (rewrite-end-state.md "The rules"; game `PrinterceptorScreen.cs:175-252`, `KButton.cs:93-105`)

## Help, sounds and shared lines

- Each tabbed screen's help lists the active tab's keys plus Tab and Shift+Tab. (legacy/OniAccess/Handlers/Screens/TabbedScreenHandler.cs:34-44; changes.md "Help screen now shows keys for the active tab ... (Codex, Research, Skills, Schedule, Starmap, Inventory, Outfits)")
- Tab switches play "HUD_Mouseover", or "HUD_Click" when the cycle wraps. Jumps between a list and its details tab play "HUD_Mouseover". (TabbedScreenHandler.cs:142-151)
- The cluster map's help names the hex keys, K, I, H, Enter, Ctrl+Enter, Space, D and the scanner keys. (ClusterMapHandler.cs:73-92)

## Mod strings used

- `STRINGS.ONIACCESS.STARMAP` (HANDLER_NAME is shared by the starmap and the cluster map), `CLUSTER_MAP` (with COMPASS, CATEGORIES, HELP), `SUPPLY_CLOSET`, `INVENTORY`, `WARDROBE`, `OUTFIT_DESIGNER`, `PRINTERCEPTOR`, and in `HANDLERS`: SUPPLY_CLOSET, INVENTORY, WARDROBE, OUTFIT_DESIGNER, DUPLICANT_BROWSER, ITEM_DROP, PRINTERCEPTOR, JOY_RESPONSE_DESIGNER. (legacy/OniAccess/OniAccessStrings.cs:49-87, 151-205, 2019-2022, 2262-2348)
- Borrowed from other areas: `SCANNER.*` (REFRESHED, EMPTY, HERE, ORIENT, INSTANCE_WITH_DISTANCE, INSTANCE_OF, AUTO_MOVE_ON and OFF, CATEGORIES.SEARCH, HELP.*), `SEARCH.NO_MATCH`, `TILE_CURSOR.UNEXPLORED` and `NOTHING_TO_SELECT`, `BUILD_MENU.START_SET`, `TOOLTIP.CLOSED`, `FABRICATOR.UNAVAILABLE`, `BUTTONS.ACCEPT`, `DUPE_DESCRIPTIONS.*`. (ClusterMapHandler.cs; ClusterScanNavigator.cs; OutfitDesignerHandler.cs:191; KleiItemDropHandler.cs:103)
- Defined in these areas and used nowhere: `INVENTORY.CONFIRM_BUY`, `INVENTORY.CONFIRM_SELL`, `INVENTORY.FACADE_FOR`, `WARDROBE.NO_OUTFITS`. (grep of legacy/OniAccess)
