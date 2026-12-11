# Decisions

Decisions about how the mod behaves that the code alone does not explain. Most are the owner's. Change one only with the owner's word, and record the change here.

## Where calling the game directly is allowed

The rule is to press the game's own control. These are the places where the player has no control to press, or the game's control cannot be used. Each call carries a comment naming the game method it stands in for, so it can be compared again after a game update.

- Building placement, tool rectangles, utility routing and the cursor itself: the mod drives the game's tools, with the cursor standing in for the mouse.
- Schedule painting, which the game does by dragging.
- Setting a personal priority with the 0 to 5 keys.
- Opening one notification out of a group. The game's entry only cycles to the next one.
- Picking a destination on the base game starmap from a list. (The cluster map pick through `SelectHex` presses the game's planet and is not a bypass.)
- A slider's `onMove`, which setting the value does not fire, and only where the screen listens to `onMove`.
- Unassigning a booster: `AssignableSlotInstance.Unassign`, because the game's decrement button is broken.
- Following a codex text link: `CodexScreen.ChangeArticle`, because the game's link handler needs the mouse position. Codex buildings two levels deep have no button, so opening one calls it too.
- The numbered bookmark slots: `UserNavigation.SetHotkeyNavPoint`.
- Selecting an entity from a mod list: `SelectTool.Select`.
- Following: the Follow Cam button when the entity is selected, `CameraController.SetFollowTarget` otherwise.
- Closing the rocket module picker: `DetailsScreen.ClearSecondarySideScreen`, because the game has no control that closes it.
- Quick cancel of a planned building: triggering `GameHashes.Cancel` on the construction, which is what the game's cancel tool does.
- Choosing an option of a sandbox selector through `selector.onValueChanged`, because the game's option buttons exist only while its panel is open, and opening it puts the keyboard in its search field.

Not allowed, the control is pressed: red alert (the top bar's button), game speed (the three speed toggles), and the front end's buttons. Controls that are pointer click handlers rather than buttons (skill widgets, skill duplicant rows) get a synthetic left click, which counts as pressing them.

## Speech

- The mod's own announcements have no switches: each is always on. The one exception is the Auto-Sweeper activity readout, a setting 1.8.2 already had.
- Nothing is withheld from speech (the rule in `CLAUDE.md`). Following speaks every status gained and lost and every errand taken up, with no repeat limit.
- Identical event lines arriving together, one after another, are merged into one line with a count ("x5"). Lines that are not next to each other are never merged, so "gained, ended, gained" is heard as it happened.
- A group and the control inside it with the same name are said once ("Game difficulty", not "Game difficulty, Game difficulty").
- Several answers to one key in one frame are all spoken, in order, as one utterance. An interrupting line clears only what was said before the key.
- A screen opened by the player's key interrupts with its name and first line. A screen the game opens on its own queues.
- When Loadstar fails and the direct Prism backend takes over: a warning in the log and one spoken line through the fallback, once per session. If the fallback cannot speak either, that is an error.
- "Loading" is spoken when a load begins.
- A key hint the game puts at the end of a button's tooltip is spoken when the game's key still works under the mod. Where the mod has taken that key, the mod's key for the same action is spoken if there is one; otherwise the hint is left out. Key names in brackets inside game text ("[A]") are spoken without their brackets.
- Punctuation keys keep the game's own names, the symbol characters ("\\", "/", "-"), wherever the mod names a key.
- Temperatures are spoken with "°" and no unit letter. Compound units keep theirs.
- The save screen's time and date are spoken as two parts, though the game writes them with nothing between.
- A line break before a lower-case word inside one game text reads on without a pause; any other line break is a pause.
- On the details screen a condition line says its state first ("met, Has astronaut"). Folded lines are joined with commas.
- Line review: a step past the last piece, or before the first, plays the boundary sound and says nothing.
- Following a duplicant that runs out of work says the game's "Idle" errand only. The mod's own "idle" is for bots, where the game names no errand.
- The crash dialog's upload progress is not spoken; the result is.

## Menus and screens

- Type-ahead has no timeout. A further letter that keeps the same match speaks the match again. Matches in the group the player is in come first; otherwise the game's ranking.
- Tab or Shift+Tab on a screen with one part says nothing. Opening an empty group says nothing.
- Escape inside an opened group closes the screen; Left leaves the group. Escape inside a link list returns to the line it was opened from.
- Escape closes the mod's settings at once from any depth.
- Landing on an item selects it wherever a sighted player would click it to change what another part of the screen shows: the skills screen's duplicant list, and every list and tab row like it. Enter is not needed. This does not cover a choice that spends, commits or cannot be undone.
- Left as they are, Enter needed: opening a codex article (landing would fill the game's history), selecting a rocket on the base game starmap (Enter on a destination would then change the first rocket's destination), and lists that hold both the choices and the button that uses the choice (planter seeds, incubator eggs, artwork and balloon styles, a duplicant's outfit categories).
- Tabbing back to a details tab starts at its top; the place inside a group is not remembered.
- A slider and the number field beside it are one line: Left and Right step the slider, Enter edits the number. Whole-number sliders step 1, 10, 100, 1000; others 1, 10, 25, 50 percent of their range. A step at the limit plays the boundary sound and says nothing.
- Threshold sensors keep the four arrow step sizes; the game's two step buttons are not used.
- A switch with a toggle waiting for a duplicant says the state it will have, plus that it is pending.
- The Ice Maker and Water Cooler, the door, the Space Scanner and the notifier type choices are one line per option.
- Selecting a thing always starts on its Status tab. Copy building from the details screen is Ctrl+B and a "Copy" line in the Actions tab.
- "Shuffle name" is offered only while renaming, as the game shows it.
- A management table keeps the game's sort between openings.
- Research: Enter on a queued technology does not cancel the queue.
- Boosters on the skills screen use Assign and Unassign buttons on the row, reached with Left and Right.
- The printing pod says "Colony has" in place of the game's "Available".
- Shift+0 to 5 on the priorities table presses the game's column control, with the game's effect on every row.
- Cluster choice in colony setup presses the game's arrows, which stop at the ends. No wrap.
- The rocket crew screen is one flat list with "Available" and "Offworld" as headings.
- A destination picked with the cluster map already open leaves the map open, with the details screen on the pressed line.
- The menu keys are fixed: they have no rebinding row, and no other key can be rebound onto one of them. They are Up, Down, Left and Right (plain, and Left and Right with Shift, Ctrl and Ctrl+Shift), Ctrl+Up, Ctrl+Down, Tab, Shift+Tab, Ctrl+Tab, Ctrl+Shift+Tab, Enter, keypad Enter, Escape, Home, End, line review on Alt+Up and Alt+Down, and Enter and Escape in a text field. A key whose default already is one of them (the map's arrows, a screen's own Tab) keeps it and can be set back to it.
- The mod's keys stay live while a game text field has been clicked into with the mouse. A blind player never gets there: the mod opens its own text entry from the keyboard.

## The map

- The map says "Colony View" when focus returns to it from a menu and nothing else is spoken.
- A key that can do nothing says why: the map's edge, Backspace with nowhere to go, the cursor size limits, tool keys on a tool without that option.
- Map arrow keys match their chord exactly; no loose modifiers.
- A key that leaves the cursor where it is replays the cell's sounds.
- A cell hidden in fog plays no cell sounds, however the cursor got there (arrow keys, a screen, the scanner).
- A jump to another world plays the cell sounds once, when the camera has settled. A follow's first step plays no direction tone (the camera is catching up from wherever the cursor was); later steps play it. Enter on a duplicant in Vitals plays the cell sounds where the cursor lands.
- The ruler's and the bookmarks' sounds have no setting.
- Ctrl+Backslash a second time does not stop a follow; cursor movement does.
- Starting or ending the Harvest or Priority tool says nothing about the view; "default view" is said only when an overlay is turned off.
- Arriving on a world under red or yellow alert says so.
- The scanner keeps "i of n" on every entry. Home moves the cursor to the entry (or says "here"); End says the distance and direction to it without moving. Leaving a search is changing category; no other key does it.
- The planned bridge's middle cell keeps its wording from 1.8.2.
- Notifications are the game's own, on Shift+N. There is no event history.
