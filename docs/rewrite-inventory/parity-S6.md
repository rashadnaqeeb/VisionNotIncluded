# Parity: S6 Trees and knowledge

S6 owns the research screen (`ResearchScreen`), the skills screen (`SkillsScreen`) and the codex, which the game calls the Database (`CodexScreen`). Paths below are under `legacy/OniAccess/` unless they start with `legacy/` or name a game file; game files are in `~/oni-rig/game-source/Assembly-CSharp/`.

The README has a section for the research screen only. Skills and codex behaviour below comes from the code and `changes.md`.

## Shared behaviour of the three screens today

- Each screen is a set of tabs. Tab and Shift+Tab cycle tabs with wrap; a wrap plays `HUD_Click`, a plain move `HUD_Mouseover`; the new tab's name is spoken, then its focused item queued, then "tab X of Y" under the verbosity setting. (Handlers/Screens/TabbedScreenHandler.cs:80, 138)
- On open the handler speaks its display name first, interrupting. (Handlers/BaseScreenHandler.cs:73)
- Help lists the active tab's keys plus Tab and the line review keys. (Handlers/Screens/TabbedScreenHandler.cs:34; changes.md "Help screen now shows keys for the active tab")
- Alt+Up and Alt+Down step through the focused item one line at a time; labels are joined with ". " so each part is its own line. The review identity is the cursor's index path, because these tabs build fresh nodes on every read. (Handlers/NavTreeHandler.cs:283; commit 8d3a267; changes.md 1.6.6 "Fixed Alt+Up and Alt+Down not stepping through breakdowns ... the Research browse tab ... the Skills screen's duplicant morale breakdown")
- Type-ahead is suppressed on the frame a tab opens, so the hotkey that opened the screen does not start a search. (Handlers/Screens/Research/QueueTab.cs:38; Handlers/NavTreeHandler.cs:118; commit b2c53ca)
- Escape on a tab that does not handle it reaches the game, which closes the management screen. (Handlers/Screens/TabbedScreenHandler.cs:134; Handlers/Screens/Research/TreeTab.cs:130)
- All three screens are detected by show patches: `ResearchScreen.Show` (not `OnShow`, which `KModalScreen.OnActivate` calls during prefab init), `SkillsScreen.OnShow`, and `KScreen.OnShow` filtered to `CodexScreen` because the codex overrides neither. (Patches/ScreenLifecyclePatches.cs:314, 321, 373; commit b2c53ca; commit 98c095f)

## Research: opening

- Opens on the Browse tab without announcing the tab name, speaks the first tech of the first bucket queued, then the banked points line queued. (Handlers/Screens/ResearchScreenHandler.cs:39)
- Banked points line: "banked research points: " then "N type" pairs joined by ", ", only types above zero, values rounded to whole numbers; nothing when `Research.UseGlobalPointInventory` is false or the inventory is empty. (Handlers/Screens/Research/ResearchHelper.cs:138)
- Research type names come from `Research.Instance.GetResearchType(id).name`, falling back to the raw id. (Handlers/Screens/Research/ResearchHelper.cs:240)

## Research: Browse tab

