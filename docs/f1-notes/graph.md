# Graph layer notes (`OniAccess/UI/Graph`)

Written by the helper that ported the layer for F1. Sources: WOTR `src/UI/Graph`, ATS `src/UI/Graph`, and both mods' tests.

## What is here

Source files, namespace `OniAccess.UI.Graph`, base class library only (no Unity, game or host type, no `using` but `System`):

- `ControlId.cs`: a control's identity.
- `GraphTypes.cs`: the vocabulary (directions, announcement parts and kinds, control type, the node vtable, node, render, state, the adjust step sizes).
- `GraphBuilder.cs`: how a screen declares a render.
- `KeyGraph.cs`: the navigation engine and focus recovery.
- `KeyGraph.Submenus.cs`: groups as submenus (from ATS).
- `KeyGraph.Search.cs`: what type-ahead searches, and landing on a result (new).
- `GraphAnnouncer.cs`: what a focus change says.
- `LiveWatch.cs`: a value that changes under the focus (from ATS).
- `GraphErrors.cs`: the error channel (from ATS).

Tests are in `OniAccess.Tests/Graph`: 142 cases. 91 came over from WOTR's and ATS's suites, 51 are new.

## How the port was done

WOTR's five files and ATS's copies of them at ATS commit 16b3e461 are identical apart from the namespace line. I checked this with `diff` for each file. So every difference between WOTR today and ATS today in these files is one of the ATS commits listed below, and I read each commit's diff before deciding on it. WOTR's `src/UI/Graph` has not changed since the copy.

The result is WOTR's text with the commits marked "applied" below. The files were then reformatted to this repository's style (tabs, brace on the same line) with `dotnet format whitespace` and the repository's `.editorconfig`.

## Decisions that other layers will meet

- The details slot keeps WOTR's name: `NodeVtable.OnTooltip` and `KeyGraph.Tooltip()`. ATS renamed them `OnDetails` and `Details()`. The rule was that WOTR's name wins. The navigator binds no key to it.
- `NodeVtable.OnAdjust` changed type, from `Action<int, bool>` to `Action<int, AdjustStep>`. See "Four step sizes" below. `KeyGraph.TryAdjust` takes `(int sign, AdjustStep step)`.
- WOTR's slots that ATS cut are kept, because WOTR is the base and ATS cut them only because nothing in ATS used them: `OnDrag` and `Drag()`, `OnDelete` and `Delete()`, `LandHere`, `HoverSound`, `SpeaksOwnPosition`, `GraphBuilder.AddLabel`. `OnDelete` has a clear use here (the old code used the Delete key in the notification menu and the tool handler). `OnDrag` has no known use in this game: F1 can delete it and `Drag()` once the navigator is settled.
- `GraphErrors` throws when no hook is installed. In ATS a report with no hook was dropped. The module must set `GraphErrors.OnError` before the first graph is built. Tests that provoke a fault set the hook themselves.
- `KeyGraph.StopLanding(render, state, stopKey)` and `KeyGraph.SlideToColumn` are public, where WOTR has them internal. The test project cannot see the module's internals (the module's assembly name changes per build, so there is no friend assembly). `KeyGraph.LevelOf` is public because the search needs the same notion of depth outside.
- The plain delegate type is written `System.Action` in `GraphTypes.cs`, because the game's global enum `Action` wins over `using System`.
- ATS's `NodeVtable.Look` (its F2 key) is not here.

## What the module must install

All are static hooks on the layer. Statics die with the module generation, so nothing needs undoing on dispose.

