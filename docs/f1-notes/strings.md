# F1 notes: the strings split and the key test

## What was done

`OniAccess/Strings/OniAccessStrings.cs` (1,442 strings in 74 groups) is now 14 files, one per area. The old file was renamed to `CommonStrings.cs` in a commit of its own, so `git log --follow` reaches its history; the next commit cut the other areas' groups out of it.

The move was done by a script, not by hand. It took whole groups with the comment lines above them, kept their original order inside each file, and refused to write unless the pieces, rejoined, were the original file. After it ran, the non-blank lines of the 14 files, sorted, were compared with the original's: the only difference is the 13 extra copies of the four wrapper lines. No group was split across two files.

Each file is `namespace STRINGS { public partial class ONIACCESS { ... } }`. The translation notes comment is at the top of `CommonStrings.cs` only.

## Which group went to which file

Common (`CommonStrings.cs`):

- SPRITES: used by the text filter, which is speech.
- SPEECH: system speech lines.
- SEARCH: type-ahead search, used by menus, the scanner and the cluster map.
- HANDLERS: screen names, used by every area. Kept whole.
- HELP: key descriptions, used by every area.
- TEXT_EDIT: text entry, part of the shared controls.
- STATES: state words, used by every area.
- BUTTONS: used by front end, management, cosmetics and side screens.
- KEY_BINDINGS: the game's key bindings screen, which belongs to the shared controls (K1) and whose words the mod's own rebinding (X1) will want too.
- TOOLTIP: used by every area.
- TABLE: the shared table screen; used by management and by skills.
- VERBOSE: verbosity and role words.
- DUPE_DESCRIPTIONS: used equally by duplicant selection (front end), the details screen and the wardrobe.

Front end (`FrontEndStrings.cs`):

- COLONY_SETUP
- PANELS: three of its five users are the main menu, colony setup and duplicant selection.
- DLC
- WORLD_GEN
- INFO: duplicant selection, the printing pod and colony setup; the details screen uses a few.
- SAVE_LOAD
- VIDEO

Management (`ManagementStrings.cs`):

- COLONY_STATS: the colony summary.
- PRIORITY_SCREEN
- VITALS_SCREEN
- CONSUMABLES_SCREEN
- SCHEDULE
- REPORT
- DIAGNOSTICS: the diagnostics browser; the map's readout key uses it too.
- RESOURCES: the resource browser; the map's pinned readout uses it too.

Knowledge (`KnowledgeStrings.cs`):

- RESEARCH
- SKILLS
- CODEX

Space and cosmetics (`SpaceCosmeticsStrings.cs`):

- SUPPLY_CLOSET
- INVENTORY
- WARDROBE
- OUTFIT_DESIGNER
- PRINTERCEPTOR
- STARMAP
- CLUSTER_MAP

Details (`DetailsStrings.cs`):

- CREW_SCREEN: the crew assignment side screen.
- RECIPE: the recipe queue.
- MODULE_SCREEN: the select module side screen.
- RECEPTACLE
- FABRICATOR: side screen words. Its UNAVAILABLE string is also spoken by the old shared widget code and the outfit designers.
- GEOTUNER
- COLORS: the Pixel Pack's colour names.
- PIXEL_PACK: the side screen; the tile cursor's building readout uses it too.
- TELEPAD
- ACCESS_CONTROL
- DETAILS
- SIDESCREENS
- CRITTER_DESCRIPTIONS: read on the details screen's properties tab.

Mod menu (`ModMenuStrings.cs`):

- HOTKEYS: the mod toggle's name in the key bindings screen.
- CONFIG: every setting's label, the audio settings included. Kept whole.

Map cursor (`MapCursorStrings.cs`):

- TILE_CURSOR
- TEMPERATURE
- GLANCE: the tile readouts. It also holds the conduit flow and sweeper activity words of map extras. Kept whole.
- SKIP
- WORLD_SELECTOR: the world switch.
- DISINFECT_SETTINGS: the germ overlay's panel.

Tools (`ToolsStrings.cs`):

- TOOLS
- SANDBOX

Building (`BuildingStrings.cs`):

- BUILD_MENU

Scanner (`ScannerStrings.cs`):

