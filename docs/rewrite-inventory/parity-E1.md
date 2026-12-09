# Parity: E1 Events

E1 owns the game events: every announcement patch registered as an event with its setting, the notification tracker, announcer and menu, activation of a notification, the message dialog opened from one, event history, the one load gate, and the patches that fix the game's audio. The last section lists every other place in the old mod that speaks without a key press, with the thread that owns its code.

All paths are under `legacy/OniAccess/` unless they start with `legacy/` or name a doc.

## Notifications: live announcements

- The mod listens to `NotificationManager.notificationAdded` and `notificationRemoved`. Notifications already present when the colony view starts (restored from the save) are seeded from the manager's private `notifications` list, without counting as new. (`Handlers/Notifications/NotificationTracker.cs:36-57`)
- Notifications are sorted by type, then by `Idx`, as the game's notification panel sorts them, and grouped by `titleText` in that order. (`NotificationTracker.cs:85-106`; game `NotificationScreen.cs:425`)
- A new arrival starts a 0.2 second quiet window. Each further arrival restarts it, so a burst is spoken once, after 0.2 seconds of silence. (`Handlers/Notifications/NotificationAnnouncer.cs:20`, `:56-60`, `:70-72`; commit 8177218)
- On a flush, each title group whose member count rose since the last flush is spoken. A group of one is spoken as its title. A group of more than one is spoken as "{title} x{count}" (`STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT`), for example "Stress Alert x3". (`NotificationAnnouncer.cs:77-108`; README "Notifications")
- A group whose count fell or stayed the same is not spoken. Removals are silent. A title that disappears and comes back is spoken again. (`NotificationAnnouncer.cs:87-90`, `:110-120`)
- Only the title (and count) is spoken live. The tooltip is not.
- Changes: the first group of a flush interrupts and the rest queue (`NotificationAnnouncer.cs:100-105`). The end state queues everything the game starts ("The rules": "Everything the game starts queues").
- Load: until the first unpause after the colony view starts, nothing is flushed. On the first unpause a batch is armed with a 1 second window, and then every group present is spoken, including those restored from the save. Later batches use 0.2 seconds. (`NotificationAnnouncer.cs:21`, `:26-27`, `:62-75`; commit cd78537; README "Notifications": "During game load, all notifications are held until you first unpause")
- Toggling the mod off and on, or a module reload, builds a new tracker and announcer, so every current notification is spoken again after the next unpause (or 1 second later if unpaused). (`Handlers/Tiles/TileCursorHandler.cs:236-241`, `:271-276`; see probes)
- The announcer is ticked from the colony view handler only (`TileCursorHandler.cs:334`), and the colony view stops ticking while any screen or menu that captures input is above it (`Input/KeyPoller.cs:85-95`). So a notification that arrives while a screen is open is spoken when the player returns to the map. Changes: in the end state events go through one dispatcher and queue; whether they wait for the map is a decision for E1 (probe in `probes-e1.md`).
- Gated by the mod toggle only through the speech pipeline being off; the tracker is torn down with the colony view handler. (`ModToggle.cs:27-36`)

## Notification menu (Shift+N)

