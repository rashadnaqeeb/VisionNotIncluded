# Parity: F1 Foundation

F1 owns the module's boot and reload, speech (pipeline, filter, line review, every backend), input (the router, modifier mapping, global keys), settings storage, verbosity, translation loading, the dev routes, and the menu engine every screen uses: the graph and navigator, type-ahead with its search scopes, and the four adjust step sizes. Paths are under `legacy/OniAccess/` unless they start with `OniAccess/` (the host, which stays in place).

## Boot, reload and dispose

- The module loads settings first, then applies its Harmony patches under a per-generation id `OniAccess.gen<N>`, so a late Dispose of an old generation cannot strip a newer one's patches. (ModuleMain.cs:33-38)
- Speech starts next: the Tolk backend when the host found the Tolk override, otherwise the backend the speech output setting selects. Then `TextFilter` sprite defaults and `StatusFilter` load. (ModuleMain.cs:40-45)
- Two persistent objects are created and kept across scene loads: `OniAccess_Input` (the key poller, the speech ticker, later the update announcer) and `OniAccess_Audio` (earcon players). (ModuleMain.cs:49-62, 100)
- The mod's strings are registered with the game for translation (`ModUtil.RegisterForTranslation(typeof(STRINGS.ONIACCESS))`). (ModuleMain.cs:68)
- First generation: a baseline "Loading" handler is pushed so the stack is never empty, and the update check starts. The router is registered by a postfix on the game's `InputInit.Awake`, not by Load. (ModuleMain.cs:70-75; Patches/GameLifecyclePatches.cs:31-56)
- The `InputInit.Awake` postfix also logs a warning when the game build does not start with `U60-764025`, the last tested build. (Patches/GameLifecyclePatches.cs:49-51)
- `MainMenu.Activate` fires before the mod's patches exist, so on the first frame the poller looks the main menu up with `FindFirstObjectByType<MainMenu>` and activates it by hand. (Input/KeyPoller.cs:45-58)
- A later generation (a dev hot reload) lands mid-session and redoes what one-shot game events did: registers the router again, reattaches conduit flow tracking to `Game.Instance`, reloads translations, recreates the LocString keys, rebuilds the screen stack from what is live, and speaks "Vision Not Included version {0} loaded". The update check does not run again. (ModuleMain.cs:76-78, 107-115, 87-89)
- Dispose runs before the next generation loads, in this order, each step logging `Log.Error` on failure: dev routes, Harmony unpatch by id, all handlers deactivated, router removed from the game's input tree, flow trackers detached, the input and audio objects destroyed, footsteps, speech shut down, and the module's assembly removed from `Localization.translatable_assemblies` so a language reload only touches live types. (ModuleMain.cs:120-153)
- Changes: the end state takes ATS's loader, which checks and loads the new build before stopping the old one and rolls back on failure. Today `ModuleLoader.Reload` disposes first, so a broken build leaves no module running. (OniAccess/Modularity/ModuleLoader.cs:37-40; end state "Structure")
- The module's assembly name carries a build timestamp because Mono binds by simple name; an unchanged name returns the old image and the reload silently does nothing. (OniAccess/Modularity/ModuleLoader.cs:15-20)
- `Game.OnDestroy` is deliberately not patched: it fires on every save load, and a speech shutdown there once killed all speech after loading a save. (Patches/GameLifecyclePatches.cs:10-14)

## Global keys

