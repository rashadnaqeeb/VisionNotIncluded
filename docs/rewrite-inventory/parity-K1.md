# Parity: K1 Controls

K1 owns the press and set helpers and node factories for every control type, the tooltip spoken with the item, text entry, the confirm and file-name dialogs, the options screens and the key bindings screen. It also carries today's menu behaviour that every screen built from its factories must keep; the engine side of that behaviour (wrapping, group jumps, type-ahead, step sizes, line review) is described in parity-F1.md. Paths are under `legacy/OniAccess/`.

## Menu keys every control screen keeps

From hotkey-reference "Menus", checked against the code:

- Up and Down move between items, wrapping with `HUD_Click` at the ends and `HUD_Mouseover` otherwise. (Handlers/BaseMenuHandler.cs:169-204; hotkey-reference "Menus")
- Ctrl+Up and Ctrl+Down jump between groups. (Handlers/BaseMenuHandler.cs:343-352)
- Home and End go to the first and last item, with `HUD_Mouseover`. (Handlers/BaseMenuHandler.cs:209-234)
- Enter activates the item. (Handlers/BaseMenuHandler.cs:361-364)
- Tab and Shift+Tab move between tabs or categories; on these screens Tab overwrites the game's CycleSpeed. (Handlers/BaseMenuHandler.cs:365-371; hotkey-reference "Menus")
- Left and Right adjust a slider or cycle a dropdown, and collapse or expand in trees. Shift, Ctrl and Ctrl+Shift give the three larger steps. (Handlers/BaseMenuHandler.cs:372-389; Handlers/Screens/BaseWidgetHandler.cs:255-279; README "Sliders")
- Letters start type-ahead; they overwrite the build submenu's letter keys, which are not open on these screens. (hotkey-reference "Menus")
- Alt+Up and Alt+Down review the focused item line by line. (Handlers/BaseScreenHandler.cs:117-129)
- Escape is left to the game, which closes the screen; a screen clears an active type-ahead first. (Input/ModInputRouter.cs:160-179; Handlers/BaseMenuHandler.cs:395-403)
- On opening, the screen name is spoken (interrupt) and the first item is queued after it on the next frame, once the controls that were not active on the first frame have appeared. (Handlers/BaseScreenHandler.cs:73-75; Handlers/Screens/BaseWidgetHandler.cs:119-167)
- Changes: the end state's menu key list ("The interface", "Menus") names neither Ctrl+Up and Down nor Alt+Up and Down. Both are today's keys; keep them unless the owner decides otherwise (plan-questions.md, "F1, K1, X1").
- Dropped: the end state leaves out a details key, a right-click key and Plus and Minus for numbers. None of the three is a general menu key in the old mod, so no menu loses a key. Two screens do use such keys: the skills screen's booster rows take Plus (`Equals` or keypad plus) and Minus to assign and unassign (Handlers/Screens/Skills/SkillsTab.cs:81-87, S6), and the starmap's Rockets tab launches with Space (Handlers/Screens/Starmap/RocketsTab.cs:13, S7). Those need the owner's decision (plan-questions.md).
- The help list for a control screen: "A-Z: Type-ahead search", "Up/Down: Navigate items", "Home/End: Jump to first or last", "Enter: Activate selected item", the four adjust lines, "Alt+Up/Down: Review current item line by line", plus the screen's own. (Handlers/BaseMenuHandler.cs:130-160)

## How each control type is pressed today