- Two levels: buckets Available, Locked, Completed, then techs. Opens at depth 1, inside Available. (Handlers/Screens/Research/BrowseTab.cs:26, 68; commit b2c53ca "Start inside Available bucket")
- Available is incomplete with every prerequisite complete; Locked is incomplete with any prerequisite incomplete; Completed is complete. Each bucket is sorted by tier, then name (ordinal). (Handlers/Screens/Research/ResearchHelper.cs:157, 169)
- A queued or active tech is not marked as such in Browse; only the Queue tab says "active". (Handlers/Screens/Research/ResearchHelper.cs:15)
- Up and Down move within a bucket, Ctrl+Up and Ctrl+Down jump between buckets, Home and End, Right or Enter on a bucket drills, Left goes back. Help shows the standard drill list. (Handlers/NavTreeHandler.cs:63, 127)
- Enter on an incomplete tech: `HUD_Click_Open`, `Research.SetActiveResearch(tech, clearQueue: true)`, "{name} queued". The game then queues every incomplete prerequisite and makes the lowest tier active. (Handlers/Screens/Research/BrowseTab.cs:92; game Research.cs:200, 155)
- Enter on a completed tech: `Negative` sound and "{name}, completed". (Handlers/Screens/Research/BrowseTab.cs:93)
- Changes: the game's own control is the tech entry's `KToggle` (`ResearchEntry.toggle`). Its click handler is swapped by queue state: on a queued tech it cancels (`OnResearchCanceled`, which clears the whole queue), otherwise it selects (`OnResearchClicked`, which also calls `ResearchScreen.CancelResearch()` and completes the queue in instant build mode). Today Enter on a queued tech re-selects it; pressing the toggle would cancel. End state "Screens": research is changed to press the game's controls. (game ResearchEntry.cs:302, 317, 328)
- Space on a tech jumps to the Tree tab on that tech, with `HUD_Mouseover`. Space is not listed in Browse help (the string `RESEARCH.JUMP_TO_TREE_HELP` exists but is unused). (Handlers/Screens/Research/BrowseTab.cs:47; Handlers/Screens/ResearchScreenHandler.cs:57; README "Browse tab")
- Changes: Space for the tree goes with the tree tab; the end state has no Space key in menus. (end state "The interface", "Screens")
- Type-ahead searches techs only, and matches the tech name, every unlocked item's name and every unlocked item's description; the search text is never spoken. (Handlers/Screens/Research/ResearchHelper.cs:214; changes.md "Research screen search now matches TechItem names and descriptions"; commit 661a452)
- Dropped: the README says all three tabs search the full tech database. Today the Queue tab's type-ahead matches only queued tech names and the points row, and the Tree tab has no search. (Handlers/Screens/Research/QueueTab.cs:79; Handlers/Screens/Research/TreeTab.cs:73; README "Tree tab")

## Research: tech label

- Order of parts, joined with ". ": name; state ("available", "locked" or "completed"); for a locked tech, "needs " plus prerequisite names joined by ", ", each completed one as "{name} completed"; progress if any points are banked into the tech, otherwise the cost; "unlocks " plus unlocked item names joined by ", "; the tech description through `TextFilter`. (Handlers/Screens/Research/ResearchHelper.cs:15, 110, 126)
- Cost: "N type" per research type above zero, joined by ", ". The number and name are joined in code, not through a format string. (Handlers/Screens/Research/ResearchHelper.cs:81)
- Progress: "{current} of {cost} {type}" per type, joined by ", ". (Handlers/Screens/Research/ResearchHelper.cs:94; STRINGS.ONIACCESS.RESEARCH.PROGRESS_ENTRY)
- Progress replaces cost only when the tech's own progress inventory has a value above zero. (Handlers/Screens/Research/ResearchHelper.cs:31, 225; commit b2c53ca)
- Unlocks are not filtered by the save's DLC; the game's entry skips items where `Game.IsCorrectDlcActiveForCurrentSave` is false. The rewrite should filter as the game does. (Handlers/Screens/Research/ResearchHelper.cs:126; game ResearchEntry.cs:205)

## Research: Queue tab

- Row 0 is always the banked points line, or "no banked research points". Then the queue in the game's order (sorted by tier by the game). (Handlers/Screens/Research/QueueTab.cs:72, 147)
- Queued tech label, joined with ". ": name; "active" for the first; progress for every type ("0 of 30 ..." included); unlocks; description. (Handlers/Screens/Research/ResearchHelper.cs:56)
- On switching to the tab the cursor is on row 0, and that row is spoken. "no research queued" is spoken only if the cursor falls past the end. (Handlers/Screens/Research/QueueTab.cs:35, 131)
- Enter on a queued tech: `HUD_Click_Open`, `Research.CancelResearch(tech)`, "{name} canceled", plus ", queue cleared" when other techs were queued. The game's cancel clears the whole queue. The cursor is pulled back to the last row if it fell off. (Handlers/Screens/Research/QueueTab.cs:98; game Research.cs:168; commit 8dfe20e; README "Queue tab")
- Enter on row 0 plays the click and re-speaks the row. (Handlers/Screens/Research/QueueTab.cs:100)
- Space on a queued tech jumps to the Tree tab on it. (Handlers/Screens/Research/QueueTab.cs:52)
- Changes: cancelling should press the queued entry's toggle, whose handler is `OnResearchCanceled`. (game ResearchEntry.cs:317)

