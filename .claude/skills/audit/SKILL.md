---
name: audit
description: Audit the whole Vision Not Included codebase (not a diff) against the project's rules - press the game's controls, read live, typed access, one registration per key, one speech rule, no silent failures, strings as LocStrings, reload safety - plus per-frame cost, abstraction quality and duplication. Use when asked to audit, review the codebase's health, or check the rules across all screens.
---

# Audit the codebase

A full audit of the mod, not a review of a change. The subject is whether the code keeps the project's rules, and its architectural health.

## Before you start

1. Read `CLAUDE.md` and `docs/framework-guide.md`. They are the rules; this skill only says how to check them. While the rewrite runs, `docs/rewrite-end-state.md` is the specification, and its section "Where calling the game directly is allowed" is the list of exceptions.
2. Scan every `.cs` file under `OniAccess/` and the strings files under `OniAccess/Strings/`. `legacy/` is the old code and is not audited.
3. The decompiled game is at `~/oni-rig/game-source`. Open the game's own screen class whenever a finding depends on what a control really does.
4. Report findings only. Do not fix anything unless asked.

## Checks, in order of importance

### 1. Press the game's controls

The central rule. A screen reads and presses the game's live controls; it does not rebuild what they do.

- Activation goes through `OniAccess/UI/Controls` (the press and set helpers and the node factories built on them): a real pointer click on the live `KButton`, `KToggle` or `MultiToggle`, or the live toggle, slider, dropdown or text field set through the control, so the game's own listeners, sounds and refusals come along.
- Flag every place a screen calls the method a control would have called: a screen's private click handler (`OnClickX`, `OnSelect_OK`), `KButton.SignalClick`, a delegate taken out of `onClick`, a game manager's method that a visible button calls. Search `OniAccess/Screens` and `OniAccess/Map` for calls on the game's screen and manager classes and judge each one: reading state is fine, changing state is a finding.
- The allowed exceptions are the ones the end state lists, where the player has no control to press: building placement, tool rectangles, utility routing and the cursor itself; schedule painting; a personal priority set with the 0 to 5 keys; opening one notification out of a group; picking a starmap or cluster map destination from a list; a slider's `onMove`. Each such call must carry a comment naming the game method it stands in for. One without the comment is a finding, and any call outside that list is a finding.
- A refusal must be heard: a disabled control is still listed and says why when the game gives a reason. Flag screens that drop disabled controls.
- Flag any own-built state that mirrors a game screen (own selection lists, own confirm logic, own copies of a panel's rows).
- Flag the game's debug and sandbox commands used outside `OniAccess/Dev`.

### 2. Read live

- Text and state come from the game's screen and its objects at the moment of speaking. Flag fields that hold game state between frames: cached labels, cached rows, cached counts, snapshots. The only acceptable field is a reference to a live component, read at speech time.
- A screen's `Build` declares its content fresh on every render. Flag retained trees, discovery steps, retry timers, rebuild bookkeeping and dirty flags.
- A value that changes while focused is a live announcement part, not polling written by hand in a screen.
- Flag a kept `LocString`: the game replaces the object in a `LocString` field when a translation loads. A label kept for later is a function that reads the field (`() => STRINGS.ONIACCESS.X.Y`), or a setting's `LocString` resolved through `Setting.Resolve`.
- Focus follows the thing: flag a `ControlId` keyed by list position where rows can come and go.

### 3. Typed access and reflection

- `Assembly-CSharp` and `Assembly-CSharp-firstpass` are referenced publicized: private game members are ordinary code. List every use of `System.Reflection`, `AccessTools`, `Traverse` and `Type.GetType("...")` against the game. Each needs a comment saying why typed access was impossible; one without is a finding. `Traverse` for a plain member read is always a finding.
- Flag string-based lookups (`GameObject.Find("...")`, `transform.Find` by name) where the game's class has a typed field.
- Harmony patches: list them all with what they patch and why. Patch classes are named `GameType_MethodName_Patch`. They are applied and removed by `ModuleMain` under the generation's Harmony id; flag a patch applied any other way without its own removal.

### 4. Keys

- One registration per key: every key is an `InputManager.Register` call that carries the binding, the help line and the handler, in a category. Flag `UnityEngine.Input.GetKey*` anywhere outside `OniAccess/Input`, the dev tools and the one documented poll in the speech layer (Control silences the system voice). Never a key polled in a screen.
- Flag a key written by hand a second time: a help line that names a key as text, a consumed-key list, a key name in a string. The game's own hotkeys can be rebound: flag any string or comment that names one as a fixed letter. Keys in speech come from `InputManager.KeyOf`.
- Every overwrite of a game hotkey is deliberate: for each mod key whose chord the game also binds by default, `docs/hotkey-reference.md` says what the original did. Flag the ones it does not list.
- The same keys in every menu, as `OniAccess/Input/CoreInput.cs` registers them. Flag a screen that gives Enter, Tab, Escape, Home, End or the arrows a meaning of its own, and any details key, right-click key or Plus and Minus.
- `UnityEngine.Input` is fully qualified inside the `OniAccess.Input` namespace.

### 5. Speech

- One speech rule, in one place. All speech goes through `Tts.Speak(text, SpeechKind)`; flag direct calls into the speech manager's backends. Callers say which kind of line it is: `KeyAnswer` only for speech that answers a key the player just pressed (a focus move, a cursor move, a command's result). Flag `KeyAnswer` on anything the game starts: an event, a notification, a screen the game opened by itself, a value changing under the focus.
- Game text is never changed, truncated or reworded. Flag tag stripping, trimming or rewording of game text outside `TextFilter`.
- Mod text is a `LocString` under `STRINGS.ONIACCESS`, in the area's strings file. Scan for English literals reaching `Tts.Speak`, node labels, screen names, help lines and settings labels. Dev routes and log lines are exempt.
- Prefer the game's own `STRINGS` over a new mod string: flag a new mod string whose text the game already has.
- Flag a sentence glued from separate strings with `+` or interpolation: a translation cannot reorder it. A sentence is one string with `{0}` variables.
- Role words and positions come from the control type and the announcer, behind the verbosity setting. Flag screens that add "button", "3 of 10" or similar by hand.
- Concise announcements, for mod text only: no positional counts, no navigation hints unless the controls are unusual, no redundant context, no type suffix when obvious, the distinguishing word first, no em dash.
- Run `./test.sh` and report the strings key test: no existing key may be renamed and no English reworded without an entry and a reason in `OniAccess.Tests/strings-removed.txt`.

