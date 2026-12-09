# Navigator group: notes for F1

Written by the helper that ported the navigator group. The commit-by-commit marks are in `ats-checklist-core.md`, section "Final marks: the navigator group as ported".

## What is here

- `OniAccess/UI/GraphNavigator.cs`: the navigator. Keys, focus, what is spoken and as which kind of line, the idle rebuild, type-ahead, line review text.
- `OniAccess/UI/Navigation.cs`: the static front the rest of the mod talks to, and the navigator's hooks to the outside (clock, frame, modifiers, speech, sound, input method), each replaceable in tests.
- `OniAccess/UI/Navigator.cs`: the contract. `NavTypes.cs`, `ElementAction.cs`: small types.
- `OniAccess/UI/GraphNodes.cs`: node factories that know nothing of the game.
- `OniAccess/UI/GraphSheet.cs`: tables.
- `OniAccess/UI/ControlTypes.cs`: the control types and their role words.
- `OniAccess/UI/Announcements/AnnouncementRegistry.cs`: the one rule for role words and positions, and the announcer's words.
- `OniAccess/Input/CoreInput.cs`: the keys every screen shares, as a table.
- `OniAccess/Input/TypedText.cs`: the buffer of typed characters.
- `OniAccess/Strings/NavigatorStrings.cs`: fifteen new strings.
- Tests: `OniAccess.Tests/UI` (three files and a kit) and `OniAccess.Tests/Input` (four files): 70 cases.

## What F1 must wire

Nothing new in `ModuleMain`. The calls it already makes are the right ones, in the right order.

At load:

- `CoreInput.Register()` (already called, step 2). It calls `Navigation.Start()` first, which sets `GraphErrors.OnError`, installs the announcer's words and rule (`AnnouncementRegistry.Install`), sets `GraphAnnouncer.SpokenForm` to `TextFilter.FilterForSpeech`, gives line review its two hooks (`LineReview.FocusedText`, `LineReview.FocusedIdentity`), and sets `InputManager.UiDispatch`, `InputManager.TakesTypedText` and `InputManager.Searching`. Then it registers the shared keys.
- `SpokenForm` is how a tooltip that only repeats the line is told from one that adds something when one of the two still has markup, and how a search matches a name with markup in it. Nothing spoken is changed by it.
- `InputManager.TypingInGameField` is the controls thread's to set.

Every frame (already so in `ModuleMain.Tick`):

1. `InputManager.Tick`. It now starts with `TypedText.Tick()`, which reads the frame's typed characters before any key handler may spend one. Then it dispatches the keys; a menu key goes to `Navigation.DispatchJustPressed`.
2. `ScreenManager.Tick`. It attaches the navigator to the focused screen and ends with `Navigation.EnsureFocus()`: the landing, a focus change the game caused, live values.
3. `Navigation.TickTypeahead`. The typed characters, after the keys, so a key that moved focus this frame has moved it.
4. The areas' ticks.
5. `TypedText.EndFrame`. What nobody read is dropped.
6. `SpeechManager.Flush`.

At dispose: `Navigation.Reset()` (already called). It starts a fresh navigator, empties `TypedText`, takes the hooks out and puts the input method back to automatic.

Names the other layers asked about, all kept: `Navigation.Active as GraphNavigator`, `PeekRender()`, `CursorId`, `Navigation.HasFocus`, `Navigation.TickTypeahead`, `Navigation.Reset`, `TypedText.EndFrame`, `TypedText.Inject`, `CoreInput.Register`.