- Ctrl+Shift+F12 toggles the whole mod. It is checked first every frame, even while the mod is off, and is the only key that works while off. It reads the physical Control key on every platform, so on a Mac it is Control+Shift+F12. (Input/KeyPoller.cs:26-33; README "Context help and mod toggle")
- F12 with no modifier opens Settings, unless Settings is already the top screen; inside Settings F12 closes it. (Input/KeyPoller.cs:67-72; Handlers/ConfigHandler.cs:129-136; README "Settings (F12)")
- Shift+/ (the physical Slash key with Shift, no Ctrl family) opens the help list unless help is already on top; inside help the same key closes it. Alt is not excluded. (Input/KeyPoller.cs:77-83; Handlers/HelpHandler.cs:72-79)
- F12 and Shift+/ are checked before any screen's own keys and have no guard for an active text field, so typing a question mark while editing text opens help. (Input/KeyPoller.cs:67-83; see probes)
- Pressing either Control key silences the system voice, as Control silences a screen reader. It only acts when the running backend takes voice settings (the Mac system voice, or Prism's SAPI or AVSpeech); screen readers stop themselves. The key is not consumed, since it also starts the mod's Ctrl combos. (Input/KeyPoller.cs:35-43; commit 72989c2)
- Help key history: help moved from F12 to Shift+/ to avoid Steam's screenshot key. (changes.md Pre-release)
- Game conflicts documented: Ctrl+Shift+F12 is the game's "Debug Trigger Error" in debug mode only; F12 is Steam's screenshot key outside the game's input; Slash is "Toggle Open" only in the Building context. (docs/hotkey-reference.md "Global")
- Insert, CapsLock and Insert with anything are screen reader keys and are never bound. (docs/hotkey-reference.md "Screen Reader Keys")
- Changes: each key becomes one registration carrying binding, help line and handler, and every mod key can be rebound (end state "The rules"). F12 stays the settings key and the context help key lists the keys live right now (end state "Speech, events, settings").

## Input routing

- Two mechanisms today: detection by polling `UnityEngine.Input.GetKeyDown` in each handler's per-frame tick, and suppression by `ModInputRouter`, an `IInputHandler` added to the game's `KInputHandler` tree at priority 50, above `PlayerController` (20), `KScreenManager` (10), `CameraController` (1) and `DebugHandler` (-1). (docs/hotkey-reference.md "How Input Works"; Input/ModInputRouter.cs:5-16, 58-65)
- The router is registered on `KInputManager.currentController`, or the default controller when there is none, and registering twice is a no-op. Unregister removes it from the same controller. (Input/ModInputRouter.cs:58-72)
- While the mod is off, the router passes every event through untouched. (Input/ModInputRouter.cs:75, 103)
- Always blocked while the mod is on, whatever is on screen: Plan1 to Plan16 (build category hotkeys; Plan16 is not contiguous in the enum), the four camera pans, `Find` and `MoveRelocateTo`. (Input/ModInputRouter.cs:24-39)
- `Find` is blocked because `PlanScreen.OnKeyUp` handles it through `BuildingGroupScreen.Instance`, which is null for a player who never opens the build category UI, and the game crashes. (Input/ModInputRouter.cs:34; commit 6c64195)
- `MoveRelocateTo` (bare Q) is blocked because the tile cursor reads cycle status on Q; Move To stays in the action menu. (Input/ModInputRouter.cs:36-38; docs/hotkey-reference.md "Overwritten Game Functions")
- On a Mac, any key pressed with Command is consumed on key-down and on its key-up, even if Command is released first: the game cannot see Command and would take Command+F as F (the Consumables screen). (Input/ModInputRouter.cs:41-42, 76-80, 104-107, 156-158; changes.md 1.7.7)
- Pass-through actions that a full-capture screen still lets reach the game: the three mouse buttons, Shift+left click, zoom in and out, and Escape. Escape must reach the game's screen so it closes itself; a screen that wants Escape consumes it first. (Input/ModInputRouter.cs:160-179)
- Key-down walk: from the top handler down, a handler that consumes the event stops the walk; a full-capture handler consumes every non-pass-through event and stops; a handler with a consumed-key list consumes events matching it and stops. (Input/ModInputRouter.cs:86-99)
- Key-up walk is the same without the handlers' own key-down hook, so a consumed key's release never reaches the game either. (Input/ModInputRouter.cs:113-125)
- Rebind-safe lookup: a consumed key is a physical key and modifier; the router scans `GameInputMapping.KeyBindings` for every binding on that key and modifier and consumes the event if it is any of those actions. A player who moves a game action to another key keeps it there. (Input/ModInputRouter.cs:128-149; commit 2385ace)
- Poll walk per frame: top to bottom; stops when a handler reports it used the key, when a handler changed the stack (so a key is never seen twice in one frame), and after a full-capture handler. (Input/KeyPoller.cs:85-96; commits 11c4a35, 89a43d9)
- When the mod uses a key it must also suppress the game's binding for it, or both actions fire. (docs/hotkey-reference.md "How Input Works")
- Keys the game leaves unbound in its Root context, safe for the mod: arrows, PageUp, PageDown, Home, End, Ctrl+R, Ctrl+B, Shift+Minus, Shift+Equals, Shift+Backspace, bare Backspace, Backtick. (docs/hotkey-reference.md "Keys NOT Bound by ONI")
- Changes: WOTR's input manager over Unity's legacy input replaces the polling. The router stays, and asks the input manager whether a key is one of the mod's right now, because ONI's own hotkeys stay live on the map (end state "What WOTR does not solve as written").

## Mac modifier mapping

- Key names in code and help are written for Windows. On a Mac: Ctrl stays Control, except Ctrl with an arrow key or Space, which is Option (Control+arrows switch Spaces and open Mission Control, Control+Space switches input source); Ctrl+F and text-field copy and paste are Command; Alt is Command. (Input/InputUtil.cs:3-58; changes.md 1.7.7; commit 9415811)
- "Any Ctrl held" means Control or (on a Mac) Option; it guards plain-key commands from firing under a Ctrl combo. (Input/InputUtil.cs:39-41)
- Help lines are rewritten for the Mac: "Ctrl+" before Up, Down, Left, Right, Arrow or Space (with optional Shift) becomes "Option+", "Ctrl+F" becomes "Command+F", and "Alt" becomes "Command". An entry marked not available on the Mac is left out of the list there (today only Alt+H, because Command+H hides the game). (Handlers/HelpEntry.cs:26-42; Handlers/Tiles/TileCursorHandler.cs:188; changes.md 1.7.3, 1.7.7)
- Digit keys: the main row and the numpad count the same. (Input/InputUtil.cs:63-70; changes.md Pre-release)

## Four adjust step sizes

- Step level from modifiers on Left and Right: plain 0, Shift 1, Ctrl 2, Ctrl+Shift 3, where Ctrl is Option on a Mac. (Input/InputUtil.cs:89-100)
- Whole-number steps: 1, 10, 100, 1000. Fractional steps, as a share of the range: 1%, 10%, 25%, 50%. (Input/InputUtil.cs:72-87; README "Sliders")
- Help lines: "Adjust value by 1 or 1 percent", "by 10 or 10 percent", "by 100 or 25 percent", "by 1000 or 50 percent". (Handlers/BaseMenuHandler.cs:140-149)
- Changes: the graph has two step sizes; F1 adds the four (end state "What WOTR does not solve as written").

## Menu navigation behaviour every screen inherits

- Opening a screen speaks its name, interrupting. (Handlers/BaseScreenHandler.cs:73-75)
- Up and Down move one item and wrap at both ends. A wrap plays `HUD_Click`, an ordinary step `HUD_Mouseover`. Items that are not valid are skipped. With one valid item, Up and Down are silent. (Handlers/BaseMenuHandler.cs:169-204; Navigation/NavTree.cs:318-346; commit 0552036)
- Home and End jump to the first or last item of the current group and play `HUD_Mouseover`, even when already there. (Handlers/BaseMenuHandler.cs:209-234; Navigation/NavTree.cs:355-365)
- Ctrl+Up and Ctrl+Down (Option on a Mac) jump to the first item of the next or previous group, wrapping with the wrap sound. At the top level they act as Up and Down. Flat lists ignore them. (Handlers/BaseMenuHandler.cs:343-352; Navigation/NavTree.cs:371-414; hotkey-reference "Menus")
- Enter activates. Tab and Shift+Tab are passed to the screen; screens without tabs swallow them. On these screens Tab overwrites the game's CycleSpeed. (Handlers/BaseMenuHandler.cs:361-371; hotkey-reference "Menus")
- Left and Right adjust the focused value with the step level from the modifiers; in tree screens they drill in and go back. (Handlers/BaseMenuHandler.cs:372-389; Handlers/NavTreeHandler.cs:135-152)
- Trees: Right, or Enter on an item with children, drills to the first navigable child with no sound and no context prefix; Right on a leaf is silent. Left goes up one level and speaks the parent item; at the top it is silent. Drilling and going back clear type-ahead. (Handlers/NavTreeHandler.cs:135-168)
- Trees: Up and Down walk every navigable node at the cursor's depth across parent boundaries, in tree order, not just the siblings. When the move crosses into another parent, the changed ancestors are spoken first, shallowest first, joined with ", ": "Category, Subcategory, Item". (Navigation/NavTree.cs:38-55, 290-346; Handlers/NavTreeHandler.cs:250-321)
- Trees: a node that vanished or turned non-navigable under the cursor sends the next move to the nearest entry in the direction of travel; the cursor path is clamped back into the tree when it shrinks. (Navigation/NavTree.cs:256-275, 334-344)
- Crossing scope: by default moves range over the whole tree; "within grandparent" confines moves at depth 2 and below to the current grandparent's subtree (the details screen's storage contents stay inside their section). (Navigation/NavTree.cs:34-55, 194-216; Handlers/Screens/DetailsScreenHandler.cs:44)
- The tree engine is pure: it returns where the cursor landed, whether it wrapped and which ancestors changed, and the screen turns that into sound and speech. Roots are rebuilt on every operation; nothing is cached. (Navigation/NavMove.cs; Navigation/NavTree.cs:57-72)
- On activation a menu's cursor goes to the first item. Returning to a screen when a dialog over it closes reactivates it, which speaks its name again and resets the cursor to the first item unless the screen restores it itself. (Handlers/BaseMenuHandler.cs:296-305; Handlers/HandlerStack.cs:93-107)
- Changes: focus follows the thing, not its position; if the game changes a list under the player, focus stays on the same item or lands on its neighbour and says so (end state "The rules").
- Screens that are not lists (the map) do not get the menu keys or line review. (Handlers/BaseScreenHandler.cs:109-116)
- Changes: the end state's menu key list names Up, Down, Left, Right, Tab, Enter, Escape, Home, End and letters, but not Ctrl+Up/Down group jumps or Alt+Up/Down line review, which are today's keys (see contradictions). (end state "The interface")

