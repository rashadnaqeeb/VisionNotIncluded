# Type-ahead search: notes for F1

Files: `OniAccess/UI/TypeAheadSearch.cs`, `OniAccess.Tests/TypeAheadSearchTests.cs`.

## Which route

The old file was moved with `git mv` from `legacy/OniAccess/Handlers/TypeAheadSearch.cs` and changed in place. WOTR's file is a port of this same file with two behaviour changes, and both are the ones the brief says not to take (list order inside a tier, a repeated letter stepping through every match). Starting from the old file left the matcher, the tiers, the length sort and the grouped merge untouched, and only the state handling had to come across from WOTR and ATS. Starting from WOTR's file would have meant putting the sort, the grouping and the repeat rule back by hand.

The move is its own commit (e88258f), so `git log --follow` shows the old history.

## What the class is

`OniAccess.UI.TypeAheadSearch` has no Unity, game, host or speech reference. It holds the typed text, the results and the cursor in them.

Members kept with WOTR's and ATS's names and meaning, so a navigator ported from them compiles against it:

- `AddChar(char)`, `Backspace()` (returns whether anything is left to search for), `Clear()`.
- `Search(int itemCount, Func<int, string> nameByIndex, Action<int> announceResult)`.
- `NavigateResults(int)`, `JumpToFirstResult()`, `JumpToLastResult()`.
- `OnNoMatch` (gets everything typed), `Buffer`, `Typed`, `HasBuffer`, `IsSearchActive`, `HasUnmatched`, `ResultCount`.
- `MatchTier(name, prefix)` and `MatchTier(name, prefix, out position)`, now public (see below).

Kept from the old ONI file: `SelectedOriginalIndex`, `GroupOf` (for the index form of `Search`).

New:

- `SearchCandidate`: `Label`, `Secondary`, `Id`, `Depth`, `GroupPath`, `HasChildren`.
- `SearchScope`: `Leaves`, `CurrentLevel`, `Roots`. Same names and meaning as the old `NavTree` enum.
- `TypeAheadSearch.InScope(candidates, scope, currentDepth, searchDepth = -1)`: the candidates a search ranges over. `searchDepth` of 0 or more is the old `SearchFixedDepth`.
- `Search(IReadOnlyList<SearchCandidate> inScope, bool groupByRoot, Action<SearchCandidate> announceResult)`: returns the ordered results.
- `Results`, `CurrentResult`.
- `SearchEditWindow` (2 seconds), `SearchKeyNow(float now)`, `SearchFresh(float now)`. These are ATS's navigator members of the same names, moved into the class with the clock passed in.

## What the navigator must do and call

The class never reads a key, never speaks and never looks at the clock. The navigator does all three.

Typed characters:

- Read them from `UnityEngine.Input.inputString` each frame, as the old `BaseMenuHandler.TryRouteToSearch` did. Take only `char.IsLetter` characters, and none while Ctrl or Alt is held.
- Set `UnityEngine.Input.imeCompositionMode = UnityEngine.IMECompositionMode.On` when a screen becomes current, so Chinese, Japanese and Korean input methods compose into the search. It has no effect without one.
- Skip typed characters on the frame a screen opens, so the hotkey that opened it is not searched (the old `SuppressSearchThisFrame`; ATS does the same by comparing the screen with the one of the last tick, clearing and returning).
- Stand down while a text field or a raw-capture screen owns the keys, and clear the search then.

For each letter, with `now` from `UnityEngine.Time.unscaledTime`:

1. `if (search.HasBuffer && !search.SearchFresh(now)) search.Clear();` with nothing spoken. A search left alone is over and this letter starts a new one.
2. Get the candidates of the focused Tab stop from the graph, opened or not, and call `TypeAheadSearch.InScope(candidates, scope, focusedDepth, searchDepth)`.
3. If nothing is in scope and `!search.HasBuffer`, the letter is not the search's: do not consume it. The old `HandleChar` returned false here.
4. Otherwise `search.SearchKeyNow(now); search.AddChar(c); search.Search(inScope, groupByRoot, Land);` and consume the key.