### 6. No silent failures

- Every catch block logs through `Log.Warn` or `Log.Error`. Flag an empty catch, and a catch that returns a default without logging.
- `Log.Error` ends the player's session. Judge every log call: anything that costs the player speech or a feature, or falls back to something worse, is an error; `Log.Warn` is only for what does not touch play. Flag errors downgraded to warnings to keep the game running, and warnings that should be errors. Flag `Debug.Log` used directly.
- Flag defensive null handling where null is not a legitimate, expected state: a swallowed null hides the bug a crash would show.
- A per-frame path that can fail every frame logs once, not sixty times a second.

### 7. Reload safety

- Everything the module hooks into the game or the host is undone when the module is disposed: Harmony patches, subscriptions to game events (`Subscribe`, `+=` on a game object's event), GameObjects and components, the handler in the game's input tree, native speech handles, translation registration, dev routes, static registries. For each hook in `OniAccess/`, find its undo step in the area's registration file (`Dispose`) or in `ModuleMain.Dispose`.
- Listeners added to game controls (`onClick +=`, `AddListener`) are a finding in a screen at all: a screen presses and reads, it does not hook.
- `Load` must work again on the same assembly after `Dispose` (the loader rolls back to the old generation): flag statics that `Dispose` leaves set.
- Nothing module-shaped is kept by the host. The host stays small: entry point, native speech preload, per-frame tick, module loader, logging, dev server core.

### 8. Structure

- Each area keeps to its own folder under `OniAccess/Screens` or `OniAccess/Map`, its own strings file and its own registration file. Flag screens, keys or events registered from the wrong place, strings in the wrong file, and anything area-specific in `ModuleMain.cs` or `Areas.cs`.
- Shared code (`UI`, `UI/Graph`, `UI/Controls`, `Input`, `Speech`, the details screen framework) is not copied into areas. Flag near-duplicates of shared helpers.
- `OniAccess/UI/Graph` and the other pure cores use only the base class library. Flag a Unity or game reference there.
- None of the old structure: no handler stack, no widget lists, no discovery step, no retry timers.
- Dev code is inside `#if DEBUG`. A Release build must contain no dev server.
- The details screen: an offline test lists every side screen class in the game and fails on any without a typed section. Report its result.

### 9. Per-frame cost and garbage

- `Tick`, `OnUpdate`, `IsActive`, `Build` and anything they call run every frame or several times a second. Flag scene scans there (`FindObjectsByType`, `GetComponentsInChildren` over large trees), LINQ and other allocations in a poll, closures allocated per frame, and string building that runs when nothing is spoken.
- Flag `Build` paths that construct content the player cannot reach (closed groups, hidden tabs).

### 10. Abstractions, reuse and complexity

- Patterns repeated in three or more files that should be one helper. Base classes or interfaces with a single implementation. Layers that add nothing.
- Similar screens solving the same problem in different ways.
- Files over about 300 lines and methods over about 50: should they be split?
- Comments that describe the change history instead of the current state. TODO comments, commented-out code, leftover temporary logging.
- Tests: every test should have a plausible failure not covered by another test, and test real code paths. Flag tests of individual screens.

## Output

Plain lists, no tables, no diagrams.

Start with a summary: the number of critical issues (a broken rule from checks 1 to 7, or a bug waiting to happen), improvements, and notes.

Then the findings, most severe first. For each:

- Area: which check it falls under.
- Files: path and line.
- What: the issue.
- Why it matters.
- Suggestion: a concrete change.
