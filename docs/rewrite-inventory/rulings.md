# Rulings

The orchestrator's answers to `plan-questions.md`, written 2026-12-10. Where this file and the plan's thread list disagree, this file wins. Where it and the end state disagree, it says so and why.

The owner's standing decision is "today's keys and today's behaviour, on the new engine". Anything below marked "provisional" follows that decision but is on the list to confirm with the owner; build it as written and keep it easy to change.

## Rules that apply to every thread

- Shared game-knowledge helpers live in `Game/`, a folder for code that knows the game and has no UI or speech of its own. K3 creates it in wave 2 and owns it; after wave 2 others ask the orchestrator or add a helper in their own area. It holds: the one utility-network table, the one order-detection table, `FormatPriority`, `ColorNameUtil`, `DebrisNameHelper`, `BiomeNameResolver`, `OpinionWord`, distance formatting, the orientation and flow-direction helpers from `BuildMenuData`, `RectangleSelection`'s geometry and format, `BuildingSettings`, and the element name and mass formats. Every thread uses these and never copies them.
- Events: the thread that owns the code that notices something registers its event and its setting with the dispatcher, from its own registration file. E1 owns the notification system, the conventions for events (names, settings, history, location), and the events with no other home. So M4 owns all of `GameStateMonitor` and registers its pause, speed, cycle and alert announcements as events; M4 owns the sweeper patch and registers its event and the earcon call; M1 registers the sandbox toggle event; S4 registers world generation progress.
- An event that is the answer to a key the player just pressed interrupts, like any other answer to a key. The raiser says so when it raises the event (the game's pause, speed, overlay and sandbox hotkeys, the mod's speed and red alert keys, picking a world, cancelling a tool). Everything else queues. This is the end state's speech rule applied, not an exception to it.
- Map keys: any area may register map-context keys from its own registration file. K3 owns the map context and the key clash test, not every key. Clashes are scoped by context, so the cluster map and the tile map may use the same physical keys.
- Screen-specific keys that exist today are kept and registered by the screen's owner, even where the end state's menu key list does not name them: Ctrl+Up and Down to jump between groups and Alt+Up and Down for line review in every menu; Tab as the world filter in the three management tables and as the day in the report; Space to paint in the schedule grid, to pin in the resource and diagnostics browsers, to launch on the base game starmap, and as the pathfinder start on the cluster map; Shift+C to clear pins; the priority table's and the schedule grid's Ctrl and Shift keys; Backslash for copy settings on the details screen. The end state's "no Space key" means no generic details key.
- Menus wrap, with the game's click sound on the wrap, as today.
- Registration test for side screens: the count comes from the game, not from a document. Abstract classes are skipped. A class the game never shows is on a declared "never shown" list with its reason, not given a fake section. A section may live in another tab (the Errands tab registers as `MinionTodoSideScreen`'s). Lookup is by exact type, then the nearest registered base class.
- Side screen interfaces nothing in the game implements (`IIntSliderControl`, `IDualSliderControl`, `INToggleSideScreenControl`, `IMultiSliderControl` outside debug, the deprecated Thermo Switch): a minimal section with offline tests only. The tester cannot place these.
- Allowed direct calls added to the end state's list, each naming the game method it stands in for: unassigning a booster (`AssignableSlotInstance.Unassign`, because the game's decrement button is broken); following a codex text link (`CodexScreen.ChangeArticle`, because the game's link handler needs the mouse position); the numbered bookmark slots (`UserNavigation.SetHotkeyNavPoint`); selecting an entity from a mod list (`SelectTool.Select`); following, by pressing the Follow Cam button when the entity is selected and `CameraController.SetFollowTarget` otherwise. The slider `onMove` bypass applies only where the screen listens to `onMove`. The cluster map pick through `SelectHex` is not a bypass; the list's entry covers only the base game starmap.
- Also allowed: closing the rocket module picker with `DetailsScreen.ClearSecondarySideScreen`, because the game has no control that closes it.
- Also allowed: quick cancel of a planned building by triggering `GameHashes.Cancel` on the construction, which is what the game's cancel tool does.
- Also allowed: choosing an option of a sandbox selector through `selector.onValueChanged`, because the game's option buttons exist only while its panel is open, and opening it puts the keyboard in its search field.
- Not allowed, press the control: red alert (`MeterScreen`'s button), game speed (the three speed toggles), and the old direct calls on the front end that F2 lists under S4.
- Controls that are `IPointerClickHandler`s, not buttons (skill widgets, skill duplicant rows): K1 provides a synthetic left click. That counts as pressing the control.
- The build menu lists buildings from the game's own data (`TUNING.BUILDINGS.PLANORDER` and the plan screen's state methods), which is reading live. Choosing a building presses the plan screen's controls.
- Player documents that disagree with the code are D1's to fix at the end. F2's lists of them stand as D1's input. Until then, `docs/hotkey-reference.md` "How Input Works" describes the old input model and is wrong for the rewrite.

## Ownership, by file or feature

Foundation (F1):
- The mod toggle's mechanics and its key. X1 only lists it.
- The key's display name, with the Mac renaming from `HelpEntry` (Option, Command, hidden entries). X1's help uses it and does not reimplement it.
- `InputInit.Awake` and the router registration from `GameLifecyclePatches.cs`. The "Saved" patch in the same file is E1's.
- The `MainMenu.OnSpawn` guard for the load screen activated behind the main menu.
- `Util/StringUtil.cs`, `Util/GameEventSubscription.cs`, and the `InternalsVisibleTo` declaration.
- The NavTree search scopes including the crossing scope and the search filter.
- Tooltip text cleaning as far as the graph announcer needs it. K1 extends it.
- The load gate's per-frame tick and its reset on a new game, a toggle and a reload. E1 uses it.
- The data type for custom scanner categories (`CustomScannerCategory.cs`), since the settings import needs its shape. M3 uses it.
- A "screen became active" signal from the screen manager, which the update announcement and others subscribe to.
- The pause menu and main menu proofs. After F1, S4 owns both screens and completes them (the seed line and copy button, DLC and news).

Controls (K1):
- `Input/TextEditHelper.cs`, `Patches/TextFieldPatches.cs`, `Handlers/TextPromptHandler.cs`, `Handlers/Tiles/SearchInputHandler.cs`: all text entry. K1 ships a prompt M3, M4 and S7 can call.
- The game's key bindings screen. (Rebinding the mod's own keys is X1's and is a different thing.)
- A reader for the game's `MaterialSelectionPanel` and `FacadeSelectionPanel`, used by M2 and S3.
- Text links inside a label (the extraction that `CodexHelper.ExtractTextLinks` does), used by S6 and S4.
- The pointer following menu focus for a sighted observer (`Input/MousePointerSync.cs`), with the hover sound check.
- `Patches/HoverSoundPatches.cs`, carried to `UI/Controls/`. E1 does not carry it again; its `KSelectable.Hover` patch serves the map cursor as before.
- Generic table features on `GraphSheet`: sort on a header, type-ahead over column names, the row and column dedupe in cell speech. The world filter is S5's helper.

Details framework (K2):
- The tab groups as today: Tab cycles inside a group, Ctrl+Tab moves between the main tabs, the side screen tabs and Actions. The Actions tab keeps its string key and its name.
- `MinionTodoSideScreen` (the Errands tab), `Util/SkyVisibility.cs`, the hex cell inventory reader in the status tab, the storage panel's expand rule.
- The secondary screen mechanism from `Patches/SecondarySideScreenPatches.cs`. Each area registers its secondary screen class, as it registers side screen sections. K2 owns the return and its focus; other threads do not set K2 state.
- A registration point in the Properties tab for sections other threads supply.
- An interface for "close and reopen quietly" that M1's armed-tool mode uses.
- The Backslash key, registered as pressing the user menu's Copy Settings button.
- The duplicant and critter appearance descriptions: one typed table keyed by the game's id, not by a name built at run time, with a test that every personality and critter has an entry. The existing string keys stay. S4 and S7 use it. The unused-key check in `sync-translations.py` must know these two classes.

Map core (K3):
- `Game/` and everything listed for it above.
- The cursor's size, stepping and keys (the big cursor's state), with a hook the area readout plugs into. M4 owns the area scanners behind the hook.
- Conduit flow entirely: `Conduit/`, the capture patch, the readout words. M3 uses its flow conflict test.
- The tool profile mechanism and the hook for a pending rectangle. M1 and M2 own the profile sections and register them.
- The Backspace return point, with one method the other map threads call to arm it.
- The "moved" event carries its cause (a step, a jump, a follow step, a camera pan, a scanner auto-move, a jump from another screen). A1 keeps today's different audio per cause; it does not add footsteps where there are none today.
- The cursor's own reaction to a world switch. The world-name announcement is E1's event; which is heard first is a probe.
- Biome names. Speak the game's name unchanged where the old code stripped and re-added a pattern, if that can be done without changing a scanner key.