- Shift+N on the map opens the notification menu. Help line: "Open notifications menu" (`NOTIFICATIONS.OPEN_MENU_HELP`). (`TileCursorHandler.cs:184`, `:593-596`)
- Shift+N overwrites the game's Sandbox Sprinkle hotkey, sandbox only. (`docs/hotkey-reference.md` "Colony Status")
- With no notifications, Shift+N plays the "Negative" sound and says "no notifications" (`NOTIFICATIONS.EMPTY`) without opening the menu. (`TileCursorHandler.cs:907-913`)
- Opening plays "HUD_Click_Open", says "Notifications" (`NOTIFICATIONS.MENU_TITLE`), then queues the first entry. (`Handlers/Notifications/NotificationMenuHandler.cs:61-69`; `Handlers/BaseScreenHandler.cs:73-75`)
- One entry per title group, in the sort order above. (`NotificationMenuHandler.cs:34-46`)
- Entry label for a group of one: "{title}. {tooltip}", where the tooltip is the member's own tooltip, cleaned (newlines become sentence breaks). If it has no tooltip, just the title. (`NotificationMenuHandler.cs:159-169`; `NotificationTracker.cs:129-139`)
- Entry label for a group of several: "{title} x{count}" only. Each member's tooltip is read in the submenu instead, because automation notifiers carry the player's text only in their own tooltip. (`NotificationMenuHandler.cs:164-166`; commit 2b3e0b8; changes.md 1.7.5 "grouped together notifications ... no longer lose their tooltip text")
- With the Verbose interface setting on, entries carry the role and position like other menus (`ComposeItem`). (`NotificationMenuHandler.cs:58`)
- Up and Down, Home and End, and type-ahead move through the entries, as in every menu. (`NotificationMenuHandler.cs:27-32`)
- Enter on a group of one plays "HUD_Click_Open", closes the menu and activates that notification (see Activation). (`NotificationMenuHandler.cs:111-114`)
- Enter on a group of several plays "HUD_Click_Open" and opens the group's submenu. (`NotificationMenuHandler.cs:115-119`)
- Delete (no modifier) dismisses the whole group under focus. (`NotificationMenuHandler.cs:97-101`; README "Notifications": "Delete -- dismiss a group"; `docs/hotkey-reference.md` "Notification Menu")
- After a dismiss: "dismissed" (`NOTIFICATIONS.DISMISSED`), then the entry now under focus is queued. If none are left: "no notifications". (`NotificationMenuHandler.cs:146-156`)
- Refusal: a group whose first member has no dismiss button plays "Negative" and says "cannot dismiss" (`NOTIFICATIONS.CANNOT_DISMISS`). (`NotificationMenuHandler.cs:139-144`)
- Escape plays "HUD_Click_Close" and closes the menu. (`NotificationMenuHandler.cs:122-131`)
- If every notification expires while the menu is open, Escape or Enter closes it with "HUD_Click_Close"; nothing else is spoken. (`NotificationMenuHandler.cs:85-95`)
- Changes: when the list changes under the menu, the old code clamps the index (`NotificationMenuHandler.cs:76-83`), so focus can land on a different group silently. The end state keeps focus on the same group by identity (the title) or says it moved ("The rules": "Focus follows the thing").
- Changes: returning from the submenu with Escape re-opens the menu at its first entry, because `BaseMenuHandler.OnActivate` resets the index (`Handlers/BaseMenuHandler.cs:296-298`). The end state keeps focus on the group that was opened.

## Group submenu

