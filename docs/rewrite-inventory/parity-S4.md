# Parity: S4 Front end

S4 owns the screens outside the colony map: main menu, the three colony setup screens, world generation, duplicant selection, the printing pod, save and load, mods, translations, videos, the welcome, story and event messages, and the crash dialog. The main menu and pause menu are also F1's proof screens; see `contradictions-s4.md` in the F2 scratchpad for the split.

Paths are under `legacy/OniAccess/`. "Game" paths are under `~/oni-rig/game-source/Assembly-CSharp/`.

## Shared behaviour of these screens

- Opening a screen speaks its name (interrupting), then queues the first item one frame later. (Handlers/BaseScreenHandler.cs:73; Handlers/Screens/BaseWidgetHandler.cs:119-166)
- A button's tooltip is spoken after its label, except where a screen suppresses it (listed per screen below). (Handlers/Screens/BaseWidgetHandler.cs:301-331)
- Up, Down, Home, End, Enter and type-ahead work as in every menu. (Handlers/BaseMenuHandler.cs:323-360)
- Tab and Shift+Tab cycle a screen's parts and wrap; the wrap plays the game's `HUD_Click` sound. (MainMenuHandler.cs:219-230; ColonySetupHandler.cs:143-168; MinionSelectHandler.cs:74-89; ImmigrantScreenHandler.cs:46-61)
- Switching part speaks the part's name, then queues its first item. (MainMenuHandler.cs:232-242; ColonySetupHandler.cs:220-227)
- Buttons are pressed with `PlayPointerDownSound` plus `SignalClick(Mouse0)`; MultiToggles get a pointer down and a pointer click. (Widgets/WidgetOps.cs:264-277)
- Changes: a disabled control is listed and says why. The old screens drop disabled buttons almost everywhere (main menu, pause menu, load screen, migration panel, event buttons, mods manage button). (rewrite-end-state.md "Menus")
- Changes: focus follows the item, not the index. The old screens reset to the first item after every rebuild, or restore by index or by label text. (ModsHandler.cs:160-180; SaveLoadHandler.cs:774-788; rewrite-end-state.md "The rules")

## Main menu (`MainMenu`)

- Three parts on Tab and Shift+Tab: Buttons, DLC, News. Help lists Tab/Shift+Tab as "Switch panel". (MainMenuHandler.cs:21-36)
- Buttons part: the Resume button first, when it exists, is active and is interactable, then the buttons the game built under `buttonParent`, in order. (MainMenuHandler.cs:58-100)
- The Resume button's label is its first child `LocText`; the fallback is the game's `RESUMEGAME`. The game writes the colony name and cycle into the button's second `LocText`, which the old code does not read. (MainMenuHandler.cs:64-65; game MainMenu.cs:595)
- DLC part: one entry per non-cosmetic DLC, "name, status". Name from `DlcManager.GetDlcTitleNoFormatting`. (MainMenuHandler.cs:151-162)
- DLC status words are mod strings: "Active" when subscribed, "Owned, not active" when owned, "Not owned" otherwise. The old comment says the game's owned-not-installed label is empty; in the current decompile it is "Not Installed", and `MainMenu.GetDLCStatusString` also has purchase and wishlist labels. (MainMenuHandler.cs:164-174; game STRINGS/UI.cs:3229; game MainMenu.cs:270)
- Enter on a DLC entry clicks its `multitoggle`: Spaced Out owned opens the activate or deactivate dialog, not owned opens the store; other packs open their store page. (MainMenuHandler.cs:256-271; game MainMenu.cs:237-250)
- DLC entries are paired with their live widgets: `logoDLC1` is Spaced Out, the rest are instantiated into `logoGroup` in `DLC_PACKS` order, then the sibling order is reversed when `reverseDlcLogoOrder` is set. A count mismatch logs a warning. (MainMenuHandler.cs:111-145; changes.md 1.6.2)
- News part: the three MOTD boxes (`boxA`, `boxB`, `boxC`) that are active, "header. body", header and body read with `GetParsedText`. Boxes load asynchronously; empty means "No news available". (MainMenuHandler.cs:180-213, 239-241)
- Enter on a news box clicks its `URLOpenFunction.triggerButton`, which opens the browser. (MainMenuHandler.cs:274-286)
- The update check's "Your mod is out of date" line is queued 3 seconds after the main menu is first reached. That trigger lives in the update code (X1), keyed on the main menu screen being active. (Updates/UpdateAnnouncer.cs:12-35)

