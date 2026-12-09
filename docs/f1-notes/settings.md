# Settings layer: notes for F1

The layer is in `OniAccess/Settings/`, its strings in `OniAccess/Strings/SettingsLayerStrings.cs`, its tests in `OniAccess.Tests/Settings/`. `BindingSetting.cs` is not here; it comes with the input layer.

## What F1 has to call

At module load, in this order:

1. `var imported = LegacyImport.Read(Mod.DataDir);` It is null unless this is the first run (no `settings.json`) and `oni-access-config.yml` is there.
2. Every area registers its settings under `ModSettings.Root`. The speech layer gets `imported?.Speech` here.
3. `var outcome = ModSettings.Initialize(Mod.DataDir, imported);` The second argument has no default on purpose, so it cannot be forgotten: it is what stores the imported scanner categories.
4. `string line = ModSettings.LoadMessage(outcome);` It is null unless the file was set aside. If it is not null, speak it once speech is up.

At module unload: `ModSettings.Reset()`.

Two things to know about the speech values:

- Set the speech settings from them (`setting.Set(...)`), before or after `Initialize`. Do not use them as the settings' defaults. Only values that differ from the default are saved, so a value used as the default is never written, and on the second run the import no longer happens.
- `SystemVoiceRate` is `LegacyImport.RateUnset` (-1) when the player never set a rate, which in 1.8.2 meant "keep the operating system's rate". `SystemVoice` empty means the operating system's own voice. `SpeechOutput` is the enum `LegacySpeechOutput` (`ScreenReader` or `SystemVoice`).

What `BindingSetting` needs when it is ported:

- The base constructor is `Setting(string key, LocString label)`. There is no localization key argument.
- `LoadValue(object)` should throw `WrongType(value, "what was expected")` for a value of the wrong JSON type, where WOTR and ATS return without a word. `ModSettings` catches it, logs an error with the setting's path and goes on with the next value.
- `BoxedValue` may stay a list of dictionaries. `ModSettings` turns it into JSON with a serializer of its own.

## What differs from WOTR, beyond ATS's fixes