- Opening says the group title (`DisplayName`), then queues the first member. (`Handlers/Notifications/NotificationSubmenuHandler.cs:24`, `:86-90`)
- Member label for a message notification (tutorial, research complete, achievement): the message's own title, `message.GetTitle()`. Its notifier is a UI object and must not be read. (`NotificationSubmenuHandler.cs:53-54`; commit bc276ea; changes.md "notification submenu now shows message titles")
- Member label otherwise: the notifier's name with a leading "• " stripped, then ", " and its coordinates relative to the printing pod (`GridCoordinates.Format`) when it has a notifier object. (`NotificationSubmenuHandler.cs:55-65`, `:71-76`; commit c6d4e3c)
- Member with no name: "{title} {n}", counting from 1 (`NOTIFICATIONS.NUMBERED_ENTRY`). (`NotificationSubmenuHandler.cs:57-60`)
- Each member then adds ". {tooltip}" from its own tooltip, evaluated with that member alone. (`NotificationSubmenuHandler.cs:67-68`; `NotificationTracker.cs:129-139`)
- Enter plays "HUD_Click_Open", closes both the submenu and the menu, and activates that member. (`NotificationSubmenuHandler.cs:102-112`)
- Escape returns to the menu. (`NotificationSubmenuHandler.cs:114-121`)
- If the group empties while open, the submenu closes by itself. (`NotificationSubmenuHandler.cs:92-96`)
- Changes: in the end state this is a submenu on the graph (ATS's submenus), not a second handler.

## Activation

The end state allows this one direct call: "Opening one notification out of a group. The game's entry only cycles to the next one." It stands in for `NotificationScreen.OnClick` and `NotificationScreen.ShowMessage`.

- If the notification has a custom click callback, it is called and nothing else. (`Handlers/Notifications/NotificationActivator.cs:20-21`; game `NotificationScreen.cs:510-517`)
- Otherwise, with a click focus: the camera focuses on that world and position (z at -40) and the tile cursor jumps there. If the focus is on another world, the jump is deferred with `TileCursor.SetPendingJump` until the world switch lands. (`NotificationActivator.cs:70-87`; commit 17921ad; changes.md "Activating a notification ... now moves the cursor to the focused target")
- A click focus with no world (Spaced Out, a visible cluster entity) opens the cluster map and focuses that hex, then selects it with the cluster map select tool. (`NotificationActivator.cs:88-107`)
- Otherwise the focus object, or the notifier when there is no focus, is selected with the select tool, which opens its details screen. (`NotificationActivator.cs:26-30`, `:96-107`)
- The Demolior notification (custom ID "LargeImpactNotification") has no click focus. Activation finds the crash stamp of the large impactor event, focuses the camera on the mid-sky cell above it, and moves the cursor there (deferred if on another world). (`NotificationActivator.cs:23-25`, `:43-68`; commit 098d645; changes.md "activating the Demolior notification focuses the camera on the impact zone")
- A message notification opens its message: if the message shows a dialog, the matching dialog prefab is instantiated in a `MessageDialogFrame` as the game does, replacing any open one. Then the message is removed from `Messenger` and the notification cleared. (`NotificationActivator.cs:31-34`, `:114-174`)
- A message with no dialog (achievements, end of day report) has its `OnClick` called instead, which opens the colony summary or the report. (`NotificationActivator.cs:115-124`)
- Divergence to fix: the game calls `message.OnClick()` for every message before showing a dialog; the old mod calls it only when there is no dialog. `GenericMessage.OnClick` (camera focus) and `DiscoveredSpaceMessage.OnClick` (sound and music stinger) are lost on the mod's path. (`NotificationActivator.cs:115`; game `NotificationScreen.cs:223-247`, `GenericMessage.cs:50`, `DiscoveredSpaceMessage.cs:47`)
- `clearOnClick` clears the notification afterwards. (`NotificationActivator.cs:36-37`)
- A failure in activation is `Log.Error`. (`NotificationActivator.cs:38-40`)

## Dismiss

- Dismissing clears every member of the title group, last first. A message notification is also removed from `Messenger`. This is what the game's dismiss button does. (`NotificationActivator.cs:181-190`; game `NotificationScreen.AddNotification` dismiss listener)

## Achievements earned

- Activating an achievement message notification captures the ids in `ColonyAchievementTracker.achievementsToDisplay` before the game's `OnClick` opens the colony summary. (`NotificationActivator.cs:116-120`)
- When the colony summary opens, each achievement is spoken as "achievement earned: {name}" (`NOTIFICATIONS.ACHIEVEMENT_EARNED`), the first after 1.5 seconds and the rest 2 seconds apart, matching the game's achievement flourish. Each line interrupts. Closing the screen stops the timer. (`Handlers/Screens/ColonySummaryHandler.cs:128-138`, `:141-147`, `:179-186`; commit 6b5318a)
- The changelog line "Activating an achievement notification announces "opening achievements" and each unlocked achievement name" (changes.md:514) is out of date: there is no "opening achievements" line now.

## Message dialog (from a notification)

- `MessageDialogFrame` is read when the game shows it. Its name is the frame's title text, which the game upper-cases; if empty, "Message" (`NOTIFICATIONS.MESSAGE_DIALOG`). (`Handlers/Notifications/MessageDialogFrameHandler.cs:27-35`; game `MessageDialogFrame.SetMessage`)
- Items, in order: each text block in the body (parsed text, falling back to raw text); a "play video" button (`NOTIFICATIONS.PLAY_VIDEO`) when the body has a video widget; the close button, labelled with the game's "OK" (`STRINGS.UI.CONFIRMDIALOG.OK`); "next message" (`NOTIFICATIONS.NEXT_MESSAGE`) when the game shows that button; "don't show again" (`NOTIFICATIONS.DONT_SHOW_AGAIN`) when the game shows that element. (`MessageDialogFrameHandler.cs:43-149`)
- The video button exists only on notifications that arrived this session: the clip id is not saved, so a message restored from a save has no video. (`MessageDialogFrameHandler.cs:85-101`; commits abc3991, cd78537)
- Next Message shows only while the Messenger holds more messages; pressing it closes this dialog and opens the next message. (game `MessageDialogFrame.OnMessagesChanged`, `OnClickNextMessage`)
- "don't show again" is spoken with its state: "on" when tutorials are hidden, "off" when they show. The toggle's sprite states are inverted (state 1 is unticked), so the state is read from `Tutorial.ShouldShowTutorials`. Ticking it hides every tutorial, not only this one. (`MessageDialogFrameHandler.cs:126-143`; changes.md 1.8.0 "The "don't show again" box on tutorial messages now reads its real state")
- Enter on a body text with one inline codex link opens the codex at that entry, with "HUD_Click_Open". With several links, a chooser opens named by the link count (`CODEX.LINK_MENU`); Enter follows one; Escape closes it with "closed" (`TOOLTIP.CLOSED`). (`MessageDialogFrameHandler.cs:151-225`; commit cd54cc3)
- Enter on a button or the toggle presses it. (`MessageDialogFrameHandler.cs:164-165`)
- Up, Down and Enter are the help lines. (`MessageDialogFrameHandler.cs:37-41`)
- Changes: in the end state this is a graph screen that reads the frame's typed fields on each render; no discovery, no `Traverse`.