## Pause menu (`PauseScreen`), F1 proof screen

- Opening queues the world coordinates, "Coordinates: {0}", from `CustomGameSettings.GetSettingsCoordinate`, not from the `worldSeed` label, which is stale before `OnSpawn`. (PauseMenuHandler.cs:24-35; commit 55af172)
- Buttons from `KButtonMenu.buttons` (`ButtonInfo.text` is a field) paired by index with `buttonObjects`; inactive or non-interactable buttons are skipped. (PauseMenuHandler.cs:37-71; commit 6575fc5)
- The coordinate copy button (`clipboard.button`) is inserted second, after Resume. Its label is the first line of the game's copy tooltip, "Copy Coordinates to clipboard". (PauseMenuHandler.cs:73-96; changes.md 1.6.3)
- `RefreshButtons` destroys the button objects, so references must be fresh. (PauseMenuHandler.cs:12-13)

## Colony setup: the three game screens

`ColonySetupHandler` serves `ModeSelectScreen`, `ClusterCategorySelectionScreen` and `ColonyDestinationSelectScreen`. (Handlers/ContextDetector.cs:166-175; ColonySetupHandler.cs:7-33)

- Changes: three screen classes, one per game screen. (rewrite-end-state.md "Screens")
- Screen name: "GAME MODE" (`MODESELECTSCREEN.HEADER`) on the first two, "CHOOSE A DESTINATION" (`COLONYDESTINATIONSCREEN.TITLE`) on the third. (ColonySetupHandler.cs:100-106)

### Game mode (`ModeSelectScreen`)

- Two entries, Survival and No Sweat, each "title, description" from `MODESELECTSCREEN.SURVIVAL_TITLE/_DESC` and `NOSWEAT_TITLE/_DESC`. (ColonySetupHandler.cs:307-333)
- Enter selects the mode. (ColonySetupHandler.cs:1117-1121)
- Changes: the old code invokes the MultiToggle's `onClick` delegate, with no pointer events and no click sound; the end state presses the toggle. (ColonySetupHandler.cs:1119)
- Tab does nothing here. (ColonySetupHandler.cs:144, 157)

### Cluster category (`ClusterCategorySelectionScreen`)

- Entries in this order when active: vanilla, classic, Spaced Out, event ("The Lab"), each "title, description". (ColonySetupHandler.cs:265-300)
- Titles come from `CLUSTERCATEGORYSELECTSCREEN.*_TITLE`, because the button's `LocText.text` holds prefab placeholders such as "_event". The description is the private `ButtonConfig.hoverDescriptionText`. (ColonySetupHandler.cs:278-292; commit 87a7ec3)
- Enter selects, which may move straight on to the next screen. Same `onClick` bypass as game mode. (ColonySetupHandler.cs:1117-1121)

### Destination (`ColonyDestinationSelectScreen`), main list

