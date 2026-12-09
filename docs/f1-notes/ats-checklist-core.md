# ATS commit checklist: the core layers

Research for F1. For each file F1 ports from WOTR, this lists what ATS changed after it copied the file, with a suggested mark for each commit. Nothing here is code.

## How to read this

- ATS repository: `/Users/rashadnaqeeb/Documents/access-mods/ats-accessibility-mod`. WOTR: `/Users/rashadnaqeeb/Documents/access-mods/wotr-access`.
- The copy arrived in three commits, not two. `16b3e461` brought the host, the dev server, `Input/InputAction`, `InputBinding`, `InputCategory`, `KeyboardBinding`, `OsKeyboard`, `Message`, `TextUtil` and a small `ModuleMain`. `931242e1` brought the UI core, `Screens/Screen`, `ScreenManager`, `ChoiceSubmenuScreen`, `Input/InputManager` and `FocusMode`, byte for byte from WOTR with only the namespace changed. `80a154dc` then cut the WOTR game code, switched the brace style and added the ATS interface rules.
- WOTR has not changed since the copy (its last commit is from November 2026), so WOTR's current file is what ATS started from.
- `80a154dc` reformatted every file (braces on the same line, tabs), so a plain diff of that commit is noise. The "what the copy commits brought" parts below come from a diff with the braces normalised.
- Marks: **apply** (a fix, or part of a named piece), **not needed** (with the reason), **ATS** (specific to ATS: its game, its Input System, its focus mode, its details key and so on), **decide** (F1 has to choose; the reason is given).
- A rule that changes many marks: in ATS and WOTR a caught exception is logged with `Main.Log?.Error` and play carries on. In ONI `Log.Error` ends the session. Many ATS commits add containment (`Safe`, `SafeRead`, `LogOnce`, `GraphErrors.Brief`). Where a mark says "apply the shape", the code path is worth having and the choice between error and warning is ONI's own.

## Screens/ScreenManager.cs

ATS commits after the copy, oldest first.