- Labels. A setting, a category and a `Choice` take a `LocString` where WOTR took a fallback text and a string key. A plain text converts by itself (`new Choice(id, "Reed")`), for labels that are not mod strings. `LabelProvider` is unchanged.
- A label is read when spoken, through `Setting.Resolve`. The game replaces a translated string's static field with a new object when it loads a translation, which happens after the module's first load, so the object handed over at registration can hold the English for good. `Resolve` therefore reads the text from the game's string table by the object's key, which is what `LocString.ToString()` does, and falls back to the object's own text when it has no key or the table has no entry. This depends on the mod's translation loader putting the translated texts into the table, as 1.8.2 did (`LocString.CreateLocStringKeys` again after `OverloadStrings`, see `legacy/OniAccess/Patches/LocalizationPatches.cs`). Every interpolated `LocString` in the mod depends on the same thing.
- `Setting.Description` is a `LocString` (ATS: `DescriptionKey`), and `DescriptionText` is its text now, or null.
- `ModSettingsRegistry.EnsureCategory(path, labels...)` takes one label per path segment, where WOTR split one text at slashes.
- `ModSettings.Initialize` takes the import's result and returns a `LoadOutcome` (`NoFile`, `Loaded`, `Unreadable`, `OtherVersion`). `Load` returns the same, where ATS returned a bool.
- The file is read and written as a `JObject` with date parsing off. With Newtonsoft's defaults a text that looks like a date comes back as a date: a `StringSetting` holding one would not load, and a key of another build would be rewritten in another form. A serializer of the layer's own is used for values, because `JsonConvert`'s default settings are process-wide and any other mod can change them.
- A saved value of the wrong JSON type is reported (see the log sites). WOTR and ATS skip it without a word.
- A saved option id that is no longer among a `ChoiceSetting`'s options is logged as a warning and the default kept. As in WOTR and ATS, the normalizing save then drops it from the file. So the options of a `ChoiceSetting` with a live provider have to be there before `Initialize`. ATS's voice picker avoids this with a button (`ActionSetting` with `Value`) and a text setting.
- `JsonSetting` is new: a setting whose value is a JSON array or object, saved as it is. It exists for the custom scanner categories (see below). It hands out copies, checks that a loaded value has the JSON type of its default, and has `Get<T>()` and `Set(object)` for plain classes.
- When a damaged or old file cannot be copied aside, nothing is saved for the rest of the session, so the only copy is not written over. ATS logged the failed copy and let the next change overwrite the file.
- Defensive null handling from WOTR is removed where null is not a legitimate state: a null list of choices, a provider that returns null, a nullable override without a fallback. These now throw.
- An empty settings file is a fresh start, as in ATS.
- Three mod strings are new, in the group `STRINGS.ONIACCESS.SETTINGS`: `FILE_UNREADABLE`, `FILE_OTHER_VERSION` (both take the copy's file name as `{0}`) and `INHERIT_DEFAULT` (the first option of a `NullableChoiceSetting` when the caller gives none).

Known limit, as in WOTR: a file of another `SchemaVersion` is copied to `settings.old.json` and everything starts from defaults, unknown keys included. The promise that another build's keys survive a save holds only between builds of the same version number. Do not bump `SchemaVersion` for a new or renamed key.

## The imported custom scanner categories

They are stored in `settings.json` under the key `scanner.custom_categories`, the constant `LegacyImport.CustomCategoriesKey`. That is the path of a setting with the key `custom_categories` inside a category with the key `scanner`. The scanner thread registers exactly this to get them:

`scanner.Add(new JsonSetting("custom_categories", STRINGS.ONIACCESS.CONFIG.CUSTOM_SCANNER_CATEGORIES, new JArray()) { Hidden = true });`

where `scanner` is `new CategorySetting("scanner", ...)` under `ModSettings.Root`. Until that setting exists the value waits in the file as a key no setting claims, and every save keeps it. A test covers both orders.

The value is a JSON array. Each element is one category, an object with these four properties, named as the properties of 1.8.2's `CustomScannerCategory`:

- `Id`: text. The category's stable id, 32 hexadecimal digits.
- `Name`: text. The name the player gave it.
- `Selectors`: an array of objects, each with `Category` and `Subcategory`, both text. They are the scanner's taxonomy keys exactly as 1.8.2 wrote them, for example `Buildings` and `Ores`. `Subcategory` is the literal `all` for a whole category.
- `Keywords`: an array of text, the search words.

A list missing in the old file becomes an empty array. Nothing else is changed, added or left out. A player with no custom categories gets no key at all.

Because the property names are the old class's, `setting.Get<List<CustomScannerCategory>>()` reads the value straight into the old class if the scanner thread carries it over, and `setting.Set(list)` writes it back.

## ATS commits per file

The copy from WOTR is ATS 16b3e461 and 80a154dc. For each file, every later ATS commit that touched it (and what 80a154dc itself changed in it).

`ActionSetting.cs`
- 1dc0b694 (review findings): `IsDefault`. Applied.
- 8e88ef6d (mod menu): `Value`, the text a button says after its label. Applied.

`BoolSetting.cs`
- 1dc0b694: `IsDefault`. Applied.

`CategorySetting.cs`
- 1dc0b694: `IsDefault`, and the doc comment of `Remove` put on the right method. Applied.

`ChoiceSetting.cs`
- 80a154dc: a choice's label looked up in whichever string table holds its key. Specific to ATS (its string tables). Here the label is a `LocString`.
- 1dc0b694: `IsDefault`. Applied.

`IntSetting.cs`
- 1dc0b694: `IsDefault`. Applied.
- 8e88ef6d: its own `Clamp` in place of Unity's `Mathf`, so the file needs no Unity. Applied.

`INullableSetting.cs`
- No commit after the copy.

`ModSettings.cs`
- 80a154dc: `Reset()` for module unload. Applied. The comment about BepInEx's folder is specific to ATS.
- 1dc0b694: only values that differ from the default are saved, and an inheriting override saves as JSON null. Applied.
- 1dc0b694: a file that is not valid JSON is copied to `settings.bad.json`, `Load` says so, and `Initialize` does not overwrite it. Applied, with the outcome as an enum.
- 1dc0b694: `LoadOne`, so one value that throws does not cost the values after it. Applied.
- 1dc0b694: `SetAside` for both copies, with a failed copy logged. Applied, and a failed copy also stops saving for the session.
- 1dc0b694: `WriteAtomic`. Applied. The fallback to a plain overwrite now logs a warning; it was silent.
- 26010b06 (one speech configuration): `ReapplyUnknown` removed, because ATS no longer built any part of the tree after the load. Specific to ATS. WOTR's method is kept, with `LoadOne` in it.

`ModSettingsRegistry.cs`
- No commit after the copy.

`NullableBoolSetting.cs`
- 1dc0b694: `IsDefault` (equal to its own default, which may be explicit), and the comments. Applied.

`NullableChoiceSetting.cs`
- 1dc0b694: `IsDefault`, comments. Applied.
- 26010b06: the file deleted, because nothing in ATS used it any more. Specific to ATS. Kept, as the task asks for the nullable kinds.

`NullableIntSetting.cs`
- 1dc0b694: `IsDefault`. Applied.
- 8e88ef6d: `IntSetting.Clamp` in place of `Mathf`. Applied.
- 26010b06: the file deleted. Specific to ATS. Kept.

`Setting.cs`
- 80a154dc: labels looked up across ATS's string tables (`ResolveLabel`). Specific to ATS. `Setting.Resolve(LocString)` stands in its place.
- 1dc0b694: the abstract `IsDefault`. Applied.
- 8e88ef6d: `VisibleWhen` and `Visible`; `SortPriority` documented as "equal ones keep the order they were added in". Applied.
- d0da0d75: a label given without a localization key may itself be a string key. Not needed: a label is a `LocString`, there are no keys to mistake.
- 1033e7bb (submenus setting): `DescriptionKey`. Applied as `Description`, a `LocString`, with `DescriptionText`.

`StringSetting.cs`
- 1dc0b694: `IsDefault`, and WOTR's game examples dropped from the comment. Applied.

`BindingSetting.cs`
- Not ported here. Its ATS commits are 80a154dc, 1dc0b694, 8e88ef6d and 4552015d.

## Log sites

Each place that catches or refuses something, and whether it is an error (the session ends) or a warning.

Copied from WOTR and ATS, where they log an error and carry on:

- `ModSettings.Initialize`, the folder cannot be created. Error. Nothing can be saved, so every change the player makes is lost.
- `ModSettings.Load`, the file cannot be read or is not valid JSON. Warning (ATS: error). The file is kept and copied to `settings.bad.json`, the session goes on with defaults, and the caller gets `LoadOutcome.Unreadable` so the player is told by speech. An error would end the session before that line could be spoken.
- `ModSettings.Load`, the file is of another schema version. Warning (ATS: a plain log line). Same reasoning: the copy is `settings.old.json` and the caller gets `LoadOutcome.OtherVersion`.
- `ModSettings.SetAside`, the copy cannot be made. Error. The player's file has no second copy, and saving is switched off for the session to keep it.
- `ModSettings.LoadOne`, a saved value throws in `LoadValue`. Error. The player's choice for that setting is gone and the default is used; the next save drops it from the file.
- `ModSettings.Save`, the file cannot be written. Error. The change is lost at the next start.

New here:

- Every `LoadValue`, a value of the wrong JSON type: throws, and `LoadOne` logs the error above. The mod never writes such a value, so the file was damaged or a setting changed its kind under a key that should have been renamed.
- `ChoiceSetting.LoadValue` and `NullableChoiceSetting.LoadValue`, a saved id that is not among the options now. Warning. An option going away is an expected state (a voice removed, a list from another build), and ending the session for it would punish the player for it at every launch.
- `ModSettings.WriteAtomic`, the file cannot be replaced in place. Warning. It is then overwritten directly and the save still happens.
- `LegacyImport.Read`, the old file cannot be read or parsed. Error. The player's speech output, voice and custom scanner categories do not come along. It happens once: `Initialize` still writes `settings.json`, so the next start does not try again. The file is read by the YAML library 1.8.2 read it with (the one inside the game), with the same rules for unknown keys, enum names and numbers, so a file 1.8.2 could use is read here.

Nothing in the layer catches without logging.

## How to add a setting (for the framework guide)

Do it in your area's `RegisterSettings`, which runs before the saved file is read.

1. Make a category under your area's name: `var category = new CategorySetting("map", STRINGS.ONIACCESS.CONFIG.SECTION_TILE_CURSOR);`
2. Add settings to it: `category.Add(new BoolSetting("lock_zoom", STRINGS.ONIACCESS.CONFIG.LOCK_ZOOM, true));`
3. Put it in the tree: `ModSettings.Root.Add(category);`
4. Keep the setting in a static field and read `.Value` when you need it. Set the field to null when the module unloads.

The label is the `LocString` itself, never its text and never a key. For a label that is not a mod string (a voice's name) pass the text. For a label that changes while the menu is open set `LabelProvider`.

The saved name is the path of keys (`map.lock_zoom`). Do not rename a key once released: the player's value stays behind under the old name. Only values that differ from the default are saved, so a default can be changed later.

The kinds:

- `BoolSetting`: on or off.
- `IntSetting`: a number with a minimum, a maximum and a step.
- `ChoiceSetting`: one of a list of `Choice`s, saved by the choice's id. Pass a function in place of the list when the choices can change, and make sure they are there before the file is read, or a saved choice is dropped.
- `StringSetting`: text.
- `JsonSetting`: a JSON array or object, for state an editor of your own writes. Read it with `Get<T>()`, write it with `Set(object)`.
- `ActionSetting`: a button. Nothing is saved for it. Set `Value` to have it say where things stand.
- `NullableBoolSetting`, `NullableIntSetting`, `NullableChoiceSetting`: follow another setting until the player changes them, and can be made to follow again.
- `CategorySetting` inside a category: a group.

What a setting can say about itself:

- `Description`: a `LocString` spoken with the setting as its description.
- `Hidden = true`: never shown. Give it a label all the same: a reset names it.
- `VisibleWhen`: shown only while the function says so.
- `SortPriority`: lower comes first; equal ones keep the order they were added in.
- `Inline = true` on a category: its settings are shown in the parent's group.
- `new CategorySetting(key, label, includeInPath: false)`: a group for the menu only, which adds nothing to the saved names.

Act on a change through the setting's `Changed` event, which also fires when the file is read and when the setting is reset, or just read the value live.

Changing many settings at once: do it inside `ModSettings.Batch(() => ...)`, so the file is written once.

A part of the tree built after the file was read: add it, then call `ModSettings.Reindex()` and `ModSettings.ReapplyUnknown()`, which gives the new settings their saved values. After removing a part, call `ModSettings.Reindex()` and `ModSettings.MarkDirty()`.

In a test: `ModSettings.Reset()`, build the tree, `ModSettings.Initialize(aTempFolder, null)`, and `ModSettings.Reset()` again in the teardown. `OniAccess.Tests/Settings/SettingsTestKit.cs` has a temp folder and a log capture.