- Items in order: cluster selector, Shuffle, Coordinates field, Customize, Launch. No back button is listed. (ColonySetupHandler.cs:344-390)
- On open, the coordinate text field is deactivated so it does not swallow type-ahead keys. (ColonySetupHandler.cs:126-137; commit 2358814)
- The list is not built until the destination panel has its cluster keys, so Shuffle is never spoken before the cluster. (ColonySetupHandler.cs:344-351; commits 10155a1, e0d0fb5)
- Cluster selector line: "CHOOSE A DESTINATION: {name}, {difficulty}, {n} World Traits, {m} Planetoids. left and right to switch, enter for details". (ColonySetupHandler.cs:417-464; changes.md 1.0.1)
- Name is `Strings.Get(belt.properName)`, falling back to `startWorldName`. Difficulty is `survivalOptions[difficulty].first`. (ColonySetupHandler.cs:421-433)
- Trait count counts only descriptors whose text starts with `<color`. (ColonySetupHandler.cs:435-441)
- Planetoid count is `belt.worlds.Count`, the worlds besides the start world, and is left out when zero. (ColonySetupHandler.cs:443-455)
- The title prefix and the hint are spoken on arrival only; after Left or Right only the name and its details are spoken. (ColonySetupHandler.cs:91-95, 359-364)
- Left and Right on the selector move to the previous or next cluster, wrapping, with `HUD_Click` on the wrap. (ColonySetupHandler.cs:1344-1370)
- Choosing a cluster fires the panel's `OnAsteroidClicked`; the line is spoken one frame later, once traits have filled. (ColonySetupHandler.cs:1227-1241, 1321-1342)
- Changes: the old code invokes `DestinationSelectPanel.OnAsteroidClicked` through reflection. The panel has its own arrow MultiToggles (`leftArrowButton`, `rightArrowButton`), which clamp at the ends instead of wrapping. (ColonySetupHandler.cs:1237-1239; game DestinationSelectPanel.cs:129-139)
- The game rerolls the seed every time a cluster is picked (`OnAsteroidClicked` calls `ShuffleClicked`). (game ColonyDestinationSelectScreen.cs:435-439)
- The selector follows the game's `selectedIndex` whenever the list is built. (ColonySetupHandler.cs:396-411)
- Enter on the selector opens the info view (below). (ColonySetupHandler.cs:1123-1134)
- Enter on Shuffle clicks it, then one frame later speaks each world's traits: "world: trait, trait. world: No Traits", start world first. If no cluster resolves, the focused item is spoken instead. (ColonySetupHandler.cs:516-541, 1177-1188, 1332-1337; changes.md 1.6.3)
- Coordinates field: "Coordinates, {text}" (trailing colon of the game string trimmed). Enter starts editing, Enter confirms, Escape cancels. (ColonySetupHandler.cs:372-385; BaseWidgetHandler.cs:240-250)
- Enter on Customize opens the customize view on Settings. (ColonySetupHandler.cs:1155-1171)
- Changes: the old code calls `CustomizeClicked` and sets `selectedMenuTabIdx` to 4 with `RefreshMenuTabs` by reflection. The game has `customizeButton` and the `menuTabs` MultiToggles to press. (ColonySetupHandler.cs:1159-1165; game ColonyDestinationSelectScreen.cs:117, 145-153)
- Launch is a plain button press. (ColonySetupHandler.cs:388)
- Tab does nothing on the main list. (ColonySetupHandler.cs:153, 167)

### Destination info view

- Opened by Enter on the selector; speaks "Target Details" (`SELECTED_CLUSTER_TRAITS_HEADER`), then the first line. Escape returns to the main list and speaks its first item. (ColonySetupHandler.cs:1129, 1395-1403)
- First line: "Description: {start world description}". (ColonySetupHandler.cs:556-564)
- Then "Difficulty: {name}, {difficulty tooltip}". (ColonySetupHandler.cs:566-577)
- Cluster with planetoids: "Nearby Asteroids: a, b", "Distant Asteroids: c, d". Distant means the matching `WorldPlacement.locationType` is `Cluster`; anything else is nearby. (ColonySetupHandler.cs:579-618)
- Then for each world, start world first: its name, "Description: {text}", then one line per coloured trait, "trait, tooltip", or "No Traits, {description}" when it has none. (ColonySetupHandler.cs:620-654)
- Single-world cluster: "World Traits:", then each trait line; italic descriptors (starting `<i>`) are read as they are; "No Traits" when there are none. (ColonySetupHandler.cs:655-691)

### Customize view: Settings, Scramble DLCs, Story Traits