`Land(SearchCandidate)` is called for the first hit and again for each step through the results. It finds the node by `candidate.Id` on the live graph, opens the groups around it if they are closed (ATS's `OpenFor`), moves focus there and speaks it. `candidate.GroupPath` has the group labels for the announcement. The navigator remembers the id it landed on.

`search.OnNoMatch = text => ...` speaks `string.Format(STRINGS.ONIACCESS.SEARCH.NO_MATCH, text)`. Set it once.

Keys while `search.IsSearchActive && search.SearchFresh(now)`:

- Up and Down, only when `search.ResultCount > 0`: `search.SearchKeyNow(now); search.NavigateResults(-1 or 1);`. Held keys repeat.
- Home and End, only when `search.ResultCount > 0`: `SearchKeyNow`, then `JumpToFirstResult()` or `JumpToLastResult()`.
- Space without Ctrl or Alt: types a space through the same four steps as a letter. The old code did this whenever a search was active. ATS allows it only within 0.3 seconds of the last letter because Space reads details there; ONI has no details key, so the window is not needed.
- Escape: `search.Clear()` and speak `STRINGS.ONIACCESS.SEARCH.CLEARED`. The screen does not close. The old code did the same.
- Backspace:
  1. `search.SearchKeyNow(now);`
  2. `if (!search.Backspace()) { search.Clear(); speak SEARCH.CLEARED; return; }`
  3. `if (search.HasUnmatched) { speak NO_MATCH with search.Typed; return; }` Focus stays on the hit.
  4. Build the candidates in scope again. If there are none, clear and speak `SEARCH.CLEARED`.
  5. `search.Search(inScope, groupByRoot, Land);`
- Any other mod key: `search.Clear()` with nothing spoken, then the key does its normal work.

When the search is not active, or not fresh, all of these keys are ordinary keys again. ATS clears the stale search silently on the next key press (`if (_search.IsSearchActive && !SearchFresh) ClearSearch(announce: false)`).

Clear the search with nothing spoken when the screen or the focused Tab stop changes, and when focus is no longer on the id the search last landed on (ATS's `_searchFocusId` check).

All speech here answers a key the player just pressed, so it is the kind that may interrupt.

What the candidates must be:

- `Label` is the name as spoken, with rich text and link markup already stripped. Matching against raw markup pushes a marked-up name out of the start-of-string tiers. The old code ran `TextFilter.FilterForSpeech` on the search text; ATS strips rich text.
- `Secondary` is anything else the item is found by: a description, what a research unlocks. The whole `Label` is the name, commas included. Only the index form of `Search` splits a label at its first comma.
- Nodes that must not be found (the old `SearchFilter` uses: pinned duplicates, buttons, rows that cannot be activated) are simply not handed over.
- A table row is one candidate, not one per cell.
- `HasChildren` is true for a group with items inside, opened or not. It decides the `Leaves` scope.
- `GroupPath` is empty at the root level, never null. `GroupPath[0]` is the root group used by `groupByRoot`.
- Hand the candidates in the order the player walks them. A scope keeps that order, and the group order of `groupByRoot` is the order in which the roots first appear.
- To confine a search to a branch (the old `CrossingScope.WithinGrandparent` on the details screen), hand only that branch's candidates. The class has no confinement of its own.

The results are a snapshot taken at the last letter that produced results. Stepping through them later goes through `Land`, which must resolve the id on the live graph and cope with an item that is gone.

Scopes the old handlers chose, for the screen threads:

- `CurrentLevel`: the details screen (with confinement to the grandparent), the recipe queue.
- `Roots`: the diagnostic browser, the starmap's destination details and rockets tabs, the fast travel menu, the custom category manager and editor.
- Fixed depth 1: the report screen.
- Grouped by root: the outfit designer.
- Its own grouping (entries before categories, through `GroupOf`): the codex categories tab.
- Everything else: `Leaves`.

## ATS commits to `src/UI/TypeAheadSearch.cs` after the copy

- 931242e1 and 80a154dc: the copy from WOTR and its compile fixes. Not needed; this file starts from the ONI original.
- 1dc0b694, "Fix every review finding": a search that cannot match ends and keeps no state. Applied where it still holds after ce600e30: a search over no items, or for a text that is only spaces, clears itself and reports no match. The rest of this commit was replaced by ce600e30 in ATS itself.
- d627fe28, Backspace edits a live search: applied. `RemoveChar` is replaced by `Backspace()`, which forgets the results so the shorter text is searched afresh. The two-second staleness of that commit lived in ATS's navigator; here it is `SearchEditWindow`, `SearchKeyNow` and `SearchFresh` on the class.
- ce600e30, unmatched letters kept aside and dead code removed: applied. `_unmatched`, `Typed`, `HasUnmatched`, the changed `HasBuffer`, `IsSearchActive`, `AddChar` and `Backspace` are as in ATS. Of the lists that commit removed as dead, `_tierNames`, `_resultNames` and `_workNames` are removed here too. `_tierPositions` and `_tierSortLengths` stay, because the length sort that ATS does not have uses them.

## WOTR commits to `src/UI/TypeAheadSearch.cs`

- e059bd1: the port from ONI with speech replaced by `OnNoMatch` and the announce callback, and `HandleKey`, `HandleChar` and `ISearchable` left out. Applied: this file has no speech call and no key handling.
- 3d5ab7a: the push-based navigator retired. Nothing in it for this file beyond comments.
- b0d3ceb, list order inside a tier in place of shortest name first: not taken. The brief keeps ONI's ranking.
- 79e2034, a repeated letter steps through every match: not taken. The brief keeps ONI's rule, that it steps through the names starting with the letter. One case of WOTR's rule is used, see the next section.

## Changes to the old ONI behaviour

Each of these is deliberate. The first three come from ATS and the brief.

- A letter that matches nothing no longer extends a buffer that can never match. It is kept aside and Backspace takes it off first.
- A search times out two seconds after its last key. The old search stayed live until Escape or another key cleared it.
- "Search cleared" after Backspace empties the text is reported by `Backspace()` returning false. The class does not speak it.
- A repeated letter with no name starting with it steps through all results. The old code did nothing at all in that case, so the key was dead and silent.
- A repeated letter counts a name that starts with the accented form of the letter. The old code compared the raw first character, so "e" typed twice never reached a name starting with "É".
- A name is still a name after folding. The old code measured the match position in the folded text (accents stripped, ligatures spelled out, Korean syllables split into their letters) but the end of the name in the text as written. A Korean or ligature name followed by a description could be ranked as a description match. The end of the name is now measured in the folded text. The sort length is still the name as written.
- For candidates, the name is the whole label and the description is `Secondary`. The comma rule remains for the index form of `Search`.
- `MatchTier` is public. It was internal with `InternalsVisibleTo("OniAccess.Tests")` declared in this file. The module has no such attribute now, and adding one here would collide with another helper adding the same one.
- The fallback that spoke the search name when no announce callback was given is gone with the speech calls. With no callback, nothing is announced.

## Errors and warnings

The file has no catch block and logs nothing, and none of the code taken from WOTR or ATS logs. There was no site to decide.

One site belongs to the navigator: ATS wraps a node's search text function in a try and reports through `GraphErrors`. Whoever builds the candidates decides that one.

## Tests

`OniAccess.Tests/TypeAheadSearchTests.cs` has 42 test methods, 54 cases with the theory rows.

Carried from the old `Program.cs` (32 methods there):

- The twelve `MatchTier*` methods. Eleven are rows of one theory, `MatchTier`; `MatchTierMultiTokenCrossSegment` is its own test.
- `SearchWordStartMatch`, `SearchMultiWordMatch`, `SearchCaseInsensitive`, `SearchMultiCharNarrowing`, `SearchRepeatLetterCycles`, `SearchRepeatLetterSkipsSubstring`, `SearchNavigateWraps`, `SearchJumpFirstLast`, `SearchTierOrdering`, `SearchTierPositionSorting`, `SearchSpaceMultiWord`, `SearchTrailingSpaceIgnored`, `SearchNameLengthTiebreaker`, `SearchMultiTokenAbbreviation`, `SearchSortsByNameLengthNotFullLabel`, `SearchNameMatchBeatsDescriptionMatch`, `SearchMultiTokenNameBeatsDescription`, `SearchLengthBeatsPosition`: carried under the same names. They now type one character at a time, as the navigator does, and check the whole result order.
- `SearchTierPositionSorting` has new items. The old pair differed in length too, so the length sort decided it and the position rule was not tested.
- `SearchNoMatch`: carried, with the kept-aside behaviour.
- `SearchBackspace`: merged into ATS's `BackspaceSearchesTheShorterTextAfresh`, which has the same failure.

Carried from ATS's `TypeAheadBackspaceTests.cs`: all six. The item list changed in one place, because with shortest name first "fi" lands on a different item than in ATS.

New: two Korean rows in the theory, the folded name, the two repeated-letter cases, a search over nothing, staleness, the four scopes, a leaf inside an unopened group, grouping by root, label against secondary, a comma inside a label, an abbreviation across label and secondary, and standing results when the list changes.

The four tests for the fixes were checked by breaking the code: each failed alone.

## Needed from other layers, and undecided

- `RemoveDiacritics` is a private copy of `legacy/OniAccess/Util/StringUtil.cs` inside `TypeAheadSearch.cs`. `OniAccess/Util` is not mine to edit, and nothing shared exists yet. When `StringUtil` or WOTR's `TextUtil` is carried over, point `TypeAheadSearch` at it and delete the copy. The scanner's search needs the same function.
- The graph layer's candidate list: this class needs only what `SearchCandidate` holds.
- `legacy/OniAccess/Handlers/ISearchable.cs` is left in `legacy/`. Nothing uses it.
- `test.sh` in this checkout is not executable. `bash ./test.sh` works.
- Undecided, for the owner: the two-second timeout is new for ONI players, who could step through results for as long as they liked. And the owner changed both ranking rules in WOTR after ear testing (b0d3ceb and 79e2034); the brief says ONI's rules stay, and they do.