- `KButton`: plays the button's pointer-down sound (`PlayPointerDownSound`), then `SignalClick(KKeyCode.Mouse0)`, so the game's own click handlers and sounds run. (Widgets/WidgetOps.cs:264-267; Widgets/ButtonWidget.cs:25-42)
- `KToggle`: `Click()`. (Widgets/ToggleWidget.cs:48-53; Widgets/ButtonWidget.cs:31-35)
- `MultiToggle`: a synthetic left-button pointer event with a click count of one, sent as `OnPointerDown` then `OnPointerClick`. (Widgets/WidgetOps.cs:269-277)
- A button-and-checkmark toggle (a `KButton` inside `HierarchyReferences` with a "CheckMark" or "Checkmark" reference, used in the audio and game options): the `KButton` is clicked. (Widgets/HierRefToggleWidget.cs:3-29)
- `KSlider`: the live slider's `value` is set, clamped to its range, which fires its listeners. Whole-number sliders step 1, 10, 100 or 1000; others step 1%, 10%, 25% or 50% of the range. (Widgets/SliderWidget.cs:33-51; Input/InputUtil.cs:72-100)
- A slider move plays `Slider_Boundary_Low` at the minimum moving down, `Slider_Boundary_High` at the maximum moving up, and `Slider_Move` otherwise, even when the value did not change. The new value is spoken only when it changed: "label, value". (Widgets/SliderWidget.cs:57-66; Handlers/Screens/BaseWidgetHandler.cs:265-273; README "Sliders")
- Unity `Dropdown` (options screens): the live dropdown's `value` is set to the next or previous option, wrapping, and `RefreshShownValue` is called; "label, option" is spoken. (Handlers/Screens/OptionsMenuHandler.cs:500-513)
- A radio group (button-and-checkmark toggles collapsed into one picker): Left and Right click the next or previous member's `KButton`, wrapping, and speak "group, member". (Handlers/Screens/OptionsMenuHandler.cs:485-497)
- Text fields: see "Text entry".
- Pressing a control the game marks not interactable plays the game's `Negative` sound and says "unavailable"; nothing is clicked. (Handlers/Screens/BaseWidgetHandler.cs:225-230)
- Changes: "press the game's controls" stays the rule; the allowed exceptions include a slider's `onMove`, which setting the value does not fire (end state "Where calling the game directly is allowed").

## How each control type is spoken today

- Button: its label. The label is read from the button's child `LocText` with `GetParsedText()`, then `.text`, then a fallback. (Widgets/WidgetOps.cs:282-291; Widgets/Widget.cs:30-36)
- Toggle: "label, on" or "label, off". A `KToggle`'s state is read from its `ImageToggleState` when it has one, else `isOn`. (Widgets/ToggleWidget.cs:19-36; Widgets/SideScreenWalker.cs:714-718)
- `MultiToggle` state: with four states, 0 is off, 1 "selected", 2 "disabled", 3 "selected, disabled"; with two or three states, 0 is "off", the last is "on", anything between is "mixed". (Widgets/WidgetOps.cs:215-240)
- Button-and-checkmark toggle: "label, on/off" from whether the checkmark object is active. (Widgets/HierRefToggleWidget.cs:31-49)
- After a toggle is pressed, its new state is spoken (interrupt). After a button is pressed nothing is spoken; the game's result speaks. (Handlers/Screens/BaseWidgetHandler.cs:232-241)
- Slider: "label, value". Whole-number sliders speak the integer; sliders from 0 up to a maximum between 1 and 100 speak the game's percent format; others one decimal. (Widgets/SliderWidget.cs:9-18; Widgets/WidgetOps.cs:246-258)
- Text field: its text when it has any, else its label. (Widgets/TextInputWidget.cs:10-15)
- A control that cannot be pressed has ", unavailable" appended to its own text, before the role and tooltip. (Widgets/WidgetOps.cs:16-21; Widgets/WidgetSpeech.cs:8-11; changes.md Pre-release)
- Verbose interface adds the role word after the text: "button", "picker", "slider", "toggle", "radio button"; text fields have none. (Widgets/VerboseMeta.cs:65-89)
- Every item's own text is cleaned like a tooltip line (see below) before it is spoken. (Widgets/WidgetOps.cs:16-17)

## Disabled controls