For the dev route `state`: `InputManager.StandDownReason()` (why the mod's keys are not live, or null) and `InputManager.IsLive(binding)` are there. `GraphNavigator.TypeaheadLive` and `Searching` say whether letters, and Space and Backspace, are the search's.

## For the speech helper: line review

`Navigation.Start` sets `LineReview.FocusedText` and `LineReview.FocusedIdentity` to the two members below, so nothing is left to wire.

- `Navigation.FocusedText()`: what the focused control says, read live on each call. Its own text, value, state and role word are one sentence joined with ", "; then the tooltip, then the position, each joined with ". " so each becomes a line of its own. Null when nothing is focused (the map, a screen with no content).
- `Navigation.FocusedIdentity`: an object to compare with `Equals`. It changes only when focus moves to another control, and stays the same while the control's text changes. Null when nothing is focused.
- The navigator does not register Alt+Up and Alt+Down.

## The keys

Registered in `CoreInput.Defaults`, all in `InputCategory.UI` except the first:

- `mod.toggle`: Ctrl+Shift+F12, in `InputCategory.Always`, calls `ModToggle.Toggle`.
- `ui.up`, `ui.down`: Up, Down. Repeat while held.
- `ui.left`, `ui.right`: Left and Right, each with four bindings: plain, Shift, Ctrl, Ctrl+Shift. Repeat while held. The binding that is down gives the step size (`Navigation.StepOf`): no modifier is `Small`, Shift `Medium`, Ctrl (or Option, or Command) `Large`, both `Huge`. It reads the binding, not the raw keys, so it follows the Mac's renaming and a rebound key.
- `ui.next`, `ui.prev`: Tab, Shift+Tab. Repeat while held.
- `ui.activate`: Enter and the keypad's Enter.
- `ui.back`: Escape. Registered with `YieldsToGame(() => Navigation.BackGoesToGame)`.
- `ui.home`, `ui.end`: Home, End.
- `ui.groupPrev`, `ui.groupNext`: Ctrl+Up, Ctrl+Down (Option on the Mac, through `AddBinding`). Repeat while held.

Every shared key is marked essential, so loading saved keys never leaves one with no key.

The navigator also answers `ui.delete` (it runs the focused node's `OnDelete`, and does not take the key when the node has none), but `CoreInput` does not register it: the brief's key list has no Delete, and the one existing help line for it is the notification menu's. The first area that needs Delete in a menu registers `ui.delete` in `InputCategory.UI`.

Letters, Space and Backspace are not actions. They arrive as typed characters (`TypedText`).

What each key does:

- Up and Down move one line and go round at the ends. The game's `HUD_Mouseover` plays on a step and `HUD_Click` on a step that went round. A list of one line is silent.
- In a screen with groups, Up and Down run through every line of the level focus is on, from one group into the next, and say the groups newly entered first ("fuel, coal").
- Right, or Enter on a group with no press of its own, goes into the group, onto its first line, with no sound and without the group's name. Right on a line with nothing under it is silent. Left goes out and speaks the group's line. Left on the top level is silent.
- Left and Right on a focused value change it, before any navigation. In a table they move across the columns and go round.
- Home and End go to the first or last line of the group or list focus is in. The line is read and the step sound played even when focus was on it already.
- Ctrl+Up and Ctrl+Down go to the first line of the previous or next group, going round with the click. On the top level of a part with groups they are Up and Down. In a table or under headings they jump between regions. A flat list leaves them alone (the key is not taken).
- Tab and Shift+Tab move between the parts of a screen and go round, with the same two sounds. With one part they do nothing, in silence. On a screen that starts unfocused, Tab past the last part gives the keyboard back to the map and says the screen's name.
- Enter presses. The node's state line, when it has one, is spoken at once.
- Escape, in this order: ends a search ("Search cleared"); leaves a group; on a screen that starts unfocused, gives the keyboard back to the map; runs the screen's `ActionIds.Back` action. `Navigation.BackGoesToGame` is true only when none of the first three applies and the screen says `BackGoesToGame`; then the key is not the mod's at all.
- While an input method is composing, every menu key is ignored.

## Type-ahead

- Typed characters come from `TypedText`, filled from `UnityEngine.Input.inputString` once a frame. Only letters start or extend a search, in any script. None while Ctrl, Alt (Option) or Command is held.
- Space joins a search that is under way and never starts one. Backspace (the typed character, 8 or 127) takes a letter off; the last one ends the search with "Search cleared".
- The frame a screen takes the focus, typed characters are dropped, so the key that opened it is not searched.
- While a search has hits, Up and Down step through them and go round, with no sound; Home and End go to the first and last hit. Escape ends the search and does not close the screen. Enter presses the hit and leaves the search standing. Any other menu key ends the search in silence and then does its own work.
- A search also ends when focus is no longer on the line it last landed on, when the screen changes, and on Enter into a group.
- There is no timeout. `TypeAheadSearch.SearchFresh` is unused. Ruling: today's behaviour.
- A hit is spoken as an answer to a key, with no sound, and without the name of the group it is in.
- What is searched is the focused part of the screen, opened or not, from a build with every group open. The screen states the scope: `Screen.SearchScope` (`Leaves` by default, `CurrentLevel`, `Roots`), `Screen.SearchDepth` (a fixed depth), `Screen.SearchGroupsByRoot`. The search filter of the old code is per node: a line that must not be found sets `NodeVtable.ExcludeFromSearch`. A table row is one candidate.
- The text matched is `NodeVtable.SearchText`, or the node's first part. `NodeVtable.SearchSecondary` (new) is other text the line is found by; a match in the name always ranks first.
- `Screen.AllowsTypeahead` false turns the search off for a screen. A focused part in which every line is excluded from the search also leaves letters alone.
- While the search takes typed text, the input manager keeps every action bound to a bare letter from firing, and while a search is under way every action on bare Space or Backspace. So a screen may bind Space (to pin, to paint) and still have a search.
- `TypedText.SpendKey()`: a key handler that moves focus into a menu calls it, so the key's own letter does not start a search there.

## Crossing scope

`Screen.Crossing` is `FullTree` by default. `WithinGrandparent` keeps Up, Down, the group jump and a `CurrentLevel` search on the third level and deeper inside the lines that share the focused line's grandparent group. It is `KeyGraph.WithinGrandparent`, which the navigator sets from the screen.

## Speech kinds

- `KeyAnswer`: every move a key made, a press's state line, a value after Left or Right, every line of the search, the screen's name when Tab or Escape gives the keyboard back to the map.
- `ScreenChange`: the landing when a screen takes the focus or gets it back.
- `LiveChange`: a value that changed under the focus, and the landing when focus moved because the list changed.

On F1's question 6, how a screen opened by a key could be told apart: the navigator cannot know, but two things already see every key. `InputManager.Tick` knows the frame it last dispatched a mod key, and `ModInputRouter.OnKeyDown` sees every key the game acts on. If each records its frame number, `ScreenManager.SyncFocus` can pass `KeyAnswer` for the name when a key went down within the last three frames (a game screen counts from its second active frame) and `ScreenChange` otherwise, and `Navigation.Attach` could take the same flag for the landing. It is a guess by timing, so a notification that opens a dialog in the same frame as an unrelated key press would interrupt. I did not build it.

## Parity: "Menu navigation behaviour every screen inherits", line by line

Kept: Up and Down with wrap and the two sounds, silent with one line; Home and End with the step sound even when already there; Ctrl+Up and Ctrl+Down between groups, as Up and Down on the top level, ignored by flat lists; Enter; Tab passed to the screen and swallowed with one part; Left and Right adjusting with four step sizes; Right and Enter drilling to the first child with no sound and no prefix; Right on a leaf silent; Left going up and speaking the parent, silent on the top level; Up and Down across parents with the changed ancestors first; the nearest line when the focused one goes; the crossing scope; the engine returning what happened and the navigator turning it into sound and speech; nothing kept between builds; the map getting no menu keys while unfocused.

Not kept, with the reason:

- "Opening a screen speaks its name, interrupting." The name is `ScreenChange`, queued. The speech rule: only an answer to a key interrupts, and the screen manager cannot tell.
- "Items that are not valid are skipped." A disabled control is listed and says "unavailable" and why (the end state). A line the screen does not declare is of course not there.
- "Returning to a screen when a dialog over it closes speaks its name again and resets the cursor to the first item." Focus returns to the control it left, and that control alone is read (the end state: focus follows the thing).
- "Drilling and going back clear type-ahead": kept. One difference: Enter on a line that is not a group leaves the search standing, so Down after it is still the next hit. The old code did the same, since Enter never touched the search.
- Escape inside a group leaves the group first. The old code let Escape close the screen from any depth. This is from the brief ("an open submenu"), not from the parity document, and is easy to turn round: drop the `InSubmenu` test in `GraphNavigator.Back` and in `BackGoesToGame`.
- Right or Enter on a group with nothing in it says "empty". The old code was silent, because such an item was not a group there. Here the line has already said "submenu" with the verbose interface on, so silence would be a key that does nothing.
- A menu's first focus is the first line, except where a part of the screen has a selected member (a radio group, a tab strip): then it is that one. The graph's rule.

From "Verbosity": the order is the control's own text, the role word, the tooltip, the counts, as today. Not carried here, because they belong to the screens that have them: "sort button" on a sortable header, ", table" or ", grid" on a screen's name (a `GraphSheet` region says "table" as its role word), "tab {0} of {1}" after a tab switch.

## Mac

- `KeyboardBinding.DisplayName` says "Option" and "Command" where the binding holds those keys (the mod's two existing strings), "Ctrl", "Shift" and "Alt" in the game's words, and the key in the game's word where `GameUtil.GetKeycodeLocalized` has one. For the arrows, Home, End, the page keys and Delete the game has no name and logs a warning when asked; those nine have mod strings (`STRINGS.ONIACCESS.KEY_NAMES`).
- An action that has no key on the Mac: `AddBinding(key, ..., onMac: false)`. The action is still registered there, with no default key. The key list leaves out an action with no key, and the player can give it one. So it is neither `MacHidden()` nor leaving the registration out: it is leaving the default out.
- `InputManager.KeyOf("ui.activate")` and `KeysOf(...)` give the key's spoken name for a line that tells the player what to press.

## InternalsVisibleTo

`[assembly: InternalsVisibleTo("OniAccess.Tests")]` for the module is at the top of `OniAccess/UI/Navigation.cs`. (The one in `Mod.cs` is the host's.)

## For the framework guide: what a screen author uses

Declaring content, on the `GraphBuilder` a screen's `Build` gets (see `graph.md` for all of it):

- `b.BeginStop(key)`: a part of the screen, reached with Tab.
- `b.AddItem(id, node)`: a line. `b.PushContext(label)` and `b.PopContext()`: a heading over lines.
- `b.BeginGroup(id, GraphNodes.Group(() => name))` and `b.EndGroup()`: a group. `b.IsExpanded(id)` lets a screen skip declaring a closed group's lines, which is what keeps a big screen cheap.
- `new GraphSheet(b, key)`, `Region(title, columns)`, `Row(primary, rowObject, cells...)`, `RowAt(...)`, `Finish()`: a table.

Identity: `ControlId.Referenced(gameObject, key)`. Pass the live game object; focus follows it.

Nodes, from `GraphNodes`. Every text is a function read at the moment of speaking, and game text is passed through as it is:

- `Text(text)`, `Heading(text)`.
- `Button(label, activate, enabled, disabledReason)`. `activate` presses the live control. It runs for a disabled button too, so the game's own refusal comes along.
- `Toggle(label, isChecked, onToggle, enabled, disabledReason)`.
- `Slider(label, value, adjust, enabled, disabledReason)`: `adjust` gets the sign and one of four `AdjustStep` sizes. `Adjust.OneSize` and `Adjust.TwoSizes` wrap a handler that knows fewer.
- `Dropdown(label, value, openList, ...)`, `ChoiceOption(label, selected, select)`, `Tab(label, selected, select)`, `Group(label, searchInside)`.
- `.WithTooltip(text)` on any of them: the tooltip is spoken with the line, after the role word. The announcer leaves it out when it only repeats the line.
- Parts for a node built by hand: `LabelPart`, `ValuePart` (live: a change under the focus is spoken), `SelectedPart`, `DisabledPart(enabled, reason)`, `TooltipPart`.

What a screen never writes: a speech call for navigation, a role word or a position in a label, a key poll, a sound for a move.

Members of `Screen` the navigator reads: `Build`, `ScreenName`, `StartUnfocused`, `InitialFocusStop`, `AllowsTypeahead`, `SearchScope`, `SearchDepth`, `SearchGroupsByRoot`, `Crossing`, `BackGoesToGame`, `GetActions` (for `ActionIds.Back`), `CapturesRawInput`, `KeepStateOnPop`, `OnStopGone`.

Asking for focus from a handler: `Navigation.FocusNode(id)`, `Navigation.FocusNode(id, quiet: true)` for a line the player has just heard, `Navigation.FocusStop(stopKey)`. The move is applied and read on the next frame.

A worked example, a save list with a filter switch and a group of older saves:

```csharp
protected override void Build(GraphBuilder b, LoadScreen view) {
	b.BeginStop("saves");
	b.AddItem(ControlId.Referenced(view.autosaveToggle, "autosaves"),
		GraphNodes.Toggle(
			() => view.autosaveLabel.text,
			() => view.autosaveToggle.isOn,
			() => Press.Click(view.autosaveToggle)));

	foreach (var entry in view.currentEntries) {
		var save = entry;
		b.AddItem(ControlId.Referenced(save, "save"),
			GraphNodes.Button(
				() => save.nameLabel.text,
				() => Press.Click(save.button),
				enabled: () => save.button.isInteractable,
				disabledReason: () => save.tooltip.GetMultiString(0))
			.WithTooltip(() => save.dateLabel.text));
	}

	var older = ControlId.Structural("older");
	b.BeginGroup(older, GraphNodes.Group(() => view.olderHeader.text));
	if (b.IsExpanded(older))
		foreach (var entry in view.olderEntries) {
			var save = entry;
			b.AddItem(ControlId.Referenced(save, "save"),
				GraphNodes.Button(() => save.nameLabel.text, () => Press.Click(save.button)));
		}
	b.EndGroup();

	b.BeginStop("buttons");
	b.AddItem(ControlId.Referenced(view.closeButton, "close"),
		GraphNodes.Button(() => view.closeLabel.text, () => Press.Click(view.closeButton)));
}
```

The field names are made up; the shape is the point. Nothing is kept between calls, every label is read when spoken, each line's identity is the game's own object, and each press is a click on the live control. One caution on the closed group: a search reads a build with every group open, and in that build `b.IsExpanded(older)` is true, so the older saves are still found by typing.

## Changes to files of other layers

Each is small and was needed for something in the brief or the rulings.

- `UI/Graph/KeyGraph.Submenus.cs`, `KeyGraph.Search.cs`: `KeyGraph.WithinGrandparent` (the crossing scope), applied in `Cross` and in `SearchCandidates` for the current-level scope. The graph notes say this is where it belongs.
- `UI/Graph/GraphTypes.cs`: `NodeVtable.SearchSecondary`.
- `UI/Graph/LiveWatch.cs`: the merged list of a node's parts is made once per node, not on every poll. The navigator polls every frame, and this was the last per-frame allocation on the idle path (it is the one named in my checklist under commit 4095258b). `Rebaseline` drops it.
- `UI/TypeAheadSearch.cs`: its own `SearchScope` enum is gone and it uses the graph's, which has the same three values. With two enums of one name, any screen file that imports both `OniAccess.UI` and `OniAccess.UI.Graph` and overrides `Screen.SearchScope` did not compile. `OniAccess.Tests/TypeAheadSearchTests.cs` got one `using` alias for it. The two `SearchCandidate` classes still share a name; only the navigator uses both.
- `Input/InputManager.cs`: `TypedText.Tick()` at the top of `Tick`; the long-frame repeat fix; `KeyOf`, `KeysOf`, `IsLive(binding)`, `StandDownReason`; the `Searching` hook and the rule that a bare letter (and, in a search, bare Space and Backspace) is search text and fires no action; a `using` alias, because `Screen` was ambiguous with Unity's.
- `Input/InputAction.cs`: `RepeatCountdown` and `RepeatArmed` in place of `NextRepeatTime`; `AddBinding(..., onMac)`.
- `Input/KeyboardBinding.cs`: `DisplayName` and `KeyName`.
- `Screens/Screen.cs`: `SearchScope`, `SearchDepth`, `SearchGroupsByRoot`, `Crossing`, `OnStopGone`.
- `Screens/ScreenManager.cs`: the `OnUpdate` guard written out (see below).
- `UI/Controls/Press.cs`: one type name qualified (`UnityEngine.EventSystems.EventSystem.current`). The game has a class named `EventSystem` in the global namespace, which wins over the `using`, and the file did not compile.

## Commit 4095258b against F1's two files

- `ScreenManager`: the poll fills kept lists, keeps the order by insertion, and returns early when nothing changed; `FocusedFirst` fills the caller's list. All as the commit has it. One thing found and fixed: `Tick` called `Safe(cur.OnUpdate, cur, "OnUpdate")`. Handing an instance method to `Safe` makes a delegate object every frame. The try is now written in place. The other `Safe(...)` calls with lambdas are on the paths that run only when the stack or the focus changes.
- `InputManager`: `RebuildLive` walks `InputCategories` and the bindings by index and fills kept collections. Nothing to change. The three hooks it calls every frame (`TakesTypedText`, `Searching`, an action's `YieldsToGame`) are lambdas with nothing captured, so they allocate nothing.
- The navigator's part: the idle rebuild runs every 0.5 seconds of real time (`IdleRenderEvery`), the live watch every frame against the kept render. A test pins both.

## What the tester should check in the game

Keys and sound:

- Up and Down in a menu: the hover sound on each step, the click when it goes round, and nothing at all in a list of one line.
- Hold Down in a long list (the codex). The repeat starts after the system's delay and runs at the system's rate. Then press Down once on a screen that is slow to build: focus moves one line, not two (the long-frame fix).
- Left and Right on a slider with no modifier, Shift, Ctrl and Ctrl+Shift: four step sizes. On the Mac the third and fourth are Option and Option+Shift.
- Ctrl+Up and Ctrl+Down (Option on the Mac) in a menu with groups, and that Control+Up on the Mac still opens Mission Control and does nothing in the game.
- Escape: with a search under way it only ends the search; inside a group it only leaves the group; on a game screen at its top level it closes the screen exactly once (the game does it, the mod stands aside); on a mod screen it runs the screen's own back.
- A press and release of Tab inside one frame with Macaw on the Mac (see the checklist's note on KeyTaps).

Type-ahead:

- Open a screen with its hotkey where that letter also starts a name in the list: the list must not jump to it.
- Type a name that sits inside a group that was never opened: focus lands on it, nothing but the line is read.
- Backspace in a search on the Mac. Unity gives Backspace as character 8 on Windows; the code also takes 127. If neither arrives on the Mac, Backspace does nothing there and needs a registered key instead.
- Space in a search ("copper ore"), and Space on a screen that binds Space with no search under way.
- A Chinese, Japanese or Korean input method: composing does not move the list, and the composed text searches.
- Type a letter with a screen reader's own key held (Insert or CapsLock) and check nothing odd reaches the search.

Focus and speech:

- Close a dialog over a screen: only the control focus returns to is read, not the screen's name or the list's.
- Pick from a dropdown and come back: the new value is read, not the old one.
- Press a button that removes its own row (delete a save): the next row is read within a moment, not half a second later.
- Leave a screen open while the game changes it (resources ticking): the value under focus is read as it changes; a row that appears or goes is noticed within half a second.
- The memory side of the idle rebuild: with a big screen open and nothing pressed, the mod's own garbage per second (F1's rebuild meter).
- Verbose interface on: "label, button, tooltip, 2 of 5"; off: "label, tooltip".
- A disabled button: "unavailable" and the game's reason, and Enter on it gives the game's refusal sound.

## Undecided

- Escape inside a group: leaves the group (the brief) or closes the screen (today). Built as the brief says.
- "empty" on an empty group, where today is silent.
- The step size strings. One action with four bindings has one help line, so the four existing lines ("Adjust value by 10 or 10 percent" and its three siblings) have no user in the generated help. The Left and Right lines are new strings. If the key list should say what each modifier does, it needs either four actions a side or a help line per binding.
- A screen opened by a key: see "Speech kinds".
- The key list shows the arrow keys through nine new strings. If the owner would sooner have no new strings there, `KeyName` can fall back to the key code's own name ("UpArrow").