## Type-ahead search

- Letters typed with no Ctrl family and no Alt start or extend a search. Characters come from `Input.inputString`, so every character typed in one frame counts and IME-composed text is accepted. Only letters count, in any script; digits never start a search. (Handlers/BaseMenuHandler.cs:256-266; Handlers/TypeAheadSearch.cs:145-160; commits 7dd9699, fb7ab6f, 39a26f7)
- A screen with nothing searchable lets letters fall through to its own keys. (Handlers/TypeAheadSearch.cs:152-155; Handlers/ISearchable.cs:8-11)
- Space joins the query only once a search is active, so screens that use Space (pin toggles) keep it otherwise. (Handlers/BaseMenuHandler.cs:268-270; Handlers/TypeAheadSearch.cs:189-195; changes.md Pre-release)
- While a search is active, Up and Down move through the results (wrapping, no sound), Home and End go to the first and last result. (Handlers/TypeAheadSearch.cs:165-178, 369-395)
- Backspace removes the last character and searches again; removing the last one clears the search and says "Search cleared". Backspace also edits a leftover query when results are no longer active. (Handlers/TypeAheadSearch.cs:179-188, 199-209)
- Escape with a search active clears it, says "Search cleared" and does not close the screen or go back. (Handlers/BaseMenuHandler.cs:395-403; changes.md 1.3.4)
- No match speaks "No match for {0}" and leaves the search active. (Handlers/TypeAheadSearch.cs:241-248, 323-328)
- A match moves the real cursor to the first result and speaks it like a normal landing (in trees with no sound and no ancestor prefix). The move is permanent. (Handlers/TypeAheadSearch.cs:397-404; Handlers/ISearchable.cs:19-23; Handlers/NavTreeHandler.cs:196-198)
- Labels are filtered through `TextFilter` before matching, and accents are ignored on both sides (é matches e; œ and æ expand to oe and ae). (Handlers/BaseMenuHandler.cs:411-414; Handlers/TypeAheadSearch.cs:454-457; Util/StringUtil.cs:11-28)
- Six match tiers, best first: start of string as a whole word; start of string as a prefix; a later word as a whole word; a later word as a prefix; a substring anywhere; and, only when the query has a space, each space-separated token as the prefix of a distinct word, in order, within one comma-separated segment ("ga pi" finds "Gas Pipe"). Word boundaries are spaces and commas. (Handlers/TypeAheadSearch.cs:441-548; changes.md 1.3.7)
- Within a tier, shorter names come first, then earlier match position. Name length counts only up to the first comma, and a match inside the name (before the first comma) ranks ahead of a match in the appended description, across all tiers. (Handlers/TypeAheadSearch.cs:269-321, 417-439; commits cf33acc, 6f1d01f, a0c9a73)
- Typing the same letter again cycles through the items that start with that letter only, never wrapping into weaker tiers ("b" then "b" goes Beaver, Bat, Brewery). (Handlers/TypeAheadSearch.cs:227-236, 342-363; commit 9c20f42)
- Optional grouping keeps results of one top-level group together ahead of the next (clothing by slot, codex articles before categories). (Handlers/TypeAheadSearch.cs:40-45, 306-321; Handlers/NavTreeHandler.cs:50-54)
- There is no timeout; the query lasts until cleared, drilled or the screen deactivates. (Handlers/TypeAheadSearch.cs:100-130; commit 304bd84)
- Search is suppressed on the frame a screen opens, so the hotkey that opened it (the Research hotkey, say) is not taken as a letter. (Handlers/BaseMenuHandler.cs:250-254, 285-291; commit 0c5ce49)
- While a menu is active, IME composition is forced on so Chinese, Japanese and Korean players can compose; it goes back to automatic when the menu closes. While a composition is in progress, every key belongs to the IME and the menu does nothing that frame. (Handlers/BaseMenuHandler.cs:296-315, 328-332; changes.md 1.4.4)
- Changes: WOTR's type-ahead, which the end state takes, keeps list order within a tier and cycles a repeated letter through all tiers; ONI ranks shorter names first and cycles only starts-with matches (see contradictions). (wotr-access src/UI/TypeAheadSearch.cs:12-20)

## Search scopes (from NavTree)

- Leaves (default): every navigable node with no navigable children, at any depth, in tree order, including leaves under nodes the player never opened. Children are built on demand to find them. (Navigation/NavTree.cs:11-17, 492-495, 506-518)
- Current level: only the nodes at the cursor's depth, still confined by the crossing scope. Used by the details screen and the recipe queue. (Navigation/NavTree.cs:19-23, 489-491; Handlers/Screens/DetailsScreenHandler.cs:40; Handlers/Screens/RecipeQueueHandler.cs:69)
- Roots: always the top level, whatever the depth; a match moves the cursor back out to it. Used by the diagnostics browser, two starmap tabs, fast travel and both custom category screens. (Navigation/NavTree.cs:25-31, 485-488)
- Fixed depth: always the nodes at one depth (the report screen searches its statistics level from anywhere). (Navigation/NavTree.cs:98-103, 482-484; Handlers/Screens/ReportScreenHandler.cs:47)
- Grouped results by root: see type-ahead above. (Navigation/NavTree.cs:464-472)
- Search filter: an extra predicate on top of the scope, used to keep command rows, pinned duplicates and non-activatable rows out of results (nine screens use it). (Navigation/NavTree.cs:105-109, 497-502)
- The search frontier is rebuilt once per keystroke and holds index paths only. (Navigation/NavTree.cs:77-80, 447-455)

## Line review (Alt+Up and Alt+Down)