Others:
- X1: `Config/ConfigItem.cs`, the update check and its announcement, the row that opens M3's custom category manager.
- M2: the combined action menu screen (M1 supplies its tool items through a registration), `SupportBuildingRange.cs` and both sections that use it, the orientation helpers' content (K3 carries the file's helpers into `Game/` first; M2 uses them).
- M1: copy settings stays one cell at a time. `ToolPickerHandler` is dead code and is dropped.
- M4: `SweeperRangeSection.cs` (through K2's registration point), `PathabilityChecker.cs`, the germ overlay's disinfect panel, all of `GameStateMonitor.cs`, the ruler's and bookmark sounds as they are today.
- M3: the Warnings category may walk the network layers it needs. The cluster map scanner (S7) reuses M3's core, so S7 starts after M3 is merged.
- S5: the colony summary from both entries, the D, Shift+D, Shift+P and Shift+I keys and their readouts, `Util/DiagnosticText.cs`, `ResourceHelper.cs`, and the reader for achievements earned (E1 hands it the ids through an interface S5 owns).
- S4, on the pause menu it takes over from F1: key the buttons with `ControlId.Referenced(entry, "button:" + entry.text)`, because the game makes its `ButtonInfo` entries anew each time; and the seed line needs its tooltip ("Share coordinates..."), which 1.8.2 read.
- S4: the message dialog opened from a notification (E1 only opens it), the crash dialog reader, the `KModalButtonMenu.Unhide` crash guard.
- S6: `CodexScreen.ChangeArticle`. Research and skills keep their other tabs as today; only the tree views become tables.
- S7: the cluster map hooks, barter and item drop hooks from `ScreenLifecyclePatches.cs`, `PrinterceptorSideScreen`, the hex cursor on the screen manager's and input manager's ordinary hooks.
- S1 and S2 each carry their own patches from `Patches/SideScreenPatches.cs`.
- S2: `SealedDoorSideScreen`, `SpecialCargoBayClusterSideScreen`. S3: `AssignmentGroupControllerSideScreen`, and both of the Meteor Blaster's screens.
- Dropped with the handler stack: `BaseScreenHandler`, `BaselineHandler`, `IAccessHandler`, `ISearchable`, `IScreenTab`, `IReviewableTab`.

## Decided by the owner, 2026-12-10

Asked with the question tool. These are settled.

Kept as built:
- A slider and the number field beside it are one line: Left and Right step the slider, Enter edits the number.
- The map says "Colony View" when focus returns to it from a menu and nothing else is spoken.
- Temperatures are spoken with "°" and no unit letter. Compound units keep theirs.
- Type-ahead has no timeout. A further letter that keeps the same match speaks the match again. ONI's ranking stays.
- When Loadstar fails and the direct Prism backend takes over: a warning in the log and one spoken line through the fallback, once per session. If the fallback cannot speak either, that is an error.
- Whole-number sliders step 1, 10, 100, 1000; others 1, 10, 25, 50 percent of their range.
- Cluster choice in colony setup presses the game's arrows, which stop at the ends. No wrap.
- Research: Enter on a queued technology does not cancel the queue.
- Copy building from the details screen: Ctrl+B and a "Copy" line in the Actions tab.
- Selecting a thing always starts on its Status tab.
- "Shuffle name" is offered only while renaming, as the game shows it.
- The Ice Maker and Water Cooler list one line per option.
- The scanner keeps "i of n" on every entry.
- The printing pod keeps "Colony has" in place of the game's "Available".
- Shift+0 to 5 on the priorities table presses the game's column control, with the game's effect on every row.
- The planned bridge's middle cell keeps 1.8.2's wording.
- A key that can do nothing says why: the map's edge, Backspace with nowhere to go, the cursor size limits, tool keys on a tool without that option.
- Threshold sensors keep the four arrow step sizes; the game's two step buttons are not used.
- The Steam achievement that unlocked during fixture building stays. Resume Game may point at any save after cleanup.

Changed by the owner's answer:
- The crash dialog reader lives in the host, so it speaks when the module has failed. F1 builds it; S4 does not.
- Tab or Shift+Tab on a screen with one part says nothing, as 1.8.2.
- Opening an empty group says nothing, as 1.8.2.
- A switch with a toggle waiting for a duplicant says the state it will have, plus that it is pending.
- Receptacles' "1 items" is fixed, by rewording `RECEPTACLE.ITEM_COUNT` or adding a singular form. Its translations are redone at the end.
- Boosters on the skills screen use Assign and Unassign buttons on the row, reached with Left and Right. No Plus and Minus anywhere.
- Arriving on a world under red or yellow alert says so, as 1.8.2. M4 had dropped it.
- The scanner's Home and End follow ATS: Home moves the cursor to the entry (or says "here"), End says the distance and direction to it without moving. Leaving a search is changing category; no other key does it.
- The event history has no screen or key of its own. It is a second part of the notification menu on Shift+N, after the game's notifications, reached with Tab.

- Asked 2026-12-10 (wave 5): a management table keeps the game's sort between openings; door, Space Scanner and notifier type choices are one line per option; Escape inside a link list returns to its line everywhere; a key hint ending a button's tooltip is spoken, as the mod's key where the mod's differs ("speak the mod keys when differing"). The rest of wave 5's rulings are in `wave5-fixes.md`.
- The owner, 2026-12-10: following has no repeat limit on status lines; every status gained or lost and every new errand is spoken, as 1.8.2. M4 removes the 10-second limit.
- The owner, 2026-12-10, in their words: "dedupes, random limits on what can be said, all are wrong. if someone moves 5 blocks of wood, I should know this", and "in general deduping is almost always the wrong choice unless there's a very good reason or it's misleading somehow". Now a rule in `CLAUDE.md`. R3 (`review-R3.md`) lists every place the rewrite withholds, merges or limits a line, against 1.8.2.
- The owner, 2026-12-10: identical event lines arriving together are merged into one line with a count ("x5"); that is reasonable and stays. A count is not a dedupe: the player hears how many.
- The owner, 2026-12-10: Escape closes the mod's settings at once from any depth (as built). A key that leaves the map cursor where it is replays the cell's sounds, as 1.8.2 (R1b 27; A1).
- The owner, 2026-12-10, asked with the question tool:
  - The event history is removed altogether. Shift+N is the game's notifications only, as 1.8.2. (E1.)
  - Starting or ending the Harvest or Priority tool says nothing about the view; "default view" is said only when an overlay is turned off. (K3; narrows R3 10.)
  - Map arrow keys match their chord exactly; no loose modifiers.
  - The tester's fixture saves, their colony records and cloud copies are deleted when testing ends.
  - A slider step at its limit plays the boundary sound and says nothing. (K1.)
  - A group and the control inside it with the same name are said once.
  - The rocket crew screen stays one flat list with "Available" and "Offworld" as headings.
- Kept, differs from 1.8.2 (R1c 2): a destination picked with the cluster map already open leaves the map open, with the details screen on the pressed line. Forcing the map shut as 1.8.2 did drops the player in Colony View, because the game deselects the craft.
- The owner, 2026-12-10: punctuation keys keep the game's own names, the symbol characters ("\\", "/", "-"), wherever the mod names a key. No word names.
- The owner, 2026-12-10: type-ahead prefers matches in the group the player is in ("s" on Granite lands on Sandstone in the same category before Sand elsewhere). Otherwise 1.8.2's ranking.
- Ruled (R4): the save screen's time and date are spoken as two parts, though the game writes them with nothing between.

## Provisional, not yet asked

Built as written here until the owner says otherwise.

- Skills: moving along the duplicant list selects that duplicant, as today (commit 98c095f).
- The ruler's and bookmark sounds get no setting.
- On the details screen a condition line reads "text, met", and folded lines are joined with commas.
- A line break before a lower-case word inside one game text reads on without a pause; any other line break is a pause.
- Escape inside an opened group closes the screen, as today; Left leaves the group.
- The narrower settings import (the owner's decision) gets a line in `changes.md` saying footsteps, verbosity and earcon settings return to their defaults.
- Audio: a cursor landing made from a screen or by the scanner skips the fog test, as 1.8.2, so earcons can play on a fogged cell.
- Audio: a move onto another world sounds once, when the camera settles; a follow's first step is silent; Vitals Enter plays the landing earcons.
- Text filter: a key name in brackets inside game text ("[A]", "[SPACE]") is spoken without its brackets; a key hint that ends a button label or tooltip line stays dropped, as 1.8.2. The game's own bracketed words ("[Food Poisoning]", "[REDACTED]") are spoken; 1.8.2 dropped them.
- Escape inside a message dialog's link list closes the whole dialog; the codex returns to its line. Inconsistent; ask the owner.
- Mod menu: Escape closes settings from any depth (1.8.2 went up one level); sections are in registration order.

## Corrections to the documents

- The game has 89 side screen classes, one abstract; about six are never shown. The end state's 87 is from an older build.
- The old suite has 435 checks: 236 move, 131 become specifications, 68 go.
- 1,442 strings, 10 unused.