## Load gate

- One gate holds the announcements the game also makes while restoring a save. It opens 1 second after the first unpause and stays open until reset. (`Util/LoadGate.cs:11-46`; commit b913b9e; changes.md "spurious diagnostic, resource, and world announcements during save load are now suppressed")
- If the game is unpaused at the start, the gate still waits 1 second. (`LoadGate.cs:32-38`; test `LoadGateStartingUnpausedStillWaits`)
- It is reset whenever the colony view handler initialises: each new game or loaded save, each mod toggle on, each module reload. (`TileCursorHandler.cs:241`)
- It is ticked from the colony view handler, so it does not advance while a screen is open over the map. (`TileCursorHandler.cs:338`)
- Gated announcements: worsening diagnostic, off-world diagnostic, world discovered, resource discovered, trapped and freed duplicants, Auto-Sweeper narration, Auto-Sweeper pickup earcon. (`Patches/DiagnosticPatches.cs:29`, `Patches/WorldPatches.cs:56`, `:87`, `Patches/ResourcePatches.cs:24`, `Patches/TrappedDuplicantAlertPatch.cs:24`, `Patches/SweeperActivityPatches.cs:39`, `Audio/SweeperPickupEarcon.cs:30`)
- Not gated: "Saved", sandbox toggle, Demolior, Minnow, world switch name, pause, speed, cycle, alerts, follow announcements. `GameStateMonitor` avoids load noise by taking a silent snapshot on its first tick instead. (`Handlers/Tiles/GameStateMonitor.cs:29-37`)
- Changes: the notification announcer has a second, separate load phase (`NotificationAnnouncer.cs:62-69`). The end state has "the load gate in one place".

## Events in E1's patches

Each of these becomes an event with a setting. None has a setting today; all check the mod toggle.