## Research: Tree tab (today)

- Changes: the whole tab is replaced by a table with tiers as rows and categories as columns, each entry linking to its prerequisites and to what it unlocks (end state "Screens", "Decisions from the owner"). The keys below are today's and do not survive as tree movement. The game gives each tech a `tier` and a `category` (named by `Db.Get().TechTreeTitles`); today's mod uses neither for layout. (game Tech.cs:15, 21)
- Changes: on opening, the cursor goes to the first root tech (no prerequisites), roots sorted by tier then name, with the roots as the sibling set. (Handlers/Screens/Research/TreeTab.cs:50; Handlers/Screens/Research/ResearchHelper.cs:187)
- Changes: Down moves to the first tech this one unlocks (`unlockedTech[0]`), making all of them the sibling set; at a leaf it says "no further techs". (Handlers/Screens/Research/TreeTab.cs:74; Handlers/NavigableGraph.cs:61)
- Changes: Up moves to the first prerequisite (`requiredTech[0]`), making the prerequisites the sibling set, or the roots if it lands on a root; at a root it says "no prerequisites" and sets the roots as siblings. (Handlers/Screens/Research/TreeTab.cs:84; Handlers/NavigableGraph.cs:79; commit b2c53ca)
- Changes: Left and Right cycle the sibling set with wrap (`HUD_Click` on wrap, `HUD_Mouseover` otherwise); silent with no sibling context or one sibling. After a jump from Space there is no sibling context until the first Up or Down. (Handlers/Screens/Research/TreeTab.cs:94, 65; Handlers/NavigableGraph.cs:114)
- Changes: each move speaks the full tech label, with "N of M" among siblings under the verbosity setting. (Handlers/Screens/Research/TreeTab.cs:37)
- Changes: Enter selects as in Browse, with the same completed refusal. Help calls it "Select or cancel research", but it never cancels. (Handlers/Screens/Research/TreeTab.cs:112; STRINGS.ONIACCESS.RESEARCH.QUEUE_CANCEL_HELP)
- README "Tree tab" describes these keys; it is to be rewritten for the table.

## Skills: opening and selected duplicant

- The selected duplicant is the screen's `CurrentlySelectedMinion`, or the first live duplicant. Opens on the Duplicants tab without announcing the tab name. (Handlers/Screens/SkillsScreenHandler.cs:44)
- Selecting a duplicant writes `SkillsScreen.CurrentlySelectedMinion`, which makes the game refresh its skill widgets and boosters. (Handlers/Screens/SkillsScreenHandler.cs:81; game SkillsScreen.cs:252)
- The game stores selections as assignable proxies (`SkillMinionWidget` sets `assignableProxy.Get()`), while `ManagementMenu.OpenSkills` sets a `MinionIdentity`. `SkillsHelper.ResolveDupe` handles both and stored duplicants. (Handlers/Screens/Skills/SkillsHelper.cs:15; game SkillMinionWidget.cs:90; game ManagementMenu.cs:815)

## Skills: Duplicants tab

