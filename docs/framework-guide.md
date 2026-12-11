# The framework guide

How to write a screen, a details section, a map key, an event, a setting and a string. Read `CLAUDE.md` first: it holds the rules, and this page says which pieces to use. `docs/decisions.md` holds the decisions on behaviour, and the places where calling the game directly is allowed.

Three screens are worked examples:

- The main menu: `OniAccess/Screens/FrontEnd/MainMenuScreen.cs`. A plain list of the game's buttons.
- The pause menu: `OniAccess/Screens/FrontEnd/PauseMenuScreen.cs`. A list read from the game's own button data, with a text line.
- The details screen: `OniAccess/Screens/Details/EntityDetailsScreen.cs`, with a dialog over it: `ConfirmDialogReader` in `OniAccess/Screens/Common/ConfirmDialogScreen.cs`. One game screen that shows, hides and changes its subject, and a second game screen stacked on top.

## The idea

- A screen is a class that says three things: when it is showing, what it contains, and how Escape leaves it.
- "What it contains" is declared fresh from the live game every time the mod needs it (on every key press, and twice a second while idle). Declare nodes; keep nothing. Every label and value is a function that reads the game at the moment of speaking.
- Every action presses or sets the game's own live control. A screen never calls the method a control would have called.
- Focus follows the game object a node was made from. When the game rebuilds a list under the player, focus stays on the same thing, or lands on its neighbour and says so.
- A screen writes no speech calls for navigation: the navigator reads what focus lands on, reads a value that changes under the focus, and says the screen's name.

## Where things go

Each area has a folder, a registration file and a strings file. Work inside yours.

- Screens: `OniAccess/Screens/<Area>/`. Map features: `OniAccess/Map/<Area>/`. Events: `OniAccess/Events/`. Sound: `OniAccess/Audio/`.
- The registration file, `<Area>Registration.cs`, is a subclass of `Area`: its `Name`, and an `override` of each entry point it has something for. A new area adds its `new <Area>Registration()` to the list in `OniAccess/Areas.cs`. The module calls the six entry points of every area in the order of that list (`Dispose` in reverse order):
  - `RegisterInput()`: the area's keys and its own input categories.
  - `RegisterSettings()`: its settings, before the saved settings load.
  - `RegisterScreens()`: its screens.
  - `Start()`: after the saved settings have loaded and speech is up.
  - `Tick()`: every frame, after the screens, while the mod is on. An area that must act while the mod stands aside (switched off, or the crash dialog up) overrides `TicksWhileAside` as `true`.
  - `Dispose()`: undo what the area hooked into the game or the host. A hook left behind is doubled by the next reload.
- Strings: `OniAccess/Strings/<Area>Strings.cs`.
- The order of the areas in `Areas.cs` must never matter to you. What every area needs is ready before the first area runs each step: the events core before `Start` (you may raise an event there), speech, the settings no area owns. Two rules keep it so:
  - Keys are registered in `RegisterInput` only. A key registered later is refused when the module loads, because it would have no saved binding.
  - Settings are registered in `RegisterSettings` only, before the saved file is read. For a settings category two areas share, both call `ModSettingsRegistry.EnsureCategory(path, labels)`; neither assumes the other ran first.