- Alt+Up and Alt+Down (Command on a Mac) step through the focused item's announcement one line at a time, in every menu, list, table and tabbed screen. Not on the tile map or the cluster map, where arrows move the cursor. Ignored when any Ctrl is also held. (Handlers/BaseScreenHandler.cs:109-129; changes.md 1.6.4)
- The content is the focused item's announcement read live each press, not the last spoken line, so a value that changed reads fresh. Screen names and notifications are never the target. (Speech/LineReview.cs:13-19)
- Lines split on line breaks and after . ! or ? followed by whitespace; each line is filtered again and empty lines dropped. For review, the item's tooltip fields and count tail are joined with ". " so each becomes its own line. (Speech/LineReview.cs:27-30, 97-106; Widgets/WidgetSpeech.cs:23-43, 53-62; changes.md 1.6.5)
- The first press in either direction speaks line one. Further presses move one line and stop at the ends, repeating the edge line. (Speech/LineReview.cs:84-89)
- The position resets only when the focus moves to another item, never when the item's text changes, so a ticking value does not trap the player on line one. Identity is the list index, the tree path, or the tab plus the tab's own identity. (Speech/LineReview.cs:32-36, 69-77; Handlers/NavTreeHandler.cs:276-283; Handlers/Screens/TabbedScreenHandler.cs:101-109)
- Nothing focused, or nothing left after filtering, speaks "Nothing to review". (Speech/LineReview.cs:64-82)
- Help line: "Alt+Up/Down: Review current item line by line". (Handlers/BaseScreenHandler.cs:54-55)

## Speech pipeline today

- Every line goes caller, then the pipeline, then `TextFilter`, then the engine, then the backend. Nothing calls the engine directly. (Speech/SpeechPipeline.cs:5-9)
- Two calls: interrupt (stop what is speaking and speak now) and queued (speak after). The caller chooses. (Speech/SpeechPipeline.cs:77-109)
- Text that filters to nothing is dropped silently. (Speech/SpeechPipeline.cs:85-86, 105-106)
- An interrupt line identical to the previous interrupt line within 0.05 seconds is dropped, so two handlers speaking the same line in one frame say it once; the window was cut from 200 ms so arrowing through identical tiles still speaks each. Queued lines are never deduplicated. (Speech/SpeechPipeline.cs:17-19, 87-91; commits b69e738, 579f828)
- The pipeline is off while the mod is toggled off; every call returns at once. (Speech/SpeechPipeline.cs:10-15, 64-66, 83, 103)
- The engine's backend is ticked once per frame in `LateUpdate`, after every `Update`, so the frame's lines are all queued before the Mac voice schedules them. A failing tick is `Log.Error`. (Speech/SpeechTicker.cs; Speech/SpeechEngine.cs:34-42)
- Switching backend shuts the old one down first, which is also the restart path when the player changes speech output. (Speech/SpeechEngine.cs:18-26)
- Today roughly 525 calls interrupt and 102 queue, so lines the game starts can cut off what the player was hearing. (end state "Why")
- Changes: WOTR's speech manager decides interrupt or queue; callers say which kind of line it is. Only speech answering a key the player just pressed may interrupt; everything the game starts queues; one frame's speech is one utterance (end state "The rules", "Speech, events, settings").

## TextFilter