- `GraphErrors.OnError`: required. Map it to `Log.Error` (see the list of sites below).
- `GraphAnnouncer.PositionText`: the "n of m" wording. Null means no positions are spoken.
- `GraphAnnouncer.ExpandedStateText`: the expanded and collapsed words for a group in a tree.
- `GraphAnnouncer.SubmenuText`: set it while groups are submenus and not a tree. It is the role word of a line that leads into a submenu, and it also switches the announcer to submenu wording.
- `GraphAnnouncer.PartFilter`: the player's settings for which kinds of part are spoken (role words, positions).
- `GraphAnnouncer.SpokenForm`: a text with the game's markup removed, from the speech layer's filter. It is used only to compare two texts (is this tooltip already said by the line), never to change what is spoken. Null means texts are compared as they are.
- `GraphBuilder.UnnamedListRole`: the word "list", said on Tab into a stop of several lines that no heading names.
- Per graph: `KeyGraph.RenderAll` (builds the same screen with `GraphBuilder.OpenAll = true`) and `KeyGraph.Wraps` (the player's wrap setting; null means lists go round).

## Four step sizes

- `enum AdjustStep { Small, Medium, Large, Huge }`, smallest to largest. The navigator maps no modifier, Shift, Ctrl and Ctrl+Shift onto them in that order, as `InputUtil.GetStepLevel` did in the old code.
- A node's handler is `OnAdjust = (sign, step) => ...`, where sign is -1 or +1.
- A node with one step size writes `OnAdjust = Adjust.OneSize(sign => ...)`.
- A node with a fine and a coarse step writes `OnAdjust = Adjust.TwoSizes((sign, large) => ...)`. Only `Small` is fine. WOTR's and ATS's node factories, which are written `(sign, large) => ...`, need this wrapper and nothing else.
- From ATS commit 6ee499b2: `KeyGraph.ArrowsAdjust(node)` is true for any node with `OnAdjust`. Left and Right adjust such a node before any navigation, so it must not be a table cell. There is nothing for Plus and Minus in this layer.

## Type-ahead: what to call

ATS already searched closed groups in two ways, and both are ported: `GraphBuilder.ForSearch` with `NodeVtable.SearchInside` (a build that opens only the marked groups), and `KeyGraph.EveryLevel(stopKey)` over the all-open render (every node of a stop, the top level first). Neither knows the old `SearchScope`, so there is one new call on top of the same all-open render.

To get the candidates, on each typed letter:

- `graph.SearchCandidates(SearchScope scope, int fixedDepth = -1, GraphRender from = null)` returns a `List<SearchCandidate>` for the focused stop, in declaration order, which is tree order.
- `SearchScope.Leaves`: every node with nothing under it, at any depth. A group with lines is left out. A group with no lines counts as a leaf.
- `SearchScope.CurrentLevel`: the nodes as deep as the focused node, in every group.
- `SearchScope.Roots`: the top level of the stop.
- `fixedDepth` of 0 or more: the nodes exactly that deep. The scope is then ignored. This is the old `SearchFixedDepth`.
- It reads `RenderAll`, so nothing is opened by looking. With `RenderAll` unset it reads the current render and finds only what is open.
- `from` lets the caller search another render, for example a `ForSearch` build.
- It leaves out nodes marked `ExcludeFromSearch`, and gives one candidate per table row (the first cell).
- Each `SearchCandidate` has `Node`, `Depth` (how many groups it is inside), `Groups` (those group nodes, outermost first), `GroupLabels()` (their labels, read live) and `Root` (the outermost group, which is what the old `SearchGroup` returned, for keeping results of one top-level group together).
- The text to match is the navigator's business: `node.Vtable.SearchText`, or `GraphAnnouncer.FirstPartText(node)` when that is null.
- The old `SearchFilter` predicate is a filter over the returned list.

To land on a result that may sit in a closed group or submenu:

- With groups as submenus: `graph.FocusInSubmenu(candidate.Node, column)`. It opens the submenus the node is in and closes every other group of the stop.
- With groups as a tree: `graph.FocusInTree(candidate.Node, column, searchOpened)`. It opens the closed groups around the node and closes nothing the player opened. `searchOpened` is a list the navigator keeps for the length of one search: the call closes the groups in it that the new result is not inside, and adds the ones it opened now. So stepping through results leaves only the last result's groups open. Pass null to keep everything open.
- `column` is the table column focus was on when the search began, or -1.
- Both return false when the node is not there after all. Both work for a group whose state the screen owns, through the group's `OnExpand` and `OnCollapse`.
- After either call the navigator speaks `GraphAnnouncer.Compose(from, graph.CurrentNode)`. ATS passes the group the result is in as `from`, so the group that opened is not announced.

One limit: a group that the game fills in only when it opens (declared with `expanded:` and `OnExpand`, with no lines while closed) has no lines in the all-open render, so its lines are not found until it has been opened. It is found itself, as a leaf.

Not built: the old `CrossingScope.WithinGrandparent`, which kept Up, Down and search inside the current section on the details screen. With each details tab as its own Tab stop it may no longer be needed. If it is, it belongs in `KeyGraph.Submenus.cs` (`Cross`) and in `SearchCandidates`.

## No silent failures: each site

The layer cannot log, so every contained fault goes through `GraphErrors` to the module's hook. All of them are errors by the rule in `CLAUDE.md`, and there is no warning site in this layer. The hook should be `Log.Error`.

- `GraphAnnouncer.PartText`: an announcement part's text closure throws. Error: the player loses part of what a control says. From ATS, which reported it and carried on.
- `GraphAnnouncer.EffectiveAnnouncements`: a control type's common parts throw. Error: every control of that type loses its role word. From ATS, same.
- `GraphBuilder.Unique`: two controls declared with one id. The second is numbered so the screen still reads. Error: focus falls back to declaration order for those two, so it can land on the wrong one when the list changes. From ATS, same. WOTR threw here.
- `KeyGraph.SelectedNodeInStop`, the `LandHere` hint throws. Error: Tab lands somewhere other than declared. WOTR had an empty catch here.
- `KeyGraph.SelectedNodeInStop`, a selected part throws. Error, through `PartText`. WOTR had an empty catch here.
- `LiveWatch.Poll` and `LiveWatch.Whole`, a live part throws. Error, through `PartText`: a change under the focus would go unspoken. ATS had two empty catches here.
- `GraphErrors.Report`, the hook itself throws. ATS swallowed it. There is no catch now: it propagates.
- `GraphErrors.Brief`, reading `Exception.TargetSite`. ATS swallowed a throw. There is no catch now.
- `GraphErrors`, more than 256 distinct faults. ATS dropped every further one. Now the memory of what was reported starts over, so nothing is dropped.
- `GraphErrors`, no hook installed. ATS dropped the report. Now it throws `InvalidOperationException`, with the original exception inside.

Both kinds of report are passed on once per distinct fault (the same message, or the same place with the same exception type, message and throwing method). A duplicate id is declared again on every render, so without this the hook would be called every frame.

`GraphBuilder.Salvage()` is ported and has no catch of its own. It finishes a build whose declaration threw partway. Whether a throwing `Screen.Build` is salvaged at all is the navigator's decision, and by the rule it is an error either way.

Not a failure but worth knowing: `GraphBuilder.Connect` drops an edge whose target was not declared, by design, so a screen can wire to a node it only sometimes declares.

## ATS commits per file

Every ATS commit that touched the file after the copy (`git log --follow`), oldest first.

`ControlId.cs`
- 1dc0b694 (review findings: `WithOrdinal` and the ordinal key): applied.
- ce600e30 (rules audit: comments): applied.

`GraphAnnouncer.cs`
- 1dc0b694 (`PartText`, a throwing part or control type is contained): applied.
- 06cf8cc6 (`LeafText(node, withoutKind)`): applied.
- 20d9678c (ordinal `StartsWith`): applied.
- ce600e30 (comments, and the `SpeaksOwnPosition` check removed): comments applied. The removal is specific to ATS, where nothing set the flag. WOTR's flag is kept.
- f6596c33 (hint parts, spoken last on entering a level): applied.
- be5b5924 (a tooltip that repeats the line is dropped): applied.
- f8cb3120 (a hint the control has just said is not repeated): applied, and it now uses the same comparison as the tooltip rule.
- 1ec30d57 (compare as spoken, without markup): applied through the `SpokenForm` delegate. ATS called its own `TextUtil`, which this layer may not reference.
- bc63df50 (Tab onto a line in an open group reads the line alone): applied.
- 1033e7bb (submenu wording, `SubmenuText`): applied.
- 782f60b6 (a position part always sorts last): applied.
- 013368f7 (`GraphErrors.Report(what, exception)`): applied.

`GraphBuilder.cs`
- 80a154dc (a context's label and role are typed parts, so the role setting governs them): applied.
- 1dc0b694 (duplicate ids are numbered, a group expands by its numbered id, comments): applied.
- 20d9678c (an empty row declares nothing, `Salvage`): applied. The doc comment of `Build` had ended up on `Salvage` in ATS: put back.
- ce600e30 (comments, `AddLabel` removed): comments applied. The removal is specific to ATS. Kept.
- 0b5956c8 (a heading is the region of the nodes under it, for Ctrl+Up and Ctrl+Down): applied.
- ef82c259 (`ForSearch`): applied.
- 8c5a50b5 (`Open(id)`): applied.
- f6596c33 (`PushContext(hint:)`): applied.
- 1033e7bb (`OpenAll`): applied.
- e46e8493 (`UnnamedListRole`, an unnamed stop of several lines says "list"): applied.

`GraphTypes.cs`
- 80a154dc (`DefaultEnabled` added, `OnTooltip` renamed `OnDetails`, `OnDrag` and `OnDelete` removed, `OnAdjust` comment): `DefaultEnabled` not needed, since d19c8a4a removed it again. The rename is not applied: WOTR's name wins. The two removals are specific to ATS. The comment is superseded by 6ee499b2.
- 1dc0b694 (a comment): applied.
- 6ee499b2 (Left and Right adjust, with priority over navigation): applied, extended to four sizes.
- 635f1e45 (`SecondaryRepeats`): applied. It is data on the secondary slot, inert while no key is bound.
- d062d93b (`SecondaryText`): applied, same.
- 687fbb81 (`GraphState.LastStopKey`): applied.
- ce600e30 (comments, `LandHere`, `HoverSound` and `SpeaksOwnPosition` removed): comments applied. The removals are specific to ATS. Kept.
- d19c8a4a (removes `DefaultEnabled`): not needed, it was never added here.
- ef82c259 (`SearchInside`): applied.
- f6596c33 (the hint kind): applied.
- e64e1d69 (`Look`, for the F2 key): specific to ATS.
- 6dc11bec (`GraphState.Forget`): applied.
- d39da64c (a comment naming a key): not needed, no key is named here.
- 782f60b6 (`NodeVtable.Cell`, for GraphSheet): applied.

`KeyGraph.cs`
- 80a154dc (`Tooltip()` renamed `Details()`, `Delete()` and `Drag()` removed, `ArrowsAdjust` added): the rename is not applied, the removals are specific to ATS, and `ArrowsAdjust` is applied in its later form.
- 1dc0b694 (a comment): applied.
- 6ee499b2 (`ArrowsAdjust` is true wherever a node adjusts): applied.
- 3b9b7fe8 (nodes sharing one reference keep their own focus): applied.
- 635f1e45 (`ToggleExpanded`, Enter on a group): applied.
- 9e48228b (a group may open onto a labelled block): applied.
- 687fbb81 (a vanished line lands on the next line of its own stop): applied.
- 928bd3da (when a stop's last line goes, focus lands on what the stop shows instead): applied.
- 20d9678c (a first seat keeps what its stop remembers): applied.
- ce600e30 (comments, the `LandHere` branch removed): comments applied. The removal is specific to ATS. Kept, and its empty catch now reports.
- 1033e7bb (the class becomes partial): applied.
- e3948285 (`Wrap`, `MoveResult.Wrapped`, regions go round): applied. The old code here also goes round, with a click.
- fb2dc993 (`Wraps`, the player's setting): applied.

`KeyGraph.Submenus.cs` (ATS only)
- 1033e7bb, e3948285, fb2dc993: all applied. My changes: `Reveal` can record the groups it opens, and `LevelOf` is public.

`LiveWatch.cs` (ATS only)
- f992366f, d0a53ca8, a943f653: all applied. My change: the two empty catches read through `GraphAnnouncer.PartText`.

`GraphErrors.cs` (ATS only)
- 1dc0b694, 013368f7: applied, with the changes listed under "No silent failures".

Tests
- ATS's `GraphFailureTests` held one test of `TypeAheadSearch` (`NoMatchKeepsTheSearchUntilItIsCleared`). It belongs to the type-ahead's owner and is not in this folder.
- The test shim was enough. Where a test compares an array with a list, the call names the type: `Assert.Equal<IEnumerable<string>>(...)`.
- `test.sh` is not marked executable in git. I ran it as `bash ./test.sh`.

## For the framework guide: the public surface

### Identity

- `ControlId.Referenced(gameObject, key)`: the usual one. The reference is the game object the control stands for, and the key is any value with equality (a string, a tuple).
- `ControlId.ForObject(gameObject)`: the object is the key too.
- `ControlId.Structural(key)`: no game object behind it.
- Equality and hashing use the key alone. The reference is used when focus is recovered.
- Focus recovery on each render, in this order: the same key and the same object. Then the same object under another key (it moved). Then the same key with a new object (it was rebuilt). Then, when the control is gone, the nearest survivor of its landing group (a table's rows), then of its Tab stop (next first, then previous), then the first node of that stop, then the nearest earlier survivor anywhere. Where the landing is a table row, the column focus was on is kept.
- Two controls declared with one id are numbered in declaration order and reported as an error.

### Declaring a screen

A screen gets a fresh `GraphBuilder` on every render and declares what the live game shows now.

- A Tab stop: `BeginStop(key)`. Everything declared after it belongs to that stop. Arrows never leave a stop. The key must be stable, because the stop's remembered place is kept under it.
- A list: `AddItem(id, vtable)` once per line. Lines of one stop are joined with Up and Down in declaration order.
- A row of several controls: `StartRow(rowKey)`, `AddItem` for each, `EndRow()`. Left and Right move inside the row. Rows that share a row key keep the position on Up and Down. A row with nothing in it declares nothing.
- A heading: `PushContext(label, role, positions, hint)` and `PopContext()`. It is not focusable. Its label and role are spoken when focus enters it from outside, and its hint last. It is also the region of the nodes under it, so the region jump moves between headings.
- A group in a tree: `BeginGroup(id, vtable, expanded, defaultExpanded)` and `EndGroup()`. The header is a focusable line, and the lines declared inside appear only while the group is open. Without `expanded:` the open groups are remembered in `GraphState.Expanded`. A screen whose game view owns the state passes `expanded:` and sets `OnExpand` and `OnCollapse` on the header's vtable. `IsExpanded(id)` lets a screen skip building a closed group's lines. `Open(id)` opens a group as if the player had.
- A submenu: the same `BeginGroup`. Whether groups behave as a tree or as submenus is the navigator's choice of calls (see below) and of `GraphAnnouncer.SubmenuText`.
- A table: GraphSheet (in `UI`) declares it. For the engine, a table cell is a node with `Vtable.Column` set (0 for the row's first cell), `Vtable.LandGroup` set to the table's key, and Left, Right, Up and Down edges wired with `AddNode` and `Connect`.
- Anything with its own shape: `AddNode(id, vtable)` and `Connect(from, dir, to, label)`. The label is spoken when the edge is crossed.
- A region inside a stop: `SetRegion(key)`.
- Where focus starts when nothing is focused yet: `SetStart(id)`, or else the first node declared. If that node's stop has a selected member, focus starts on the selected member.
- `Build()` returns the render, or null when nothing was declared.

### What a control is: `NodeVtable`

- `Announcements`: the parts of what the control says, each a `NodeAnnouncement(text, live, kind)`. The text is a function read at speaking time. The kinds are in `AnnouncementKinds`: label, role, value, selected, enabled, tooltip, position, hint. A disabled control is still declared, with an enabled part that says why.
- A live value: a part with `live: true`. While the node is focused, a change of that part's text is spoken by itself.
- `ControlType`: gives the role word and the order of the kinds.
- `OnActivate`: Enter. `StateText`: the line spoken right after an activation or an adjust.
- `OnAdjust`: Left and Right, with one of four step sizes.
- `OnDelete`: the Delete key.
- `OnTooltip`, `OnSecondary` (with `SecondaryText`, `SecondaryRepeats`) and `OnDrag`: slots with no key in this game.
- `SearchText`, `ExcludeFromSearch`, `SearchInside`: for type-ahead.
- `LandHere`: a hint that Tab into the stop should land on this node.
- `HoverSound`: a sound in place of the navigator's default when focus lands.
- `Column`, `Cell`, `LandGroup`: set by GraphSheet for table cells.
- `SpeaksOwnExpansion`, `SpeaksOwnPosition`: the label already says it.

### What the navigator calls

One `KeyGraph` per screen: `new KeyGraph(renderCallback, state)`. The `GraphState` is the only thing kept between renders (focus, the remembered place per stop, the open groups).

Each frame, for the focused screen:

- `graph.Rerender()`. It builds the screen fresh and recovers focus. False means the screen declared nothing.
- Compare `graph.CurrentNode.Id` with the id last spoken. If it changed without a key press, the game changed the list under the player: speak `GraphAnnouncer.Compose(lastNode, graph.CurrentNode)` as a queued line.
- `liveWatch.Poll(graph.CurrentNode, now)`. It returns the texts of the live parts that changed, or null. Speak them queued.

On a key (each call rerenders first and returns what happened, and the navigator speaks it):

- Arrows: `Move(dir)`. When it did not move, `Wrap(dir)`. `MoveResult.Wrapped` is the cue for the click.
- Left and Right on a node where `KeyGraph.ArrowsAdjust(node)` is true: `TryAdjust(sign, step)`, then speak `StateText`.
- Home and End: `MoveToEdge(dir)`, or `MoveToSiblingEdge(first)` in a tree, or `MoveToSubmenuEdge(first)` in submenus.
- Tab: `MoveStop(dir, wrap)`.
- The region jump: `MoveRegion(dir)`.
- A tree: `TreeRight()`, `TreeLeft()`, and `ToggleExpanded()` for Enter on a group with no activation of its own. `KeyGraph.InTree(node)` says whether Left and Right mean tree moves.
- Submenus: `StepOnLevel(dir)` for Up and Down, `StepSubmenu(dir)` for the jump to the next submenu, `EnterSubmenu()`, `LeaveSubmenu()`. `HasSubmenus()` says whether the focused stop has any. The steps read `RenderAll` to see what is on a level.
- Enter: `Activate()`. Delete: `Delete()`.
- Type-ahead: `SearchCandidates`, then `FocusInSubmenu` or `FocusInTree` (see above). `FocusAtColumn(id, column)` is enough for a result that is in the current render.
- A screen's own jump: `Focus(id)`, `FocusByReference(gameObject)`, or `state.NextSuggestedMove = id` for the next render.

What to say after a move: `GraphAnnouncer.Compose(from, to, transitionLabel)`. It compares the two nodes' chains of headings and groups and says only the levels newly entered, then the control. `ComposeFull(to)` says the whole chain. `LeafText(node)` is the control alone.

The live watch around a press:

- `liveWatch.Activated(id, now)` when the player presses a node: the node going disabled because of that press is then not spoken.
- `liveWatch.Answered(id, now)` when the press was answered in words: the node changing shape because of it is then not read again.
- `liveWatch.Rebaseline()` after the navigator has just spoken the new state itself, and when the screen changes.

Leaving a list that should open at its top next time: set `state.CurKey = null` and call `state.Forget()`.