- Today most discovery drops a control that is not interactable: dialog buttons, options buttons, the options menu's buttons; a slider that is not interactable cannot be landed on at all. (Handlers/Screens/ConfirmDialogHandler.cs:98-99, 129; Handlers/Screens/OptionsMenuHandler.cs:153, 361; Widgets/SliderWidget.cs:20-25)
- Where a disabled control is listed, it is announced with "unavailable" and refuses Enter with the `Negative` sound. (Widgets/WidgetOps.cs:18-19; Handlers/Screens/BaseWidgetHandler.cs:225-230; changes.md Pre-release)
- Changes: a control that is disabled is still listed and says why when the game gives a reason (end state "The interface").

## Tooltip spoken with the item

- The tooltip is appended after the item's text (and role), separated by ", ". (Widgets/WidgetSpeech.cs:27-43; Handlers/Screens/BaseWidgetHandler.cs:301-303)
- Source: the first enabled `ToolTip` on the control's object, then on its children, then on its parents. A disabled `ToolTip` is skipped, because prefab defaults the game switches off often hold missing-string keys. (Widgets/WidgetOps.cs:57-73)
- `RebuildDynamicTooltip()` is called before reading, so dynamic tooltips are current. Every `multiString` entry is read and joined into sentences, adding a period where an entry does not end in . ! or ?. (Widgets/WidgetOps.cs:125-152)
- Cleaning each entry: private-use characters (U+E000 to U+F8FF, which TMP puts in place of sprites) and the object replacement character are removed; bullets become sentence breaks; newlines become ". "; doubled spaces, " ," and repeated periods are tidied; leading spaces and periods trimmed. (Widgets/WidgetOps.cs:154-196)
- The tooltip is then run through `TextFilter`, split on ". ", and any sentence that equals one of the comma-separated parts of the item's own text is dropped. Comparison is against the item's undecorated text, so a sentence is never dropped for matching a role word. If nothing new is left, only the item is spoken. (Widgets/WidgetOps.cs:99-123; Widgets/WidgetSpeech.cs:35-37)
- A radio group reads the tooltip of the member that is currently selected, not the container's. (Handlers/Screens/OptionsMenuHandler.cs:514-532; Widgets/WidgetOps.cs:34-47)
- A control can suppress its tooltip. (Widgets/WidgetOps.cs:32; Widgets/Widget.cs:16)
- For line review the tooltip's sentences are joined with ". " so each is its own line. (Widgets/WidgetSpeech.cs:23-26, 53-62)
- Out-of-band re-announcements (first item on open, after a text edit ends, after a category switch) use the same composition. (Handlers/Screens/BaseWidgetHandler.cs:162-166, 305-315, 342-353)
- Changes: owner's decision, tooltips are spoken with the item as today, with no details key (end state "Decisions from the owner").

## Text entry