- Saved: after `SaveLoader.Save(string, bool, bool)` returns, for manual saves and autosaves alike, "Saved" (`GAME_STATE.SAVED`). Interrupts today. (`Patches/GameLifecyclePatches.cs:17-24`; commit 3f85994; changes.md "Announce "Saved" after the game finishes saving")
- Worsening diagnostic: when the game flashes a row in the colony diagnostics sidebar (`ColonyDiagnosticScreen.DiagnosticRow.TriggerVisualNotification`, a private nested class), "{diagnostic name}: {message}". If the message is blank, the opinion word instead (critical, bad, warning, concern, suggestion, normal, good: `DIAGNOSTICS.OPINION_*`). Interrupts today. (`Patches/DiagnosticPatches.cs:12-43`; `TileCursorHandler.cs:886-905`; commit bdb5cbc; changes.md "Diagnostic alerts are now automatically announced when conditions worsen")
- The game decides when that fires: only rows shown in the sidebar (by each diagnostic's display setting), only the active world, only when the opinion got worse or a hidden row turned bad, at most once per 300 game seconds per row. The postfix runs even when the game skipped its flash because one was already running. (game `ColonyDiagnosticScreen.cs:180-201`, `:465-490`)
- Off-world diagnostic (Spaced Out): when the world selector flags a world other than the active one whose overall opinion got worse (checked every 4 seconds), "{world name}: {status}, {opinion}", or "{world name}: {opinion}" when the world has no status text. Interrupts today. (`Patches/WorldPatches.cs:52-71`; game `WorldSelector.Sim4000ms`; changes.md "Off-screen world diagnostic degradation is announced with the world name and status")
- World switch: on either public `CameraController.ActiveWorldStarWipe` overload, if the target is not already the active world, the destination's name. This covers the world list, the game's number hotkeys and starmap clicks. Interrupts today. (`Patches/WorldPatches.cs:13-45`; commit f544b10; changes.md "Switching worlds now announces the destination world name")
- World discovered (Spaced Out only): when `WorldContainer.SetDiscovered` turns a world from undiscovered to discovered, "{name} discovered" (`WORLD_SELECTOR.DISCOVERED`). Interrupts today. (`Patches/WorldPatches.cs:78-98`; changes.md "Newly discovered worlds are announced by name")
- Resource discovered: when `DiscoveredResources.Discover(Tag, Tag)` adds a tag that was not known, "Discovered: {name}" (`RESOURCES.DISCOVERED`), name with link markup stripped. Queued today. (`Patches/ResourcePatches.cs:14-29`; commit 7196ac2)
- Duplicant trapped: when the trapped-duplicant diagnostic of any world turns bad, "{name} is trapped" (`SPEECH.DUPE_TRAPPED`) and the sound "Diagnostic_Active_Bad". The name is the diagnostic's click-through duplicant, or the game's "stuck" text when there is none. Interrupts today. (`Patches/TrappedDuplicantAlertPatch.cs:35-40`, `:54-62`; commit ed24a59; changes.md "Trapped duplicants are now announced immediately ... even if you're viewing a different world")
- Duplicant freed: when it stops being bad, "{name} no longer trapped" (`SPEECH.DUPE_UNTRAPPED`) with the name heard when trapped, and the sound "HUD_Click". (`TrappedDuplicantAlertPatch.cs:41-48`)
- This bypasses the game's 300 second row cooldown and its active-world gate. Rocket interiors never count as trapped (game `TrappedDuplicantDiagnostic.CheckTrapped`). The per-world state is static and is not cleared between loads (see probes). (commit ed24a59)
- A failure in the trapped patch is a warning today; it costs the player the alert, so by the error rule it should be `Log.Error`. The same applies to the diagnostic and world patches (`DiagnosticPatches.cs:40`, `WorldPatches.cs:42`, `:68`, `:95`).
- Demolior detected (DLC4): when the large impactor's notification sequence completes, "Demolior detected, impact in {cycles}" (`DEMOLIOR.DISCOVERED`), cycles formatted by the game. Interrupts today. (`Patches/LargeImpactorPatches.cs:7-21`; commit 098d645; changes.md "Demolior ... spoken announcements for discovery, impact, destruction, and damage milestones")
- Demolior impact: on `LargeImpactorEvent.InitializeLandingSequence`, "Demolior has impacted the colony" (`DEMOLIOR.IMPACTED`). (`LargeImpactorPatches.cs:23-41`)
- Demolior destroyed: on `LargeImpactorEvent.UnlockWinAchievement`, "Demolior destroyed" (`DEMOLIOR.DESTROYED`). (`LargeImpactorPatches.cs:43-61`)
- Demolior health: after each `LargeImpactorStatus.Instance.DealDamage`, when health crosses a 10 percent boundary downward, "Demolior {percent}%" (`DEMOLIOR.HEALTH`), the boundary only (90, 80 ...). Reset to 100 at detection and when health reaches zero. (`LargeImpactorPatches.cs:63-86`)
- Minnow rewards (Aquatic DLC): when a quest site spawns its rewards, one frame later, "Rewards gained: {items}" (`MINNOW.REWARDS`), items comma-joined, each "{count} {name}" (`MINNOW.REWARD_COUNT`) when more than one, names from the scanner's debris naming. Found by diffing the pickupables at the site cell and one cell either side. Interrupts today. Nothing found is a warning. (`Patches/MinnowPatches.cs:17-101`; commit 1a6ec1a)
- Minnow next site: when the game reveals the next quest site, "{site name} revealed, {distance from the cursor}" (`MINNOW.NEXT_SITE`), the name being the shared site name. Queued today. (`MinnowPatches.cs:103-119`)
- Changes: all of these interrupt or queue by hand today. In the end state each is an event that queues (unless it answers a key, see contradictions), has its own setting, and goes to the history with its map location where it has one ("Speech, events, settings").

## Game fixes carried

- Pause muffling: after `SpeedControlScreen.Pause`, the game's `SpeedPausedMigrated` mixer snapshot is stopped immediately, so all sounds, the mod's earcons included, play clearly while paused. No setting, not tied to the mod toggle. (`Patches/AudioMixerPatches.cs:4-10`; commit 4746fba; changes.md "Disable the game's pause audio snapshot so all sounds play clearly while paused")
- Hover sounds: while the mouse is locked to the cursor (`KInputManager.isMousePosLocked`), `KButton.OnPointerEnter` and `KToggle.OnPointerEnter` run with their sound player disabled, restored after, and `KSelectable.Hover` runs with `playAudio` false. No setting. (`Patches/HoverSoundPatches.cs:5-38`; commits 4746fba, 3ef142f; changes.md "Suppress UI hover sounds triggered by camera movement")
- Never patch `Game.OnDestroy` to shut speech down: it fires when a save loads, not only on quit. (`Patches/GameLifecyclePatches.cs:11-14`; commit 35a7d58)

## Settings

- No setting gates any E1 announcement today. Each spoken announcement listed here and below needs a setting in the end state ("Game events go through one dispatcher. Each has a setting.").
- Settings that gate game-started speech elsewhere today: "Auto-Sweeper activity readout" (`ModConfig.SweeperActivityReadout`, on by default) and "Sweeper pickup earcons" with its volume (`SweeperPickupEarcons`, `SweeperPickupVolume`), both under Miscellaneous; "Follow movement earcons" (`FollowMovementEarcons`, off by default). (`ModConfig.cs:37`, `:40-41`, `:51`; changes.md 1.7.0, 1.7.1 and 1.7.7)
- The update notice obeys "Check for updates" (`ModConfig.CheckForUpdates`). (`ModConfig.cs:22`)

## Future events in other threads' code

Everything else in `legacy/` that speaks because the game did something, not as the answer to a key. Each becomes an event; the thread named owns the code. Order of parts is as spoken. "Interrupt" and "queued" describe today.

### Colony state (`Handlers/Tiles/GameStateMonitor.cs`, owner M4 colony status readouts)

Polled every frame the colony view ticks. The first tick only records the state. (`GameStateMonitor.cs:16-37`)

- Paused: the game's "Pause" (`STRINGS.UI.TOOLTIPS.PAUSEBUTTON`), interrupt. (`:39-42`)
- Unpaused: "unpaused, {speed}" (`GAME_STATE.UNPAUSED`), speed from the game's SLOW, MEDIUM, FAST strings, interrupt. (`:43-45`, `:244-251`)
- Speed changed while running: the speed name, interrupt. Also the answer to the mod's backtick key, which speaks nothing itself. (`:46-48`, `:72-79`)
- New cycle: "Cycle {n}", interrupt. (`:51-55`; changes.md 1.6.7 "the automatic new-cycle announcement")
- Red alert on: the game's "Red Alert" name; off: "Red Alert off". Yellow alert likewise, only when red did not change. Interrupt. Also the answer to the mod's Ctrl+R, which speaks nothing itself. (`:57-69`, `:93-96`)
- README "Colony status": "The mod also announces automatically without input: pause/unpause (with speed on unpause), speed changes, new cycles, and red/yellow alert transitions."
- Not gated by the load gate. Frozen while a screen is open; on return only the latest state is compared.

### Following (`DupeNavigator.cs`, `BotNavigator.cs`, `ExternalFollowListener.cs`, owner M4)

- While following a duplicant with Ctrl+Backslash: each status item added, its name; each removed, "ended {name}" (`DUPES.FOLLOW.STATUS_ENDED`). Main-category statuses are skipped. Queued. (`Handlers/Tiles/DupeNavigator.cs:166-186`)
- Duplicant chore changed: the task part of the duplicant readout, queued. (`DupeNavigator.cs:212-220`)
- Duplicant puts on or takes off a suit: the suit's name, or "ended {suit}", queued. (`DupeNavigator.cs:188-210`; changes.md 1.5.0 "while following a dupe with the camera you hear when they put one on or take it off")
- Following a bot with Ctrl+Backslash: every status added or removed (no category filter), and chore changes, queued. (`Handlers/Tiles/BotNavigator.cs:161-187`)
- The game's own Follow Cam on any entity: status added and removed (main category skipped for duplicants only), and chore changes as the chore type's name or "idle" (`DUPES.IDLE`), queued. (`Handlers/Tiles/ExternalFollowListener.cs:72-106`; changes.md "Status and chore changes are now announced when using the game's Follow Cam on any entity")
- Follow movement earcon: a direction tone for each tile the followed entity moves, when "Follow movement earcons" is on. Audio, owner A1. (`Audio/FollowMovementEarcon.cs`)

### Auto-Sweeper (`Patches/SweeperActivityPatches.cs`, owner M4; earcon owner A1)

- While an Auto-Sweeper is the open details screen target and "Auto-Sweeper activity readout" is on: each completed pickup, "Picked up {item, amount}, from {source}" (`DETAILS.SWEEPER_PICKED_UP`); each completed delivery, "Dropped {item, amount}, to {building, coordinates}" (`DETAILS.SWEEPER_DROPPED`). Queued. Load-gated. (`SweeperActivityPatches.cs:28-111`; changes.md 1.7.0)
- When the Auto-Sweeper under the tile cursor picks something up and "Sweeper pickup earcons" is on: the "auto-sweeper" earcon at its volume. Load-gated. (`Audio/SweeperPickupEarcon.cs:27-48`; changes.md 1.7.1)

### Map (owner K3)

- Active world changed (any cause): the cell readout at the new cursor position (the pending jump cell, or the printing pod), interrupt. Comes after the world name from E1's world switch event; both interrupt today. (`Handlers/Tiles/TileCursor.cs:91-109`; `TileCursorHandler.cs:326-331`)
- A camera pan started by the game ends: the cell readout where the camera stopped, interrupt. (`TileCursor.cs:250-286`; `TileCursorHandler.cs:340-345`)
- Overlay changed (usually the game's overlay hotkeys): the overlay's name, interrupt, or queued for two frames after the mod asks for it. Skipped while a timelapse screenshot is taken and when the mode did not change. (`TileCursorHandler.cs:293-308`, `:40`)

### Tools, build and sandbox (owners M1 and M2)

- The game switches to the select tool under a tool mode (right-click, the game's cancel, another tool's hotkey): "canceled" (`TOOLS.CANCELED`), the "Tile_Cancel" sound, the mode closes. Interrupt. (`Handlers/Tools/ToolHandler.cs:117`, `:151-157`; `PlaceToolHandler.cs:43-49`; `CopySettingsHandler.cs:44-50`; `MoveToLocationHandler.cs:46-52`; `Handlers/Sandbox/SandboxToolHandler.cs:133-139`)
- Overlay changed under a filtered tool: "filtered" or "filter removed", plus ", selection cleared" when a selection existed. Queued. Not for dig. (`ToolHandler.cs:159-183`)
- Build mode, active tool changed by the game: select tool after a one-per-world building, "placed"; select tool otherwise, "canceled"; back to a build tool, the material summary (queued); prebuild tool, the game's error message from the hover card; any other tool, "canceled" and that tool's mode opens. (`Handlers/Build/BuildToolHandler.cs:230-262`)
- A game tool turning on from outside the mod opens its mode, which announces itself. (`TileCursorHandler.cs:935-969`)
- Sandbox turned on or off (by the game's sandbox hotkey): "sandbox tools on" or "sandbox tools off" (`SANDBOX.TOOLS_ON`, `TOOLS_OFF`), interrupt. (`Patches/SandboxPatches.cs:17-26`)
- The sandbox parameter menu refreshed by the game: the first parameter is re-read, queued. (`SandboxPatches.cs:32-38`; `Handlers/Sandbox/SandboxParamMenuHandler.cs:259-262`)

### Screens (owners S4, S5, S7, K2)

- World generation (S4): every 2 seconds, "{n} percent" (`WORLD_GEN.PERCENT`) once progress has risen 25 points since the last line; "World generation complete" at the end. Interrupt. (`Handlers/Screens/WorldGenHandler.cs:51-72`)
- Videos (S4): "Video playing" (`VIDEO.PLAYING`) on the first frame, then each timed audio description as the video reaches it, then, when the victory loop's close button appears, the first item of the loop screen. All queued. (`Handlers/Screens/VideoScreenHandler.cs:91-136`; changes.md "Audio descriptions for tutorial videos")
- Colony name filled late (S4): the colony name field's "{label}, {name}" once the game fills it, interrupt. (`Handlers/Screens/MinionSelectHandler.cs:785-795`)
- Supply closet item reveal (S7): on the server's answer, the item's rarity, category, name and description, or the game's error text; on no items, the game's message. Interrupt. (`Handlers/Screens/KleiItemDropHandler.cs:166-197`; `Patches/ScreenLifecyclePatches.cs:185-218`; changes.md "Supply Closet item reveals now announce immediately when the server confirms")
- Barter result (S7): "Transaction complete" or "Transaction failed", interrupt. (`Handlers/Screens/Inventory/BarterConfirmationHandler.cs:94-102`; `Patches/ScreenLifecyclePatches.cs:171-178`)
- Cluster map opened by the game for a destination pick (S7): "select destination" instead of the title, then the hex. (`Handlers/Screens/ClusterMap/ClusterMapHandler.cs:105-116`; `Patches/ScreenLifecyclePatches.cs:438-450`)
- Codex article changed by the game (S6): the content tab re-reads its first item, queued. (`Handlers/Screens/Codex/ContentTab.cs:90-97`; `Patches/ScreenLifecyclePatches.cs:382-391`)
- Details screen target changed while open (K2): the new target's name (interrupt), then its first section (queued). (`Handlers/Screens/DetailsScreenHandler.cs:472-488`)
- The game destroys or hides the focused control under any old widget screen: the first item is re-read, queued; on the save list, the item at the same index. Changes: the end state keeps focus by identity instead. (`Handlers/Screens/BaseWidgetHandler.cs:169-193`; `Handlers/Screens/SaveLoadHandler.cs:697-708`)

### The mod itself (owners F1 and X1)

- Mod loaded: "Vision Not Included version {version} loaded" (`SPEECH.MOD_LOADED`) when the game initialises localisation, and again after a module reload. Interrupt. (`Patches/LocalizationPatches.cs:14-15`; `ModuleMain.cs:114`)
- Update available (X1): 3 seconds after the main menu first becomes active, once, "Your mod is out of date. Please run the installer." (`SPEECH.MOD_OUT_OF_DATE`), queued, held while the mod is off. (`Updates/UpdateAnnouncer.cs:12-36`; changes.md 1.8.1 "The mod tells you when an update is out")
- Not events: "Vision Not Included on" and "off" answer Ctrl+Shift+F12 (`ModToggle.cs:31`, `:45`); "Error, {0} failed" (`SPEECH.HANDLER_FAILED`) is the old handler stack's error line and goes with it (`Handlers/HandlerStack.cs:64`, `:100`, `:140`).

## History

- Dropped: there is no event history in the old mod. Changes: the end state adds one: each spoken event goes to a history the player can review, with its map location where it has one ("Speech, events, settings"; ATS's history and per-event settings).

## Mod strings used

- `STRINGS.ONIACCESS.NOTIFICATIONS`: `GROUP_COUNT`, `NUMBERED_ENTRY`, `MENU_TITLE`, `EMPTY`, `DISMISSED`, `CANNOT_DISMISS`, `OPEN_MENU_HELP`, `DISMISS_HELP`, `MESSAGE_DIALOG`, `NEXT_MESSAGE`, `DONT_SHOW_AGAIN`, `PLAY_VIDEO`, `ACHIEVEMENT_EARNED`.
- `GAME_STATE.SAVED`; `DEMOLIOR.DISCOVERED`, `IMPACTED`, `DESTROYED`, `HEALTH`; `MINNOW.REWARDS`, `REWARD_COUNT`, `NEXT_SITE`; `WORLD_SELECTOR.DISCOVERED`; `RESOURCES.DISCOVERED`; `SPEECH.DUPE_TRAPPED`, `DUPE_UNTRAPPED`; `DIAGNOSTICS.OPINION_CRITICAL` to `OPINION_GOOD`.
- Game strings reused: `STRINGS.UI.CONFIRMDIALOG.OK`, `STRINGS.UI.COLONY_DIAGNOSTICS.TRAPPEDDUPLICANTDIAGNOSTIC.STUCK`, `STRINGS.BUILDINGS.PREFABS.MINNOW_IMPERATIVE_POI_A.NAME`.