- Nothing area-specific goes in `ModuleMain.cs` or `Areas.cs`. Shared code (`UI`, `UI/Graph`, `UI/Controls`, `Input`, `Speech`, `Screens`' base classes, the details framework) is used by every area: change it with care and only for what all areas need; prefer a helper in your own area.
- A Harmony patch is a class with `[HarmonyPatch]` anywhere in your area, named `GameType_MethodName_Patch`. The module applies every such class at load and removes them at unload; you write no patching code. Private game methods are named directly (`nameof(InputInit.Awake)`).

Two traps of this game's assemblies:

- The game has global types named `Action` and `DateTime`. Write `System.Action` and `System.DateTime`.
- The game replaces the object in a `LocString` field when a translation loads. Never keep a `LocString` in a field or pass one to something that keeps it. Where a label is kept for later, pass a function that reads the field: `() => STRINGS.ONIACCESS.HELP.SELECT_ITEM`. The settings classes are the one exception: they take the `LocString` and resolve it by its key each time.

## A screen over one of the game's screens

Most screens are this. The game keeps its open screens in `KScreenManager`'s stack; the mod's `ScreenManager` reads that stack every frame and makes one mod screen for each live instance of a registered class. Nothing is hooked: there is no patch on a show method and no event to miss.

1. Open the game's class in `~/oni-rig/game-source` and read it: its fields, what `OnActivate`, `OnShow` and `OnKeyDown` do, what each button's listener does.
2. Derive from `GameScreen<T>` with the game's class, and register it from your area's `RegisterScreens`:

```csharp
ScreenManager.RegisterGame<PauseScreen>(view => new PauseMenuScreen(view));
```

3. Declare the content in `Build(GraphBuilder b, T view)` from the live `view`.

What the base class does for you:

- The screen is active while the game's screen is (`IsScreenActive()`), from the second frame on: the game is still filling a view in on the frame it opens.
- It sits where the game puts its screen: its layer is `Layers.Game` plus the game's sort key, and screens of one layer keep the game's own order. A dialog the game opens over your screen is on top of it without either knowing the other.
- Two live instances of one class are two screens, each with its own `View`.
- A subclass of a registered class with no registration of its own uses its nearest base class's.
- Escape is left to the game (`BackGoesToGame`): the game's screens close themselves on the game's own Escape, with their own sounds and side effects. The mod closes nothing.
- The screen owns the keyboard (`Exclusive`): none of the game's hotkeys act under a menu.

What you may override:

- `ScreenName`: spoken when the screen gains focus. Read it from the game (the screen's title text) wherever the game has it.
- `Shown(view)`: for a class whose object stays active while it shows nothing. Answer from the game's own state.
- `Subject(view)`: for one view that serves many things in turn (the details screen). When the object it returns changes, the screen starts afresh in place: its name is spoken again and focus goes to the top.
- `Layer`, when the game's order is not what the player sees.
- `Exclusive => false` and `InputCategories`, for a screen that shares the keyboard with the map.
- `KeepStateOnPop => true`, where leaving is not really closing.

How a game screen comes and goes:

- A screen that closed and opens again starts at its top and says its name, unless it says `KeepStateOnPop`.
- Some game screens hide themselves while a dialog of their own is up (the pause menu behind its "quit?" question). That is covered, not closed: while another game screen is over its place the screen keeps its focus, and when it comes back the line the player left is read, without the screen's name.
- A screen that says its name when focus comes back to it (the map, which has nothing focused to read) does not say it when the key that closed the screen over it was answered in words in the meantime: after a jump from a menu the player hears the cursor's readout, not the map's name after it. With nothing else spoken the name is said as before. When the answer comes later than the key (picking a world closes the list now, and the cursor's readout comes once the game has switched), the handler that closes the screen calls `ScreenManager.PromiseAnswer()`, and the name is not said in the wait.
- When a screen leaves, the screen under it does not get the focus at once. The game's flows close one screen and open the next a frame or two later; the screen underneath is given the focus, its name and its focused line only if nothing new has opened after three frames. A screen that opens new takes the focus the frame it counts.

A game screen class that is modal and has no mod screen is read by the last-resort reader (`UncoveredModalScreen`: its texts and buttons in order), and a warning names the class in the log once: write it a screen of its own. A modal with nothing to read (`LoadingOverlay`) goes on `UncoveredModalScreen.NothingToRead`: it is not read, every mod screen under it stands aside while it is up, and nothing is logged.

## A screen that is not in the game's stack

The map, the mod's own menus, and game views that are not `KScreen`s or are shown by `SetActive` alone: derive from `Screen`, answer `IsActive()` from the live game every frame, give it a `Layer` from `Layers`, and register one instance with `ScreenManager.Register(new MyScreen())`.

- Game views that need this: `MinionSelectScreen` never activates (its `OnSpawn` skips the base), so it is not on the game's stack and `IsScreenActive()` is false for it, though its three `CharacterContainer`s are on the stack. `OutfitBrowserScreen` and its siblings are not `KScreen`s and are shown by `SetActive` alone. `LockerMenuScreen` and `LockerNavigator` are on the stack from launch, inactive until opened, so `GameScreen<T>` fits them. `LoadScreen` is on the stack only while open in an ordinary setup; the game can also keep it active behind the main menu for its save migration panel, and its screen must answer `Shown` false then.
- A mod menu handles Escape itself: it leaves `BackGoesToGame` false and offers a back action (`GetActions` returning an `ElementAction` with `ActionIds.Back`).
- A sub-screen the mod opens from a screen (a list of choices) is not registered: the parent calls `PushChild(child)` and `RemoveChild(child)`.
- `ScreenManager.ScreenActivated` is raised when any screen comes onto the stack, for code that waits for a screen it does not own.

## Declaring content

`GraphBuilder` builds the screen. Declare top to bottom what the live view shows now.

- `b.BeginStop("name")`: start a Tab stop. Everything added until the next `BeginStop` belongs to it. Up and Down move inside a stop; Tab and Shift+Tab move between stops. The key must be stable: the stop's remembered place is kept under it.
- `b.AddItem(id, node)`: one line. `b.AddLabel(id, () => text)`: a line of text.
- `b.StartRow(rowKey)` ... `b.EndRow()`: controls side by side, moved through with Left and Right.
- `b.PushContext(label, role)` ... `b.PopContext()`: a heading. It is spoken once, when focus enters it, and Ctrl+Up and Ctrl+Down jump between headings.
- `b.BeginGroup(id, headerNode)` ... `b.EndGroup()`: a group: a line that leads into a submenu, entered with Right or Enter and left with Left. Type-ahead finds the lines inside a group, not the group; `GraphNodes.Group(label, foundByName: true)` makes the group a hit by its own name too (codex categories). Under the `CurrentLevel` and `Roots` scopes a search finds only the lines on its level; `searchInside: true` adds the lines inside that group, open or closed, and landing on one opens it (a storage filter's resources). The search reads a build with every group open, so a closed group's lines cost nothing until a letter is typed. Check `b.IsOpen(id)` before building a closed group's lines when they are costly.
- `b.SetStart(id)`: where focus lands first.
- `b.NodeCount`: how many lines have been declared so far, for code that asks whether something it ran against the builder declared anything.
- Tables: `GraphSheet` (see "A table" below). Rows as rows, columns as columns, for values the player reads and compares.

Identity, which is what makes focus follow the thing:

- `ControlId.Referenced(gameObjectOrModel, key)`: the usual one. The reference is the game object the line stands for; the key is any stable value.
- `ControlId.ForObject(gameObject)`: the object is the key too.
- `ControlId.Structural(key)`: a line no game object stands behind.
- Never key by list position where rows can come and go: the next row would silently take over the focus.

The nodes (what a line says and does). Every text is a function read at the moment of speaking, and game text is passed through as it is: the speech layer strips rich text and names icons.

Over one live control, one line each, from `OniAccess/UI/Controls/GraphBuilderControls.cs`. The identity is the control's own object. A control that is null or hidden is left out; a disabled one is declared. The label is the text the game shows inside the control (for a control that is only a picture, its tooltip); pass `label` where the game shows the name elsewhere. The tooltip is the control's own. A control the game destroys under focus is not read again until the next render declares what stands there now: the navigator checks the node's target (the control) and its identity's object before it reads the kept node.

- `b.Button(control)`: anything a left click presses: a `KButton`, a `MultiToggle` used as a button, a Unity button, or a control that only handles pointer clicks (a skill widget, a row). `b.Button(control, () => enabled)` where the game keeps the enabled state somewhere else.
- `b.Toggle(ktoggle)`: "label, on" or "off", from what the game shows (the toggle's picture where it has one, not `isOn`).
- `b.Toggle(multiToggle)`: a `MultiToggle` used as a check box, up to four states: off, on, mixed, or off, selected, disabled.
- `b.Toggle(control, () => isOn)`: a control whose state the game shows another way (a button with a check mark).
- For all three, `settlesLater: true` where the game changes the state a frame or more after the click: the state is then spoken when it changes.
- `b.Tab(control, () => selected)` and `b.Choice(control, () => selected)`: a tab, and one of several options.
- `node.SelectsOnLanding(control, () => selected, enter)`: a line whose selection decides what another part of the screen shows (the skills screen's duplicants, the saves of a colony). Landing on it presses the control, with no Enter; `enter` moves focus into the part it shows. Only where the selection does nothing else, and only where the part is a Tab stop of its own: in one list the player would select every line on the way past.
- `b.Slider(slider, label, value)`: a `KSlider` or Unity slider. Left and Right move it; no modifier, Shift, Ctrl and Ctrl+Shift are the four step sizes (1, 10, 100, 1000 for a whole-number slider; 1, 10, 25 and 50 percent of the range for any other). Pass `value` to read the value as the game shows it; without it the bare number is spoken.
- `b.Dropdown(unityDropdown, label)`: a picker. Left and Right pick the previous and next option and go round.
- `b.DropDown(gameDropDown, label, value: () => ...)`: the game's own `DropDown` (side screens). Pass `value` where the dropdown keeps no label of its choice (it shows a picture). A group: Enter opens the game's list, each row is the game's row with the game's own enabled state and reason, Enter on a row picks it.
- `b.TextField(field, label)`: a `KInputTextField`, `KInputField` or `KNumberInputField`. Enter starts typing (see "Text entry").
- `b.NumberField(numberField, label, units)`: a number field with the units text the game shows after it: "Capacity, 500 kg". `units` reads the label beside the field, for a field whose own text has none.
- `b.SliderWithField(slider, numberField, label, units)`: one line for a slider and the number field beside it, which are two views of one value. Left and Right step the slider with the four sizes; Enter types in the field; the value is the field's text with its units. Pass `value` where the field's text is not the setting. Declare this, not a slider line and a field line that read alike.
- `b.SliderSet(set, () => fallbackName)`: one of the game's `SliderSet`s (the slider side screens) as that one line, named by the game's title over the slider. `ControlNodes.SliderText(value, decimals, units)` writes a setting as the game writes its minimum and maximum.
- `b.Picker(label, toggles, () => chosenIndex)`: two or more of the game's toggles of which one is chosen (Above and Below), as one picker: "Send Green Signal if: Below". Left and Right click the neighbour, going round. `chosenIndex` reads the game's own state; pass `value` where the game names the choice somewhere other than on the toggle.
- `b.Line(locText)`, `b.Line(rowObject)`, `b.Line("key", () => text)`: a line of text: one of the game's texts, every text under an object, or text the screen composes. Left out while blank.

Each takes an optional `id:` for a control the game makes anew while what it stands for stays (a panel the game rebuilds on every change): `b.DropDown(dropdown, label, id: ControlId.Referenced(module, "crew"))`. Without it the identity is the control's own object, and a rebuilt control is a new line.

Each returns the node, to adjust in the same line:

- `.WithTooltip(() => text)` replaces the tooltip, `.WithoutTooltip()` removes it.
- `.WithValue(() => text)` adds a value after the label (a button that shows a count).
- `.On("my.key", () => ..., () => state)` gives one of the screen's own keys a meaning on this line (see "A key of your own").
- `.Answer(() => text)` speaks the text after a press, as the key's answer, unless the control refused the press. `.OnEnter(() => { ...; return text; })` makes Enter run the function and speak what it returns (null for nothing).

The same nodes without adding them, for a table cell or a node under another identity: `ControlNodes.Button(control)`, `ControlNodes.Toggle(...)` and so on, in `OniAccess/UI/Controls/ControlNodes.cs`, with `ControlNodes.Id(control)` for the identity.

By hand, from `OniAccess/UI/GraphNodes.cs`, for a line no single control stands behind: `Text(text)`, `Condition(text, state)` (a line that says its state first: "met, Has astronaut"), `Heading(text)`, `Button(label, activate, enabled, disabledReason)`, `Toggle(label, isChecked, onToggle, ...)`, `Switch(label, state, onToggle, ...)` (a state in words), `Slider(label, value, adjust, ...)` (`adjust` gets the sign and one of four `AdjustStep` sizes and answers whether the value moved: false at the end, with the boundary sound played, and that step is silent; `Adjust.OneSize` wraps a handler that knows one size), `Picker(label, value, step, ...)`, `TextField(label, text, edit, ...)`, `ChoiceOption`, `Tab`, `Group(label)`. The `activate` of a node built by hand still presses a game control.

What the reading helpers give, in `OniAccess/UI/Controls/Spoken.cs`: `Spoken.Text(locText)` (one text as the game shows it; `LocText.text` can hold the prefab's placeholder, and a label the game has just rewritten is laid out first, so it is never a frame behind), `Spoken.Texts(root)`, `Spoken.IsOn(ktoggle)`, `Spoken.MultiToggleState(toggle)`, `Spoken.SliderValue(slider)`, `Spoken.Tooltip(control)`, `Spoken.IsBlank(text)`, and the words `Spoken.OnOff(on)` and `Spoken.Met(met)`. `ControlNodes.NameOf(control, fallback)` is a control's name as the game shows it (its text, else its tooltip, else the fallback); `ControlNodes.TextOr(control, fallback)` leaves the tooltip out.

Rules the nodes follow, so a screen does not have to:

- The tooltip is spoken with the line, after the role word. It is cleaned (new lines and bullets become sentence breaks, sprite characters go), and a sentence of it that only repeats the line, or one comma-separated part of the line, is left out.
- A disabled control says "unavailable". The game's reason is nearly always its tooltip, which is spoken anyway; pass `disabledReason` only for a reason the game shows somewhere else.
- A press on a disabled control is still sent. The control refuses it with the game's own sound, and "unavailable" is said again.
- A value that changes while focused is spoken by itself: the value part of a node is live.
- A label that ends in a colon, as many of the game's do, leads into its value with a space, not a comma: "Threshold: 1000 g". Pass the game's label as it is.
- After Enter on a toggle its new state is spoken; after a step on a picker its value is, changed or not; after a step on a slider its value is, and a step at the slider's end says nothing (the game's boundary sound is the answer). Enter on a picker goes to the next option; Enter on a slider reads its value again.
- A press that changes its own line (a button the game relabels when pressed, a value the click sets) is answered with the changed part, once: as the answer to the key when the game changes it in the click or within half a second, and as the game's change when it comes later while focus is still on the line. A button that greys itself out says "unavailable". A part that went blank makes the whole line be read as it is now. Live parts that change with the press are said with its answer. Nothing for the screen to write: do not give such a button a state line of its own. A label that changes with no press is not spoken; make it a value (`.WithValue`) if the player should hear it change.
- Role words ("button") and positions come from the control type and the announcer, behind the verbose setting. Never write them into a label, and never write a speech call, a key poll or a sound for a move.

Moving focus from a handler: `Navigation.FocusNode(id)`, `Navigation.FocusStop(stopKey)` or `Navigation.FocusRow(rowObject)`; it is applied and read on the next frame. With `byKey: true` the landing is spoken as the answer to the key that asked for it.

- A request is for the focused screen. To say where another screen should land when it gets the focus (a child screen closing, or a screen's own `OnFocus`, which runs before the navigator turns to it), name the screen: `Navigation.FocusNode(id, on: parentScreen)`.
- A key that leaves focus where it is and changes what the line is about (a world filter, the day a report shows): `Navigation.ReadFocused(prefix)` reads the focused line again in full, after the prefix, as the key's answer.


A disabled control is still declared. It says it is unavailable, and why when the game gives a reason.

## A table

`OniAccess/UI/GraphSheet.cs`. One Tab stop of regions (a region is a heading and a target of Ctrl+Up and Ctrl+Down), rows walked with Up and Down with the column kept, cells with Left and Right.

```csharp
var sheet = new GraphSheet(b, "priorities") { SearchColumns = true };
sheet.Region(worldName, columnNames);
sheet.HeaderRow(GraphNodes.Text(() => nameHeader), sortHeaders);
foreach (var row in view.rows)
	sheet.Row(ControlNodes.Button(row.nameButton), row.identity, cellNodes);
sheet.Finish();
```

- `Row(primary, rowObject, cells)`: the primary cell is the row itself (its name); the cells after it are texts (`Func<string>`) or nodes of their own (a toggle, a button). Pass the game object the row stands for: focus follows it, and when it goes focus lands on a neighbouring row and says so. A null cell leaves its column empty. `Line` is a full-width line.
- What a cell says: its row's name, its column's name, its value. The row's name is said only when the move changed the row, and the column's only when the move changed the column; arriving from anywhere else (opening, a search, coming back from a dialog, line review) says all three. Nothing for the screen to do.
- Enter on any cell does what it does on the row's primary, unless the cell has its own.
- `HeaderRow(primary, cells)`: a row of column names the player can land on. `GraphSheet.SortHeader(() => column, () => sort, press)` is a header that sorts on Enter: `press` presses the game's own sort control for the column, `sort` reads the game's sort state as a `SheetSort`, and "column, sorted high to low" (or "low to high", "sort cleared") is spoken.
- Type-ahead finds rows by their names and keeps the column. With `SearchColumns = true` it finds the columns of the focused row by their names and moves across the row: for a table of few rows and many columns.
- For a column of names pass `alphabetical: true` to `SortHeader`: "Name, sorted A to Z".
- Focus on a row from a handler: `Navigation.FocusRow(rowObject)` keeps the column focus is in; `Navigation.FocusRow(rowObject, column)` names one (0 is the row's own name).
- With the verbose interface on a cell adds "row 2 of 9" and "column 3 of 12", each only when it changed; a table's heading adds "table".
- A value changed with Left and Right cannot be a cell (those keys move between columns). Give it a key of its own (`.On(...)`, see "A key of your own") or a line of its own.

## Pressing and setting

The nodes above do this for you. For a node built by hand:

`OniAccess/UI/Controls/Press.cs`:

- `Press.Click(control)`: a real left click through Unity's event system on the live control: pointer down, up and click, so the game's listeners, sounds and refusals come along. It works for anything that handles a pointer click. A disabled control gets the click too and refuses it (a `KButton` with its own sound; anything else with the game's refusal sound played by `Press`). A control under a canvas group that takes no input gets no click, only the refusal sound.
- `Press.ClickKeepingSelection(control)`: the same click, leaving the control selected as the mouse does. Only for a control that opens a panel which closes when the control loses the selection (the priority table's header list): Unity sends Enter and the arrows to a selected control.
- `Press.DoubleClick(control)`: a click and then a second one counted as a double click, for a control whose double-click listener does something of its own (the vitals table's select and focus).
- `Press.Shown(control)`: whether the game shows the control. Do not declare controls the game hides.
- `Press.Enabled(control)`: whether a click would do the control's job: its own flag and every canvas group above it.
- `Press.ScrollIntoView(control)`: scroll the lists the control is in until it is inside their windows.
- `Press.Refused()`: the game's sound for a press that is refused.

`OniAccess/UI/Controls/Set.cs`:

- `Set.SliderStep(slider, sign, step)` and `Set.Slider(slider, value)`: set the live slider, then send it the keyboard's move event with no direction. A `KSlider` answers that with `onMove`, which is the only thing many of the game's screens apply a value from; setting the value alone does not fire it. The slider's own sound is held back for that event and the game's slider sound for where the step ended is played instead (the boundary sound at an end). A disabled slider is left alone, with the refusal sound. Both answer whether the value changed (the game may refuse a value by putting the old one back).
- `Set.DropdownStep(dropdown, sign)` and `Set.Dropdown(dropdown, index)`: a Unity or TextMeshPro dropdown.
- `Set.Text(field, text)`: write a field and end the edit, as typing and Enter do. For typing by the player use `TextEdit`.

Never `SignalClick`, never the screen's own `OnClick...` method, never a delegate taken from `onClick`. The few places where the game has no control to press are listed in `docs/decisions.md` ("Where calling the game directly is allowed"); each such call carries a comment naming the game method it stands in for.

## Text entry

`OniAccess/UI/Controls/TextEdit.cs`. `b.TextField(field, label)` is all a screen writes for one of the game's fields.

- Enter on the line says "Editing" and the text, and gives the live field the keyboard: letters, the caret keys, selection and deletion are the field's own, and typed text goes through the input method editor.
- While the edit runs every other mod key is off, the settings and help keys included: what is typed is text. Enter confirms: the field is deactivated, so the game's own end-of-edit listeners run. Escape puts the old text back and says "Cancelled". Up or Down reads the whole text. Copy and paste use the clipboard.
- The mod speaks what the caret passes, what a selection gains or loses and what is deleted. Typing is silent.
- When the edit ends, focus is back on the field's line, which is read again with its new text.
- `TextEdit.Begin(field, onEnd, currentText)` starts an edit from a handler of your own. Pass `currentText` for a field the game normally puts into edit mode itself (a name that turns into a field when clicked): the field's own text is left over from its last edit.
- A search field the game activates when a screen opens takes the letters meant for type-ahead. Deactivate it when the screen opens (`field.DeactivateInputField()`).

Where the game has no field to type in (a name for a bookmark, a search): `TextPrompt.Open(name, initialText, text => ...)` in `OniAccess/Screens/Common/TextPrompt.cs`. The name is spoken, then "Editing" and the text; Enter gives the text to the caller before the prompt is gone; Escape closes it and the caller hears nothing. It is one of the game's own fields, kept off screen, so everything above holds. An empty text is given like any other: what it means is the caller's rule.

## Dialogs the game opens over your screen

Nothing to do. The game's confirm dialog, its dialog with a list of buttons, its information dialog, the save-name dialog, the options screens and the key bindings screen are covered in `OniAccess/Screens/Common/`. When your screen presses a button that makes the game open one, the dialog is read by its own screen, and when it closes focus is back on the line it left, which is read again. Do not speak a dialog's text yourself and do not call its confirm method: the player presses its buttons.

## Shared readers

- `b.MaterialPanel(panel)` and `b.MaterialSlot(selector)` (`OniAccess/UI/Controls/MaterialPanelNodes.cs`): the game's `MaterialSelectionPanel`, wherever a screen hosts one. One slot's materials as lines, those the colony has enough of first ("Sandstone, 12.5 t, selected"; "Granite, 150 kg, insufficient"), and a header naming the chosen material ("Select Refined Metal: Copper, 400 kg"); several slots as one group each; Enter clicks the game's toggle, and Tab into the part lands on the chosen material. The panel's priority and rotate buttons are the host screen's.
- `b.FacadePanel(panel)` (`FacadePanelNodes.cs`): the game's `FacadeSelectionPanel`: one line per blueprint, "name, selected", then the supply closet button.
- `TextLinks.In(richText)` and `TextLinks.InLabel(label)` (`TextLinks.cs`): the `<link="ID">text</link>` tags of a text as a list of id and shown text, in order, for a screen that declares a line to follow each. Read the label's raw `text`, not the parsed text, which has no tags. Following a link is the screen's.
- None of these opens a Tab stop: call `b.BeginStop` first, or add them to a stop of your own.

## The pointer

`OniAccess/UI/Controls/FocusPointer.cs` keeps the game's mouse position on the focused line's control, for a sighted observer, and scrolls the control into view. Every node made over a control (`b.Button(control)`, `ControlNodes.Button(control)` and the rest) knows its control, whatever its identity is. A node built by hand is placed by the game object in its identity (`ControlId.Referenced`, `ControlId.ForObject`), or by `node.Target = control` where its identity is a data object; a line with neither leaves the pointer where it was. The game's hover sounds are silent while the pointer is held.

## The keys every menu has

Registered once, in `OniAccess/Input/CoreInput.cs` (line review: `OniAccess/Speech/SpeechRegistration.cs`); a screen gets them by being a screen.

- Up and Down move through a list or the rows of a table, and wrap at the ends with the game's click sound.
- Left and Right move across a row or a table's columns, go into and out of a group, and change a focused value: no modifier, Shift, Ctrl and Ctrl+Shift are the four step sizes (`AdjustStep`).
- Tab and Shift+Tab move between the parts of a screen. On a screen with one part they do nothing, in silence.
- Enter presses. Escape goes back.
- Home and End. Ctrl+Up and Ctrl+Down jump between groups. Alt+Up and Alt+Down review the focused item line by line.
- Letters search the focused part of the screen (type-ahead). A screen chooses the scope with `SearchScope`.
- A screen may bind a mod action to a bare key that types a character (0 to 5 on the priorities table, Backslash on the details screen). While that action is live the key is its own: it acts, and its character never reaches the search. Any other such key joins a search that is under way, and the game does not get it. Letters always belong to the search.

Escape closes the screen from any depth; Left is the key that leaves a group. Opening a group with nothing in it says nothing: where an empty group should speak, declare a line in it that says so.

There is no details key, no right-click key and no Plus and Minus. A screen gives the keys above a meaning of its own only by a deliberate decision recorded in `docs/hotkey-reference.md` (Tab as the world filter in the management tables and as the day in the daily report; Space to paint in the schedule grid, to pin in the resource and diagnostics browsers, to launch on the starmap and as the pathfinder start on the cluster map); "A key of your own" says how.

## A key of your own

One registration per key. It carries the binding, the help line and the handler; the key list, the context help and the rebinding rows are generated from it.

```csharp
public static readonly InputCategory Map = new InputCategory("map", () => STRINGS.ONIACCESS.HANDLERS.COLONY_VIEW, inMenus: false);

public static void RegisterInput() {
	InputManager.Register("map.read_coordinates", () => STRINGS.ONIACCESS.HELP.READ_COORDS, Map, ReadCoordinates)
		.AddBinding(KeyCode.K);
}
```

- The id is the saved name of the key's binding: do not rename it once released.
- A category is created with the name the key list gives its keys (read when spoken) and whether its keys act while a menu has the keyboard, where a bare letter is the type-ahead search's and cannot be bound.
- The help line is a function reading a `LocString`.
- The category decides when the key is live. A screen lists the categories it uses in `InputCategories`, in priority order; the live keys are those of every active screen's categories, walked from the focused screen down to the first exclusive one, plus `InputCategory.Global`. The same chord in two live categories goes to the higher one. An area defines its own categories in its registration file; `category.LiveWith(other)` declares that it is live whenever `other` is, so their keys may not clash.
- Write the combo the Windows way: `AddBinding(KeyCode.F, ctrl: true)`. On a Mac it becomes the Mac's combo by one rule (`KeyboardBinding.ForPlatform`): Ctrl with an arrow or Space is Option, Ctrl+F is Command, Alt is Command.
- A screen the player types into (a text field being edited) says `BlocksGlobalKeys`: while it is focused the `Global` keys are off, so the settings key and the help key do not fire on what is typed. The screen's own categories stay live, and so does the mod's on and off key.
- `.Fixed()` for a key every menu shares: the player cannot rebind it, and no other action can be given its combos unless they are among that action's own defaults.
- `.Repeating()` for a key that repeats while held. `InputManager.Held("id")` for per-frame polling of a held key.
- Never poll a key yourself. Never name a key in a string: `InputManager.KeyOf("id")` gives the key the player has set.
- The game keeps its own hotkeys on the map. A mod key takes its chord away from the game only while the key is live (`ModInputRouter` asks `InputManager`). A mod key that takes a chord the game binds by default is a deliberate decision, documented in `docs/hotkey-reference.md` with what the original did.
- A key that does nothing in the current state says so.

A key of one screen, and a menu key with another meaning on one screen:

- Give the screen a category of its own and list it before the menu's: `InputCategories => new[] { MyScreenKeys, InputCategory.UI }`. A chord bound in both goes to the earlier one, so Tab registered in `MyScreenKeys` is the screen's while that screen is focused and the menu's everywhere else.
- Space and letters: a bare letter is type-ahead's while the focused part of the screen can be searched, and Space and Backspace are once a search is under way. So are digits and the marks names are written with (a hyphen, an apostrophe): they join a search that is running and never start one. A screen may bind Space; it acts whenever no search is running.
- A key that acts on the focused line (pin this row, set this cell): register it once with a handler that calls `Navigation.RunKey("my.key")`, and declare on each node what it does there with `.On("my.key", () => Press.Click(row.pinButton), () => stateText)`. The state text is spoken at once as the key's answer. `RunKey` answers false when the focused line has nothing for the key, and the handler then says so.
- `Navigation.FocusedReference` is the game object behind the focused line, for a handler that needs it.

## Speech

`Tts.Speak(text, kind)` is the only way to speak, and the kind is all the caller decides:

- `SpeechKind.KeyAnswer`: the answer to a key the player just pressed (a cursor move, the result of a command). It cuts off what is being spoken.
- `SpeechKind.ScreenChange`: a screen that opened or closed, and the line focus landed on. It cuts off speech when the player pressed a key or clicked just before (it is that key's answer); a screen the game opens on its own is queued.
- `SpeechKind.LiveChange`: a value that changed under the focus. Queued.
- `SpeechKind.Event`: something the game did. Queued. Use the event dispatcher, not this, unless the line has to be heard before a load.

Everything said in one frame goes out as one utterance. The frame's first answer to a key cuts what was said before it; every answer after it in the same frame is kept, so a key may answer in several lines (a name, then its details) and all are heard, in order. A line the next one begins with (then a comma) is said once, in the next. Game text is never changed, truncated or reworded; `TextFilter` at the speech layer's one chokepoint strips markup, and turns the line breaks and bullets inside one label into pauses (a line the game wrapped in mid-sentence reads on); it also speaks a key hint that ends a line of game text as the key that works now: the mod's key where a mod key `StandsFor` the game's action (`InputAction.StandsFor`), else the game's. So pass a multi-line label through as it is. A screen rarely calls `Tts.Speak` at all.

Behind `Tts`, in `OniAccess/Speech/`:

- `SpeechManager` is the one place every line comes in through, and it alone decides whether a line interrupts. It gathers a frame's lines and hands them over as one utterance in `Flush()`, which the module calls last in every frame.
- `Speaker` is what the lines are spoken through: the ways to speak that are open, the choice between them for each line (`SpeechRouting` holds the rules), the voice, and what happens when one fails.
- `LoadstarBackend` speaks through Loadstar: the running screen reader through Prism, or a system voice. It also finds a line Loadstar accepted and never spoke.
- `DirectPrism` is the direct Prism backend, open only while it is wanted: for a screen reader Loadstar does not reach (VoiceOver on the Mac), or as the whole fallback when Loadstar cannot load, open or speak.
- No way to speak at all, and a line that was lost, are errors.

## An event

Something the game does that the player should hear: a notification, an alert, a discovery. The area that owns the code that notices it declares it.

```csharp
public static readonly EventDef Saved = new EventDef("saved");
```

- Every event is always on: none has a switch in the settings.
- Raise it from your patch or your poll: `EventDispatcher.Raise(Saved, text)`, or a `ModEvent` subclass when the text has to be worked out (its `GetMessage` runs on the next tick, after the game method has finished).
- The dispatcher does the rest: it batches for 0.2 seconds, orders the lines by their event's `priority` and then by arrival, turns identical lines of one event that follow each other into one with a count ("Stress Alert x3"), and speaks queued.
- Around a load: while a scene loads or the mod is off, nothing is spoken. From then until the game has run for a second (a loaded save starts paused; the second counts from the player's first unpause, and a pause does not start it over), the game replays some of its state through code that raises events. An event the replay would raise as news (a discovery, a diagnostic, the sweeper's activity) is declared `gatedAtLoad: true` and is dropped then. An event the player must still be told once the game runs (the notifications standing at load, a duplicant trapped in the save) is declared `heldAtLoad: true`: it waits and is spoken then. Every other event is spoken whenever it happens, paused or not: nothing else is withheld. Do not check for a load yourself, and keep any state of your own (the last value seen) up to date while the game settles, so the replay is not news later.
- The game's `App.isLoading` is up for part of one frame, after the module's tick, so polling it in a tick sees nothing. When a scene is swapped the dispatcher drops what was raised and what waits by itself. An area that must say or drop something of the scene being left subscribes to `LoadGate.BeforeSceneLoad` in its `Start` and unsubscribes in its `Dispose`: it is raised from the game's own call just before the swap, with the old scene still whole. What must be heard before the load (world generation's "complete") is sent with `Tts.Speak` and `SpeechManager.Flush()` there, since an event raised then would be dropped with the rest.
- An event that is the answer to a key the player just pressed (the game's pause hotkey, cancelling a tool, picking a world) is raised with `EventDispatcher.RaiseAsAnswer(def, text)`: it is spoken at once and interrupts, as any answer to a key does. Only the raiser knows that. It is spoken just after a load too, before the game has run: the overlay, pause and speed keys work then. Where one game method is reached both by the player and by the game itself (a world switch), `PlayerInput.JustActed` says whether a key or click came just before.
- Never speak from a patch directly. Do not check `ModToggle` in a patch: the dispatcher drops what is raised while the mod is off.
- A sound that belongs to the event (the trapped duplicant's alarm) goes with it: `new EventWithSound(def, text, soundName)` plays it when the event is taken up.

Conventions:

- Names. The event's key is a short noun phrase in snake case naming what happened (`resource_discovered`, `world_switched`, `trapped`), never a verb for what the mod does ("announce_..."). It is only for the log.
- The text. The game's own words where it has them; a mod sentence with values is one `LocString` with `{0}`. Make the text the same for the same thing, so a burst collapses with a count: a notification's text is its title alone.
- What not to raise: what a screen the player has open already says. There is no repeat window: every time a thing happens it is spoken, and identical lines in a row are counted ("x5").


### The events area

`OniAccess/Events/` holds, besides the core:

- The notifications (`Notifications/`): each notification the game adds is an event (`GameEvents.Notification`), held at a load. Shift+N on the map opens the notification menu, read live from the game's notification panel (with none standing it refuses, "no notifications"): one line per title, a group of several opens into its members, Enter opens one, Delete presses the game's dismiss button for the group.
- The events with no other home (`GameEvents`): saved, resource discovered, diagnostic worsened, duplicant trapped and freed, world switched, world discovered, another world's diagnostic, Demolior and the Minnow quest.
- The pause muffling fix (`GameFixes/`).

## A setting

In your area's `RegisterSettings`, which runs before the saved file is read:

```csharp
var category = new CategorySetting("tile_cursor", STRINGS.ONIACCESS.CONFIG.SECTION_TILE_CURSOR);
_lockZoom = new BoolSetting("lock_zoom", STRINGS.ONIACCESS.CONFIG.LOCK_ZOOM, true);
category.Add(_lockZoom);
ModSettings.Root.Add(category);
```

- Keep the setting in a static field and read `.Value` when you need it; set the field to null in `Dispose`.
- The saved name is the path of keys (`tile_cursor.lock_zoom`): do not rename a key once released. Only values that differ from the default are saved.
- A category keeps its children in the order they are shown: by `SortPriority`, lower first, then in the order added. Set it before adding.
- Kinds: `BoolSetting`, `IntSetting`, `ChoiceSetting`, `StringSetting`, `JsonSetting`, `ActionSetting` (a button), and `CategorySetting` for a group.
- The settings live in `settings.json` in the mod's data folder. The released mod's `oni-access-config.yml` is read once, on the first run, for the speech choices and the custom scanner categories, and is never written.


## A string

- Mod text is a `LocString` in your area's strings file, in a `public partial class GROUP` under `public partial class ONIACCESS` (namespace `STRINGS`). The game builds the key from the class names: `STRINGS.ONIACCESS.GROUP.NAME`.
- Search the game's own `STRINGS` in `~/oni-rig/game-source` first, and use the game's string when it has one.
- Reuse the existing key for an existing string. Translations in six languages are matched by key alone: a renamed key loses all six without a trace, and changed English blanks them. `./test.sh` compares every key and its English with the released template; a key that has to go or change is listed with its reason in `OniAccess.Tests/strings-removed.txt`, and in your report.
- New English follows the concise-announcement rules in `CLAUDE.md`. A sentence with variables is one string with `{0}`, never pieces glued together.
- Use it at the call site: `string.Format(STRINGS.ONIACCESS.SPEECH.MOD_LOADED, version)`. Never look a string up by key at run time.

## A details section

`OniAccess/Screens/Details/`. The details screen is one screen over the game's `DetailsScreen` (`EntityDetailsScreen.cs`). The game shows three parts at once: the main panel, the side screen panel and the user menu. Each tab the game is showing is a Tab stop, so at most three are declared at a time.

- Tab and Shift+Tab press the game's next tab button of the part focus is in. Ctrl+Tab and Ctrl+Shift+Tab move to the first tab of the next part: main tabs, side screen tabs, Actions. These four, Backslash (copy settings) and Ctrl+B (copy building) are the screen's own keys, in the `details` category. The last two press the game's own buttons for those shortcuts. None is a bare letter: letters are the screen's type-ahead search.
- A tab is a `DetailsTab` (`DetailsTab.cs`): whether the game offers it, whether the game shows it, how to press its tab button, and what it contains. It declares through a `TabWriter`: `w.Section(id, header)`, then `w.Line(id, node)`. In the main panel's tabs a section is a line the player goes into; in the others it is a heading.
- A new subject starts on the Status tab, and a tab is entered at its top. The tab's name has just been spoken, so a first line that only repeats it (the Status tab's own "STATUS" header) is landed on without being read.

### A side screen section

The configuration tab is built from one typed section per side screen class of the game. To write one:

1. Read the class in `~/oni-rig/game-source`.
2. Add `OniAccess/Screens/Details/SideScreens/Sections/<Class>Section.cs`:

```csharp
internal sealed class SingleCheckboxSection: SideScreenSection<SingleCheckboxSideScreen> {
	protected override void Build(GraphBuilder b, SingleCheckboxSideScreen screen, GameObject target) {
		b.Toggle(screen.toggle, () => screen.target.GetCheckboxValue(), label: () => Spoken.Text(screen.label))
			.WithTooltip(() => screen.target.CheckboxTooltip);
	}
}
```

3. In `OniAccess/Screens/Details/SideScreens/SideScreenCatalog.cs`, in the group it belongs with, add `SideScreens.Register(new SingleCheckboxSection());`. A class may have only one line: registering it twice throws.

What a section is:

- It is typed on the game's class, names that class's own fields and presses that class's own controls. A member the game renames is a build error.
- It holds no state. `Build` is called on every render with the live side screen, only while the game shows that screen, and declares what it shows now. `target` is the selected thing.
- It declares straight into the `GraphBuilder`, with the control lines of "Declaring content". The heading over its lines is the game's title for the side screen (`GetTitle()`); override `Title` where the game's title key has no string (`ProgressBarSection`).
- A section that declares nothing gets no heading (a side screen that shows nothing for this target, such as the sealed door screen on an ordinary door).
- The game makes a side screen the first time it is valid for a target and keeps it, hidden when it is not. The tab reads only instances the game is showing. Never make, show or activate one.
- Rows inside a collapsed category are inactive, and some are not wired until their category has been opened. Declare the category as a group whose state is the game's: `b.BeginGroup(id, node, open: gameSaysOpen)` with `OnOpen` and `OnClose` on the node pressing the category's own toggle, and declare its rows only while it is open.
- Lists the game rebuilds under the player take their identity from what a row stands for (a tag, a recipe id, a duplicant), not from the row object or its position.
- Sections are run twice per render: once into a builder of their own, to see whether they declare anything and to keep a section that throws from taking the screen down, then for real. So `Build` must have no effect on the game.

Other entries in the catalog:

- `SideScreens.ReadByBase<T>()`: the class adds nothing the player meets to the side screen class it derives from, so that class's section reads it.
- `SideScreens.ReadByTab<T>("Errands")`: the class is read by another tab of the details screen.
- `SideScreens.NeverShown<T>("reason")`: the game never shows the class. No fake section. If the game shows it after all, that is an error in the log.
- `SideScreens.Unknown` is the reader for side screens no entry covers (Workshop mods); it says the screen is unverified. A Workshop class that derives from a game class uses that class's section: lookup is by exact type, then the nearest base class with an entry.

The registration test (`OniAccess.Tests/Details/SideScreenRegistrationTests.cs`) takes the list of side screen classes from the game's assembly and fails for a concrete class with no line of its own, also where it derives from a registered class. Abstract classes have none: a line on one would be inherited by every class under it.

### A secondary screen

The panels the game opens beside the details screen with `DetailsScreen.SetSecondarySideScreen` (the recipe queue, the ownables list, the crew assignment, the module picker).

1. In `OniAccess/Screens/Details/Secondary/`, derive from `SecondaryScreen<T>` (`SecondaryScreen.cs`) with the game's class. Declare its content in `Build(GraphBuilder b, T view)` as for any screen over a game screen.
2. Implement `Close(view)`: press the control the game closes it with. The game has no Escape for these.
3. Return what the instance is showing from `Subject(view)` (the recipe, the module slot). Where the details screen has a line for each thing the secondary screen can show (a recipe row per recipe), override `ReturnsTo(view)` with the identity of the line for what it shows now, as the section declares it: focus then returns to that line, not to the one that first opened the screen.
4. In `SideScreenCatalog.cs`, with the other secondary screens, add `ScreenManager.RegisterGame<T>(view => new MyScreen(view));`.

What the base class does:

- Opening is the section's business: a line presses the game's control that opens the secondary screen. Nothing else is called.
- The screen is active only while it is the secondary screen the details screen shows, and sits on top of the details screen. Its name is the title the game shows over it.
- The game clears the secondary screen before every open and reuses one instance per prefab. When the player cycles (the next recipe, the module picker reopened after Build), the instance is hidden and shown again within a frame: the screen is not popped and nothing is stacked. Its subject changes, so it starts afresh in place: focus goes to the top and that line is read, without the screen's name again.
- When the game hides it, focus is back on the control of the details screen that opened it, and that control alone is read. Nothing needs to be set on the details screen for this.
- If the game selected another thing while it was up (Build in the module picker selects the new module), the details screen starts afresh for the new subject: it says the new name with the tab, and lands on the same control (the side screen object is the same one, so its Add Module button is too), or at the top of that tab when the control is not there.
- The instance keeps its rows from the last time it was shown, and its labels may be filled after it opens. Declare from the game's data for the current subject.

### A section in the Properties tab

For a list the mod composes for the selected thing, which no panel of the game holds. From the owning area's `RegisterScreens`:

```csharp
PropertiesSections.Register((w, target) => {
	var arm = target.GetComponent<SolidTransferArm>();
	if (arm == null) return;
	w.Section(ControlId.Structural("sweeper.range"), () => STRINGS.ONIACCESS.DETAILS.IN_RANGE);
	foreach (var building in ...) w.Line(DetailsIds.For(building), ...);
});
```

It is called on every render, declares nothing for a thing it does not apply to, and keeps nothing. Registered sections come last in the tab.

### Leaving for a tool and coming back

When a tool takes over from the select tool (copy settings and move to from the user menu, the cluster map's destination pick from a side screen), the game deselects and hides the details screen. The screen keeps the player's place by itself; if the game selects the same thing again when the tool ends, the screen continues where it was, without its name, and reads the control focus returns to. A tool mode that has already told the player what happened calls `DetailsReturn.Quietly()` as its tool ends: then nothing is read on the return. If the game does not bring the screen back within a few frames, the kept place is dropped.

A game action that shows other things on the way and selects the first one again at the end (Select Destination on a rocket module with the cluster map closed: the module, its craft, nothing, the module) calls `DetailsReturn.KeepPlace(() => stillGoing)` while the details screen still shows the first thing. The place is kept through the other subjects shown while `stillGoing` holds; when the first thing is shown again the screen continues there without its name and reads the focused line (nothing, after `Quietly()`); another thing shown once `stillGoing` no longer holds is the player's own doing and drops the place.

Where the action also deselects the thing and shows a screen over the map, and the thing is to be selected again when that screen closes (the destination pick with the map closed, the printerceptor), `DetailsReturn.ReselectWhen(() => screenIsOpen)` does both: it keeps the place while the screen is open and, once it has opened and closed, selects the thing again. `DetailsReturn.CancelReselect()` gives up, for an action that ends without wanting the thing back (the pick cancelled with the map left open).

### Appearance descriptions

`AppearanceDescriptions` (`OniAccess/Screens/Details/AppearanceDescriptions.cs`) is the one table of the mod-written descriptions of duplicants and critters, keyed by the game's own ids (`Personality.nameStringKey`, a critter config's `ID`). Screens that show a duplicant or a critter ask it: `ForPersonality(personality)` (also takes a `MinionIdentity`, a `MinionStartingStats` or the key) and `ForCritter(gameObject)` or `ForCritter(tag)`, where a young critter gets its adult's. Null means there is none; the line is then left out. Nobody builds a string key at run time. An offline test checks that every personality and critter of the game has an entry, and lists the few robots and the hive that have no description.

## The map

The tile map is a screen (`OniAccess/Map/Cursor/MapScreen.cs`) at the bottom layer, showing whenever a colony is loaded. It has no controls. It shares the keyboard with the game: the map's keys are the mod's, every other key reaches the game's own hotkeys. The map core (`OniAccess/Map/Cursor`) owns the cursor and what it says; the other map areas plug into the hooks below from their own registration files, and never copy what a hook already gives.

### Game knowledge: `OniAccess/Game`

Namespace `OniAccess.GameHelpers` (a namespace named `Game` would hide the game's `Game` class). Code that knows the game and has no UI or speech of its own. Use these; never write the same table or test again.

- `UtilityNetworks`: the one table of utility networks. A row (`UtilityType`: `Power`, `Liquid`, `Gas`, `Conveyor`, `Automation`, `TravelTube`) gives the overlay, the line, connection and replacement layers, the conduit type, the tool filter name, the live manager and the live flow. Lookups: `ForOverlay`, `ForConduitType`, `ForLayer`; `UtilityNetworks.ActiveOverlay` is the overlay the player is looking at. `network.HasLine(cell)` says whether a piece of the line is on a cell.
- `Orders`: the one place an order is found on a cell. `Orders.Collect(cell, list)`, `Orders.Collect(cell, kind, list)`, `Orders.Find`, `Orders.Has`, the marked-for tests, `DigLabel`, `DigTargetName`, `SameTypeKey`, the building and replacement layer lists, and `Orders.FirstPickupable(cell)`, the first of the loose items, critters and duplicants on a cell (step through them with `nextItem`).
- `Bridges`: what a bridge is, which way it runs, joint plates, ports registered on a line layer, the words for a line's shape, and `ConstructionName` ("constructing X", "deconstructing X").
- `Fog.IsRevealed(cell)`: the one fog test.
- `GridCoordinates.Format(cell)`, `GridDistance.FormatDistance(from, to)`, `DirectionNames`, `StepDirection`.
- `PriorityFormat.FormatPriority`, `ElementFormat` (mass and backwall name), `DebrisNameHelper`, `BiomeNameResolver`, `ColorNameUtil`, `DiagnosticOpinion.OpinionWord`, `WornSuit`, `Tiles.IsHollowTile`, `TemperatureWarnings`, `PortLabels`, `GermSources`.
- `StatusFilter`: which status items a building speaks under which overlay.
- `BuildingOrientation`: how a rotation is named, and which buildings are anchored on their input end.
- `RectangleGeometry`: bounds, counts and the spoken size and summary of a rectangle of cells.
- `BuildingSettings.Describe(go)` and `DescribeAtCell(cell)`: the values a player set on a building.

The game has global types named `Direction`, `UtilityNetwork`, `Game` and `World`. A type of ours with such a name loses to the game's inside our namespaces, which is why ours are `StepDirection` and `UtilityType`.

### A map key

Register it from your own area, into the map's context:

```csharp
InputManager.Register("map.home", () => STRINGS.ONIACCESS.BOOKMARKS.HELP_HOME, MapInput.Category, JumpHome)
	.AddBinding(KeyCode.H); // takes the game's CameraHome on the map
```

- `MapInput.Category` is live while the map has the keyboard: the map screen is up and no menu that owns the keyboard is over it. `MapInput.Live` answers that for per-frame work.
- A key that could do nothing says why: `MapInput.Refuse(line)` speaks the line with the game's refusal sound. `MapInput.PlaySound(name)` plays one of the game's interface sounds.
- A map key that takes a chord the game binds by default says so in a comment at its registration, naming what the game's key did, and in `docs/hotkey-reference.md`.
- A mode over the map (a tool, placement, the scanner's search) is a screen of its own above the map screen: `Exclusive => false`, its own `InputCategory` first in `InputCategories`. Its keys shadow the map's keys of the same chord while it is up; the other map keys stay live, and so does the cursor.
- `MapInput.DocumentGameKey(action, label)` lists one of the game's own hotkeys in the map's help without taking it.

### The cursor

`TileCursor` is one cell of the active world, standing in for the mouse: the mouse is locked to it every frame the map's keys are live, so the game's tools act there.

- `TileCursor.Cell` is where it is.
- `TileCursor.JumpTo(cell, cause)` moves it and speaks the cell. `JumpTo(cell, cause, MoveSpeech.Silent)` moves without speaking, for a caller with its own line. A `prefix` is spoken before the readout in the same line. It answers false, and nothing happens, for a cell outside the active world.
- A cell on another world: start the switch through the game and call `TileCursor.SetPendingJump(worldId, cell, cause)` first; the cursor lands there when the world arrives.
- `TileCursor.IsInWorldBounds(cell)` and `IsAtWorldEdge(cell, direction)` are the world's bounds on the shared grid.
- `TileReadout.Content(cell)` is what the cursor would say of a cell, for a caller that composes its own line.

Nothing else writes the cell, so nothing moves the cursor without the event:

```csharp
TileCursor.Moved += move => { /* move.From, move.Cell, move.Cause, move.Revealed */ };
```

- Causes (`MoveCause`): `Step` (an arrow), `Skip`, `Jump` (home, a bookmark, a duplicant, a scanner teleport, fast travel, Backspace), `ScannerAutoMove`, `FromScreen` (a jump asked for from another screen), `FollowStep` and `CameraPanStep` (the camera took the cursor along: not spoken), `CameraPan` (a pan the game started has ended), `WorldSwitch`.
- The event is raised after the cell changed, the mouse was locked and the camera followed, and before the readout is spoken. Sound, the ruler and anything else that follows the cursor subscribe here; pass the cause that fits when you move the cursor, because sound differs by cause.
- `TileCursor.Blocked` is raised when an arrow is pressed at the world's edge.
- Subscribers are dropped when the module unloads. A subscriber that throws is reported as an error and does not stop the move.

### Backspace

`ReturnPoint.Arm(fromCell)` arms Backspace to return to the cell the cursor is leaving. Call it before a jump that arms whether or not the cursor moves (a scanner teleport, a duplicant jump), or `ReturnPoint.ArmIfMoved(fromCell)` after a jump that may go nowhere (home, a bookmark, fast travel), so a failed jump keeps the earlier return point.

### The tile readout

A section (`ICellSection`; derive from `CellSection`) is stateless: it reads the live game for a cell and adds pieces of text. One composer, `TileReadout`, runs the sections of the active overlay's profile and joins what they say.

- Fog. A section declares when it is visible. `SectionVisibility.Revealed`, the default, is left out on an unrevealed cell by the composer; `Always` is for a section that reads only the player's own state (a selection). For any other cell a section looks at (a port a few cells away, a bridge's end), it reads through `ctx.ObjectAt(cell, layer)` and `ctx.IsRevealed(cell)`, which answer nothing in the fog.
- Claims. `ctx.Claim(go)` marks an object as read; `ctx.IsClaimed(go)` asks. An object claimed by one section is not read again by a later one.
- `ctx.Overlay` is the active overlay and `ctx.Network` its utility network, if it has one.
- The sections are in `Readout/Sections.cs` (`Sections.Building`, `Sections.Element`, ...), reusable in a profile of your own.
- An overlay's profile is its spoken name and its sections in order: `OverlayProfiles.Register(overlayId, new OverlayProfile(() => name, sections))`. An overlay without one reads as the default view.

### A tool's readout

While a tool is the game's active tool, its profile changes the readout. Register by the game's tool class; nothing is switched on or off, the composer asks the game which tool is active on every readout:

```csharp
ToolProfiles.Register<DigTool>(new ToolProfile(ToolProfileMode.Prepend, new ICellSection[] { selection, dig }));
ToolProfiles.Register<BuildTool>(tool => tool.def.isKAnimTile ? tiles : buildings);
```

- `Replace`: the tool's sections are the whole readout. `Prepend`: the tool's, then the overlay's. `Append`: the overlay's, then the tool's, for what should be heard last so it can be cut off (a building's extent).
- A mode that takes rectangles registers its pending first corner: `PendingRectangle.Register(() => corner or Grid.InvalidCell)`. With "Rectangle size while selecting" on, the readout carries the rectangle's size.
- A mode that has just said it is closing calls `MapOverlay.QueueNext()`, so the overlay's name, which often changes back at that moment, queues behind the closing line.

### The big cursor

`CursorSize` holds the size (1, 3, 5, 9 or 21 cells a side) and its keys, and steps the cursor by its own width. `CursorSize.IsArea`, `Radius`, `Size`, `Corners()` (the area as two corner cells, for a tool that treats it as a rectangle) and the `Changed` event are for everyone. The area's summary plugs in:

```csharp
AreaReadout.RegisterDefault(area => /* area.Cells, area.TotalCells, area.UnexploredCount, area.Overlay */);
AreaReadout.Register(OverlayModes.Light.ID, area => ...);
```

With no reader registered the big cursor reads its centre cell.

### Skips

- An overlay's rule: `SkipStrategies.Register(overlayId, strategy)`, a signature (`ISkipStrategy`) or a step rule (`ILineSkipStrategy`).
- A place every skip stops at: `SkipEngine.AddStop((startCell, cell) => bool)` (the ruler's lines).

### The tooltip key and conduit flow

- The I key reads the game's hover card for the cursor cell, then the building's settings. `TooltipKey.Lead` is a hook for text that goes first (the Auto-Sweeper's arm): it gets the cell, the object the chosen block describes or null, and whether anything was captured. `TooltipCapture.GetTooltipLines()` gives the captured card one line per block.
- Conduit flow (`OniAccess/Map/Cursor/Conduit`, namespace `OniAccess.Map.Cursor.ConduitTracking`, because a namespace named `Conduit` would hide the game's class): `FlowTracker.For(network)` is the recent flow history of liquid, gas and rail; `FlowRouting.IsFlowConflict(network, cell)` is the game's Flow Conflict test; `BridgeFlowCapture.TryGetOutputCell(network, inputCell, out outputCell)` finds a bridge's output from its input.
- `LineShapes.ShapesSpoken` is a function the sound area sets: while it answers false, lines do not speak their shape (the shape is heard).

### Settings

The map core makes three categories other areas add their settings to with `ModSettingsRegistry.EnsureCategory`: `CursorSettings.TileCursorCategory`, `CursorSkipCategory` and `UtilityCategory`.

## Errors

- Every catch logs. `Log.Error` ends the player's session, on purpose: use it for anything that costs the player speech or a feature or falls back to something worse. `Log.Warn` is for what does not touch play.
- No defensive null handling: null-check only where null is a legitimate, expected state.
- A throw in a screen's `Build`, in a node's handler or in a screen hook is caught by the framework, logged as an error once, and does not take the other screens down. With the dev server enabled the session goes on and the error is read with `/log?level=error`.

## The crash dialog

The dialog a player meets after `Log.Error`, or after any crash of the game, is read by the host (`OniAccess/CrashDialog/`), not by a screen: it must speak when the module has failed. It has its own speech and reads the keyboard itself, since the dialog turns the game's input off. While it is up (`Mod.CrashDialogUp`) the module stands aside: no screen is active and no mod key is live. Do not write a screen for `ReportErrorDialog`.

## Trying it

A Debug build's dev server (see `CLAUDE.md`) drives the running game:

- `GET /state`: the scene, the mod's screen stack, the live key categories.
- `GET /graph`: the focused screen as it would be spoken, one line per control. The fastest way to see a whole screen.
- `GET /gui`: the game's screen stack and whether a mod screen covers each; `/gui?path=NAME` dumps the live UI under a name, for screens the mod does not cover yet.
- `POST /input` with `key DownArrow`, `key Return`, `key F+ctrl` or `action Escape`: a physical key, seen by the mod and by the game. The reply ends with the lines spoken.
- `POST /type`: letters for type-ahead. `GET /keys`: the keys live right now.
- `GET /speech?since=N` (one line per frame, the utterance exactly as it was sent to speech) and `GET /log?level=error`.
- `ScanProfiler` (`OniAccess/Map/Scanner/ScanProfiler.cs`, Debug builds only) measures the scanner in the running game, called through `/eval`. The scanner itself carries no measuring.

Check every time: the screen's name is spoken when it opens; a screen the game opens by itself does not cut off speech; Escape closes it and focus returns where it was; a disabled control says so; nothing is read twice; no error in the log.