- SCANNER
- CUSTOM_CATEGORY

Map extras (`MapExtrasStrings.cs`):

- BIG_CURSOR: the big cursor and the area scan.
- DUPES: following and cycling duplicants.
- BOTS
- GAME_STATE: mostly the colony status readouts. Its speed, cycle, alert and "Saved" lines are announcements (events).
- RULER
- FAST_TRAVEL
- BOOKMARKS

Events (`EventsStrings.cs`):

- DEMOLIOR: three announcements and two status lines.
- MINNOW
- NOTIFICATIONS

Audio (`AudioStrings.cs`):

- No group. The file holds the empty `ONIACCESS` class, ready for the audio thread's new strings. The old audio text is all setting labels, which are in CONFIG.

One oddity carried over unchanged: in `DetailsStrings.cs` the comment "Door/checkpoint access control side screen" sits above TELEPAD's comment, not above ACCESS_CONTROL. It was like that in the old file, and the two groups are still adjacent.

## The key test

`OniAccess.Tests/StringsKeyTests.cs`, seven tests.

- The real check: every key of `strings_template.pot` is in the code with the same English, or is listed in `OniAccess.Tests/strings-removed.txt`. A line of that list whose key is still in the code unchanged fails. So does a line whose key is not in the template at all, which the brief did not ask for: without it a mistyped key in the list would only show up as a confusing "missing" report for the real key. Keys that exist only in code pass.
- A second real check, also not in the brief: every `LocString` under `STRINGS.ONIACCESS` is public and static with a value, in public classes. The game gives any `LocString` a key (`LocString.CreateLocStringKeys` uses all binding flags) but writes only the public ones to the template (`Localization.MakeRuntimeLocStringTree` uses the default flags), so a string declared without `public` could never be translated and nothing would say so.
- Five tests of the checker on made-up data: continuation lines, escapes and CRLF in the parser (the real template has no multi-line string, so it would not catch a parser fault there); a missing and a changed key are reported and a new one is not; the list excuses a key and stale lines fail; the list's format; and the comparison of English.

On that last one: the game's template writer replaces the typographic apostrophe and quotes with plain ones and the ellipsis character with three dots. The test applies the same replacements to the code's English before comparing, so such a string does not fail for a difference the template cannot hold. No current string has these characters.

The code is walked the way the game builds the template: `GetFields()` and `GetNestedTypes()` with default flags, key `STRINGS.ONIACCESS.GROUP[.SUBGROUP].NAME`. The walk starts at `typeof(STRINGS.ONIACCESS)`. The game's own walk starts at every top-level class of namespace `STRINGS` in the mod's assembly, so a second such class would be in the template without being seen by the test. There is none.

The files are found by walking up from the test assembly's folder to the first folder that holds `strings_template.pot`. Checked by running `test.sh` from `/`.

Checked by breaking things on purpose and putting them back: a renamed key, a reworded string, a string without `public`, a stale line and a mistyped line in the list were each reported.

The test reads only public members of `LocString`, so it does not depend on the private access that Mono allows and .NET 8 may not.

The xUnit shim has no `Assert.Throws`. The test file has a small private helper, `AssertFormatError`, in its place.

`strings_template.pot` is unchanged from `main`.

## sync-translations.py

The split changes nothing for it. The script never reads the C# sources. It copies the template the game generates and rewrites the `.po` files to match. The game builds that template by reflection over the compiled assembly, sorted by key at every level, so neither the file a string is in nor its order in the file can show in it. The template's file name comes from the namespace (`strings_template.pot`), not from the assembly's name, so the module's timestamped name does not matter either.

The planned check for unused keys was not added.

## Errors and warnings, ATS commits

Nothing here was ported from WOTR or ATS, so there are no logging sites to decide and no ATS commits to list. The test has no catch block other than the one in `AssertFormatError`, which is the assertion itself.

## For F1

- `test.sh` is committed without the executable bit (mode 100644), so `./test.sh` fails with "permission denied". `bash ./test.sh` works. `build.sh` has the bit. I did not change it: the file is not mine.
- The split script is not in the repo. It is short and can be rewritten from this description if a group has to move later; moving a whole group by hand between two files is also safe, because the key test catches any slip.