- `9e2552aa` Loading-screen gate. Adds `public static Func<bool> Suspended`; `Resolve` returns an empty list while it answers true; cleared in `Reset`. Mark: **apply** the hook. It is generic, and ONI has a loading overlay under which no screen should be read. ONI supplies its own test.
- `1dc0b694` Fix every review finding. `Resolve` reads `Layer` through a guard so a throwing `Layer` counts as inactive; `ApplyDiff` commits the new stack in a `finally` so a throwing hook does not make the same screens pop and push again next frame; `KeepStateOnPop`, `StartUnfocused` and `IsPlayerWindow` are read through `SafeRead`; `Safe` becomes `internal` so `Screen` can use it for child hooks; `Suspended` is read through `SafeSuspended`. Mark: **apply the shape**. The `finally` in `ApplyDiff` matters most: without it one throwing `OnPush` repeats every frame.
- `db9b7e53` Controls layer. Adds `public static Func<int> Floor` (the lowest layer that may be active; screens under it stand aside), `Press.Tick()` and `TextEntry.Tick()` at the top of `Tick`, and `TextEntry.Reset` and `Press.Release` in `Reset`. Mark: **decide**. `Floor` exists because ATS stands aside when the game shows a popup no mod screen covers. ONI's screen manager reads the game's own screen stack, so an uncovered game screen on top is the same case; if F1 wants the mod to stand aside there, this is the mechanism. The two `Tick` calls are ATS's control helpers (a held button, typing in a game field); ONI's `UI/Controls` owner decides whether it has anything to tick. The reset calls go with them.
- `898ac59e` Fixes from the first game test. Adds `ReturningFromChild` (true while focus comes back from a child the screen opened, found by walking `OpenedFrom`), so the screen's name is not repeated. Adds `_underFloor`: a screen that left the stack only because it stood aside under the floor keeps its navigation state. Wraps the two `Tick` calls in `Safe`. Adds `LogOnce` (a poll that keeps throwing is logged once, capped at 256 messages) and uses it in every per-frame guard. Mark: **apply** `ReturningFromChild` (it removes a doubled screen name). `_underFloor` goes with `Floor`. `LogOnce` is **not needed** for errors in ONI, since the first error ends the session; it is still the right shape for anything ONI makes a warning in a per-frame path.
- `4ab8ced7` A screen that gets focus back does not say its name again. Adds `Regained` and the `_hadFocus` set, `Forget(screen)` called from `PopTree` and from `Screen.RemoveChild`; `SyncFocus` sets `Regained = cur != null && !_hadFocus.Add(cur)`; both cleared in `Reset`. Mark: **apply**. Doubled speech: without it every dialog closed over a screen repeats that screen's name.
- `b7229fac` The stack holds still for the frame a view arrives in. Adds `NoteArrival()` (called from a view screen's `IsActive` on the frame its view appears) and `_arrivalFrame`; in such a frame `Tick` skips `ApplyDiff` and `SyncFocus`, and gives no `OnUpdate` to a focused screen whose outer screen is already gone from the desired list. Mark: **decide**, leaning to not needed. It exists because ATS's `ViewScreen` waits one frame for the game to fill a new view in, and a popup swapped for another would otherwise let the screen under both be read in between. It only matters if ONI's screens also delay their own arrival by a frame. If ONI ever sees "screen A closes, B opens one frame later, the screen under both is read in between", this is the fix.
- `a943f653` A screen leaving in a held frame is not watched. In a held frame with the focused screen already gone, `EnsureFocus` is skipped, so LiveWatch does not read "disabled" for controls that are disappearing. Mark: goes with `b7229fac`, same decision.
- `d469dca1` Mod windows play the game's popup and button sounds. Adds `WindowSounds()` and `_windows`, called from `Tick` after the second `SyncFocus`. Mark: **ATS**. It calls ATS's own sound manager. If ONI wants an open and close sound for mod windows it is new code with ONI's sounds; the rule worth keeping is "compare once a frame, so one key plays one sound".
- `b8ae11e9` A view that turns to a new subject restarts its screen in place. Adds `Restart(screen)`, `_restart`, `ApplyRestarts()` (called between `ApplyDiff` and `SyncFocus`) and `OuterOf`. A restart unfocuses the screen if it is focused, calls `Navigation.Attach(null)`, pops it, clears its navigation state even if it keeps state on pop, and pushes it again, so its name is spoken and focus goes to the top, without the screen under it being read. Mark: **apply**. ONI's details screen is one instance that retargets when the player selects another building or duplicant; this is exactly that case.
- `20d9678c` Core fixes from the rules audit. In this file: `Layer` is read with a plain `try` in the loop, not through `SafeRead(() => s.Layer, ...)`, which allocated a closure per active screen per frame. Mark: **apply**. Per-frame garbage.
- `013368f7` Lag. `Safe` formats the exception's stack only for a fault not logged before (keyed by `GraphErrors.Brief(e)`), not on every frame it repeats. Mark: **apply** with GraphErrors if any guarded hook can throw repeatedly without ending the session; otherwise not needed.
- `4095258b` Far less garbage. See the section on this commit below. Mark: **apply**.

What the copy commits brought to this file (not explained by any later commit):

- `Register` refuses a null screen and a duplicate `Key` (logs an error, keeps the first). In ONI a duplicate key is a programming error and should end the session.
- `Registered` list exposed.
- `Tick` wraps `OnUpdate` in `Safe`, and `SyncFocus` wraps `OnUnfocus` and `OnFocus` in `Safe`. WOTR calls `_focused?.OnUnfocus()` and `Current?.OnUpdate()` bare.
- `IsPlayerWindow` becomes a property on `Screen`. WOTR's version is a string test on the key (`service.` prefix or `overlay.modlog`).
- `Reset()`: unfocus, pop every screen top to bottom with children first, forget every registration, clear `_focused` and `PreviousFocused`. Called from the module's `Dispose`. WOTR has no reset: it has `Initialize()` with `if (_registered.Count > 0) return`. **Apply**: without `Reset` a reloaded module either keeps the old module's screen objects or registers twice.
- `Initialize()` and its screen list are gone; each area registers its own screens from its registration class.

What WOTR's file has that must not come along:

- `using Kingmaker...`, `Initialize()` with its 60 registrations, `RegisterServiceWindow`, `RC()`.
- `IsPlayerWindow(Screen)` by key prefix. The idea (closing a window the player opened from the map lands back on the map, not on the HUD control that opened it: the `Blur()` at the end of `SyncFocus`) is generic and ATS kept it.

## Input/InputManager.cs

ATS commits after the copy, oldest first.

- `1dc0b694` Fix every review finding. Injection code goes behind `#if DEBUG`. Adds the type-ahead rule: while the navigator's type-ahead is live, a binding in a category ranked below UI on a key that types a character is taken out of the live set (`_typeaheadShadowed`, `TypeaheadLive()`, `TypesCharacter(binding)`). Adds `StandingDown`. Mark: **apply** the `#if DEBUG`. The type-ahead rule: **decide**. In ONI the game's own letter hotkeys are not the mod's bindings, so this rule only covers mod actions on bare letters in a lower category (map keys under an open menu). If a menu can be open with the map's category still live below it, ONI needs the rule; the router also has to consume the letter so the game does not act on it.
- `8e88ef6d` Mod menu. Adds `IsLive(InputBinding)`. Mark: **apply** if the mod menu's key list is taken from ATS (it marks which keys are live now); harmless otherwise.
- `8785db85` A long frame no longer fires a key repeat. The repeat timer changes from an absolute time (`NextRepeatTime` against `Time.unscaledTime`) to a countdown in held time (`RepeatCountdown`, `RepeatArmed` on `InputAction`), and one frame counts for at most 0.1 seconds. Mark: **apply**. Without it a slow build on the very key press being handled looks like the key was held, and fires a second step the player never asked for. This is a real doubled-action bug and ONI's large screens (codex, research) will hit it.
- `6c57c54b` Key help on the question mark. Adds `CharBinding` handling: a character binding is skipped while typed characters belong to someone else (`CharactersFree()`, `Screen.TakesTypedText`, the navigator's `Searching`). Mark: **decide**. `CharBinding` exists so "?" works on every keyboard layout. ONI's context help key is not a typed character today. Not needed unless ONI binds a key by its character.
- `e2272db3` Question mark: the key that types it runs no other command. `Tick` dispatches a typed-character action first and returns. Mark: goes with `6c57c54b`.
- `4552015d` Keys live only with their own map loaded. Adds `MapAnywhere` (a category live whatever screen is up while a map is loaded) and `LoadedMap()`. Mark: **ATS** as written (its two maps). The idea is close to ONI's need for map keys that stay live under panels; ONI's selective consumption is designed by F1 and may not need a category for it.
- `26010b06` Strings name the keys the player has set. Adds `KeyOf(actionKey)` and `KeysOf(...)` for sentences that tell the player what to press. Mark: **apply**. ONI's rule is never to name a key as a fixed letter, and this is the helper for that. The "none" string becomes a `LocString`.
- `90a7fa46` Shift+letter jump keys over the HUD. Adds `ShiftLetterBound`; `TypesCharacter` stops claiming Shift+letter. Mark: **ATS** (removed again by `500e3eec`).
- `7f4200a6` `Screen.JumpKeys`. Adds `AddJumpKeys()`: the focused screen may name one more category whose Shift+letter bindings are live where no live key holds the chord. Mark: **ATS**.
- `b2bb302e` Keys pressed and released within one frame. In this file only `KeyTaps.Shutdown()` in `Reset`. Mark: **ATS** as code (it listens to Input System events). See `KeyTaps.cs` below for the problem it solves, which ONI may also have.
- `500e3eec` Only bare letters and Space belong to the search. `TypesCharacter` is narrowed to unmodified letters and Space, plus punctuation keys only where the layout has a letter on them (`LayoutHasLetter`, an Input System call); `ShiftLetterBound` removed. Mark: the rule is **apply** if the type-ahead rule is taken (digits, punctuation and anything with a modifier stay free for other bindings); `LayoutHasLetter` is **ATS** and has no legacy-input equivalent.
- `4095258b` Far less garbage. See below. Mark: **apply** the two `RebuildLive` changes; the `AddJumpKeys` change is ATS.

What the copy commits brought:

- `TypingInGameField` (a `Func<bool>` set by the layer that knows the game's text fields) and `SuppressInput` (a static bool), replacing WOTR's direct calls to `Game.Instance.RootUiContext.IsInInputField` and `UI.TextEntry.SuppressInput`. **Apply** the hook shape; ONI sets it from its own text-field test.
- `Register` throws on a duplicate action key. **Apply**.
- `Find(key)`, `ActiveCategories`, `IsLive(category)`. **Apply**; the dev `state` route and the key help use them.
- `screen.InputCategories` may be null.
- `StandDownReason()` in place of two early returns, so the dev route can say why a key did nothing.
- `Dispatch(action)` as the one dispatch point, real or injected, with a `try` around it. WOTR dispatches inline with no guard. **Apply the shape**: one point is what makes injection honest. Whether a throwing handler is an error is ONI's rule (it is: the player's key did nothing).
- Injection: `Inject(actionKey)`, `InjectText`, `LastInjectOutcome`, `PendingInjections`, `DrainInjection` (one injected action per frame, under the same live and shadow rules as a real key), `ShadowOwner`, `Injecting`. **Apply**: the dev routes `type` and `state` and the tester's key injection rest on it.
- `Reset()` clears actions, live state, hooks and the injection queue, called from `Dispose`. **Apply**: reload leak otherwise (every action registered twice).
- `TypedText.Tick()` at the top of `Tick`. **ATS** (Input System text events); ONI reads `UnityEngine.Input.inputString`.

What WOTR's file has that must not come along:

- `using Kingmaker` and `IsTypingInTextField()` reading `Game.Instance.RootUiContext`.
- Nothing else. The file is otherwise generic. Note for ONI: `Tick` returns early "with focus mode off only Global is live, so the game keeps its own keys". ONI has no focus mode; the equivalent is the router asking the input manager whether a key is one of the mod's right now, which `IsLive(binding)` and `_live` already answer.

## Input: the other shared files

### InputAction.cs

- `6ee499b2`, `4552015d`: comment changes and removal of the unused `JustPressed`, `Held`, `Released` properties and of `Group`/`Grouped`. Mark: **not needed**. WOTR's settings tree uses `Group`; keep WOTR's unless ONI's key list drops it too.
- `635f1e45` `RepeatingWhen(Func<bool>)`: an action repeats while held only while a condition holds, asked each frame. ATS uses it for Backspace (repeats where it deletes typed text, not where it is the right click). Mark: **not needed** for that use, since ONI has no right-click key. Cheap to carry if type-ahead wants a repeating Backspace only during a search.
- `8785db85` `NextRepeatTime` becomes `RepeatCountdown` and `RepeatArmed`. Mark: **apply** (the long-frame repeat fix, see InputManager).
- `ad7d5293` `HelpKey`/`HelpAs` (several actions share one line of the key help) and `IsFixed`/`Fixed()` (navigation keys cannot be rebound and no other action can take their keys). Mark: **decide**. The end state says every mod key can be rebound, which argues against `Fixed`. `HelpAs` is worth having if ONI's generated help groups "Up, Down, Left, Right" on one line.
- Copy commits: `Label` becomes `LabelKey` with `DisplayLabel => Loc.T(LabelKey)`; `AddBinding(Key, ...)` on the Input System enum; the Mac Cmd overload removed. For ONI the label is a `LocString`, the key type stays `KeyCode`, and the Cmd overload stays (see below).

### InputBinding.cs

- `6c57c54b` adds `case "char"` to `Deserialize`. Mark: goes with `CharBinding`.
- `4552015d` removes `Released()`. Mark: **not needed**, but note ONI's router consumes key-up events, so check whether anything in ONI asks a binding for its release before dropping it.

### InputCategory.cs

- `4552015d` adds `SettlementAnywhere` and `WorldMapAnywhere`; `500e3eec` adds `BuildingPanel`. Mark: **ATS**.
- Copy commits: WOTR's categories `Exploration`, `InGame`, `WorldMap`, `Windows`, `Formation`, `LocalMap` replaced by `Settlement`, `WorldMap`, `Placement`. ONI defines its own list; only `Global` and `UI` are shared.

### KeyboardBinding.cs

- `1dc0b694`, `912630a5`, `29164ba3`, `3fb4dfa9`, `81e40e9a`: `KeyName` built up in steps: a string-table name for keys that type no character, the digit row as digits in every layout, punctuation named by the character the layout has on that key, spoken sign names (`Signs`, `SignName`), `Sayable` for layouts whose key names are lone combining marks. Mark: **ATS** as code (all of it reads `Keyboard.current[key].displayName` from the Input System). The need is real in ONI too: a key name must be speakable and in the player's language. The game has `GameUtil.GetKeycodeLocalized(KKeyCode)` (used by its own bindings screen), which is the game's text and therefore the first choice.
- `4552015d` removes `Released()` and tests the key before the modifiers. Mark: **not needed**.
- `b2bb302e` `JustPressed` goes through `KeyTaps.Pressed`. Mark: **ATS** (see KeyTaps).
- `ad7d5293` `Named(string key)`: this combo's modifiers with another name in the key's place ("Ctrl+arrow keys"), for grouped help lines. Mark: goes with `HelpAs`.
- Copy commits: `KeyCode` to the Input System `Key`; `Cmd`, `MacCmdKey` and `CmdHeld` removed; `ModifiersMatch` without Cmd.

What WOTR's file has that ONI must keep, and ATS dropped: the Mac's Command key. WOTR's `KeyboardBinding` has `Cmd`, `MacCmdKey(KeyCode)` (the arrows and the number row move from Ctrl to Cmd on the Mac, because Ctrl+arrows and Ctrl+digits belong to macOS) and `CmdHeld`, all gated on `MacNative.IsMac`; `InputAction.AddBinding` applies the rule to defaults. ATS is a Windows build run through Wine, so its copy replaced `MacNative.IsMac` with `false` and then deleted the code. ONI runs natively on the Mac and has its own rule, recorded in `rewrite-must-not-lose.md`: Command is swallowed, and the mod's logical Alt is Command. That is not WOTR's rule (Ctrl becomes Cmd for arrows and digits). **Start from WOTR's version here, not ATS's, and replace WOTR's Mac rule with ONI's.** ATS's version has no Mac modifier at all.

### OsKeyboard.cs

- `4552015d` removes `Refresh()`. Mark: **not needed**.
- Copy commits: `LoadMac()` and `ReadGlobalDefault` removed (they read `InitialKeyRepeat` and `KeyRepeat` with `/usr/bin/defaults`). **Take WOTR's version**: ONI needs the Mac path. Two things to check in WOTR's `ReadGlobalDefault`: it starts a process and waits up to two seconds, once, on first use; and its `catch { return -1; }` is an empty catch that ONI's rule forbids (it should warn: the player only loses their own repeat rate).

### New in ATS: CoreInput.cs

Registers the Global and UI actions. WOTR registers them in `ModuleMain`. Commits `9ab5ee50`, `6ee499b2`, `635f1e45`, `6c57c54b`, `4552015d`, `b2bb302e`, `0b5956c8`, `e64e1d69`, `d39da64c`, `ad7d5293`, `e59046f0` all change which keys ATS binds (Shift and Ctrl with Enter and Backspace, Space for details, F2 for look, the question mark, Ctrl+Up and Down for headings, Shift+I). Mark: **ATS** as a list of keys. Two things are worth taking:

- The file itself as the place for the shared registrations, out of `ModuleMain`.
- `6ee499b2`: Left and Right carry extra bindings with Shift and with Ctrl on the same action, so the navigator sees one action and reads the held modifier for the step size. ONI needs four step sizes (plain, Shift, Ctrl, Ctrl+Shift), so the same pattern with one more binding.
- `0b5956c8`: `ui.regionPrev` and `ui.regionNext` on Ctrl+Up and Ctrl+Down work in every list that has headings. WOTR has region keys already; check the binding does not collide with a game hotkey ONI leaves live.

### New in ATS: KeyClashes.cs (named piece: the key clash test)

Pure logic with no Unity types, tested by `tests/KeyClashesTests.cs`.

- `91446d35` creates it. `Clash(a, b)`: two categories clash when they are the same or one is live whenever the other is (`Covers`). `GiveWay(all)`: after the saved keys are loaded, a default that collides with a key the player gave to another action gives way, unless that would leave an essential action with no key. `ActionKeys` is the plain record it works on. Called from `Screens/Mod/KeyRebinding.GiveWay()` at load (`ModuleMain`), and `KeyRebinding` uses `Clash` to refuse or steal on rebind.
- `ad7d5293` adds `Fixed` to `ActionKeys` (a fixed action never loses its key).
- `500e3eec` adds the `BuildingPanel` case to `Covers`.

Mark: **apply** the file and its test. `Covers` is the only part that names categories and is rewritten for ONI's category list. Note what the test does not do: it does not check the registered defaults against each other. If F1 wants "no two default bindings clash" as an offline test, that is a new test over the registrations using `Clash`; in ATS that check runs only at rebind time.

ONI adds a clash class ATS does not have: a mod key against a game hotkey the mod leaves live. `KeyClashes` knows nothing about that.

### New in ATS: KeyTaps.cs

- `b2bb302e` creates it: it listens to Input System events and records keys that went down this frame, because a key pressed and released between two frames leaves no trace in polled state. Two sources: a screen reader that takes a key and posts it on (Macaw with Tab), and a quick press at a low frame rate. A tap counts only when it is the one key of its frame and the frame was under 0.25 seconds.
- `59dae216` a key keeps the modifiers it was pressed with, even when the modifier comes up in the same frame.

Mark: **ATS** as code. The problem is worth a test in ONI: legacy `Input.GetKeyDown` is set from OS events between frames and does report a press and release inside one frame, so ONI is probably unaffected, but Macaw posting Tab on the Mac is exactly the case and ONI supports Macaw. Ask the tester to check Tab with Macaw at a low frame rate.

### New in ATS: TypedText.cs and CharBinding.cs

- `TypedText` (`80a154dc`, `1dc0b694`, `6c57c54b`, `9b31dd29`): one buffer of the characters typed this frame, fed by `Keyboard.onTextInput` and by dev injection, read by type-ahead. `Consume(c)` takes a character and drops its repeats while the key stays down; `SpendKey()` drops the letter of a key that just moved focus into a menu, so a map key's own letter does not start a search; `EndFrame()` drops anything unread; `Shutdown()` removes the keyboard subscription on dispose.
- `CharBinding` (`6c57c54b`): a binding on a typed character.

Mark: the event subscription is **ATS**. The buffer as the one typed-text source is worth keeping in ONI over `UnityEngine.Input.inputString`, for two reasons: the dev route `type` injects into the same buffer, so tests drive the same path as real typing, and `SpendKey` is a real fix ONI will need (a mod map key that opens a menu must not start a type-ahead search with its own letter). The type-ahead helper owns the reader side; F1 owns the buffer.

## Screens/Screen.cs

ATS commits after the copy, oldest first.

- `1dc0b694` Fix every review finding. `PushChild` runs the child's `OnPush` through `ScreenManager.Safe`; `RemoveChild` runs `OnPop` and `Navigation.ScreenClosed` through `Safe`, so the unlink below them always runs and the chain never keeps a half-removed child. Mark: **apply the shape**. The point is the order: unlink even if a hook throws.
- `898ac59e` Fixes from the first game test. `OnFocus` returns without speaking the name when `ScreenManager.ReturningFromChild`. Adds `OpenedFrom` (the screen that pushed this one, kept after the child is removed), set in `PushChild`. Mark: **apply**. Doubled speech: closing a dropdown list repeated the screen's name.
- `4ab8ced7` Regained focus. `OnFocus` also returns when `ScreenManager.Regained && !StartUnfocused` (a map that comes back unfocused still says its name, since the name is all there is to hear). `RemoveChild` calls `ScreenManager.Forget(child)`. Mark: **apply**.
- `d469dca1` `IsModWindow`. Mark: **ATS** (goes with `WindowSounds`).
- `6c57c54b` `TakesTypedText`. Mark: goes with `CharBinding`; not needed otherwise.
- `83705783` `InvokeAction(string id)` loses its `args` parameter, with `ElementAction`. Mark: **not needed**. Keep WOTR's signature unless F1 also simplifies `ElementAction`.
- `7f4200a6` `JumpKeys`. Mark: **ATS**.
- `922ea2ac` `Wrap` removed: Tab wraps on every screen. Mark: **decide**. It is an interface rule, not a fix. Today's ONI behaviour for Tab at the last part of a screen decides it.
- `cc4681f2` `OnStopGone()`: on a map screen, the Tab stop focus was in has emptied and nothing is focused now. Mark: **decide**, see the navigator's part of the same commit.
- `d1821bce` `EnterDoesOnlyOption`, `89f17965` `HasCloseBeside`, `9975dc6e` `DefaultOption`: Enter on a plain text line presses the screen's only control, or its declared default. Mark: **decide**. An interface rule ATS added for message popups ("Enter does the only option from anywhere in a window"). ONI's dialogs have real buttons the player lands on; not needed unless the owner wants the rule.
- `e64e1d69` `LookThings`, `6fa5c469` `LooksStopHere`: the F2 "what it looks like" key. Mark: **ATS**.

What the copy commits brought:

- `AllowsGameAction(string actionName)`: whether a game input action still reaches the game while this screen has the keyboard. It serves ATS's focus mode, which blocks all game keys. Mark: **ATS**; ONI works the other way round (the game keeps its keys, the mod consumes only its own).
- `IsPlayerWindow` as a virtual property.
- `GetHelpMessages()` removed (help comes from the registrations).
- `UiAndWindows` removed.

What WOTR's file has that must not come along:

- `UiAndWindows` and the `InputCategory.Windows` it names.
- `GetHelpMessages()`, if ONI's help is generated from the registrations as the end state says.
- Comments that name WOTR screens (formation window, dialogue, exploration).

Note for ONI's speech rule: `OnFocus` calls `Tts.Speak(ScreenName)` queued. A screen name is something the game started unless a key opened the screen; F1 decides which kind of line it is.

## Screens/ChoiceSubmenuScreen.cs

- `83705783` `ElementAction(ActionIds.Back, () => Close())` without a label. Mark: goes with `ElementAction`.
- `922ea2ac` no `Wrap = true` (every screen wraps). Mark: goes with the Tab wrap decision.
- `d39da64c` comment only (Space, not F1). Mark: **ATS**.
- `7c73e576` a `look` callback per option for F2. Mark: **ATS**.
- `38974a69` an `about` callback: option i's description, added as a tooltip part and spoken with it. Mark: **apply**. ONI speaks tooltips with the item, and dropdown options in ONI have tooltips.

What the copy commits brought: `tooltip` renamed `details` (`OnTooltip` became `OnDetails` in the graph); `_options` defaults to an empty list; the WOTR click sound on open (`UiSound.Play(Kingmaker.UI.UISoundType.ButtonClick)`) removed; `GraphNodes.Position(i + 1, count)` no longer added by the screen.

What WOTR's file has that must not come along: the `UiSound.Play(Kingmaker...)` call. Everything else is generic. ONI has no details key, so the `tooltip`/`details` callback has no key to fire it; leave the parameter out, or keep it unused for a later use.

## ATS's own screen bases (not in WOTR)

These are not shared files, so there is nothing to mark, but two of them carry fixes that reach into the shared core:

- `Screens/ViewScreen.cs`: a screen over one game view object. It finds the view at most twice a second while missing (`LocateEvery = 0.5f`, "finding scans the scene") and keeps only the reference. It delays its own arrival by one frame, calls `ScreenManager.NoteArrival()` then, and calls `ScreenManager.Restart(this)` when the view object is swapped or its `Subject` changes. This is the caller for `b7229fac` and `b8ae11e9` above. ONI's screens over the game's `KScreen` stack need the `Subject` idea for the details screen.
- `Screens/PopupScreen.cs`: a `ViewScreen` over the game's popup list. Its `Locate` is the function `4095258b` fixed (see below). `IPopupScreen.Claims` and `PopupScreens.Floor` are how "a popup no mod screen covers makes every screen under it stand aside" is decided.
- `Screens/TooltipScreen.cs`, `Screens/Layers.cs` (named layer constants: `Layers.Panel`, `Layers.Popup` and so on). `Layers` is worth copying as an idea: WOTR writes layer numbers by hand in each screen.

## UI/GraphNavigator.cs

49 ATS commits. WOTR's file is almost entirely generic; the game-specific parts are listed at the end. Commits oldest first.

- `1dc0b694` Fix every review finding. (1) `GraphErrors.OnError` is hooked to a per-screen `LogOnce` in the constructor. (2) `BuildRender` catches a throwing `Screen.Build`, logs once and returns null, so the screen reads as empty and the tick goes on. (3) Injection branches behind `#if DEBUG`. (4) `TypeaheadLive` property; `TickTypeahead` stands down when `InputManager.StandingDown`. (5) `FiredFromSearchKey(action, arrows)`: Up and Down are reserved for the search only while it has results. (6) `SearchTextOf` catches a throwing `SearchText` and uses `GraphAnnouncer.FirstPartText`. Mark: **apply**. (1) and (2) are the navigator's half of GraphErrors. For ONI a throwing `Build` is an error by the rule (the player loses the screen). (5) is a real fix: in WOTR an arrow pressed during a search with no results is swallowed.
- `f992366f` LiveWatch. The inline `WatchLive` loop is replaced by the `LiveWatch` class (`_live.Poll(node, time)`, `Rebaseline()`, `Activated(id, time)`); Enter and the secondary key call `Activated` before acting, so a control that goes disabled because of the press stays silent. Mark: **apply** (named piece). Note WOTR's loop has `try { v = anns[i].Text?.Invoke(); } catch { }`, an empty catch; it goes away with this change.
- `fb064e13` FocusStop and FocusNode from an unfocused screen. `Blur` clears `_pendingStop`; `EnsureFocus` treats a pending stop like a pending focus; a request whose target is not in the render puts an unfocused screen back to unfocused instead of leaving the start node seated as a side effect of the rerender. Mark: **apply**. ONI's map keys that enter a HUD part at a named stop are this case; without it a failed request silently moves focus onto the first control.
- `6ee499b2` Plus and Minus gone. Removes ATS's own `ui.increase` and friends; Left and Right adjust before any navigation, Shift read from the keyboard for the large step. Mark: the removal is **not needed** (WOTR never had those actions). The Shift read is the hook for ONI's four step sizes; WOTR's `VtableAdjust(sign)` always passes `large: false`.
- `635f1e45` Enter on a group with no activation expands or collapses it (`_graph.ToggleExpanded()`); `SecondaryRepeats`. Mark: **apply** the Enter part (it needs `KeyGraph.ToggleExpanded`, in the graph helper's area). `SecondaryRepeats` is **ATS** (Backspace as right click).
- `d062d93b` After the secondary key, the node's `SecondaryText` or `StateText` is spoken at once. Mark: **ATS** (no right-click key in ONI).
- `ca4d4e4b` A screen that gets focus back has its focused node at once. `Attach` rerenders immediately when the state has a remembered cursor, and `OnInputJustPressed` rerenders first when there is a remembered cursor but no render. Mark: **apply**. Lost key: in WOTR, after a dialog closes over a screen, `HasFocus` is false and `_graph.CurrentNode` is null until the next idle render (up to 6 frames), so a key pressed right then falls through or does nothing.
- `cb231342` Fix for the commit above: it had set `_lastIdleRender = int.MinValue`, and `frameCount - int.MinValue` overflows to a negative number, so the throttle said "too soon" and the landing was never read. Replaced by a `_renderDue` flag. Mark: **apply** with `ca4d4e4b`. WOTR's field also starts at `int.MinValue`; it is harmless there only because the first `EnsureFocus` always has `CurKey == null`. Do not keep that initial value.
- `04f222a2` Focus coming back to the control it left reads that control alone. `_spokenOn` (per live screen, the control last read before focus went elsewhere) and `_returnKey`; on return the differ speaks `GraphAnnouncer.LeafText(node)`, not the full entry path. Cleared in `ScreenClosed`. Mark: **apply**. Doubled speech: without it, closing a dropdown or a dialog re-reads the control's list, group and tab.
- `a943f653` `Answered(node, text)`: speaks a press's answer, rebaselines, and tells LiveWatch the press was answered (`_live.Answered`), so a shape change that answers a press is not read again. Mark: **apply** with LiveWatch.
- `6c57c54b` `Searching` property. Mark: goes with `CharBinding`.
- `06cf8cc6` A button greyed by the player's own press is read on return without "disabled". `_pressedHere`, `_pressedOn`, `_returnPressed`; on return to the pressed control the leaf text leaves out the enabled part and LiveWatch is told it was activated. Mark: **apply** with `04f222a2`. It is small and removes a false "disabled".
- `20d9678c` Rules audit. (1) A build that keeps throwing for more than 0.5 seconds shows what it declared before the throw (`GraphBuilder.Salvage()`), and while builds fail they run at the idle pace, not every frame (`BuildFailing`, `_failingSince`). (2) "No details" interrupts. Mark (1): **decide**. Under ONI's rule the first throwing build ends the session, so salvage has nothing to do. If F1 makes a throwing build a warning for some class of screen (a Workshop mod's side screen), salvage and the idle pace both matter: without the pace limit a failing build throws and allocates every frame.
- `d627fe28` Type-ahead: Backspace edits a live search; a search goes stale two seconds after its last key (`SearchEditWindow`, `SearchFresh`, `SearchKeyNow`, `SearchBackspace`). Mark: the type-ahead helper's call. The staleness rule is worth having in ONI either way: without it a search stays "live" and keeps swallowing the keys it reserves until some other key clears it.
- `ce600e30` Rules audit. Removes `_pendingAnnounce`, `AnnounceCurrent`, `FocusedStopKey`, `PlayHover`, `regionEntry`. Adds the unmatched-letters rule for type-ahead. Adds the return hold: the control the player pressed to open what just closed is read three frames later, once, so the game has filled in the result (`ReturnHoldFrames`, `_returnHoldUntil`). Mark: the removals are **not needed** (check each for a WOTR caller ONI keeps). The return hold: **apply** with `06cf8cc6`. It fixes stale speech: the player picks from a dropdown and hears the old value on return.
- `d4469f2a`, `6b86f360` Type-ahead details (the last Backspace says "search cleared"; `Searching` respects staleness). Mark: type-ahead helper.
- `90a7fa46` Shift+letter skip in `TickTypeahead`. Mark: **ATS** (removed by `500e3eec`).
- `b2bb302e` `KeyTaps` in the search's Escape and arrow reads; `FiredFromSearchKey` also accepts `JustPressed`. Mark: **ATS** as code. The `Held() || JustPressed()` change is worth checking on legacy input: a key that is down and up in one frame is `JustPressed` but not `Held`.
- `922ea2ac` Tab wraps on every screen. Mark: **decide** (see Screen.cs).
- `f2227e88`, `1053fdef` `FocusShow.Moved(FocusedControl)` on every focus move: plays the game's hover sound, highlights the control and scrolls it into view. `FocusedControl` exposes the game object behind the focused node. Mark: **apply** the hook, with ONI's own `FocusShow`. ONI's legacy mod already plays hover sounds; the gain is one place for it. WOTR's `PlayHover` and `UiSound.Hover()` are the same idea tied to WOTR's sounds.
- `cc4681f2` Focus never drifts from an emptied HUD stop into another. In `EnsureFocus`, on a `StartUnfocused` screen, when focus moved by itself to a node in a different stop because the old stop no longer exists, the navigator blurs and calls `Screen.OnStopGone()`. Mark: **apply**. It is the rule "if the game changes a list under the player, focus stays on the same item, or lands on its neighbour and says so" applied to a whole stop disappearing on the map screen. Without it focus jumps silently to another part of the HUD and the next Enter acts there.
- `ef82c259` Typing finds what is inside closed groups. `BuildRender(screen, forSearch)` sets `GraphBuilder.ForSearch`; `RebuildSearchScope` builds a second render with closed `SearchInside` groups opened; `OpenFor(result)` opens the groups a result is in and closes the ones the previous result opened. Mark: **apply**, with the type-ahead helper. This is one of the search scopes the end state says the foundation must build ("search over leaves that have not been opened yet").
- `d1821bce`, `89f17965`, `9975dc6e` `OnlyOption()` and `Press(node)`: Enter on a plain line presses the screen's only control or its default. Mark: **decide** (see Screen.cs).
- `92f0062c` A search result inside a group is announced from the group, so the group opens without being named. Mark: **apply** with `ef82c259`.
- `ca88ee23` Tab does nothing on a screen with one stop (it does not re-read the stop). Mark: **apply** if Tab wraps; with WOTR's no-wrap rule the case does not arise.
- `e64e1d69`, `6fa5c469` `ui.look` (F2). Mark: **ATS**.
- `6dc11bec` The lists around a map start at the top each time. `Blur` calls `_state.Forget()`; `Enter(stopKey)` on a `StartUnfocused` screen clears the expansion set and the stop memory before landing. Mark: **decide**. An interface rule for the map's HUD parts: a window keeps the player's place, the lists around the map do not. ONI's top-bar and HUD parts are the same kind of thing.
- `d39da64c` comment only. Mark: **ATS**.
- `bc63df50` `FocusedStop` property. Mark: **apply** if a screen needs to ask which stop has focus (it replaces WOTR's `FocusedStopKey`, which `ce600e30` removed).
- `1033e7bb` Groups as submenus. `KeyGraph.RenderAll`, `Submenus` (on when `GraphAnnouncer.SubmenuText` is set), `Side(tr)`, `InSubmenu`, `StepSubmenu`, the submenu branches in `Arrow`, `JumpEdge`, Enter, the region keys and the search scope (`EveryLevel`, `FocusInSubmenu`). Mark: **apply** (named piece). In ATS it is a player setting; in ONI it is the engine for tree screens that drill one level at a time, so F1 decides whether it is per screen or global.
- `e3948285` Lists go round at their ends (`_graph.Wrap(dir)`, `MoveResult.Wrapped`, `FocusShow.Wrapped()` plays a click). `fb2dc993` makes it a setting (`KeyGraph.Wraps`). Mark: **decide**. An interface rule; ONI today decides.
- `1d2c268f` Left and Right at the end of a value stay silent: the adjust runs inside `ControlNodes.Step(...)`, which holds back the "nothing changed" repeat. Mark: **apply** the behaviour in ONI's own control helper: a slider at its limit should not repeat its value on every key repeat.
- `a9dc0644` `FocusNode(id, quiet)`: the next landing on that node is not spoken. This is WOTR's `announce: false` under another name, which `ce600e30` had removed and this commit brought back. Mark: **not needed**; WOTR's `_pendingAnnounce` already does it. Note the difference: WOTR marks the node as spoken at focus time; ATS suppresses at announce time, which also survives the return hold.
- `129e7294`, `d561f9d3` A pressed button that goes away: wait 0.1 seconds for the screen it opened before reading what focus fell to (`_acted`, `Acted(id)`, `AwaitingScreen`, and `_renderDue = true` while waiting). Mark: **apply**. Stale and doubled speech: the player presses a button, the button disappears, focus falls to a neighbour which is read, and then the screen the button opened is read over it. ONI has many such buttons (a list entry that opens a dialog and is removed).
- `782f60b6` `ComposeMove` sets `GraphSheet.From` around the compose call so a table cell can say only the row or the column that changed. Mark: **apply** with the `GraphSheet` change of the same commit.
- `500e3eec` A letter with Shift is a command key, never a search letter (except where Shift types a different letter, as in Thai); `FiredFromSearchKey` ignores Shift bindings. Mark: **apply** if ONI binds mod keys on Shift+letter while a menu is open; type-ahead helper otherwise.
- `013368f7` `LogOnce(screen, message, full)`: the key is the brief message, the stack is written once. Mark: **apply** with GraphErrors.
- `e46e8493` `GraphBuilder.UnnamedListRole` set in the constructor ("list" spoken on Tab into an unnamed stop of several lines). Mark: **apply** if role words stay; it is behind ONI's verbosity setting.
- `e59046f0` Space types into a search only within 0.3 seconds of the last letter (`SpaceWindow`, `SpaceTypes`). Mark: **ATS** (Space is its details key). In ONI Space has no menu meaning, so a space in a search needs no window.
- `4095258b` Idle rebuild every 0.5 seconds. See below. Mark: **apply**.

What the copy commits brought:

- `PeekRender()` and `CursorId` for the dev graph dump. **Apply** (named piece: the graph dump).
- `ui.tooltip` became `ui.details`; `ui.drag` and `ui.delete` removed; `ui.increase` and friends added (then removed again by `6ee499b2`).
- `KeyGraph.ArrowsAdjust(focusNode)` gates the Left and Right adjust (then loosened by `ce600e30`: any node with an adjust behaviour takes Left and Right, so screens keep such nodes out of tables). ONI's sliders are never in a table, so either works.
- Type-ahead reads `TypedText.Take()` and the Input System keyboard in place of `UnityEngine.Input`. **ATS**; ONI stays on WOTR's legacy input calls here.
- `InjectedSearchKey` for injected presses during a search (an injected press has no held key). **Apply** with injection.
- `VtableAdjust(sign, large)` with the `large` flag passed through.

What WOTR's file has that must not come along:

- `UiSound.Hover()` in `PlayHover` (WOTR's sound).
- `ui.drag` and `ui.delete` cases and their strings, `ui.tooltip` if ONI has no details key.
- `Loc.T("...")` string lookups, which become `LocString` references.
- `kb.Cmd` in `FiredFromSearchKey` follows whatever ONI does with Command.
- The class comment's history (TreeGraphAdapter, the retired push-based navigator).

## Commit 4095258b in detail

"Far less garbage: the mod's own frame work no longer drives the collector." 2026-12-09.

The finding: garbage collections were the mod's worst stutters, 80 ms frames, and most of the garbage came from the mod's own per-frame work. Measured with a debug-only meter (`Dev/AllocMeter.cs`) that reads the heap's used size before and after each stage of the module's tick. Two separate causes, two separate fixes.

### Cause 1: per-frame allocations in the screen poll and the input layer

A settlement at rest went from 5.3 KB a frame to 0.2 KB.

`Screens/ScreenManager.cs`:

- `FocusedFirst()` was a C# iterator that also made a `new List<Screen>()` for every outer screen on the stack, every time it was walked. It was walked at least twice a frame (the input layer and `WindowSounds`). Added `FocusedFirst(List<Screen> into)`, which clears and fills a list the caller keeps, reversing each chain in place. The old `IEnumerable` form stays for callers off the hot path and now just fills a new list.
- `Resolve()` made a new `List<Screen>`, a new `Dictionary<Screen, int>` and then `active.OrderBy(...).ToList()` every frame. Now it fills two kept lists (`_desired`, `_layers`) and keeps them sorted by inserting each screen after every screen of the same or a lower layer, which is the same stable order `OrderBy` gave.
- `ApplyDiff(desired)` returns at once when the desired list is the same as the stack (`SameAsStack`, reference compare by index). Only when something changed does it copy the list (`new List<Screen>(desired)`), because `Resolve`'s list is reused next frame and the stack must not alias it.
- `WindowSounds()` used `Where`, `ToList`, `Except` and `Any` every frame. Now two kept lists are swapped (`_windows`, `_windowsSpare`) and compared with plain loops (`AnyNotIn`, `AnyClosedAlone`). This part is ATS only.
- `Reset()` clears the new kept lists.
- `using System.Linq` is gone from the file, which is a good guard: nobody adds LINQ to the poll by accident.

`Input/InputManager.cs`:

- `RebuildLive()` calls `ScreenManager.FocusedFirst(_focused)` with a kept list.
- `foreach (var c in screen.InputCategories)` became an index loop. `InputCategories` is an `IReadOnlyList<InputCategory>`; a `foreach` over an interface boxes an enumerator on every call, for every active screen, every frame.
- The same change in `AddJumpKeys` over `a.Bindings` (ATS only).

`Screens/PopupScreen.cs`:

- `Locate()` did `foreach (var popup in PopupScreens.Shown)`, which boxes an enumerator. There is one `PopupScreen<T>` instance per popup class and each is polled every frame: 65 boxed enumerators a frame. Now an index loop.

### Cause 2: the idle rebuild

With focus in the settlement HUD, 2.3 MB a second went to 0.2 MB.

`UI/GraphNavigator.cs`:

- `EnsureFocus` rebuilds the focused screen's whole graph while idle, to catch content appearing, focus drifting and structure changing. WOTR and ATS did this every 6 frames (`IdleRenderEvery = 6`, about 0.1 seconds at 60 frames a second). On the settlement HUD one rebuild allocated 430 KB, so the HUD alone forced a collection every few seconds.
- The throttle is now in real time: `IdleRenderEvery = 0.5f` seconds against `Time.unscaledTime`, with `_lastIdleRender` a float starting at `float.MinValue`. Frame counts were the wrong unit anyway: at a low frame rate 6 frames is long, at a high one it is short and costs more.
- What does not slow down: on throttled frames `WatchLive(cached)` still runs every frame against the cached render, and its closures read the live game, so a value that changes under the focus is still spoken at once. Every key press rerenders before acting. `_renderDue`, a pending focus or stop, and an unfocused cursor all still force a render.
- What does slow down: a structure change the player did not cause (a row appearing or disappearing) is heard up to 0.5 seconds late.

`Screens/Settlement/BuildStop.cs` (ATS only, but the pattern is the point):

- The build menu declared every building of every category on each render, though closed categories show none. Now a closed group declares nothing inside it (`b.IsExpanded(id)`, then `break`). A search still builds everything, through the `ForSearch`/`RenderAll` render. This is what took one rebuild from 430 KB to almost nothing.

`ModuleMain.cs`: `Stage(what, run)` routes through `AllocMeter.Stage` when the meter is on (debug builds).

### What this means for ONI

- All of cause 1 applies to WOTR's base as it stands: WOTR's `ScreenManager.Resolve` has the `OrderBy(...).ToList()`, `FocusedFirst` is the allocating iterator, and `InputManager.RebuildLive` has both `foreach` loops. ONI's poll is heavier than ATS's if it walks the game's screen stack and asks every registered screen, so the per-screen cost of `IsActive` matters most: no LINQ, no `foreach` over an interface, no closure, no `GetComponent` search in `IsActive`.
- Related earlier fix in the same spirit: `20d9678c` removed `SafeRead(() => s.Layer, ...)` from the poll because the lambda allocated a closure per active screen per frame. Any `Safe(() => ...)` wrapper on a per-frame path has the same cost; `ScreenManager.Tick` still has several (`Safe(() => cur.OnUpdate(), ...)`). They are small, but they are per frame.
- One per-frame allocation ATS did not remove, for the graph helper: `GraphAnnouncer.EffectiveAnnouncements` builds a new list and runs `result.RemoveAll(a => !PartFilter(type, a))`, a closure, on every call, and LiveWatch calls it every frame for the focused node. It is in both WOTR and ATS today.
- Cause 2 applies in full. ONI's screens are larger than ATS's (the codex, research, the build menu, a details screen with many sections). The end state lists "the cost of describing a screen on every render, measured on a long list built from live codex data" as something to prove; this commit is the measurement method and the two remedies: a slower idle rebuild in real time, and closed groups that declare no children.
- Take the meter too (`Dev/AllocMeter.cs`, 77 lines, debug only) or its idea. Without it these costs are invisible.
- A caution on the 0.5 seconds: ONI's rule is "if the game changes a list under the player, focus stays on the same item, or lands on its neighbour and says so". With a 0.5 second idle rebuild the "says so" can come half a second after the change. A key press always rebuilds first, so Enter never acts on a stale row; that is the property that matters.

## UI/GraphNodes.cs

- `6ee499b2` comment only (Left and Right adjust, not Plus and Minus). Mark: **not needed**.
- `ce600e30` `Position(index, count)` removed and the `position` parameter dropped from every factory: the builder stamps positions itself. Mark: **apply** if the graph helper's `GraphBuilder` stamps positions (it does in ATS). One place for "n of m" is what lets a verbosity setting turn it off everywhere.
- `d19c8a4a` comment only (role words on by default). Mark: **ATS**; ONI keeps today's default behind its verbosity setting.
- `ef82c259` `Group(label, searchInside)`. Mark: **apply** with the search-inside-closed-groups piece.
- `d39da64c` comment only. Mark: **ATS**.

What the copy commits brought:

- Every factory that takes a WOTR view model is gone: `MenuEntry`, `Slider(SettingsEntitySliderVM)`, `GameToggle`, `GameDropdown`, `GameDifficulty`, `SettingsTab`, `KeyBindingSlot`, `UnsupportedSetting`, `LootItem`, `StashItem`, `DisplayItem`, `SelectionItem`, `VendorItem`.
- What is left is game-agnostic and takes closures: `LabelPart`, `ValuePart(value, live)` (new), `DisabledPart`, `SelectedPart`, `TooltipPart`, `Text`, `Heading`, `Button(label, activate, enabled, pressWhenDisabled)`, `Toggle`, `Slider(label, value, adjust(sign, large), enabled, description)` (new, generic), `ChoiceOption`, `Dropdown`, `Tab`, `Group`.
- `Button(..., pressWhenDisabled)`: a disabled button with its own failed-click sound still gets the click. This matches ONI's rule "a control that is disabled is still listed, and says why", and "press the game's controls so the game's refusals come along".

For ONI: start from WOTR's file, delete the view-model factories listed above (lines 165 to the end, except `Group`, `Dropdown` and `Tab`), and take ATS's generic `Slider` and `ValuePart`. The slider's `adjust(sign, large)` needs a third and fourth step size for ONI.

## UI/GraphSheet.cs

- `1dc0b694` Row keys by object identity. WOTR keys a row's cells with the string `prefix + "row" + rowRef.GetHashCode() + "c" + col`. Two different objects with the same hash code get the same key, and an object whose hash code changes loses its focus. ATS replaces the string with a `RowCellKey` (prefix, object, column) that compares class instances by reference and strings and structs by value. Mark: **apply**. This is the focus-identity rule itself: "each control has an identity taken from the game object it stands for".
- `6ee499b2` comment only: a value the player changes does not go in a table cell. Mark: note for ONI. The priority table sets cells with its own keys (0 to 5, Shift+Up and Down), not with Left and Right, so it is not in conflict.
- `ce600e30` Removes `FollowRowRefs` and `RowAt` (a row whose cells sit at explicit logical columns, for sparse grids). Mark: **not needed**, and for `RowAt` the opposite: keep WOTR's. ONI's research and skills tables (tiers as rows, categories as columns) are sparse grids. `FollowRowRefs = false` (an object that moves to another table does not drag focus with it) is also worth keeping for any pair of ONI lists an item moves between.
- `bc63df50` Table cells say their row and column as a position part. `782f60b6` then says only what a move changed: the row going down, the column going across, both on arriving from elsewhere (`Cell`, `Table.Key`, `Place(cell)`, `GraphSheet.From` set by the navigator, `NodeVtable.Cell`). Text cells use `LabelPart`. Mark: **decide**. It is a position readout, so it falls under ONI's verbosity setting and the "no positional counts" rule for mod text. The mechanism (a part that knows where the move came from) is what a column header on column change already does in WOTR through edge labels.
- `b57423b9` `Row(primary, rowRef, NodeVtable[] cells)`: a row whose cells are nodes of their own, a null cell leaving its column empty. `560eb3a7` comment: a switch may be a cell. Mark: **apply** if `RowAt` is not kept; they overlap. ONI's consumables and priorities screens need cells that are controls.

What the copy commits brought: only string keys (`common.role.table`, `common.value.blank`) and comments.

What WOTR's file has that must not come along: nothing game-specific. Comments mention the vendor and the gold row.

## UI/Navigation.cs and UI/Navigator.cs

- `635f1e45` `SecondaryRepeats`. Mark: **ATS**.
- `ce600e30` Removes `AnnounceCurrent`, `FocusedStopKey`, `OnInputHeld`, `OnInputReleased`, and the `announce` flag of `FocusNode`. Mark: **not needed**. `AnnounceCurrent` in WOTR re-reads the focus when focus mode engages; ONI has no focus mode but may want it for a "repeat" key. Check ONI's callers before dropping any of them.
- `f2227e88` `Navigation.Reset` calls `FocusShow.Reset()`; `Navigation.EnsureFocus` calls `FocusShow.On(focused control)` every frame (the highlight follows focus). Mark: **apply** the hook if ONI has a `FocusShow`; the reset is a reload-leak guard for whatever it holds.
- `a9dc0644` `FocusNode(id, quiet)`. Mark: **not needed** (WOTR's `announce` flag).

What the copy commits brought: `Navigation.Reset()` (a fresh navigator, dropping every screen's state), called from the module's `Dispose`. **Apply**: the navigator holds dictionaries keyed by screen objects of the old module.

Note for ONI's speech rule: `Navigator.Speak(text, interrupt)` is the one helper every navigator line goes through. ATS's comment states the rule ONI wants: interrupt only for speech that answers a key just pressed. In the navigator the callers already say which kind it is by the flag; F1's speech layer may want the flag to become a kind.

## UI/NavTypes.cs

No ATS commit after the copy, and the copy commits changed nothing but formatting. Take WOTR's.

## UI/ControlTypes.cs

- `db9b7e53` adds `TextField` ("label, text field, value"; activation starts typing). Mark: **apply**. ONI has text fields.
- `ce600e30` removes `Item`. Mark: **not needed**; keep or drop by whether ONI uses it.
- `d19c8a4a` comment only. Mark: **ATS**.

What the copy commits brought: role-word string keys use underscores (`radio_button`, `combo_box`, `key_binding`) where WOTR has spaces; `Spell` removed. For ONI the role words are `LocString`s, and existing ONI strings for role words keep their keys.

What WOTR's file has that must not come along: the `Spell` type.

## UI/ElementAction.cs

- `ce600e30` `ActionIds` reduced to `Back`. `83705783` `ElementAction(id, execute)` with a plain `Action` and no label. Mark: **not needed**, harmless to take. In both mods the only action the navigator ever looks up is `Back`. If F1 simplifies it, `Screen.InvokeAction` and `ChoiceSubmenuScreen` change with it.

The copy commits changed nothing here. WOTR's `ActionArgs.cs` (anonymous-object arguments) is only used by the labelled form.

## UI/Announcements

- `AnnouncementRegistry.cs`, `20d9678c`: `PartEnabled(typeKey, kind)` is asked for every part of the focused node every frame (LiveWatch calls it through `EffectiveAnnouncements`), and each call built two setting keys by string concatenation and looked both up. Now the two settings are found once per type and kind and kept in `_lookup`, cleared in `RegisterDefaults`. Mark: **apply**. Per-frame garbage, in WOTR's base as it stands.
- `AnnouncementRegistry.cs`, `fb1b409c`: a comment for ATS's string checker. Mark: **ATS**.
- `AnnouncementRegistry.cs`, `ce600e30`: removes the reflection call to a static `RegisterSettings(CategorySetting)` on announcement classes. Mark: **apply**. It is reflection by name over the mod's own classes, which ONI's typed-access rule discourages, and nothing used it.
- `AnnouncementRegistry.cs`, `d19c8a4a`: role words and positions on by default. Mark: **ATS**. ONI keeps today's default.
- `CommonAnnouncements.cs`, `ce600e30`: removes `CountAnnouncement`. Mark: **not needed**.
- `CommonAnnouncements.cs`, `f6596c33`: adds `HintAnnouncement` (the game's explanation of a section, spoken last on entering it, with its own setting). Mark: **decide**. ONI has section tooltips; whether they are a "hint" kind with a setting is a design choice.
- `Announcement.cs`, `AnnouncementSettingsAttributes.cs`: no commit after the copy.

What the copy commits brought:

- The registry drops WOTR's per-element-class overrides (`[AnnouncementOrder]`, `ElementSettingsKeyAttribute`, `DeriveElementKey`, `include_suffix`) and keeps only the per-control-type overrides. `AnnouncementOrderAttribute.cs` is deleted.
- The default for a kind comes from `AnnouncementKinds.DefaultEnabled(kind)` (then removed again by `d19c8a4a`). For ONI this is where "role words and positions behind today's verbosity setting, with today's default" plugs in.
- Category labels become string keys.

What WOTR's files have that must not come along: nothing game-specific. `AnnouncementOrderAttribute` and `ElementSettingsKeyAttribute` belong to WOTR's retired element classes; check whether anything in WOTR's graph still reads them before porting them.

One thing to decide by ONI's rule: the registry's `try { RegisterGlobal(t); } catch { Log.Error(...) }` loop logs and carries on. A setting that failed to register costs the player a setting, so it is an error.

## UI/TextEntry.cs (ATS: UI/Controls/TextEntry.cs)

ATS did not keep WOTR's file. `db9b7e53` wrote a new one in `UI/Controls`, and four commits followed (`94845e7f`, `898ac59e`, `d062d93b`, `26010b06`). So there is no commit-by-commit list against WOTR's copy; what matters is how the two differ.

WOTR's version: listens to the field's `onValueChanged` and `onEndEdit`, focuses the field at once in `Begin`, echoes each change, and on end speaks "label: value" and calls `Navigation.AnnounceCurrent()`. `SuppressInput` is true while active plus the one frame editing ended in. It has English literals in code ("text", "blank", "space").

ATS's version (a per-frame state machine: idle, waiting, editing, ending):

- The field is given focus only once the key that started the edit is released, and the mod's keys come back only once the key that ended it is released, so neither Enter nor Escape is read twice. WOTR covers only the ending side, and only for one frame.
- No listeners on the game's field. It polls `text` and `caretPosition` each frame, so nothing of the mod's stays attached to a game object across a reload.
- Caret movement is spoken (the character under the caret, or "end").
- A change is diffed by common prefix and suffix, so a mid-string edit and a paste read correctly.
- A multi-line field (Enter is a new line) is told not to restore its text on Escape for the length of the edit, since Escape is its only way out.
- On end it speaks the field's final text as the game left it (the game may change it in its own end-of-edit listener), says "cancelled" when the field reports it, and does not repeat a value that was just echoed whole (`d062d93b`).
- `Reset()` for module unload gives the keys back and deactivates the field.
- `PutDownStrayFocus()`: a game field that takes focus by itself while a mod screen has the keyboard is put down again. ATS-specific trigger, but ONI has screens that focus a search field on open, where the same thing happens.
- `898ac59e`: `Tick` is called through `Safe`. `26010b06`: the opening line names the Escape key by its bound name.

Mark: **decide**, leaning to ATS's shape. The end state keeps ONI's own text editing ("rectangle selection, conduit flow readout, tooltip text cleaning, text editing" are kept, and the Mac text keys patch). The three properties worth having whichever code is the base: no listeners left on game objects, both keys released before the keyboard changes hands, and the final text read from the field after the game's own listener ran. ONI's fields are `KInputTextField` (a `TMP_InputField`), so ATS's code fits; its key-down test is Input System code and becomes `UnityEngine.Input.GetKey`.

What WOTR's file has that must not come along: the English literals, and `Navigation.AnnounceCurrent()` if F1 drops it.

## Message.cs

- `1dc0b694` comments only. Mark: **not needed**.
- `64693b2b` Two changes. (1) The composing half is deleted: `Raw` (public), `MaybeRaw`, `Join`, the `+` operator, `IsEmpty`, `ResolveRaw`, the parts list. (2) `ObjectToDict` keeps the `PropertyInfo[]` of each anonymous type in a static dictionary, because "labels are resolved many times a second" and `type.GetProperties()` allocates a new array on every call. Mark for (2): **apply** if `Message` is ported at all. Per-frame garbage: LiveWatch resolves the focused node's labels every frame. Mark for (1): **not needed**; check WOTR callers of `Join` and `+` in the files F1 ports first.

The larger question for ONI is whether `Message` comes along. It is WOTR's string-table lookup with `{name}` substitution from an anonymous object. ONI's mod text is `LocString` with the game's own formatting, and the rule is "a `LocString` reference at the call site, not a key lookup at run time". Every `Loc.T("key", new { ... })` call in the ported files turns into a `LocString` and a format call, and then `Message` has no caller. If it does stay for a transition, the reflection over the anonymous object runs on every resolve; with the cache from `64693b2b` only the `GetValue` calls and the dictionary remain.

Nothing in WOTR's file is game-specific.

## TextUtil.cs

WOTR's file is 56 lines: `StripRichText` and `RemoveDiacritics` (which its comment says was ported from this mod). ATS's is 329 lines after 11 commits, nearly all of it Against the Storm's text conventions (sprite names as words, icons beside inflected words, bullets, full-width brackets, order tasks).

- `1dc0b694` stops deleting the content of `<sub>` and `<sup>` blocks: in TextMeshPro that content is real text the sighted player reads. Mark: **not needed** as code, since ONI's `TextFilter` is kept and owns this; check that `TextFilter` does not drop sub and superscript content (ONI writes chemical formulas and units with them).
- `68d798a3` narrows the tag pattern from `<[^>]+>` to `</?[a-zA-Z#][^<>]*>`. WOTR's pattern deletes any text between a less-than and a greater-than sign ("if x < 5 and y > 2" loses its middle). Mark: **apply** wherever WOTR's `StripRichText` survives (type-ahead's `SearchTextOf` calls it). Game text is never changed, and this pattern changes it.
- `d9b2160f`, `57c70342`, `3583965b`, `716b12d3`, `6e3c3e9c`, `be137468`, `00ddad97`, `6de0ef88`, `e2071084`: Against the Storm text cleanup. Mark: **ATS**.

For ONI: `TextFilter` and its tests are kept and sit above the speech engine. `TextUtil.StripRichText` should become a call into `TextFilter`, or go, so there are not two strippers with different rules.

## FocusMode.cs

Specific to each game in both mods, and ONI has neither. WOTR's holds the game's `KeyboardAccess.Disabled` scope; ATS's patches four methods of its game's input service. All nine ATS commits after the copy are marked **ATS**: `1dc0b694`, `898ac59e`, `7a72f3b1`, `1b207028`, `b2ae7e9d`, `20d9678c`, `ce600e30`, `26010b06`, `a28a034c`. ONI's equivalent is `ModInputRouter`, which is kept.

Four lessons from ATS's history that apply to `ModInputRouter` and the input manager together:

- `898ac59e` "Escape handled once" and `7a72f3b1`: the decision "does the mod hold this key" is latched for the frame. A key the mod acts on can close the very screen that made the key the mod's; the game, polling later in the same frame, must still not see that key, or one Escape closes the mod's screen and then also does the game's own Escape. ONI's router consumes at event time, which is the same guarantee, as long as the answer it asks the input manager for is the one from the start of the frame and not one recomputed after the dispatch.
- `7a72f3b1` again: code that runs inside the game's own input path must never throw into it; on a failure the game keeps the key and the failure is logged once.
- A Harmony id per module generation (`Guid.NewGuid()` in the id), so unpatching an old generation can never strip a newer one's patches. Reload leak otherwise.
- `FocusMode.Tick` clears the event system's selected object every frame while a mod screen has the keyboard, because Unity's UI module sends Enter to whatever uGUI control is selected, and a click (the mod's own synthetic one included) selects a button. ONI already carries a patch for this class of bug (the side-screen Enter double toggle). Since ONI presses real controls with real clicks everywhere now, this needs a general answer, not one patch per screen.

The navigator tests `FocusMode.Active` in several places (`EnsureFocus` speech, `TickTypeahead`, `FocusedControl`, `RebuildLive`). In ONI these become the mod's own on/off switch or go.

## ModuleMain.cs (structure only)

WOTR's is 1,084 lines: `Load`, `Tick`, `Dispose`, plus every setting (`BuildSettings`), every key (`RegisterInput`, 560 lines) and game glue (pause, control, quick save, windows). ATS's is 197 lines: an ordered `Load`, a staged `Tick`, a stepped `Dispose`, and nothing else. Each area has a registration class beside its code with `RegisterInput`, `RegisterSettings`, `RegisterScreens`, sometimes `Tick` and `Dispose`. This is the structure ONI's `CLAUDE.md` already asks for ("each area's registration file holds its undo steps").

ATS commits, grouped. Most only add one area's lines.

- `80a154dc` The boot order and the reason for each step: strings; input actions (before settings, so saved key bindings load onto them); the settings tree, then the saved values; speech (after settings); screens; dev routes. And a `Dispose` that empties every static. Mark: **apply** the order and the principle.
- `9e2552aa` `ScreenManager.Suspended` set at load; the `dev-fail-load` marker: a build that has never started refuses to, so the loader's rollback can be watched. Mark: **apply** both. The marker is how "the reload rolls back on a broken build" (a thing to prove in the end state) gets tested.
- `c384df2e` `InputManager.TypingInGameField` set at load. Mark: **apply**.
- `1dc0b694` `Tick` runs each stage through `Stage(name, action)`: one stage that throws does not stop the others, and the same failure is logged once, not every frame. `Dispose` runs each undo through `Step`. Mark: `Step` in `Dispose` is **apply** (one failing undo must not skip the rest, or the reload leaks). `Stage` in `Tick` is **decide**: in ONI an exception in a tick stage is an error and ends the session, so containment has nothing to contain. The stage names still earn their place as the units the allocation meter measures.
- `91446d35` `KeyRebinding.GiveWay()` right after the settings load. Mark: **apply** with KeyClashes.
- `9d02ab1b` `Stage("speech", SpeechManager.Flush)` as the last stage: everything said in one frame goes out as one utterance. Mark: **apply** (named piece). The speech helper has the buffer; F1 has to place the flush after every stage that can speak, including events.
- `013368f7` `Hitches.FrameStart` first and `Hitches.FrameEnd` last: a line in the log, at most every five seconds, for frames over 30 ms, saying how many had a garbage collection and how long the mod's own tick took. Mark: **apply**. 63 lines, no game types, and it is what lets a player's "it lags" report be told apart: collection, the mod, or the game.
- `4095258b` the allocation meter hook in `Stage`. Mark: **apply** with the meter.
- `1e8f908a`, `0d1d283a`, `65a4ba96`, `742267ba`, `8e88ef6d`, `ac0adf48`, `ee8be40f`, `1dc7b452`, `4552015d`, `26010b06`, `2b80618e`, `f64d46f9`, `b1d05e58`, `241bcf00`: one area's registration or tick line each. Mark: **ATS**.

Why the resets matter more in ONI than in WOTR. WOTR's `Dispose` undoes only hooks into the game (focus scope, audio, speech, Harmony, events, its GameObject) and leaves `ScreenManager`, `Navigation`, `InputManager` and the settings as they are, on the reasoning that a new generation is a new assembly with fresh statics. That stops being true with the loader ONI takes from ATS: after a failed start it calls `Load` again on the old assembly, whose statics are still populated. Hence `ScreenManager.Reset`, `Navigation.Reset`, `InputManager.Reset`, `ModSettings.Reset`, `FocusMode.Reset`, `TextEntry.Reset` and the rest. Each of them is a reload-leak fix and each was added by the copy commits or soon after.

What WOTR's file has that must not come along: all of `RegisterInput` and `BuildSettings` as one block (they split by area), `MigrateMacCmdBindings`, the setup wizard, pause and control ticks, quick save and load, the exploration ticks. In `Tick`, `catch { }` around the disable path is an empty catch.

## Host and dev server

ONI's host today (`OniAccess/Modularity`, `OniAccess/Dev`) matches WOTR's, as the end state says. Checked against ATS's fixes: ONI's `ModuleLoader.Reload` disposes first and loads second, its `CSharpEvaluator` redirects `Console.Out`, its `SpeechLog` is a list with `RemoveAt(0)`, its `OnMain` has no cancel on timeout, and its HTTP server has no `Origin` check.

### Modularity/ModuleLoader.cs (ATS: Host/Modularity/ModuleLoader.cs)

Named piece: the reload that checks the new build first. It arrived whole in `16b3e461`.

- `Prepare`: read the bytes (and the `.pdb` when present, so stack traces have line numbers), load, resolve every type with `GetTypes`, find the entry type, construct it. Nothing of the running generation is touched. A `ReflectionTypeLoadException` is reported with each loader exception's message.
- `Reload`: refuse an unchanged assembly name; `Prepare` the new build and refuse it with a report if that fails; only then dispose the old and `Start` the new. If the new one's `Load` throws, it is disposed, and the old type is constructed and started again without counting a generation.
- `Start`: a `Load` that threw partway has already hooked some things, so `Dispose` is called on it, then `HostCleanup` (the host removes every module route itself: nothing module-shaped may stay registered in the host).
- `Describe`: generation, assembly name, file time, "stale: yes" when a newer build is on disk, failed reloads, last error.

Later commits:

- `9e2552aa` after a rollback the file on disk is still the build that failed, so the loaded-file time is not updated and `Describe` keeps saying stale. Mark: **apply**.
- `1dc0b694` (1) `CompileAll` in debug builds: every method of the new build is compiled now (`MethodHandle.GetFunctionPointer()`), so a method that names a member the game or the host no longer has is found at reload, not at its first call in the middle of play. (2) After a failed rollback `CurrentAssembly` and the module type are cleared, so nothing claims a dead generation is loaded. (3) The tick guard logs the same failure once and counts repeats. Mark: **apply** (1) and (2). (1) matters most for ONI: the module is compiled against a publicized assembly, and `GetTypes` alone does not catch a missing field inside a method body. (3) is **not needed** if a tick failure is an error.

Two things for ONI's rule. A refused reload and a rolled-back reload must not go through `Log.Error`: that ends the session, which is the opposite of "keeps the old one running". They are dev-only events with a report returned to the caller; a warning is the right level. And ONI's current loader lacks WOTR's and ATS's refusal of an unchanged assembly name; without it a reload of an unrebuilt file runs `Load` again on live statics.

What WOTR's file has that must not come along: nothing game-specific. WOTR's mention of a `/assets` route is its own.

### Modularity/Contracts.cs (ATS: Host/Modularity/IModModule.cs)

The same interface. ATS's comment adds one sentence that is now a contract: "Dispose must also be safe after a Load that threw partway." Mark: **apply** the sentence; `ModuleMain.Dispose` has to honour it.

### Host/Main.cs (ATS: Host/Plugin.cs)

Each is its game's entry point; ONI keeps `Mod.cs`. ATS commits:

- `c384df2e` `DevFrameCap` from a `dev-fps` marker file: the host holds the game at that frame rate with vsync off, so a test rig running in the background does not take the owner's GPU. Mark: **apply** if the tester wants it; small.
- `1dc0b694` the dev-only statics (`SpeechMuted`, `AudioMuted`, `DevFrameCap`) and the ticker's mute code go behind `#if DEBUG`. Mark: **apply** the principle; ONI already has an automatic dev mute.
- `4552015d` removes `Enabled` (the master switch). Mark: **not needed**; ONI has its own mod toggle.

Worth keeping from WOTR's `Main`: the ticker's `[DefaultExecutionOrder(-10000)]`, so the mod's tick runs before the game's scripts each frame. Without it there is a frame of input latency. ONI's router gets keys from the game's input tree, so check where the module's tick sits relative to it.

### Dev/DevServer.cs (ATS: Host/Dev/DevServer.cs)

`16b3e461` brought the named host routes `wait`, `log` and `quit`, and `mute`:

- `POST /wait?timeout=MS`: the body is a C# boolean expression, compiled once and checked every frame until true or the timeout. Replies with satisfied, frames and elapsed time. This replaces sleeping in test scripts.
- `GET /log?since=N&grep=TEXT`: log lines from a ring fed by a log listener. ATS listens to BepInEx; ONI has no such listener, so it needs `Application.logMessageReceived` (or its threaded form) for Unity's log, which is where the `[OniAccess]` lines go.
- `POST /quit`: sets a flag the pump acts on.
- `GET /speech?since=N&wait=MS`: `wait` blocks until the next line, so a test does not poll.
- `POST /eval?settle=MS`: the reply ends with the lines the code caused to be spoken.
- `GET /health` is answered off the main thread, with the frame number and the time since the last frame, so a frozen game still answers and says it is frozen.

Later commits:

- `c384df2e` the `dev-fps` marker constant. Mark: with `DevFrameCap`.
- `1dc0b694` a job the main thread has not started when its caller times out is abandoned (`Interlocked.CompareExchange` on a state field), so work never runs after the caller gave up and retried; one that has just started is waited for. `/health` shows the plugin folder. Mark: **apply**. Without it a timed-out request runs later anyway, and a retried key press happens twice.
- `7224d746` evals run under a watchdog and are interrupted after their timeout (default 20 seconds); a wait predicate that never returns is interrupted too; wait handles are disposed; `/health` counts eval assemblies, cache hits and interrupts. Mark: **apply**. An eval with an endless loop otherwise freezes the game for good.
- `4552015d` removes an unused method. Mark: **not needed**.

### Dev/DevHttpServer.cs

- `1dc0b694` refuses any request that carries an `Origin` header or whose `Host` is not this loopback port. A web page open in a browser on the same machine can reach a loopback port, and this server runs arbitrary C#. Mark: **apply**.

### Dev/CSharpEvaluator.cs

- `1e8f908a` a fix to `/wait`: the predicate is evaluated as a `Func<bool>` lambda through the same `Evaluate` path as `/eval`, because the evaluator's separate `Compile` entry point fails on some game types. Mark: **apply** with `/wait`.
- `7224d746` (1) Output is captured through Mono.CSharp's own `InteractiveBase.Output`, not by swapping `Console.Out`. In ATS the swap froze the game because BepInEx patches `Console.SetOut`; ONI has no BepInEx, so the freeze does not apply, but swapping the process's console on the main thread is still worth dropping. (2) A compiled eval is cached by its source text and reused (512 entries), because Mono.CSharp makes a new dynamic assembly per compile and Mono never unloads one; the cache is dropped when a compile declares a session variable (found by reflection into the compiler library's private `fields`, with a comment saying why). (3) `Interrupt()` aborts running eval code from another thread; `RunPredicate` for waits. Mark: **apply** (2) and (3). (2) matters for long test sessions: a `/wait` polled thousands of times otherwise leaves thousands of assemblies.
- `4552015d` cleanup. Mark: **not needed**.

A fact from ATS's file comment that holds for ONI too: evaluated code compiles against the game assembly as shipped, not the publicized copy, so it sees only public members. `DevApi.Get`, `GetStatic` and `Call` (reflection helpers, debug only) are how a tester reads private state. That is reflection by name, allowed here because it is the dev surface and not the mod.

### Dev/SpeechLog.cs (ATS: Host/Dev/LineRing.cs)

- `7224d746` the ring becomes a fixed array with a growing index: adding a line never moves the others. Mark: **apply**; it also serves `/log`.

### Dev/DevModuleRoutes.cs, DevApi.cs, GraphDump.cs (module side)

- `80a154dc` brought the named module routes. `GET /graph` (`GraphDump`): the focused screen's whole graph in navigation order, one line per control reading what arriving on it from the previous line would speak, with stop and region boundaries, the focus marker and each node's id; `edges=1` adds each direction's destination. It is side-effect free (`GraphNavigator.PeekRender`, a throwaway render). `POST /input`: action keys injected one per frame through the production dispatch point, each reported with its outcome ("consumed by navigator", "performed", "not live (category X not active)", "not live (shadowed by Y)", "standing down: ..."), then what was spoken. `POST /type`: characters for the type-ahead, as if typed in one frame. `GET /state`: the live input categories and the screen stack top first, with the focused screen marked, each with key, layer, name and parent. Mark: **apply** all four. `DevApi` gains `Get`, `GetStatic` and `Call`.
- `4552015d` cleanup. Mark: **not needed**.

For ONI `/state` should also say what the selective consumption decided: which mod keys are live now. That is the thing a tester cannot otherwise see.

What WOTR's `DevModuleRoutes` has that must not come along: `/loadsave` and `/assets` as written (its game's save loading and locale refresh). ONI needs its own `loadsave`.

### Dev/DevGameRoutes.cs, GuiInspector.cs, Probe.cs, AllocMeter.cs

- `DevGameRoutes` (`1e8f908a`, `9e2552aa`, `7224d746`, `b2bb302e`, `ed00df54`): `/key` (real key events through the Input System, proving a key reaches the mod and does not reach the game), `/loadsave`, `/game`. Mark: **ATS** as code. The idea of `/key` is what ONI's tester needs to prove selective consumption; on legacy input it has to go in at the game's own `KInputManager` level, which is ONI-specific work. `7224d746` here: a timed-out `/key` releases its keys and drops the rest of its steps, so a key is never left held down. Whatever ONI builds needs the same.
- `GuiInspector` (`16b3e461`, `1e8f908a`): the two files share a name and nothing else. WOTR's `GuiInspector` dumps the mod's own graph for the focused screen; in ATS that job moved to `GraphDump` and the `/graph` route. ATS's `GuiInspector` is new: a raw dump of the game's live UI, every shown canvas as an indented tree of the objects that carry text or a control, with `path=`, `all=1` and `depth=` filters. It needs no knowledge of any screen, so it works on screens the mod does not cover yet. Mark: **apply** ATS's shape for `/gui` and `GraphDump` for `/graph`; the raw dump is how a section author sees what a side screen holds.
- `Probe` (`16b3e461`, `4552015d`): compiled probes called from `/eval`. `PrivateAccess()` reads private and protected game members as ordinary code, which is the proof the end state asks for first ("Mono allows the private access at run time on the Mac"). Mark: **apply** the idea with ONI's members; ONI's `ModuleMain` already registers a `/probe` route.
- `AllocMeter` (`4095258b`): see the section on that commit. Mark: **apply**.

## The mod menu

Not shared code. ATS did not copy WOTR's mod menu screens (`ModMenuScreen`, `ModSettingsScreen`, `BasicSettingsScreen`, `HelpScreen`, `ModKeyCaptureScreen`, `ModTextEntryScreen`, `UI/ModSettingNodes.cs`); it wrote its own under `Screens/Mod` in `8e88ef6d` (a line-by-line comparison finds almost nothing in common). So there is no checklist. The settings helper has the settings layer; for the screens F1 picks one family. Fixes in ATS's family worth knowing if WOTR's is the base:

- `606e2a2c` key clashes are checked again after a reset to defaults; help opens under the loading screen.
- `86e9c6cd` a bound letter starts no type-ahead search in the key list; a window says its name once.
- `ad7d5293` the key list groups keys that belong together on one line (`HelpAs`, `KeyboardBinding.Named`).
- `KeyHelp.cs`: the list of keys live right now, generated from the registrations and `InputManager.IsLive(binding)`. This is the end state's "the context help key lists the keys live right now".
- `KeyCaptureScreen.cs` reads the pressed key itself through the Input System and does not use `Screen.CapturesRawInput`; that part is ATS code. A key row is a `GraphNodes.Dropdown` whose value is the action's keys, with add, clear and reset in a `ChoiceSubmenuScreen`.

## Places in WOTR's files that swallow an exception

For F1's list of sites to decide by ONI's rule. These are in the WOTR copies of the files covered here.

- `UI/GraphNavigator.cs`, `WatchLive`: `try { v = anns[i].Text?.Invoke(); } catch { }`. Empty catch. A throwing live text loses the player a spoken change: error. Goes away if LiveWatch replaces the loop; check LiveWatch's own catch.
- `UI/GraphNavigator.cs`, `PlayHover`: `try { custom(); } catch { }`. Empty catch around a hover sound: warning.
- `Screens/ScreenManager.cs`, `SafeIsActive` and `Safe`: log an error and carry on. A screen whose `IsActive` throws is never shown: error.
- `Input/OsKeyboard.cs`, `ReadGlobalDefault`: `catch { return -1; }`. The player keeps default repeat timing: warning.
- `Modularity/ModuleLoader.cs`: `catch { }` around `AssemblyName.GetAssemblyName` in `Reload` and `catch { return "?"; }` in `SafeWriteTime`. Dev only: warning.
- `Modularity/ModuleLoader.cs`, `Tick`: logs an error every frame and carries on. In ONI the first one ends the session.
- `ModuleMain.cs`, `Tick`: `catch { }` in the disabled path; `Dispose`: logs an error per failed step and carries on (right for `Dispose`, where the steps after it must still run; the level is ONI's choice).
- `UI/Announcements/AnnouncementRegistry.cs`: logs an error per failed registration and carries on: error.
- `Host/Main.cs`: "Host initialization failed" is logged and the game goes on without the mod: error, and the player must be told, as ONI's `LoadInitial` comment already says.

ATS adds many more of the same shape (`Safe`, `SafeRead`, `LogOnce`, `Stage`, `GraphErrors`). The named piece GraphErrors is "one screen's failure does not take the others down silently". Under ONI's rule the word that matters is "silently": the failure is reported as an error, and containment is only worth its code where ONI decides a failure is a warning (a Workshop mod's screen).

## The fixes that matter most

In order. Each is something F1 loses by porting WOTR's file as it stands.

1. `4095258b`, the garbage fix. Three parts, all needed: the screen poll and the input layer allocate nothing per frame (`Resolve`, `FocusedFirst(list)`, `ApplyDiff` early return, index loops over `InputCategories`); the idle rebuild runs every 0.5 seconds of real time, not every 6 frames, while LiveWatch still runs every frame; closed groups declare no children. With it take `20d9678c` (no closures in the poll; `AnnouncementRegistry.PartEnabled` looks its two settings up once) and `64693b2b` (`Message` keeps each type's properties), and the meter (`Dev/AllocMeter.cs`) and `Hitches.cs` to see the next one.
2. Every static emptied on dispose, and the loader that checks first and rolls back. `ScreenManager.Reset`, `Navigation.Reset`, `InputManager.Reset` and the rest exist because the loader can run `Load` again on the same assembly. Miss one and a rollback doubles keys or speech. `Dispose` runs each undo in its own step and is safe after a `Load` that threw partway. A refused or rolled-back reload must not be logged as an error in ONI.
3. `8785db85`, a long frame no longer fires a key repeat. Without it a slow screen build on the key being pressed moves the player two steps.
4. `ca4d4e4b` with `cb231342`, a screen that gets focus back has its focused node at once. Without it the first key after a dialog closes is lost. Do not keep `_lastIdleRender = int.MinValue`.
5. Speech not repeated on return: `898ac59e` (`ReturningFromChild`, `OpenedFrom`), `4ab8ced7` (`Regained`), `04f222a2` (the control alone, not its whole path). Without them every closed dropdown and dialog re-reads the screen name and the control's list, group and tab.
6. `129e7294` with `d561f9d3`, a pressed button that goes away: wait 0.1 seconds for the screen it opened before reading what focus fell to. And `ce600e30`'s return hold with `06cf8cc6`: the control the player pressed is read three frames after return, once the game has filled in the result, without a false "disabled".
7. LiveWatch as a class (`f992366f`) with `Activated` and `Answered` (`a943f653`): a value that changes under the focus is spoken, and a change the player's own press caused is not spoken twice.
8. `b8ae11e9`, `ScreenManager.Restart`: one screen instance that turns to a new subject starts afresh in place. ONI's details screen needs it.
9. `1dc0b694` in `GraphSheet`: table rows keyed by the object itself (`RowCellKey`), not by its hash code in a string. This is the focus-identity rule for every table.
10. `fb064e13` and `cc4681f2`: a focus request with no target leaves an unfocused screen unfocused, and focus never drifts from an emptied stop into another one. Both stop Enter from acting on something the player has not heard.
11. `1dc0b694` in `ScreenManager.ApplyDiff` and `Screen.RemoveChild`: the stack is committed and the child unlinked even when a hook throws.
12. `9d02ab1b`: the speech flush is the last stage of the tick, after everything that can speak.
13. Type-ahead and keys: `1dc0b694` (arrows are reserved for the search only while it has results), `d627fe28` (a search goes stale after two seconds), `TypedText.SpendKey` (a key that opens a menu does not start a search with its own letter), and the narrowed tag pattern in `StripRichText` (`68d798a3`).
14. Dev server: an abandoned job never runs late (`1dc0b694`), evals are cached and can be interrupted (`7224d746`), requests from web pages are refused (`1dc0b694`), `CompileAll` at reload (`1dc0b694`).
15. One thing not to take from ATS: its `KeyboardBinding`, `InputAction.AddBinding` and `OsKeyboard` have no Mac support at all. ONI runs natively on the Mac. Start from WOTR's and put ONI's Command rule in.

## Final marks: the navigator group as ported

Added after the port (the second task). These replace the suggested marks above for the files listed here: the navigator group, `CoreInput`, `TypedText`, and the items applied to F1's `InputManager`, `InputAction`, `KeyboardBinding`, `Screen` and `ScreenManager`. The sections on `ModuleMain`, the host, the dev server, `FocusMode`, `Message`, `TextUtil` and `TextEntry` keep their suggested marks; those files are not in this port. `Message` and `TextUtil` are not ported at all (mod text is a `LocString` read at the call site, rich text is stripped by the speech layer), and `TextEntry` is the controls thread's.

Marks: applied, not needed (with the reason), ATS (specific to ATS). "Ruling" means the orchestrator's rulings and `docs/rewrite-inventory/parity-F1.md`: today's keys and today's behaviour.

### UI/GraphNavigator.cs

- `1dc0b694`: applied. The error hook is set in `Navigation.Start`; a throwing build is contained in `BuildRender`; a throwing search text is contained; arrows are the search's only while it has results. The `#if DEBUG` injection branches are not needed: ONI's dev key injection is physical, so there is no injected path in the navigator.
- `f992366f` (LiveWatch): applied.
- `fb064e13`: applied.
- `6ee499b2`: applied in ONI's form. Left and Right adjust before any navigation, with one of four step sizes read off the binding that is down (`Navigation.StepOf`). There were never Plus and Minus actions here.
- `635f1e45`: Enter on a group with no press of its own goes in: applied. `SecondaryRepeats`: ATS.
- `d062d93b`: ATS (no secondary key).
- `ca4d4e4b`, `cb231342`: applied (`_renderDue`; `_lastIdleRender` is a time and starts at `float.MinValue`).
- `04f222a2`: applied.
- `a943f653`: applied (`Answered`).
- `6c57c54b`: ATS. `GraphNavigator.Searching` exists here for another reason: Space and Backspace are the search's while one is under way.
- `06cf8cc6`: applied.
- `20d9678c`: applied (a build that keeps throwing shows what it declared, and failing builds run at the idle pace). A throwing build is still an error.
- `d627fe28`: Backspace edits a search: applied, through the typed character. The two-second staleness: not needed. Ruling: today's search has no timeout. `TypeAheadSearch.SearchFresh` is there and unused.
- `ce600e30`: the unmatched-letters rule and the return hold: applied. `AnnounceCurrent`, `FocusedStopKey`, `OnInputHeld`, `OnInputReleased` and `regionEntry` are gone, as in ATS; nothing in ONI calls them. `PlayHover` became `PlayMove`, which plays the game's own two sounds.
- `d4469f2a`: applied.
- `6b86f360`: not needed (no staleness).
- `90a7fa46`: ATS.
- `b2bb302e`: ATS (KeyTaps).
- `922ea2ac`: applied. Ruling: Tab wraps on every screen.
- `f2227e88`, `1053fdef`: applied as sound only. `Navigation.MoveSound` plays `HUD_Mouseover` on a step and `HUD_Click` on a step that went round; a node's own `HoverSound` replaces the step sound. Highlighting the control and scrolling it into view are the controls thread's (`MousePointerSync`); `GraphNavigator.FocusedReference` gives it the object.
- `cc4681f2`: applied (`Screen.OnStopGone`).
- `ef82c259`: applied through the graph's `SearchCandidates` over the all-open render, which replaces ATS's `ForSearch` build and `OpenFor`.
- `d1821bce`, `89f17965`, `9975dc6e`: not needed. Decision: "Enter does a screen's only option" is not taken.
- `92f0062c`: applied (a hit inside a group is read without the group's name).
- `ca88ee23`: applied.
- `e64e1d69`, `6fa5c469`: ATS.
- `6dc11bec`: applied (the lists around the map are entered at their top).
- `d39da64c`: ATS.
- `bc63df50`: applied (`FocusedStop`).
- `1033e7bb`: applied. In ONI groups are always submenus; it is not a setting.
- `e3948285`: applied. `fb2dc993` (wrap as a setting): not needed. Ruling: menus wrap. `KeyGraph.Wraps` is left unset.
- `1d2c268f`: not needed here. It lives in ATS's control helpers; the controls thread decides whether a slider at its limit repeats its value.
- `a9dc0644`: applied (`FocusNode(id, quiet)`).
- `129e7294`, `d561f9d3`: applied, with one addition: after a press the screen is looked at again on the next frame and once more 0.15 seconds later (`Pressed`). With the idle rebuild at 0.5 seconds, ATS's 0.1 second wait had almost nothing left to wait for.
- `782f60b6`: applied (`GraphSheet.From`).
- `500e3eec`: not needed. Ruling: today a letter typed with Shift is a search letter like any other; only Ctrl, Alt and Command keep typed text out of the search.
- `013368f7`: applied through `GraphErrors.Report(what, exception)`.
- `e46e8493`: applied. "list" is a role word, so it is spoken only with the verbose interface on.
- `e59046f0`: ATS.
- `4095258b`: applied (the idle rebuild every 0.5 seconds of real time, the live watch every frame).
- From the copy commits: `PeekRender` and `CursorId` applied. `InjectedSearchKey` not needed: the search keys are handled where every press arrives, so a real and an injected press take one path.

### UI/GraphNodes.cs, GraphSheet.cs, Navigation.cs, Navigator.cs, NavTypes.cs, ControlTypes.cs, ElementAction.cs

- `GraphNodes` `ce600e30` (no position parameter): applied. `ef82c259` (`searchInside`): applied. `6ee499b2`, `d19c8a4a`, `d39da64c`: ATS or comments. WOTR's view-model factories are left out. `Slider` takes the four step sizes.
- `GraphSheet` `1dc0b694` (rows keyed by the object): applied. `ce600e30`: not applied, on purpose: `RowAt` and `FollowRowRefs` are kept from WOTR. `bc63df50`, `782f60b6` (a cell's row and column, each only when the move changed it): applied with ONI's "row {0} of {1}" and "column {0} of {1}", as position parts, so only with the verbose interface on. `b57423b9` (a row of nodes): applied. `6ee499b2`, `560eb3a7`: comments, applied.
- `Navigation`, `Navigator` `ce600e30`: applied. `a9dc0644`: applied. `635f1e45`: ATS. `f2227e88`: sound only, see above.
- `NavTypes`: no ATS commit.
- `ControlTypes` `db9b7e53` (`TextField`): applied, with no role word, as today. `ce600e30` (`Item` removed): applied; `KeyBinding` and `Spell` are left out too, since nothing in ONI uses them. `d19c8a4a`: ATS. Role words come after the control's own text and before the tooltip, which is today's order.
- `ElementAction` `ce600e30`, `83705783`: applied. F1's `Screen` is written against this shape.

### UI/Announcements

- Only `AnnouncementRegistry` is ported, and it is small: it holds the one rule (role words and positions are spoken only with the verbose interface on) and installs the announcer's words. `20d9678c` (the settings lookup kept per type and kind): not needed, there is no lookup. `ce600e30` (no reflection): applied, there is none. `fb1b409c`, `d19c8a4a`: ATS. `f6596c33` (`HintAnnouncement`): not needed; the hint kind is in the graph and has no setting.
- `Announcement.cs`, `CommonAnnouncements.cs`, `AnnouncementSettingsAttributes.cs` and WOTR's `AnnouncementOrderAttribute.cs` are not ported. They exist to generate a setting per kind and per control type. ONI has the one switch.

### Input

- `InputManager` `8785db85` (a long frame fires no repeat): applied, with `InputAction.RepeatCountdown` and `RepeatArmed`. `26010b06` (`KeyOf`, `KeysOf`): applied. `8e88ef6d` (`IsLive(binding)`): applied. `1dc0b694` and `500e3eec` (the type-ahead rule): applied in ONI's form: while a menu's search takes typed text no action on a bare letter fires, and while a search is under way none on bare Space or Backspace. `6c57c54b`, `e2272db3` (`CharBinding`): not taken. `4552015d`, `90a7fa46`, `7f4200a6`, `b2bb302e`: ATS. `4095258b`: already in F1's file. `StandDownReason` added for the dev route.
- `InputAction` `ad7d5293`: `Fixed` not taken (decision); `HelpAs` not taken yet, nothing needs it. `635f1e45` (`RepeatingWhen`): not needed.
- `KeyboardBinding`: ATS's key naming is ATS's. The display name here uses the game's names, the Mac's Option and Command, and nine mod strings for keys the game has no name for.
- `CoreInput.cs`: the file's shape applied, the keys are ONI's.
- `TypedText.cs`: applied over `UnityEngine.Input.inputString`. `CharBinding`, `KeyTaps`: not taken.

### Screens

- `Screen` `cc4681f2` (`OnStopGone`): applied. `922ea2ac`: F1's file has no `Wrap`. The Enter-does-the-only-option members, `JumpKeys`, `IsModWindow`, `TakesTypedText`, the look members: not taken.
- `ScreenManager`: checked against the checklist and against `4095258b`. Everything marked apply is there in ONI's form. One thing found: `Tick` handed `cur.OnUpdate` to `Safe`, which makes a delegate every frame; the guard is now written out.

### Log sites in the ported code

- `Navigation.Start`: `GraphErrors.OnError` is `Log.Error`. Through it go: an announcement part that throws, a control type's common parts that throw, two controls with one id, a `LandHere` hint that throws (all four from the graph layer), a screen's build that throws, the salvage of such a build that throws, a node's search text that throws, a key whose handler throws (`Navigation.DispatchJustPressed`), and a throw in the per-frame focus update (`Navigation.EnsureFocus`). Error in every case: the player loses speech, a key or a stable focus. In ATS each of these was logged as an error and play went on.
- `Navigation.MoveSound`: `Log.Warn` when the game's menu sound cannot be played. The move is still spoken; only the sound is lost.
- `ScreenManager.Tick`, the `OnUpdate` guard: `Log.Error` once per fault, as F1 had it.
- WOTR sites that are gone: the empty catch around a live part in `WatchLive` (LiveWatch reports through `GraphErrors`), and the empty catch in `PlayHover` (a node's own sound that throws is now caught with its key and is an error, because the throw would also cost the spoken move).