- Tab and Shift+Tab cycle Settings, Scramble DLCs (`MIXING_SETTINGS_HEADER`), Story Traits, wrapping with `HUD_Click`. Each switch speaks the part name and its first item. (ColonySetupHandler.cs:143-168, 194-227; commit dbc3439)
- The game's tab indices are 2 story traits, 3 mixing, 4 settings. (ColonySetupHandler.cs:175-192)
- Escape closes the view, resets the game tab to 1 and speaks the main list's first item. Without the reset the Shuffle and Coordinates items stay hidden. (ColonySetupHandler.cs:1382-1393; commit 9127f37)
- Settings: list rows "label, value"; toggle rows "label, enabled or disabled" (MultiToggle state 1 is enabled); the seed row "label, seed". (ColonySetupHandler.cs:698-784)
- A row with an empty label falls back to its config's `label`, then `id`, then "setting". (ColonySetupHandler.cs:713-725)
- Left and Right on a list row press `CycleRight` or `CycleLeft` if interactable, call `Refresh` at once, and speak "label, value, value tooltip". Nothing is spoken when the value did not change at an end. (ColonySetupHandler.cs:1248-1310; commits 29ce21c, f6ed774)
- Enter on a toggle row speaks "label, new state, state tooltip". The new state is the inverse of the old, because `ChangeState` runs on the next update. (ColonySetupHandler.cs:1190-1207)
- Changes: the old code calls `ToggleSetting` and `Refresh` directly; the row's `Toggle` MultiToggle runs the same `ToggleSetting` when pressed. (ColonySetupHandler.cs:1198; game CustomGameSettingToggleWidget.cs:28)
- Enter on the seed row presses its `RandomizeButton` and speaks the row. The seed text field itself is not editable from the mod. (ColonySetupHandler.cs:1209-1217)
- Scramble DLCs: built by walking `contentPanel` sections; each visible section's title is spoken as its own line, then its rows. (ColonySetupHandler.cs:878-946)
- A section title is read with `ForceMeshUpdate` then `GetParsedText`, then `.text` unless it starts with "_", then the string at the `LocText.key`. (ColonySetupHandler.cs:891-918; commits 6cbf052, f6ed774)
- Sections with collapsed content, or with no rows and an active "LabelNoOptions", are skipped. (ColonySetupHandler.cs:920-938)
- Rows whose `OverlayDisabled` child is active are skipped. (ColonySetupHandler.cs:958-959, 1000-1001)
- DLC rows (a "Checkbox" child): "name, enabled or disabled"; Enter speaks the inverse of the old state, for the same deferred `ChangeState`. (ColonySetupHandler.cs:955-995, 1144-1153)
- Cycler rows (a "Cycler" child): "name, value"; Left and Right press `Cycler/Arrow_Left` or `Arrow_Right`. (ColonySetupHandler.cs:997-1031, 1272-1286)
- Story Traits: the story shuffle button first when active (the game shows it only with more than 5 stories), then one row per story. (ColonySetupHandler.cs:791-793; game ColonyDestinationSelectScreen.cs:121)
- Story row: "name, present or not present, description". State is `CustomGameSettings.GetCurrentStoryTraitSetting(id).id == "Guaranteed"`. (ColonySetupHandler.cs:834-852)
- Story names come from `Db.Get().Stories` because the row label is empty when read. Rows are matched to stories by order: active children of `storyRowContainer`, in `Stories.resources` order. (ColonySetupHandler.cs:800-827; commit 12083f8)
- On pure vanilla the description is the `_SHORT` string. (ColonySetupHandler.cs:847-851)
- Enter on a story row clicks its checkbox (by invoking `onClick`) and speaks the row again. (ColonySetupHandler.cs:1136-1142)

## World generation (`WorldGenScreen`)

- Opening speaks "Generating world". (WorldGenHandler.cs:23)
- Every 2 seconds it reads `offlineWorldGen.currentPercent` (0 to 1); at each new 25 percent step it says "{n} percent". (WorldGenHandler.cs:18-72)
- At 1 it says "World generation complete". Completion is checked before the 25 percent step, so a jump straight to the end is still announced. (WorldGenHandler.cs:61-65; commit 5b9043f)
- Fallback: parse `percentText` when the field read fails. (WorldGenHandler.cs:91-106)
- Every key is swallowed while it runs; the game itself ignores Escape and right click here. (WorldGenHandler.cs:25-28; game WorldGenScreen.cs:60-71)
- Progress lines interrupt today. Changes: they are game-started lines and queue. (WorldGenHandler.cs:62, 68; rewrite-end-state.md "Speech, events, settings")

## Duplicant selection (`MinionSelectScreen`)