- Enter on a text field starts editing and says "Editing, {text}". The field is activated (`ActivateInputField`), and keys go to the field. (Input/TextEditHelper.cs:20-29; Handlers/Screens/BaseWidgetHandler.cs:243-251)
- A second form, for fields whose game code would normally switch them into edit mode, shows the field, writes the current value into it, selects and activates it; the caller passes the current value because the field's own text is stale from the last edit (the schedule rename). (Input/TextEditHelper.cs:31-48)
- Enter confirms: the field is deactivated so the game's end-edit runs; nothing is spoken for the confirm itself, and the field is then re-spoken queued. (Input/TextEditHelper.cs:84-88, 131-140; Handlers/Screens/BaseWidgetHandler.cs:247, 342-353; commit 630d497)
- Escape cancels: the value from before editing is put back, the field is deactivated, and "Cancelled, {text}" is spoken. Escape is consumed, so it does not close the screen. (Input/TextEditHelper.cs:117-154)
- If the field is gone when confirming, it is treated as a cancel: a warning, and "Cancelled, {old text}". (Input/TextEditHelper.cs:131-140)
- Up or Down with no modifier re-reads the whole text, or "blank" when empty. (Input/TextEditHelper.cs:90-102; changes.md 1.3.8)
- Left and Right speak the character to the right of the caret, "space" for a space, "blank" at the end. Ctrl with Left or Right (Option on a Mac) speaks the word to the right of the caret. Home and End move the caret and speak like any caret move: the first character after Home, "blank" after End. (Input/TextEditHelper.cs:112-113, 214-231, 261-268; changes.md 1.3.8)
- Selection (Shift with arrows, Ctrl+Shift with arrows, Shift+Home and End, Ctrl+A) speaks the text that was added to or removed from the selection, with no "selected" or "unselected" word; a single character uses the "space" rule. Collapsing a selection with a plain arrow speaks the character to the right of the caret. (Input/TextEditHelper.cs:183-193, 237-259; changes.md 1.3.8)
- Backspace and Delete speak what was removed. Typing and replacing are silent; the player reviews with Up or Down. (Input/TextEditHelper.cs:172-182, 233-235)
- Ctrl+C (Command on a Mac) copies the selection, or the whole text when nothing is selected, and says "Copied". Ctrl+V replaces the whole field with the clipboard and says "Pasted, {text}". (Input/TextEditHelper.cs:60-82; changes.md 1.3.8, 1.7.7)
- The first frame after editing starts, after paste and after Up or Down, no change is announced, so the setup does not speak. (Input/TextEditHelper.cs:104-110, 156-161)
- While editing, the screen's own navigation keys are off. (Handlers/Screens/BaseWidgetHandler.cs:149-151)
- Mac text keys: before the field reads a key, Option+Left and Right become word moves (the field treats Command as Windows' Ctrl), Command+Left and Right become Home and End, Command+Up and Down become the start and end of the text; Shift still selects. Patched on the Mac only. (Patches/TextFieldPatches.cs:6-37; changes.md 1.7.7)
- The global Shift+/ and F12 keys are checked before the text field and have no guard for editing. (Input/KeyPoller.cs:67-83; see probes)

## Text prompt (mod-owned single-line entry)

- Used for fast travel names and custom scanner category names and keywords. (Handlers/Tiles/FastTravel/FastTravelMenuHandler.cs:145, 157; Handlers/Tiles/Scanner/CustomCategoryEditorHandler.cs:174, 206)
- The mod clones the input field from the game's `FileNameDialog` prefab (`ScreenPrefabs.Instance.FileNameDialog`, private `inputField`), parents it under `Global.Instance.globalCanvas`, and moves it off screen, so editing uses the game's own text field and the text entry rules above. (Handlers/TextPromptHandler.cs:11-19, 81-111)
- Opening speaks the prompt, then "Editing, {initial text}". Enter calls the caller with the text before closing, so the screen below sees the change when it comes back. Escape closes without calling it. The clone is destroyed on close. (Handlers/TextPromptHandler.cs:44-79, 113-119)
- If the field cannot be made, the prompt closes with only a warning in the log. (Handlers/TextPromptHandler.cs:46-50)
- Help: "Enter: Activate selected item", "Escape: Close". (Handlers/TextPromptHandler.cs:28-31)
- Changes: under the error rule, a prompt that cannot open costs the player a feature and is `Log.Error` (CLAUDE.md "No silent failures").

## Confirm dialogs

- Used for `ConfirmDialogScreen`, `InfoDialogScreen` and `CustomizableDialogScreen`, and with a fixed name for `GameOverScreen` (the game's "COLONY LOST"), `VictoryScreen` ("SUCCESS: IMPERATIVE ACHIEVED!") and `PatchNotesScreen` ("IMPORTANT UPDATE NOTES"). (Handlers/ContextDetector.cs:144-145, 210-231)
- Name spoken on open: the fixed name, else the dialog's `titleText`, else its `header`, else the game's "Confirm". (Handlers/Screens/ConfirmDialogHandler.cs:18-19, 147-172)
- The contents are read on the frame after opening, because the game fills the dialog after it activates. (Handlers/Screens/ConfirmDialogHandler.cs:23; Handlers/Screens/BaseWidgetHandler.cs:59-64, 124-127)
- Order: the message as a readable line, then any active text fields, then the buttons. The message is the private `popupMessage`, else the first child text that is not the title (so the title is not read twice). (Handlers/Screens/ConfirmDialogHandler.cs:35-80)
- Buttons: the private `confirmButton`, `cancelButton` and `configurableButton` objects, each only if active and interactable, labelled from their text with "OK" and "CANCEL" as fallbacks. If none of the three exists, every active, interactable child `KButton` with a label (the info dialog's button panels). (Handlers/Screens/ConfirmDialogHandler.cs:82-144)
- The message, a text field and the buttons are spoken as a list; focus starts on the message. (Handlers/Screens/ConfirmDialogHandler.cs:6-9)
- Key binding conflicts are confirm dialogs. (Handlers/Screens/KeyBindingsHandler.cs:20)

## File-name dialog

- `FileNameDialog`, the save-name entry. Name: the game's "SAVE NAME". (Handlers/Screens/FileNameDialogHandler.cs:15; Handlers/ContextDetector.cs:199-201)
- The game activates the text field when the dialog opens; the mod deactivates it so the player chooses when to edit with Enter. (Handlers/Screens/FileNameDialogHandler.cs:23-36)
- Items: the name field, then OK, then Cancel (fallback labels "OK" and "CANCEL"). The field speaks its text; only when empty does it say "SAVE NAME" with nothing after it. (Handlers/Screens/FileNameDialogHandler.cs:38-89; Widgets/TextInputWidget.cs:10-15)

## Options screens

- One reader for `OptionsMenuScreen` and its sub-screens. Names: "Audio options", "Graphics options", "Game options", "Data options", "Feedback", the game's "Credits", else the game's "Options". (Handlers/Screens/OptionsMenuHandler.cs:874-889; Handlers/ContextDetector.cs:147-157)
- The options menu itself: its buttons, read from the private `buttons` list (label from each entry's `text`) and `buttonObjects`, keeping only active and interactable ones. (Handlers/Screens/OptionsMenuHandler.cs:140-164)
- Sub-screens, in this order: on Feedback and Data, every text of at least 25 characters that is not the title and not inside a button, as readable lines; then button-and-checkmark toggles (collapsed into pickers where they form a radio group); then sliders; then `KToggle`s; then `MultiToggle`s (full screen and low resolution in graphics); then Unity `Dropdown`s (resolution, colour mode, audio device); then any other active, interactable `KButton` not inside one of those. (Handlers/Screens/OptionsMenuHandler.cs:172-381)
- Controls named with "drag", "resize" or "scrollbar" are left out as mouse-only. (Handlers/Screens/OptionsMenuHandler.cs:858-869)
- Radio groups: button-and-checkmark toggles that share a parent and were made from the same prefab (same object name) become one picker, "Temperature units, Celsius"; independent toggles side by side (always play music, mute on focus lost) have different names and stay toggles. The group's label is the nearest preceding text at the same level, then the parent's own text, then a preceding text one level up. (Handlers/Screens/OptionsMenuHandler.cs:534-628, 704-750)
- Labels: a toggle's "Label" reference, else nearby text, else its object name split into words with "Button", "Toggle", "Slider" or "Dropdown" removed ("alwaysPlayMusicButton" becomes "Always Play Music"). Generic button words (the game's OK, CANCEL, close tooltip, BACK and Cancel, plus "Apply", "Yes", "No") are refused as labels, because the Done button's text bled into toggle labels. (Handlers/Screens/OptionsMenuHandler.cs:50-66, 196-243, 829-856)
- A label that is a missing-string key ("MISSING.STRINGS.UI.FRONTEND.SCREEN.FULLSCREEN") is read as its last segment in title case, "Fullscreen". (Handlers/Screens/OptionsMenuHandler.cs:810-827)
- Sliders take their label from the audio `SliderContainer`'s name label, else nearby text, else the nearest text one level up with a trailing ": value" stripped ("Camera Pan Speed: 100%" becomes "Camera Pan Speed"). (Handlers/Screens/OptionsMenuHandler.cs:254-283, 752-808)
- Slider values: the audio `SliderContainer`'s own value text when present; a 0 to 1 slider as a rounded percent; a slider over 1 as a rounded whole number. (Handlers/Screens/OptionsMenuHandler.cs:627-653)
- Dropdowns take their label from sibling text only (the dropdown's own caption is its value) and speak "label, option". A dropdown that is not interactable cannot be landed on. (Handlers/Screens/OptionsMenuHandler.cs:329-352, 466-482)
- The graphics Apply button is not interactable until a setting changes. Every frame the reader checks whether its interactable state still matches whether it is listed, and rebuilds the list when it does not, keeping the position; Apply joins the buttons at the end, after the setting just changed. (Handlers/Screens/OptionsMenuHandler.cs:33-37, 85-117; changes.md 1.5.1)
- Credits: each team as one line, "Team: member, member", skipping the prefab's inactive template entries, then the Close button. (Handlers/Screens/OptionsMenuHandler.cs:408-460)
- Changes: options is redesigned; today it is a crawler over seven screens that can speak object names as labels (end state "Screens").

## Key bindings

- `InputBindingsScreen`, name "Key bindings". (Handlers/Screens/KeyBindingsHandler.cs:23; Handlers/ContextDetector.cs:159-160)
- Rows are the active children of the screen's private `parent` object: the action's text and the key's text, spoken "action, key", or "action, Unbound" when the key text is empty or "None". (Handlers/Screens/KeyBindingsHandler.cs:93-136)
- The last item is "Reset all to defaults": pressing it clicks the game's reset button, rebuilds the list, puts focus on the first row and says "All bindings reset to defaults". (Handlers/Screens/KeyBindingsHandler.cs:138-145, 210-219)
- Enter on a row clicks its rebind button one frame later; clicked at once, the game's key scanner saw Enter still down and bound Enter to the action. (Handlers/Screens/KeyBindingsHandler.cs:221-237)
- When the game's private `waitingForKeyPress` turns on, "Press a key for {action}" is spoken. While it is on, the mod does nothing with keys, so the game's scanner gets the next key. When it turns off, the list is rebuilt and the focused row re-spoken with its new key. (Handlers/Screens/KeyBindingsHandler.cs:160-200)
- Tab and Shift+Tab click the game's next and previous category buttons, play `HUD_Click` when the category wrapped, and speak "category, first row". The category is the screen's title text, else the private category list at the active index. (Handlers/Screens/KeyBindingsHandler.cs:243-296)
- Help adds "Tab/Shift+Tab: Switch panel". (Handlers/Screens/KeyBindingsHandler.cs:57)

## Screens and dialogs this thread's helpers serve

- The screen list and how each is found today is in parity-F1.md, "Screens found by ScreenLifecyclePatches". The ones K1 rebuilds: the confirm dialog family, `FileNameDialog`, `OptionsMenuScreen` and its six sub-screens, `InputBindingsScreen`. (Handlers/ContextDetector.cs:144-231)
- `KModalButtonMenu.Unhide` throws when a child dialog closes after the parent menu (the options menu is one) was destroyed; the mod skips it then. (Patches/ScreenLifecyclePatches.cs:91-111)

## Mod strings used

- `TEXT_EDIT.EDITING`, `CANCELLED`, `COPIED`, `PASTED`, `BLANK`, `SPACE`; `KEY_BINDINGS.UNBOUND`, `PRESS_KEY_FOR`, `RESET_ALL`, `BINDINGS_RESET`; `HANDLERS.KEY_BINDINGS`, `AUDIO_OPTIONS`, `GRAPHICS_OPTIONS`, `GAME_OPTIONS`, `DATA_OPTIONS`, `FEEDBACK`; `STATES.ON`, `OFF`, `MIXED`, `SELECTED`, `DISABLED`; `FABRICATOR.UNAVAILABLE` (the "unavailable" word, shared). (OniAccessStrings.cs)