- Lists live duplicants plus stored ones (from the screen's private `sortableRows`, read by `Traverse`), sorted by name, ordinal. (Handlers/Screens/Skills/DupeTab.cs:104)
- Label: "{name}, {N} points, morale {M} of {E}" for a live duplicant (morale and expectation rounded); "{name}, Stored" for a stored one. (Handlers/Screens/Skills/SkillsHelper.cs:154)
- Moving onto a row selects that duplicant as a side effect of speaking it. (Handlers/Screens/Skills/DupeTab.cs:84; commit 98c095f "Auto-select dupe on cursor move")
- On entering the tab the cursor lands on the selected duplicant if found, else row 0. (Handlers/Screens/Skills/DupeTab.cs:33)
- Enter jumps to the Skills tab with `HUD_Mouseover`, announcing it. (Handlers/Screens/Skills/DupeTab.cs:95; Handlers/Screens/SkillsScreenHandler.cs:67)
- Changes: the game's own selection control is the row's `SkillMinionWidget.OnPointerClick`, which also calls `NotificationHighlightTarget.View()` and plays `HUD_Click`. (game SkillMinionWidget.cs:86)

## Skills: Skills tab

- Top level: Dupe Info, Available, Locked, Mastered, and Boosters. Boosters appears only for a live bionic duplicant with Bionic Booster subscribed (`DlcManager.IsContentSubscribed(DLC3_ID)`). Opens at depth 1 inside Dupe Info. (Handlers/Screens/Skills/SkillsTab.cs:24, 43, 207, 226; Handlers/Screens/Skills/SkillsHelper.cs:441)
- Skills listed are those not deprecated and whose `requiredDuplicantModel` is empty or matches the duplicant's model, sorted by tier, skill group name, skill name. (Handlers/Screens/Skills/SkillsHelper.cs:54)
- The list does not filter by `Game.IsCorrectDlcActiveForCurrentSave(skill)`, which the game's screen does; a skill such as `Mining4` (Spaced Out only) may be listed in a base game save. The rewrite should filter as the game does. (Handlers/Screens/Skills/SkillsHelper.cs:54; game SkillsScreen.cs:891; game Database/Skills.cs:136)
- Buckets: Mastered if `HasMasteredSkill`; Available if `CanMasterSkill(GetSkillMasteryConditions)`; otherwise Locked. A stored duplicant has only Mastered or Locked. (Handlers/Screens/Skills/SkillsHelper.cs:133)
- Type-ahead searches only the skill rows, by skill name; Dupe Info, hat and booster rows are excluded. (Handlers/Screens/Skills/SkillsTab.cs:36, 135)
- Space on a skill jumps to the Tree tab on it. (Handlers/Screens/Skills/SkillsTab.cs:70)
- Changes: Space goes with the tree tab. (end state "Screens")

## Skills: skill label

- Order of parts, joined with ". ": name; skill group name; status; skill description; perk descriptions joined by ", " (perks filtered by the save's DLC); "{N} morale need" when not mastered, not granted and the cost is above zero; "mastered by {N}" counting live duplicants only. (Handlers/Screens/Skills/SkillsHelper.cs:178, 290, 312)
- Status for a live duplicant: "granted" or "mastered" (granted means `HasBeenGrantedSkill`); "available", followed by "morale deficit" if the `StressWarning` condition is set and "interested" if `SkillAptitude` is set; otherwise the lock reason. (Handlers/Screens/Skills/SkillsHelper.cs:216)
- Lock reason, first match wins: `UnableToLearn` gives "blocked by {trait}" with the trait from `Traits.IsChoreGroupDisabled` on the skill group's chore group, or "cannot learn"; `MissingPreviousSkill` gives "needs " plus the unmastered prerequisites; `NeedsSkillPoints` gives "no skill points"; else "locked". (Handlers/Screens/Skills/SkillsHelper.cs:249, 269, 279)
- Status for a stored duplicant: "mastered" or "locked". (Handlers/Screens/Skills/SkillsHelper.cs:240)

## Skills: learning

- Enter on a skill row (Skills or Tree tab): no resume gives `Negative` and "cannot learn"; already mastered gives `Negative` and "{name}, mastered"; not learnable gives `Negative` and "{name}, {lock reason}"; otherwise `MinionResume.MasterSkill`, `SkillsScreen.RefreshAll`, `HUD_Click_Open`, "{name} learned". (Handlers/Screens/Skills/SkillsHelper.cs:624)
- Changes: the game's control is `SkillWidget.OnPointerClick` (left button), an `IPointerClickHandler`, not a `KButton`. It also handles instant build mode by mastering every prerequisite. (game SkillWidget.cs:414)

## Skills: Dupe Info rows

- Rows for a live duplicant, in order: "{name}, {N} points"; "interests: " plus skill groups with aptitude above zero, or "no interests"; morale breakdown; morale expectation breakdown; "{X} of {Y} experience to next point"; "hat: {name}" or "hat: no hat". (Handlers/Screens/Skills/SkillsHelper.cs:326)
- A stored duplicant has one row: "{name}, stored". (Handlers/Screens/Skills/SkillsHelper.cs:330)
- Breakdowns: the game's header (`STRINGS.UI.SKILLS_SCREEN.MORALE` or `MORALE_EXPECTATION`) and total, then each non-zero modifier as "{description} {sign}{value}", joined with ". " so line review steps one modifier at a time. (Handlers/Screens/Skills/SkillsHelper.cs:384; commit 8d3a267)
- XP: `TotalExperienceGained` minus the previous bar over the next bar minus the previous bar, from `MinionResume.CalculatePreviousExperienceBar` and `CalculateNextExperienceBar`. (Handlers/Screens/Skills/SkillsHelper.cs:355)
- Hat name: `TargetHat` if set (a change is pending), else `CurrentHat`, named by the first skill whose `hat` matches, else the raw hat id. (Handlers/Screens/Skills/SkillsHelper.cs:407; commit 4daeda2)
- The "hat:" prefix keeps the row from being mistaken for a skill. (commit 3c93432)

## Skills: hats

- Enter or Right on the hat row opens the hat list: "None" first, then `MinionResume.GetAllHats()` by source name. (Handlers/Screens/Skills/SkillsTab.cs:145, 163; Handlers/Screens/Skills/SkillsHelper.cs:419)
- None: `SetHats(CurrentHat, null)` and `ApplyTargetHat()` at once, "None selected". (Handlers/Screens/Skills/SkillsTab.cs:246)
- A hat: `SetHats(CurrentHat, hat)`, a new `PutOnHatChore` only if the duplicant owns the hat, "{hat} queued" in both cases. Then `RefreshAll` and `HUD_Click_Open`. (Handlers/Screens/Skills/SkillsTab.cs:250)
- This mirrors the game's `OnHatDropEntryClick`. Changes: the game's control is the hat `DropDown`, so the rewrite picks its entry. The game's dropdown is disabled for stored duplicants. (game SkillsScreen.cs:530, 558)

## Skills: boosters (bionic duplicants)

- First row: "{assigned} of {unlocked} booster slots used" from `BionicUpgradesMonitor.Instance.AssignedSlotCount` and `UnlockedSlotCount`. (Handlers/Screens/Skills/SkillsHelper.cs:453)
- Then one row per booster type (every prefab with `BionicUpgradeComponent`, plus any assigned): "{name}. {N} assigned. {N} available. {description}". Assigned counts slots by the assigned component's prefab id; available counts unassigned pickupables of that tag in the duplicant's world; the description is `BionicUpgradeComponentConfig.UpgradesData[tag].stateMachineDescription`. (Handlers/Screens/Skills/SkillsHelper.cs:465, 608; commit 32625d6)
- Enter on any booster row speaks "use plus to assign, minus to unassign". (Handlers/Screens/Skills/SkillsTab.cs:184)
- Plus (Equals or keypad Plus) assigns one: refused with `Negative` and "no boosters available" when none is free, or "no empty slots" when no slot is unlocked, unassigned and uninstalled (mid-ejection slots excluded); otherwise `BionicUpgradeComponent.Assign`, `RefreshAll`, `HUD_Click_Open`, "booster assigned". (Handlers/Screens/Skills/SkillsTab.cs:79, 295; Handlers/Screens/Skills/SkillsHelper.cs:523)
- Minus (Minus or keypad Minus) unassigns one: "none assigned" when none; otherwise the last slot holding that type that is installed and matches its installed upgrade, else the last slot holding that type; `Unassign`, `RefreshAll`, "booster unassigned". This matches the game's `DecrementBoosterAssignment` order. (Handlers/Screens/Skills/SkillsTab.cs:327; Handlers/Screens/Skills/SkillsHelper.cs:559; commit 70779e4)
- The game's own decrement button does nothing: `DecrementBoosterAssignment` tests `if (sMI == null)`, the inverse of what it means. The mod's unassign cannot press that button. (game SkillsScreen.cs:702)
- The game's increment button (`AssignmentIncrementButton`) assigns without checking for a free slot; the game's row `MultiToggle` only increments when a booster is free and a slot is unused. (game SkillsScreen.cs:692, 861)
- Changes: Plus and Minus go. The end state leaves out Plus and Minus (end state "The interface"); the boosters need another way to press increment and decrement. See contradictions.

## Skills: Tree tab (today)

- Changes: replaced by the tier table with links to prerequisites (end state "Screens"). The game lays out skill groups as rows and tiers as columns. (game SkillsScreen.cs:877)
- Changes: the tab is rebuilt for the selected duplicant's model; it opens on the first root skill for that model, roots sorted by group name then skill name. (Handlers/Screens/Skills/TreeTab.cs:49, 141; Handlers/Screens/Skills/SkillsHelper.cs:73)
- Changes: Down to the first skill that lists this one in `priorSkills` ("no further skills" at a leaf); Up to the first prior skill ("no prerequisites" at a root); Left and Right cycle siblings with wrap sounds; each move speaks the skill label with "N of M" under verbosity. (Handlers/Screens/Skills/TreeTab.cs:79)
- Changes: if the selected duplicant's model changed since the graph was built, the next arrow rebuilds it and resets to the first root. (Handlers/Screens/Skills/TreeTab.cs:150)
- Changes: a jump from Space sets the siblings to the children of the skill's first parent, or the roots. (Handlers/Screens/Skills/TreeTab.cs:61; commit 98c095f)
- Changes: Enter learns the skill as above. (Handlers/Screens/Skills/TreeTab.cs:124)
- The tab's name reuses `RESEARCH.TREE_TAB` and its root line `RESEARCH.ROOT_NODE`. (Handlers/Screens/Skills/TreeTab.cs:24, 100)

## Codex: opening and tabs

- Screen name is the game's `STRINGS.UI.CODEX.TITLE`. On open the game's search field is deactivated so it does not steal typed characters, then the Categories tab opens without announcing its name and speaks its first item queued. (Handlers/Screens/Codex/CodexScreenHandler.cs:26, 38; commit 2358814)
- Two tabs: Categories and Content. From Categories, Tab and Shift+Tab cycle. From Content, Tab, Shift+Tab and Escape all return to Categories with the cursor on the article being read. (Handlers/Screens/Codex/CodexScreenHandler.cs:58, 68, 98; commit ae787b2)
- Escape on Content first clears an active type-ahead, then returns. (Handlers/Screens/Codex/CodexScreenHandler.cs:69; commit 383171f)
- Every `CodexScreen.ChangeArticle` call is followed: on Content it rebuilds and speaks the new article; on Categories it switches to Content. This catches links from elsewhere (`ManagementMenu.OpenCodexToEntry`, from message dialogs and the details screen's codex button) and the game's refresh on an unlock. (Patches/ScreenLifecyclePatches.cs:383; Handlers/Screens/Codex/CodexScreenHandler.cs:115; commit cd54cc3; game CodexScreen.cs:312)

## Codex: Categories tab

- Top level combines `HOME`'s `CategoryEntry` children with categories found from entries' `category` strings (lore: My Log, E-mails, Journals, Research Notes, Notices, Investigations). A category id that is itself a `CategoryEntry` is nested and not promoted. A category with no entry gets a stand-in named from `STRINGS.UI.CODEX.CATEGORYNAMES.<ID>`. (Handlers/Screens/Codex/CodexHelper.cs:27, 184; commits 8f1f790, 55e02c8; changes.md "Database: lore categories")
- Top-level order: Root, LESSONS, CREATURES::GeneralInfo, MYLOG, INVESTIGATIONS, EMAILS, JOURNALS, RESEARCHNOTES, NOTICES, CREATURES, PLANTS, then the rest by `sortString` or name. (Handlers/Screens/Codex/CodexHelper.cs:14, 80)
- An entry is shown when not disabled, right for the save's DLC, and with at least one content container that has no lock or an unlocked lock. This replicates `CodexScreen.HasUnlockedCategoryEntries`. (Handlers/Screens/Codex/CodexHelper.cs:155)
- Levels: category, entry or sub-category, entry, sub-entry. Enter on a category drills; Enter on an entry opens its article (`HUD_Click_Open`, `ChangeArticle`, switch to Content); Right on an entry drills into its sub-entries (critter morphs and the like); Left goes back. (Handlers/Screens/Codex/CategoriesTab.cs:98, 117, 133, 138; changes.md "critter morphs and other sub-entries are now navigable via Right arrow")
- Sub-entries are offered only when an entry has two or more and is not a category; hidden when disabled, wrong DLC or locked. (Handlers/Screens/Codex/CodexHelper.cs:239, 252)
- Enter on a sub-entry opens the parent article with the content cursor on that sub-entry's first container. (Handlers/Screens/Codex/CategoriesTab.cs:146; Handlers/Screens/Codex/ContentTab.cs:264)
- Type-ahead searches every entry, every sub-entry and the top categories, from any level, with articles ranked above categories. The search list is rebuilt once per keystroke, never kept between passes, because the codex can gain entries live. (Handlers/Screens/Codex/CategoriesTab.cs:29, 159, 179; commits 4964908, 132ff9e, 2d58987; changes.md "Encyclopedia type-ahead now includes top-level categories")
- A search result lands on the matched sub-entry, not the entry's first. (Handlers/Screens/Codex/CategoriesTab.cs:218; commit b15cbcd; changes.md "Fix Codex Categories type-ahead landing on the first section")
- Moving to a search result does not clear the search, so further letters refine it. (commit 2169a46; changes.md "Fixed type-ahead in the codex categories tab forgetting previous letters")

## Codex: Content tab, list and keys

- The article is read from `CodexCache.entries[activeEntryID]`, its containers in order, as a flat list. Up and Down, Home and End, Ctrl+Up and Ctrl+Down jump between headings with wrap (`HUD_Click` on wrap). (Handlers/Screens/Codex/ContentTab.cs:127, 287)
- With no article: "no article selected". (Handlers/Screens/Codex/ContentTab.cs:111)
- After any article change the cursor goes to the top and the first item is spoken queued. (Handlers/Screens/Codex/ContentTab.cs:90)
- Enter on an item with one link follows it (`HUD_Click_Open`, `ChangeArticle`); with several, opens a link menu named "{N} links" whose Enter follows and whose Escape closes with the tooltip-closed line; on a video, plays it through `VideoScreen.PlayVideo` and its overlay text. (Handlers/Screens/Codex/ContentTab.cs:171, 194; Handlers/Screens/Codex/LinkMenuHandler.cs)
- A link to a sub-entry lands on that sub-entry's section. (Handlers/Screens/Codex/ContentTab.cs:202)
- Alt+Left or Backspace goes back in the codex history, Alt+Right forward; "nothing to go back to" and "nothing to go forward to" at the ends. Backspace goes to an active type-ahead first. (Handlers/Screens/Codex/ContentTab.cs:217, 235; commits d26909c, 83d4388, c115a97; changes.md "Fix Alt+Left/Right not navigating history")
- Changes: history today calls the private `HistoryStepBack` and `HistoryStepForward` through `Traverse`. The game has `backButtonButton` and `fwdButtonButton` KButtons with click sounds gated on the same ends. (Handlers/Screens/Codex/ContentTab.cs:239; game CodexScreen.cs:308)
- Changes: Alt+Left and Alt+Right are not in the end state's menu key list; decide whether history keeps them. (end state "Menus")
- Changes: the game's video widget has its own `KButton` (`VideoWidget.button`); today the mod plays the clip itself. (game VideoWidget.cs:33)

## Codex: Content tab, what each widget says

- Locked containers collapse to one "locked content" line per lock id run. Containers for another DLC are skipped. (Handlers/Screens/Codex/ContentTab.cs:303)
- Title, Subtitle and `CodexCollapsibleHeader` are headings for Ctrl+Up and Down. (Handlers/Screens/Codex/WidgetTextExtractor.cs:143)
- Multi-line text is split into one item per line; deeper bullets (eight spaces) are merged onto their parent line ("Atmosphere: Carbon Dioxide, Oxygen"); lines that are only markup are dropped; empty widgets are skipped. (Handlers/Screens/Codex/WidgetTextExtractor.cs:47, 83; commits a48e7f8, 98fcda8, cfedf3d; changes.md "Codex articles split multi-line text blocks", "collapse sub-bullets")
- Text with tooltip: text and tooltip through `WidgetOps.AppendTooltip`. Label widgets: their label. (Handlers/Screens/Codex/WidgetTextExtractor.cs:110)
- An indented label with icon is merged with the following body text: "Meat, 4800 kcal". (Handlers/Screens/Codex/ContentTab.cs:352)
- Complex recipe: title (fabricator if the panel uses it, else first result), "requires" ingredients as "name, amount" joined by "; ", "produces" results the same way, then "made in {fabricator}, " unless on the fabricator's own article or titled by it, then "time: {duration}". Simple recipe: result, then ingredients. (Handlers/Screens/Codex/WidgetTextExtractor.cs:230, 279; commits ae787b2, 72215e5)
- Conversion panel: title unless it repeats the first input or converter name, inputs (per cycle when continuous, custom formatting when given, invalid tags skipped), "produces" outputs, then the converter name unless it is this article or a sub-entry of it. (Handlers/Screens/Codex/WidgetTextExtractor.cs:320, 378)
- Temperature transition: element, transition temperature, "produces" result and secondary ore; sublimation and off-gassing name their product. (Handlers/Screens/Codex/WidgetTextExtractor.cs:412)
- Configurable consumer recipe: name, description, ingredients. Element category list: its header as a heading, then every prefab with the category tag. (Handlers/Screens/Codex/WidgetTextExtractor.cs:471, 504)
- Video: "Video" then the overlay texts. Content-locked indicator: "locked content". Images, dividers, spacers and the critter lifecycle widget are silent. (Handlers/Screens/Codex/WidgetTextExtractor.cs:131)
- The sub-entries container (one subtitle plus body lines that only link to this article's own sub-entries) becomes one heading item "entries: Sweetle, Grubgrub" that follows those links. A container that links elsewhere is read normally. (Handlers/Screens/Codex/ContentTab.cs:451; commit f6daad3)
- Reference links atop the Plants and Creatures pages (`CodexPreTitleLinks`) are one followable item each; a missing target is logged and skipped. (Handlers/Screens/Codex/ContentTab.cs:403; commit f18df78)
- Building articles with element converters get one grouped line per converter after the Effects subtitle: "takes {input}, {rate per second}" then "produces {output}, {rate}, {temperature}" where temperature is "building temperature", "minimum {T}" or "input temperature". A converter with no inputs folds into the previous group. A byproduct (the Gleaner's Caviar) is spoken with its input's group. The game rows these replace are skipped by exact text: the "Inputs:" heading, each converter's descriptors, the per-converter "input names:" headers and the byproduct descriptors. Per-cycle conversion panels are kept. (Handlers/Screens/Codex/WidgetTextExtractor.cs:540, 675, 715; Handlers/Screens/Codex/ContentTab.cs:299, 387; commits 10cc66b, 7fa7f87, ec5b227, 31ba723; changes.md "Codex effects for multi-converter buildings")
- Links come from body text markup, a large-icon label's `linkID`, and recipe and conversion panels, filtered to ids that are entries or sub-entries (`FindSubEntry` is case-insensitive). (Handlers/Screens/Codex/WidgetTextExtractor.cs:155)
- Recipe and conversion links are built with `CodexCache.FormatLinkID(tag.ProperName())`; the game's own panel buttons use `UI.ExtractLinkID(ProperName())`. Whether any of these links survive the filter today is unverified (see probes). (Handlers/Screens/Codex/WidgetTextExtractor.cs:728; game CodexRecipePanel.cs:117)
- Game text placeholders such as `{Hotkey/X}` are resolved by `TextFilter`, added for the codex. (Speech/TextFilter.cs:134; commit ae787b2)

## Strings shared with other areas

- `SKILLS.DUPES_TAB` is also the schedule screen's tab name, and `SKILLS.ASSIGNED` is used by the assignment group handler. (Handlers/Screens/Schedule/DupesTab.cs:18; Handlers/Screens/AssignmentGroupControllerHandler.cs:180)
- `CODEX.LINK_MENU` and `CODEX.FOLLOW_LINK_HELP` are used by message dialogs. (Handlers/Notifications/MessageDialogFrameHandler.cs:185)
- S6 reads `TABLE.STORED`, `STATES.NONE`, `TOOLTIP.CLOSED`, `HANDLERS.VIDEO` and the `HELP` strings from other areas.