- Two levels. The top level lists: Colony name field, Shuffle name, "Select duplicants", Embark, Back. (MinionSelectHandler.cs:117-214)
- Colony name: "Colony name, {text}" from `BaseNaming.inputField`; Enter edits, Enter confirms, Escape cancels. (MinionSelectHandler.cs:119-141, 528-533)
- When the colony name is still empty on arrival (before `BaseNaming.OnSpawn` fills it), "Colony name" alone is spoken, then the name as soon as it appears. (MinionSelectHandler.cs:134-138, 786-796; commit 378ba2f)
- Shuffle name (`shuffleBaseNameButton`): click, then one frame later "Colony name, {new name}". (MinionSelectHandler.cs:143-152, 535-539, 589-604; commit 3f5b93b)
- Embark is `proceedButton` with its own label, fallback "EMBARK"; Back is `backButton`, fallback "Back". (MinionSelectHandler.cs:172-205)
- "Select duplicants" enters the duplicant level on slot 1, speaking "Slot 1, {first line}". (MinionSelectHandler.cs:160-170, 513-526)
- Duplicant level: Tab and Shift+Tab change slot and speak "Slot {n}, {first line}", wrapping with `HUD_Click`. Help lists "Switch duplicant slot". (MinionSelectHandler.cs:60, 74-98)
- Escape on the duplicant level returns to the top level and speaks its first item. (MinionSelectHandler.cs:762-779)
- Slot lines in order: the character lines (see "Character details"), with Rename and Shuffle name inserted after the name and species lines, then Interest filter, Species filter, Reroll. (MinionSelectHandler.cs:257-286, 293-325)
- Rename edits the name field of `characterNameTitle`, starting from the current name. (MinionSelectHandler.cs:542-560; commit 0de3871)
- Shuffle name presses `randomNameButton` even though the game keeps it hidden, then one frame later speaks the name line. (MinionSelectHandler.cs:312-321, 469-477, 562-567, 606-612)
- Interest filter: "Interest filter, {skill group}" or "Interest filter, Any" from `guaranteedAptitudeID`. Left and Right cycle Any, then each entry, wrapping. (MinionSelectHandler.cs:361-444)
- Species filter, Bionic Booster Pack only: "Species: Any", "Species: Standard Duplicant" or "Species: Bionic Duplicant" (the game's `MODELTITLE` plus the model name) from `permittedModels`; Left and Right cycle Any, Standard, Bionic, wrapping. (MinionSelectHandler.cs:668-752)
- After either filter changes, one frame later the filter line is spoken, then the new name and interests queue. Focus stays on the filter. (MinionSelectHandler.cs:654-662, 747-752; commit 378ba2f)
- Changes: both filters call the dropdown's private `onEntrySelectedAction` through reflection; the end state uses the dropdown helper on the game's `DropDown`. (MinionSelectHandler.cs:430-437, 733-739)
- Reroll (`reshuffleButton`, labelled "REROLL"), when interactable: click, then one frame later speak the name and queue the interests. Focus stays on Reroll. (MinionSelectHandler.cs:446-462, 569-587, 629-652)
- Tooltips are not spoken for the name buttons, interests, the species lines, "Select duplicants" (it picked up an unrelated tooltip), or any plain line on the duplicant level. (MinionSelectHandler.cs:484-503)
- The containers fill by coroutine; a slot is read only once its `stats` is set, with up to 10 retries. (MinionSelectHandler.cs:48-51, 233-239)

## Printing pod (`ImmigrantScreen`)

- Tab and Shift+Tab move between the 3 or 4 offers, duplicants and care packages mixed, wrapping with `HUD_Click`; each switch speaks the offer's first line. Help lists "Switch option". (ImmigrantScreenHandler.cs:33, 46-69)
- A duplicant offer reads the character lines (see "Character details"), then Print and Reject All. (ImmigrantScreenHandler.cs:147-173, 285-299)
- A care package reads, one line each: name, quantity, "Colony has: {amount}", description, effects (when not blank), then Print and Reject All. (ImmigrantScreenHandler.cs:179-279)
- Care package text comes from the container's private `GetSpawnableName`, `GetSpawnableQuantityOnly`, `GetCurrentQuantity(activeWorld.worldInventory)`, `GetSpawnableDescription` and `GetSpawnableEffects`, not from its labels. It is read once `carePackageInstanceData` is set. (ImmigrantScreenHandler.cs:182-268; commit 1325e7a)
- The game's "Available: {0}" is stripped to the amount and re-spoken as the mod's "Colony has: {0}". (ImmigrantScreenHandler.cs:216-244; commit d6a5b94)
- Print selects the offer and presses `proceedButton` one frame later. Changes: the old code calls `SelectDeliverable` directly; each container has its own `selectButton` toggle that does the same. (ImmigrantScreenHandler.cs:349-363, 446-459; game CharacterContainer.cs:174, 420-427; game CarePackageContainer.cs:72, 186-191)
- Reject All presses `rejectButton` and speaks "Reject All Printables?"; the dialog lists "Reject All" and "Cancel", labelled from game strings because their own labels read empty. (ImmigrantScreenHandler.cs:85-112, 365-380; commit d6a5b94)
- Cancel or Escape in the dialog presses `cancelRejectionBtn` and speaks the offer's first line. (ImmigrantScreenHandler.cs:394-410, 419-423)
- The dialog's open state is also synced every frame from `rejectConfirmationScreen.activeSelf`. (ImmigrantScreenHandler.cs:461-475)
- Escape outside the dialog presses `closeButton`, which closes without rejecting. (ImmigrantScreenHandler.cs:424-437)
- No tooltips on any line here. (ImmigrantScreenHandler.cs:305-319)

## Character details (both screens)

From `CharacterWidgetBuilder`, one line each, in this order:

- Name, from `characterNameTitle.titleText`. (Widgets/CharacterWidgetBuilder.cs:17-29)
- "Bionic Duplicant" (`DUPLICANTS.MODEL.BIONIC.NAME`) right after the name for a bionic duplicant. (Widgets/CharacterWidgetBuilder.cs:30-37)
- One line per interest: "Interest: {all active texts in the entry, comma separated}". (Widgets/CharacterWidgetBuilder.cs:46-75)
- One line per trait, skipping trait 0 as the game does: "Positive trait: name, tooltip" or "Negative trait: ..."; for bionic duplicants "Bionic upgrade: ..." or "Bionic bug: ...". Tooltip bullets become commas. (Widgets/CharacterWidgetBuilder.cs:81-122; commit d8744ba)
- One line per expectation label: "text, tooltip". (Widgets/CharacterWidgetBuilder.cs:127-158)
- One line per attribute group: "text, tooltip" with line breaks as commas. (Widgets/CharacterWidgetBuilder.cs:163-197)
- The mod's appearance description, "description: {text}", looked up at run time as `STRINGS.ONIACCESS.DUPE_DESCRIPTIONS.<personality name, dashes to underscores, upper case>`; skipped when there is no string. (Widgets/CharacterWidgetBuilder.cs:203-212; changes.md 1.3.0)
- The game's bio text (`description` label). (Widgets/CharacterWidgetBuilder.cs:214-220)

## Load screen (`LoadScreen`)

- Changes: redesigned; today every label is frozen when the list is built. (rewrite-end-state.md "Screens")
- Levels: migration panel, colony list, saves of one colony, one save's details. Enter goes down, Escape goes up one level; at the colony list Escape is left to the game, which closes the screen. (SaveLoadHandler.cs:23, 644-732)
- The migration panel comes first whenever it is active: its count and info texts, then whichever of Migrate, Continue, More Info, Open Saves are active and interactable, labelled by the game. (SaveLoadHandler.cs:45-55, 533-610; changes.md 1.6.1)
- After pressing a migration button: if the panel closed, speak "Save and load" and the first colony; otherwise rebuild and speak the first line. (SaveLoadHandler.cs:617-632)
- Colony list: Save info, Convert all to cloud, Convert all to local (each only when active and interactable, labelled from the button or the mod fallback), then the colonies, then Load More. (SaveLoadHandler.cs:77-142)
- Colony line: the entry's `HeaderTitle`, `SaveTitle`, `HeaderDate` and `LocationText`, comma separated. (SaveLoadHandler.cs:177-202)
- Enter on a colony clicks its "Button" reference and moves to its saves, at once or as soon as `colonyViewRoot` becomes active. (SaveLoadHandler.cs:654-669, 688-693)
- Save line: "newest" and "auto-save" first when those labels are active, then `SaveText`, then `DateText`. Only children of the view's "Content" whose name contains "Clone" are read. (SaveLoadHandler.cs:279-339, 464-499)
- Enter on a save clicks its row, which is what fills the detail panel, then lists the details. (SaveLoadHandler.cs:751-769; commit 7466b5e)
- Detail lines: Title, Date, InfoWorld, InfoCycles, InfoDupes, FileSize, Filename, then AutoInfo when active (the version warning), then the save's Load button, then Delete. (SaveLoadHandler.cs:382-456)
- Escape from details returns to the same save in the list; Escape from saves presses the view's Back button and speaks "Save and load" and the first colony. (SaveLoadHandler.cs:774-821)
- When the focused item's object is destroyed (after a delete), the list is rebuilt and the item now at that index is spoken. (SaveLoadHandler.cs:695-710)
- `HierarchyReferences` here store `RectTransform`s, so references are read untyped and the `LocText` taken from the object. (SaveLoadHandler.cs:204-222)
- Delete and overwrite confirmations are the confirm dialog (K1).
- The screen is activated quietly while the main menu spawns, to check for old saves; that activation is not an open and must not be announced. (Patches/ScreenLifecyclePatches.cs:41-74; changes.md 1.6.1)

## Save screen (`SaveScreen`)

- Lines: New save (`newSaveButton`), each existing save as "title, date" (an overwrite target), Close. (SaveScreenHandler.cs:23-73)
- Save clones are checked with `activeSelf`, not `activeInHierarchy`, and the list is retried while active clones are not yet readable. (SaveScreenHandler.cs:36, 70-72; commit 1bc9f55)
- New save opens the file name dialog and a save row opens an overwrite confirmation; both dialogs are K1's.

## Mods (`ModsScreen`)

- One line per mod: "title, enabled or disabled" from the entry's `Title` and `EnabledToggle` (state 1 is enabled). (ModsHandler.cs:27-65)
- After each mod, its Manage button when interactable, labelled by the game ("Browse" or "Subscription"), fallback "Manage". (ModsHandler.cs:67-84)
- Then Toggle all (label read live, it switches between enable all and disable all), Workshop, Close. (ModsHandler.cs:88-104)
- Enter on a mod clicks its toggle; the game then destroys and rebuilds every entry, and focus returns to the mod with the same title. (ModsHandler.cs:115-127, 160-180)
- Enter on Toggle all clicks it and keeps the index. (ModsHandler.cs:129-139)

## Translations (`LanguageOptionsScreen`)

- One line per language from the screen's private `buttons` list, preinstalled first, then Workshop packs. (TranslationHandler.cs:39-80)
- Label from the button's `Title`. Workshop buttons read "Title" (the prefab text), so the label falls back to the object name minus "_button", which is the mod title. (TranslationHandler.cs:52-66; commit f89efd9)
- The current language reads "selected, {language}". It is found from `Localization.GetSelectedLanguageType`: the language code plus "_button" for preinstalled, the saved language mod's title plus "_button" for Workshop. (TranslationHandler.cs:68-78, 96-114)
- Then Workshop, Uninstall, and the dismiss button ("Back"). (TranslationHandler.cs:82-85; game LanguageOptionsScreen.cs:66)

## Videos (`VideoScreen`)

- On the first frame it queues "Video playing". (VideoScreenHandler.cs:91-95)
- The video's audio is lowered to 0.3 once per opening, so descriptions are easier to hear. (VideoScreenHandler.cs:101-106; commit c96c2b2)
- Timed descriptions: every frame, each description whose time has passed in the current clip is queued, in order; the cursor resets when the clip changes. A looping clip's descriptions play once. (VideoScreenHandler.cs:107-119)
- Description table: Artifact, Artifact_loop, Digging, Geothermal, Insulation, LargeImpactorDefeatedVideo, LargeImpactorSpacePOIVideo, Leave, Leave_loop, Locomotion, Morale, Piping, Power, Spaced_Out_Intro, Stay, Stay_loop, geothermal_loop, aquatic_loop, with times in seconds. (VideoDescriptions.cs:7-148; changes.md 1.0.2)
- Clip lookup is case sensitive; `geothermal_loop` and `aquatic_loop` are lower case in the game's assets. (VideoDescriptions.cs:135-147; changes.md 1.6.0)
- While unskippable nothing is listed. When `closeButton` becomes active (a skippable video, or the victory loop), the list is built and its first line queued: the overlay text (victory message), then Close, then Proceed. (VideoScreenHandler.cs:54-89, 125-139)
- The first-launch intro video stays on top of the main menu until it ends or is skipped. (changes.md 1.7.3; commit fbfb066)
- Escape is the game's: it stops a skippable video or a slideshow. (game VideoScreen.cs:138-156)

## Welcome, story and event messages

- Welcome (`WattsonMessage`): "Welcome message", then the text, then the button. The text is the cluster layout's `welcomeMessage` (string key resolved), else the Spaced Out or base welcome body; the label itself reads a missing-string key. (WattsonMessageHandler.cs:15-68)
- Story message (`StoryMessageScreen`, victory sequence): "title. body" as one line, then the button (fallback "OK"). Read a frame late, up to 3 retries, because title and body are set after the screen shows. (StoryMessageHandler.cs:15-64)
- Event (`EventInfoScreen`, story trait discovery and completion, game events): the screen name is the event's header. One line "header. description. location. time" (location and time only when shown), then each active, interactable button under `buttonsGroup`. Read a frame late, up to 3 retries. (EventInfoHandler.cs:15-93; changes.md Pre-release)
- Disabled `ToolTip` components on these popups are not read; they hold unresolved missing-string text, which was spoken as "MISSING" after the text and buttons. The rule lives in the shared tooltip reader (K1). (Widgets/WidgetOps.cs `GetEnabledTooltip`; commit 5ae17fa; changes.md 1.0.4)

## Crash dialog (`ReportErrorDialog`)

- Not a `KScreen`; found from its `Start` and removed in `OnDestroy`. (Patches/ScreenLifecyclePatches.cs:393-416)
- On open: "Error, {CrashLabel text}". (ErrorScreenHandler.cs:35-37)
- Enter: when Continue is shown, continue and queue "continuing"; otherwise "cannot continue". Any other key repeats the crash label. (ErrorScreenHandler.cs:41-59)
- The game disables `KScreenManager` input while this dialog is up, so the old code reads keys straight from Unity. (ErrorScreenHandler.cs:14-16; game ReportErrorDialog.cs Start)
- Changes: Continue is pressed as a button, not by calling `OnSelect_CONTINUE`. (ErrorScreenHandler.cs:45)
- Not read today: the message field, the mod list in the disable-mods mode, Submit, More Info, Quit. (game ReportErrorDialog.cs:20-95)

## Finding these screens

- `MainMenu.Activate` runs before the mod's patches, so the old code looks for the main menu on its first frame. (Input/KeyPoller.cs:45-58)
- The main menu activates again under the first-launch intro video; one handler per screen instance keeps the video on top. (commit fbfb066)
- `MinionSelectScreen.OnSpawn` does not call the base `OnSpawn`, so `KScreen.Activate` never runs for it. (Patches/ScreenLifecyclePatches.cs:297-306; game MinionSelectScreen.cs:144-156)
- `PauseScreen`, `VideoScreen` and `ImmigrantScreen` hide themselves with `Show(false)` during set-up; their real opening and closing is `OnShow`. (Patches/ScreenLifecyclePatches.cs:224-236, 278-283)
- `PauseScreen` also hides with `SetActive(false)` while its save confirmation is up, which is not a close. (Handlers/HandlerStack.cs:244-246)

## Not covered by the old code

Listed so the rebuild can decide; none is a parity item.

- Destination screen: the back button, the cloud or local save buttons, the story traits summary label, and the Spaced Out cluster details button. (game ColonyDestinationSelectScreen.cs:24, 196-232, 414, 429-433)
- Settings seed and the coordinate are typed only through the Coordinates field; the seed row has a text field too. (game CustomGameSettingSeed.cs:16)
- Mods: the description tooltip and version label of each mod, and load order. (game ModsScreen.cs:200-253)
- Video slideshows. (game VideoScreen.cs:142)

## Mod strings used

Keys only; another agent maps the strings.

- `HANDLERS.MAIN_MENU`, `PAUSE_MENU`, `WORLD_GEN`, `MINION_SELECT`, `PRINTING_POD`, `SAVE_LOAD`, `MODS`, `TRANSLATIONS`, `VIDEO`, `STORY_MESSAGE`, `EVENT_INFO`, `ERROR_SCREEN`, `WELCOME_MESSAGE`.
- `HELP.SWITCH_PANEL`, `SWITCH_DUPE_SLOT`, `SWITCH_OPTION`.
- `DLC.ACTIVE`, `OWNED_NOT_ACTIVE`, `NOT_OWNED`; `PANELS.BUTTONS`, `DLC`, `NEWS`, `NO_NEWS`, `PLANETOIDS`, `SEED`, `COLONY_NAME`, `SHUFFLE_NAME`, `RENAME`.
- `COLONY_SETUP.CLUSTER_SELECTOR_HINT`; `INFO.DIFFICULTY`, `SETTING`, `INTEREST_FILTER`, `SLOT`, `INTEREST`, `POSITIVE_TRAIT`, `NEGATIVE_TRAIT`, `BIONIC_UPGRADE`, `BIONIC_BUG`, `DUPE_DESCRIPTION`, `COLONY_HAS`.
- `STATES.ENABLED`, `DISABLED`, `GUARANTEED` ("present"), `FORBIDDEN` ("not present"), `ANY`, `SELECTED`.
- `WORLD_GEN.COMPLETE`, `PERCENT`; `SAVE_LOAD.SAVE_INFO`, `CONVERT_ALL_TO_CLOUD`, `CONVERT_ALL_TO_LOCAL`, `DELETE`, `NEWEST`, `AUTO_SAVE`; `BUTTONS.MANAGE`, `TOGGLE_ALL`.
- `VIDEO.PLAYING` and every key under `VIDEO.DESCRIPTIONS`; `TOOLTIP.CONTINUING`, `CANNOT_CONTINUE`; all of `DUPE_DESCRIPTIONS`.