- Order: strip control characters except newline, carriage return and tab (TMP's `GetParsedText` emits null bytes for empty fields); turn the masculine ordinal º into the degree sign °; drop the C or F after a degree sign (keeping ° so "degrees" is still read; Kelvin is left alone); drop the bullet •; drop the game's " (Original)" plant mutation suffix; resolve the game's `{Hotkey/Action}` and click placeholders with `LocText.ParseText`. (Speech/TextFilter.cs:109-137; changes.md 1.1, 1.3.0)
- Plain text with no `<`, `[` or `{` only has whitespace collapsed. (Speech/TextFilter.cs:139-141)
- Then: known sprites become words ("warning" to "warning:", the two logic signal sprites to "green signal" and "red signal"); unknown sprites are removed and logged once each at debug level; link tags keep their text; text from `{Hotkey}` onward is removed; all remaining tags are removed; ":." becomes ":"; numeric brackets keep their content ("[45%]" becomes "45%"); other bracketed sprite names are removed; empty "[]" and "()" are removed; whitespace collapses; the result is trimmed. (Speech/TextFilter.cs:143-183, 78-83)
- The mutation suffix uses the game's own localized `STRINGS.CREATURES.PLANT_MUTATIONS.NONE.NAME`. (Speech/TextFilter.cs:82, 90-92)
- 25 offline tests cover it. (legacy/OniAccess.Tests/Program.cs:128-157)

## Prism (direct backend, the end state's fallback)

- The host preloads the platform's Prism library from `native/win-x64/prism.dll`, `native/linux-x64/libprism.so` or `native/osx/libprism.dylib` under the mod folder, with `LoadLibrary` or `dlopen`, so the module's `DllImport("prism")` resolves. A failed preload is a warning; an unknown platform is `Log.Error`. (OniAccess/Mod.cs:111-139)
- Config version 3 (Prism 0.18). The struct layout must match `prism.h` field for field or `prism_init` reads the registry pointer from the wrong offset; a test pins its size and that offset. (Speech/PrismBackend.cs:9-29; legacy/OniAccess.Tests/PrismMarshalTests.cs; commit cb9e39b)
- Screen reader output asks Prism for its best-ranked backend. A specific backend id that cannot be acquired or initialized falls back to the best one with a warning. (Speech/PrismBackend.cs:200-232)
- Text goes to Prism as null-terminated UTF-8 bytes. Marshalling through the ANSI code page once made every accented or non-English line silently unspoken. Backend and voice names are decoded as UTF-8 too. (Speech/PrismBackend.cs:104-108, 321-345; changes.md 1.6.6; commit faddfea)
- Prism init failure, a missing native library or a failed init is `Log.Error`; a failed speak or stop is a warning; "not speaking" from stop is ignored. (Speech/PrismBackend.cs:210-243, 354-378)
- A backend accepts voice settings only when it reports all of set volume, set rate, get rate, count voices, get voice name and set voice; screen readers do not, SAPI and AVSpeech do. (Speech/PrismBackend.cs:50-58, 184-198)
- Prism addresses voices by index only, so it has no stable voice identifier. (Speech/PrismBackend.cs:434-435)

## Macaw

- On a Mac, Prism's registry is built with Macaw's plugin from `~/Library/Application Support/Macaw/prism/libMacawPrismPlugin.dylib` joined to the built-in backends. Macaw ranks above VoiceOver and reports itself available only while it runs, so "best" is Macaw while Macaw runs and VoiceOver or AVSpeech otherwise. (Speech/PrismBackend.cs:35-42, 246-284; Speech/SpeechOutputSelector.cs:63-66; commit cb9e39b)
- No plugin file: Prism's built-in backends, logged as info. A plugin that is present but fails to load is `Log.Error`, because the player installed the reader it speaks to. (Speech/PrismBackend.cs:254-284)

## Tolk override (Windows)

- On Windows only, a `tolk_override.dll` in the mod's data folder switches speech to Tolk. The host copies every `.dll` and `.ini` from the data folder to `%TEMP%/OniAccess`, renaming the override to `Tolk.dll`, preloads the companion DLLs and then Tolk. (OniAccess/Mod.cs:77-109; changes.md 1.0.3, 1.2.0)
- The data folder survives Workshop updates, which is why the override lives there and not in the mod folder. (changes.md 1.1.2; commit 16a5f13)
- Tolk is loaded with SAPI allowed as a fallback, logs the detected screen reader, and speaks with Tolk's own interrupt flag. (Speech/TolkBackend.cs:34-90)
- With Tolk running, the Speech section of Settings is hidden, since there is nothing to switch. (Handlers/ConfigHandler.cs:165-167)

## Speech output selection

- Screen reader output (default): Prism's best backend. System voice: SAPI on Windows, Speech Dispatcher on Linux, the mod's own Mac voice on a Mac. (Speech/SpeechOutputSelector.cs:7-13, 40-70)
- If the Mac voice cannot start, it is `Log.Error` and speech falls back to Prism's best backend, which lands on the screen reader. (Speech/SpeechOutputSelector.cs:54-61)
- Voice, rate and volume are applied whenever the backend takes them. Settings store 0 to 100; backends take 0 to 1 and reject anything outside, so values are clamped. (Speech/SpeechOutputSelector.cs:68-69, 198-209)
- A saved voice is found first by its backend identifier, then by name and language (the name alone when no language was saved), because the OS list reorders as voices are installed and macOS ships one name in a dozen languages. A saved voice that is not installed is `Log.Error` and the backend's default stands. (Speech/SpeechOutputSelector.cs:99-104, 130-148; ModConfig.cs:9-16)
- With no saved voice, on a Mac the macOS Spoken Content voice is used; with no saved rate, on a Mac the Spoken Content rate is used even under a picked voice, so the speed heard in the voice picker is the speed heard next launch. SAPI already starts on the Windows control panel voice and rate. (Speech/SpeechOutputSelector.cs:15-28, 90-120; changes.md 1.7.4; commit 72989c2)
- Volume always starts at 100, since the system reading volume is easily lost under the game's music. (Speech/SpeechOutputSelector.cs:24-27, 121)
- The Spoken Content voice comes from `NSSpeechSynthesizer.defaultVoice`; the rate from the undocumented `SpokenContentDefaultVoiceSelectionsByLanguage` key of the `com.apple.Accessibility` defaults domain, an array alternating language code and a dictionary with `voiceId` and `rate`, parsed with a period whatever the game's locale. (Speech/MacSpokenContent.cs:16-100)

## Gapless Mac system voice

- AVSpeech's own queue leaves about 120 ms of silence between lines for compact voices and about 250 ms for Eloquence, heard as speech stopping on every line. So each line is rendered with `writeUtterance:toBufferCallback:` and played back to back on the mod's own `AVAudioEngine` player node in the voice's native format, separate from the game's audio and with its own volume. (Speech/MacSpeechStream.cs:9-28; changes.md 1.7.5; commit 446b806)
- Each rendered line is trimmed of silence (threshold 0.004, keeping 5 ms either side), brought to -10 dBFS RMS (gain at most 8, limiter ceiling 0.95), faded in over 2 ms and out over 4 ms on a raised cosine so it does not click, and followed by 50 ms of silence. (Speech/SpeechSamples.cs:9-32; Speech/MacSpeechStream.cs:70, 324-326; changes.md 1.8.0; commit 2c28668)
- A render is complete when the synthesizer's delegate reports the utterance finished, not at the first zero-frame buffer: AVSpeech splits text over about 200 characters at sentence ends with a zero-frame buffer after each piece, and ending there dropped the rest of long lines. Until the delegate has been heard once, three seconds of no progress after a zero-frame buffer also ends a render. (Speech/MacSpeechStream.cs:48-60, 191-203; changes.md 1.8.2; commit 4c6c58b)
- A render that delivers nothing for 30 seconds is abandoned with `Log.Error`; the first render in a process can take seconds while the voice's extension starts. (Speech/MacSpeechStream.cs:62-71)
- A render cannot be aborted, so an interrupt retires the synthesizer and callback block with it and a fresh synthesizer takes the next line at once; retired sets are freed only after their end marker. AVSpeech sends the end marker twice, so a block is not reused until two are free. (Speech/MacSpeechStream.cs:30-47, 108-113)
- Interrupt: drop everything queued, retire the render in flight, stop the player node. (Speech/MacSpeechStream.cs:183-188; Speech/MacSystemVoiceBackend.cs:122-125)
- The engine stops by itself after an output device change; it is restarted before scheduling, since scheduling on a stopped engine raises an Objective-C exception .NET cannot catch. (Speech/MacSpeechStream.cs:377-382)
- A voice with another native sample rate reconnects the player and drops what the old voice had queued. A voice change applies to lines queued after it. (Speech/MacSpeechStream.cs:385-391; Speech/MacSystemVoiceBackend.cs:186-194)
- If the stream cannot be set up or can no longer render, it is `Log.Error` and lines go through AVSpeech's own queue with gaps from then on. Settings show which: "streamed" or "AVSpeech queue, pauses between lines". (Speech/MacSystemVoiceBackend.cs:64-74, 122-136; Handlers/ConfigHandler.cs:191-198)
- Callbacks arrive on the main dispatch queue between frames; everything happens on the main thread inside the mod's own autorelease pools. The delegate class outlives a module reload, so each load repoints its methods at its own callback. (Speech/MacSpeechStream.cs:30-47, 216-236)
- Changes: the end state keeps the gapless voice, Macaw support, voice lookup by identifier and the Tolk override only where Loadstar does not already do the same job as well; F1 checks each (end state "What comes from where").

## Verbosity

- One setting, "Verbose interface", off by default, read live. (Verbosity.cs:12-13; ModConfig.cs:21)
- Order of an item's announcement: the item's own text (with "unavailable" when the control cannot be pressed), then the role word, then "submenu", then the tooltip, then the counts. Off, the output is the body plus tooltip. (Widgets/WidgetSpeech.cs:7-43)
- Role words: "button" (only when the row can be activated), "picker" for dropdowns (never "combo box"), "slider", "toggle", "radio button". Text fields and read-only rows get none. (Widgets/VerboseMeta.cs:65-89)
- "submenu" on a row that opens a sub-list. "{0} of {1}" position among the valid items, left out for a single item. Tables: "row {0} of {1}" when the row changed, "column {0} of {1}" when the column changed, "sort button" on sortable headers. (Widgets/VerboseMeta.cs:19-63; Widgets/NavPosition.cs)
- A table or grid screen name gains ", table" or ", grid", unless the name already ends with that word. A tab switch queues "tab {0} of {1}" after the tab's own announcement when there is more than one tab. (Verbosity.cs:15-44)
- The setting's row has a tooltip: "for weaklings like Chaosbringer who get lost in "basic" UI". (Handlers/ConfigHandler.cs:233-238; commit 8a8ff7b)
- Changes: role words and positions stay behind today's setting, with today's default (end state "Speech, events, settings"); the end state also bans positional counts in mod text by default (CLAUDE.md "Concise announcements"), which this setting already respects.

## Settings storage

- File `oni-access-config.yml` in `<Util.RootFolder()>/mods/OniAccess`, the Klei data folder, so a Workshop update does not wipe it. (ConfigManager.cs:9, 14-16; OniAccess/Mod.cs:52; commit 16a5f13)
- No file: defaults, logged. A file that parses to null or throws: defaults with a warning. A non-recoverable YAML error is `Log.Error`. (ConfigManager.cs:17-34, 51-56)
- Saved after every change, with all values written out: the game's bundled YamlDotNet leaves out values equal to the type default, so a true-by-default setting turned off was lost on reload. (ConfigManager.cs:36-49; changes.md 1.1; commit 5cb07f1)
- Changes: WOTR's settings layer in a new file. A bad file is set aside, not overwritten (today the next save overwrites it with defaults). `oni-access-config.yml` is read once to import speech output, voice, rate, volume and custom scanner categories, and never written (end state "Speech, events, settings", "What stays identical for players").

## Translation loading

- After the game's `Localization.Initialize`, the mod loads `translations/<code>.po` from its folder for the current language code; if that file does not exist it tries the part before the first underscore ("ru_klei" becomes "ru"). English or an empty code loads nothing. A missing file is logged as info. (TranslationLoader.cs:6-33; Patches/LocalizationPatches.cs:5-8)
- After loading, `LocString.CreateLocStringKeys(STRINGS.ONIACCESS)` runs again: `OverloadStrings` updates the LocString fields but not the global strings table, and string interpolation reads the table, so mod text came out in English. (Patches/LocalizationPatches.cs:9-13; changes.md 1.1.1; commit 755dc76)
- Shipped translations: es, fr, ko, pt, ru, zh. (translations/)
- Changes: the end state has the game load the translations itself from `LocString` and `.po`, and splits the strings into one file per area without changing keys (end state "Strings").

## Startup announcement

- "Vision Not Included version {0} loaded" is spoken after the language is set, from the `Localization.Initialize` postfix, so it is in the player's language. A reload speaks it again. (Patches/LocalizationPatches.cs:14-15; ModuleMain.cs:114; commit f298b31)
- Before any screen is known, the baseline handler says "Loading". (Handlers/BaselineHandler.cs:9, 22-24)

## Screen lifecycle the screen manager must replace

- Today a screen is found by Harmony patches on its activate or show method feeding `ContextDetector`, which maps a screen type to a handler factory and pushes it. The full list of hooked screens follows in "Screens found by ScreenLifecyclePatches". (Handlers/ContextDetector.cs; Patches/ScreenLifecyclePatches.cs)
- One handler per screen instance, wherever it sits; a screen activated again while its handler is buried is ignored (the main menu activates again under the first-launch intro video). (Handlers/ContextDetector.cs:89-97; changes.md 1.7.3; commit fbfb066)
- Stale handlers are cleared before a push, because a new `Hud` activates from a patch before the per-frame cleanup runs; a second map handler's teardown once destroyed the new cursor. (Handlers/ContextDetector.cs:82-87; commit eb183a2)
- A closing screen pops its handler from the top, or removes it from wherever it is buried. (Handlers/ContextDetector.cs:110-129; commit d633803)
- Every frame, handlers whose screen was destroyed or hidden without a deactivate are removed, except screens managed by show patches (the pause menu hides itself with `SetActive(false)` during the save confirmation) and handlers pushed this frame or last frame (screens are briefly inactive during modal transitions). (Handlers/HandlerStack.cs:233-262; commits 3c3e5f4, a65f782)
- Rebuilding from scratch (mod toggled on, or a reload): every live `KScreen` that is registered and `IsScreenActive()` gets its handler; non-capturing ones (the map) go below capturing ones (menus), then by position in `KScreenManager`'s screen stack. `IsScreenActive` rather than `activeInHierarchy`, because screens that hide by canvas alpha keep their object active. (Handlers/ContextDetector.cs:353-417; commit 4b0cb49)
- A handler that throws while activating is `Log.Error` and speaks "Error, {0} failed" with the screen's name, and is not pushed. (Handlers/HandlerStack.cs:54-70, 93-105)
- Changes: the screen manager reads the game's own screen stack and asks each screen whether it is active, coping with several instances of one class and with screens that are not `KScreen`s (end state "What WOTR does not solve as written"). GraphErrors replaces the failure line (end state "What comes from where").

## Screens found by ScreenLifecyclePatches

Every screen the old code detects, how it is detected, and the quirk that forced it. The screen manager must find each of these another way. Unless stated, a screen is detected by the generic postfix on `KScreen.Activate` and dropped by the generic prefix on `KScreen.Deactivate` (a prefix because `Deactivate` pops the screen and destroys it). (Patches/ScreenLifecyclePatches.cs:59-89; Handlers/ContextDetector.cs:135-344)

### Generic activate and deactivate

- `MainMenu` (a plain `KScreen`): its `Activate` fires before the mod's patches exist, so the first frame finds it with `FindFirstObjectByType<MainMenu>`. It activates again under the first-launch intro video; the second activation must not put the menu over the video. (Input/KeyPoller.cs:45-58; Handlers/ContextDetector.cs:89-97; changes.md 1.7.3)
- `LoadScreen`: the game creates and activates it during `MainMenu.OnSpawn` (force active, activate on spawn) and keeps it active for its save-migration panel; that activation is not the player opening it and must be ignored, or "Save and load" is spoken behind the main menu. A flag is set in a prefix on `MainMenu.OnSpawn` and cleared in a finalizer. (Patches/ScreenLifecyclePatches.cs:41-57, 70-73; changes.md 1.6.1; commit 8b2c73a)
- `ConfirmDialogScreen`, `InfoDialogScreen`, `CustomizableDialogScreen`: one confirm-dialog reader. `GameOverScreen`, `VictoryScreen` and `PatchNotesScreen` use the same reader with a fixed name. (Handlers/ContextDetector.cs:144-145, 210-231)
- `OptionsMenuScreen` and its sub-screens `AudioOptionsScreen`, `GraphicsOptionsScreen` (internal to the game, so found by name), `GameOptionsScreen`, `MetricsOptionsScreen`, `FeedbackScreen`, `CreditsScreen`; `InputBindingsScreen` (key bindings). (Handlers/ContextDetector.cs:147-160)
- Colony setup: `ModeSelectScreen`, `ClusterCategorySelectionScreen`, `ColonyDestinationSelectScreen`; `WorldGenScreen`. (Handlers/ContextDetector.cs:166-179)
- `SaveScreen`, `FileNameDialog`, `ModsScreen`, `LanguageOptionsScreen`. (Handlers/ContextDetector.cs:196-208)
- `BarterConfirmationScreen`: made on demand, not pushed through the screen stack, so a postfix on its own `OnActivate` pushes it as well; the duplicate guard stops a second handler. (Patches/ScreenLifecyclePatches.cs:160-168; Handlers/ContextDetector.cs:249-252)
- `WattsonMessage`, `EventInfoScreen`, `StoryMessageScreen`, `MessageDialogFrame` (its `OnActivate` is declared on the class, so the generic patch fires). (Handlers/ContextDetector.cs:254-261, 327-330)
- `Hud`: the map. It is the one non-capturing screen, so map keys fall through to the game. (Handlers/ContextDetector.cs:268-269)
- `RetiredColonyInfoScreen` (colony summary): detected by the generic patch on first open, but later opens reuse the instance with `Show(true)` and never activate again, so a postfix on its `Show` also pushes and pops; the duplicate guard absorbs the double on first open. (Patches/ScreenLifecyclePatches.cs:342-351; commit a65f782)

### Show-managed screens

These call `Show(false)` (or `OnShow`) during their own setup, so the generic patches skip them (they would push a screen nobody opened) and a postfix on `Show` or `OnShow` pushes on true and pops on false. The stale-handler sweep also leaves these alone when their object is merely inactive. (Handlers/ContextDetector.cs:25-40; Patches/ScreenLifecyclePatches.cs:20-39; Handlers/HandlerStack.cs:244-247)

- `PauseScreen`: patched on `OnShow` (it overrides `OnShow`, not `Show`). It hides itself with `SetActive(false)` while the save confirmation is up and must survive that. (Patches/ScreenLifecyclePatches.cs:224-229; commit 3c3e5f4)
- `VideoScreen`: `OnShow`. (Patches/ScreenLifecyclePatches.cs:231-236)
- `ImmigrantScreen` (printing pod): `OnShow`, which it declares. (Patches/ScreenLifecyclePatches.cs:278-283)
- `PrinterceptorScreen`: `Show`, not `OnShow`, to skip the `Show(false)` in its own `OnActivate`; the game reveals it with `Show()` from `HijackedHeadquarters.ActivatePrintInterface`. (Patches/ScreenLifecyclePatches.cs:285-295)
- `LockerMenuScreen` (supply closet) and `KleiItemDropScreen`: `Show`. (Patches/ScreenLifecyclePatches.cs:113-125)
- `KleiInventoryScreen`: the supply closet's navigator shows and hides it with `SetActive`, not `Show`. First open fires `OnShow(true)`; re-opens fire only `OnCmpEnable`, so that is patched too, guarded by `IsActive()` (false on first open, true after); closing fires only `OnCmpDisable`, which the class does not declare, so `KModalScreen.OnCmpDisable` is patched and filtered by type. (Patches/ScreenLifecyclePatches.cs:127-158; commit e879f80)
- `JobsTableScreen`, `VitalsTableScreen`, `ConsumablesTableScreen`: subclasses of `TableScreen`, a `ShowOptimizedKScreen` that hides by canvas alpha without deactivating; the management menu toggles them with `Show`. One postfix on `TableScreen.OnShow`, filtered by what is registered. (Patches/ScreenLifecyclePatches.cs:238-248)
- `DetailsScreen`: one instance that shows and hides; `OnPrefabInit` calls `Show(false)`. Pushed from `OnShow(true)` only. Dropped from `OnCmpDisable`, because `RootMenu.CloseSubMenus` hides it with `SetActive(false)` and never calls `Show(false)`; `OnCmpDisable` catches both. (Patches/ScreenLifecyclePatches.cs:250-276; commit d222d59)
- `ResearchScreen`: `Show`, because its base `KModalScreen.OnActivate` calls `OnShow(true)` during setup. (Patches/ScreenLifecyclePatches.cs:309-317)
- `SkillsScreen`, `ScheduleScreen` (a plain `KScreen` the management menu toggles with `Show`), `ReportScreen` (its parameter is named `bShow`), `AllResourcesScreen`, `AllDiagnosticsScreen` (both `ShowOptimizedKScreen`; the diagnostics browser is also opened by the mod's Shift+D), `StarmapScreen`, `ClusterMapScreen`: `OnShow`. (Patches/ScreenLifecyclePatches.cs:319-340, 353-367, 418-430)
- `CodexScreen`: overrides neither `Show` nor `OnShow`, and Harmony needs the target declared on the patched type (targeting `CodexScreen` once threw and killed every patch in the mod), so `KScreen.OnShow` is patched and filtered by type. (Patches/ScreenLifecyclePatches.cs:369-378; commit 2c230a0)

### Screens with their own spawn hook

- `MinionSelectScreen`: its `OnSpawn` does not call `base.OnSpawn`, so `KScreen.Activate` never runs; a postfix on `OnSpawn` pushes it. Nothing pops it explicitly: the generic deactivate prefix and the stale sweep do. (Patches/ScreenLifecyclePatches.cs:297-307)

### Screens that are not KScreens

- `ReportErrorDialog` (the game's crash and error dialog) is a plain `MonoBehaviour`: pushed from a postfix on `Start`, popped from a prefix on `OnDestroy` when it is the top handler. (Patches/ScreenLifecyclePatches.cs:393-416)
- `OutfitBrowserScreen`, `MinionBrowserScreen`, `JoyResponseDesignerScreen`, `OutfitDesignerScreen` are `KMonoBehaviour`s shown and hidden by the supply closet's navigator with `SetActive`. Pushed from a postfix on each class's `OnCmpEnable`, only once its `Config.isValid` (it is enabled before it is configured), and not again if its handler is already on top (`Configure` toggles it off and on). The first three are popped from one postfix on `KMonoBehaviour.OnCmpDisable` filtered by type (they do not declare it); `OutfitDesignerScreen` declares `OnCmpDisable` and has its own postfix. (Patches/ScreenLifecyclePatches.cs:466-556)

### Other hooks in the same file that are not lifecycle

These live in the file the end state deletes and need owners of their own (see contradictions).

- `KModalButtonMenu.Unhide` is skipped when its private `panelRoot` is null: a child dialog's close event can fire after the parent menu was destroyed, and the game's own `Unhide` then throws. A game fix. (Patches/ScreenLifecyclePatches.cs:91-111)
- `ClusterMapScreen.ShowInSelectDestinationMode`: when a side screen asks for a destination and the map is already open, no show event fires, so the map's handler is removed and pushed again and the game's private `m_closeOnSelect` is forced on so the map closes after the pick and returns the player to the side screen; when the map was not open, "select destination" is spoken. Also tells the details screen to keep its place when it comes back. (Patches/ScreenLifecyclePatches.cs:432-464; commit 8d66ed7)
- `CodexScreen.ChangeArticle` notifies the codex reader of every article change (player navigation, links, unlock refreshes). (Patches/ScreenLifecyclePatches.cs:380-391)
- `BarterConfirmationScreen.ShowResultPanel` passes the purchase result to its reader. (Patches/ScreenLifecyclePatches.cs:170-180)
- `KleiItemDropScreen.PresentItem`, `OnOpenItemRequestResponse` and `PresentNoItemAvailablePrompt` feed the item-drop reader; on first open they fire inside `Show` before the reader exists, so the item or the "no item" state is held until it activates. (Patches/ScreenLifecyclePatches.cs:182-222)

### Screens pushed from other patch files (for completeness)

- `SecondarySideScreenPatches.cs` pushes the recipe queue, ownables, assignment group and module selection screens (replacing rather than stacking when one is already on top); `BuildMenuPatches.cs` pushes the action menu. These belong to K2 and M2. (Patches/SecondarySideScreenPatches.cs:31-43; Patches/BuildMenuPatches.cs:12, 50)

## Mod toggle (runtime mechanics; X1 owns the feature)

- Off: speak "Vision Not Included off" while speech still works, deactivate every handler, turn the speech pipeline off, then mark the mod off so the router passes everything. (ModToggle.cs:27-37)
- On: mark on, turn speech on, speak "Vision Not Included on", rebuild handlers from the live screens. No state dump. (ModToggle.cs:38-48)
- Gated by the toggle: the router, the poller, the screen lifecycle patches (except the inventory screen's disable hook, `KleiInventoryScreen_OnCmpDisable_Patch`), and the event patches (build menu, diagnostics, impactor, Minnow, resources, sandbox, side screens, secondary side screens, sweeper, trapped duplicants, world, "saved"). Patches that never check the toggle: `AudioMixerPatches`, `HoverSoundPatches`, `ConduitFlowPatches`, `DragToolPatches`, `HoverTextDrawerPatches`, `LocalizationPatches` and the Mac text-field patch. (grep `ModToggle.IsEnabled` in Patches/; Patches/ScreenLifecyclePatches.cs:152-158; Patches/TextFieldPatches.cs)

## Dev server (Debug builds only)

- Inert unless the environment has `ONIACCESS_DEV=1` or the marker file `devserver.enable` exists in the mod's data folder; the marker survives a Steam relaunch, which does not pass the environment on. Loopback HTTP on port 8772, or `ONIACCESS_DEV_PORT`. (OniAccess/Dev/DevServer.cs:40-43, 96-138)
- Keeps the player loop running while the game is unfocused (`runInBackground`), reasserted every frame. (OniAccess/Dev/DevServer.cs:118-122, 143)
- Host routes: `POST /eval` (C# against the live game, REPL state kept between calls), `GET /speech?since=N` (lines spoken since cursor N, as "index: text", first line "cursor: N"; a ring of 500 lines kept in the host so it survives a reload), `GET /screenshot` (writes a PNG and returns its path, waits up to 8 s), `POST /reload` (dispose and load a fresh module, 60 s), `GET /module` (generation, assembly name, file and its write time), `GET /health` and `GET /` ("ok"). Anything else is "[404] method route". (OniAccess/Dev/DevServer.cs:10-36, 162-212; OniAccess/Dev/SpeechLog.cs)
- Work runs on the main thread: a request queues a job and waits up to 30 s ("[timeout] ..."). Only jobs queued before the frame's pump run in it, so a route can let one frame pass between two steps. (OniAccess/Dev/DevServer.cs:83-90, 140-159)
- Module routes, registered on load and removed on dispose: `/gui`, `/input`, `/loadsave`. (Dev/DevModuleRoutes.cs:16-36)
- `/gui`: the game state, the handler stack top first with the active one marked and "captures input" flags, the game's `KScreen` stack top first with "inactive" marks, and the help list. (Dev/GuiInspector.cs)
- `/input` body `key <KeyCode>[+ctrl][+shift][+alt]` injects a Unity key for one frame: `GetKeyDown` and `GetKey` answer true for it and its modifiers that frame, `GetKeyUp` the next frame (without the release the game's controller keeps the key held and ignores later presses). `ctrl` and `alt` are the mod's logical modifiers (`alt` is Command on a Mac); `control`, `option` and `cmd` are the physical keys. `action <Action>` dispatches a game action as key down and key up through the game's input tree, so it reaches the router and the screens. The route returns after the next frame has run. Any other body lists the forms and every action. (Dev/DevInput.cs:10-113; Dev/DevModuleRoutes.cs:38-55; commit e695927)
- Injection does not touch `Input.inputString`, so type-ahead letters cannot be injected with `/input`, and `Input.anyKeyDown` stays the physical keyboard. (Dev/DevInput.cs:33-43; OniAccess/Dev/DevServer.cs:144-145)
- `/loadsave` (body a save path, or empty for the newest save of the current DLC) works only from the main menu, starts the load the way the Resume button does, and blocks until the colony is interactive, up to 180 s, answering "loaded: state | handler | name". (Dev/DevModuleRoutes.cs:57-86)
- Driver mute: any request except `/speech`, `/health`, `/` and `/module` mutes the mod's speech output; every line still reaches `/speech`. It starts muted, since the driver launched the game. The next physical key or click lifts it. (OniAccess/Dev/DevServer.cs:25-28, 69-73, 144-145, 171-172; Speech/SpeechPipeline.cs:33-52; Dev/DevModuleRoutes.cs:20-21)
- `DevApi` gives eval code the module assembly, `Say` through the real speech path, and `Screen()` as "menu", "ingame" or "loading" with the active handler. (Dev/DevApi.cs)
- Changes: ATS's routes `wait`, `log`, `quit`, `state`, `type` and the graph dump are added; F1 gives the tester a way to survive a module error and read it through `/log` (end state "What comes from where"; rewrite-plan "Errors while testing").

## Troubleshooting

- The player log has the answer: `%USERPROFILE%\AppData\LocalLow\Klei\Oxygen Not Included\Player.log` on Windows, `~/Library/Logs/Klei/Oxygen Not Included/Player.log` on a Mac. Mod lines start with `[OniAccess]`. (README "Troubleshooting"; CLAUDE.md "Game log")
- `Log.Error` maps to `Debug.LogError`, which the game's crash reporter treats as a crash. (CLAUDE.md "No silent failures")

## Mod strings used

- `SPEECH.MOD_LOADED`, `MOD_ON`, `MOD_OFF`, `NO_COMMANDS`, `HANDLER_FAILED`; `SEARCH.CLEARED`, `NO_MATCH`; `HELP.NAVIGATE_ITEMS`, `JUMP_FIRST_LAST`, `SELECT_ITEM`, `ADJUST_VALUE` and its three larger forms, `TYPE_SEARCH`, `REVIEW_LINES`, `NOTHING_TO_REVIEW`, `JUMP_GROUP`, `OPEN_GROUP`, `GO_BACK`, `MAC_OPTION`, `MAC_COMMAND`; `HANDLERS.LOADING`; `SPRITES.*`; `VERBOSE.*`. (OniAccessStrings.cs)
