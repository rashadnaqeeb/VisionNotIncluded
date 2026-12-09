# Speech layer: notes for F1

Written 2026-12-10 by the speech helper. The research behind the decisions is in `docs/f1-notes/speech-research.md`. Nothing here was run in the game. What was checked outside the game is marked "measured".

## What is built

All in `OniAccess/Speech/`, tests in `OniAccess.Tests/Speech/`. One new mod string, in `OniAccess/Strings/SpeechLayerStrings.cs`: `STRINGS.ONIACCESS.SPEECH.FALLBACK_PRISM`, "Fallback speech: Prism".

- `SpeechManager.cs`: the one way in (`Output`), the frame's utterance (`Flush`), the choice of what speaks, the settings, `Tick`, `Describe`.
- `SpeechRouting.cs`: the rules for what a line is spoken through, as plain functions, and the constant that holds the Mac arrangement.
- `SpeechBatch.cs`: one frame's lines as one utterance (from ATS 9d02ab1b).
- `UtteranceWatch.cs`: finds lines Loadstar accepted and did not speak.
- `SpeechConfig.cs`: the Speech settings (WOTR's name, ATS's single-config form, ONI's two-mode content) and the 1.8.2 import.
- `SpeechVoices.cs`: the voice pick vocabulary (WOTR's) and Loadstar's id hash.
- `SpeechRegistration.cs`: the area's entry points and the two line review keys.
- `MacReaders.cs`: whether VoiceOver or Macaw is running, asked of macOS.
- `Loadstar/Speech.cs`, `Loadstar/Status.cs`: ATS's trimmed binding, only the header comment changed.
- Carried with `git mv` and changed: `TextFilter.cs`, `LineReview.cs`, `PrismBackend.cs`, `MacSystemVoiceBackend.cs`, `TolkBackend.cs`, `ISpeechBackend.cs`, `SpeechOutputSelector.cs`.
- Carried unchanged: `MacSpeechStream.cs`, `SpeechSamples.cs`, `ObjC.cs`, `MacSpokenContent.cs`, `IVoiceControl.cs`.
- Removed with `git rm`: `SpeechEngine.cs`, `SpeechPipeline.cs`, `SpeechTicker.cs`. `legacy/OniAccess/Speech/` is empty.
- `Tts.cs` is F1's and is unchanged.

## The contract, as built

- `Tts.Speak(text, kind)`, `Tts.Stop()`: unchanged.
- `SpeechManager.Imported`: the property `ModuleMain` already sets. `RegisterSettings` takes it over and clears it.
- `SpeechManager.RegisterSettings()`, `Initialize()`, `Flush()`, `Tick()`, `Silence()`, `Shutdown()`, `Describe()`: the names `ModuleMain`, `Areas` and the dev route already call.
- `SpeechRegistration.RegisterInput()`, `RegisterSettings()`, `Tick()`, `Dispose()`: as `Areas.cs` calls them.

What `Output` does, in order: nothing while `ModToggle.IsEnabled` is false; `TextFilter`; drop a line that filtered to nothing; record it for the dev server (Debug builds, muted or not); stop there if muted; add it to the frame. A `KeyAnswer` line empties the frame first and makes the frame interrupt.

There is no "record of the last line" for line review in the chokepoint. F1's later ruling made line review read the navigator's focus live, so nothing is recorded.

Lines said before `Initialize` are not lost: `Flush` holds the frame until speech is open.

## What F1 has to do

1. Nothing in `ModToggle.cs`: it already speaks its lines as `SpeechKind.KeyAnswer` and flushes before it switches off. The test `SwitchedOffTheModSaysItsOffLineAndNothingAfterIt` covers the result.
2. Line review's two hooks, when the navigator lands, one line each, anywhere in `Load`:
   - `LineReview.FocusedText = Navigation.FocusedText;` (a `Func<string>`: the focused item's full announcement, null or empty when nothing is focused)
   - `LineReview.FocusedIdentity = () => Navigation.FocusedIdentity;` (a `Func<object>`)
   `SpeechRegistration.Dispose` clears both. Until they are set, the keys say "Nothing to review".
3. The module's `InternalsVisibleTo("OniAccess.Tests")`. The rulings give that declaration to F1, and the module does not have one yet. My tests need it, so `SpeechRegistration.cs` carries one. A second identical declaration compiles without a warning (measured), so add yours whenever you like and delete mine then.
4. Order in the frame. `ModuleMain.Tick` as it stands is right: `SpeechManager.Flush` last, and the speech area's `Tick` anywhere before it. `Tick` does not depend on running before the input layer.
5. Order in `Dispose` as it stands is right. `Shutdown` runs after `ModSettings.Reset`; it does not touch the settings tree.
6. `release.sh` still copies only Prism into `native/` (said in the research notes; not mine to change).

Nothing else needs wiring.

## For the settings screens, later

The settings are registered under the category `speech`; no screen is built.

- `speech.output`: a choice, `screen_reader` (default) or `system_voice`, with the existing labels.
- `speech.voice`, `speech.voice_name`, `speech.voice_language`: hidden. The saved voice as a pick (`v:<hex>`, Loadstar's id), and the name and language it had.
- `speech.rate`: 0 to 100. Its default is the operating system's rate, read when the settings are built (the Mac's Spoken Content rate; on Windows the Speech control panel's rate from the registry). Only a value that differs from the default is saved, so a rate the player never moved follows the system, and the slider shows the speed that is heard. That is how "unset" survives without a special value.
- `speech.volume`: 0 to 100, default 100.
- `SpeechManager.Default.VoiceRow`: the button row for the voice list. Its value is the current voice's label. The screen thread sets its `Run`.
- The voice row, the rate and the volume are shown only while a voice the mod controls is speaking (`SpeechManager.VoiceSettingsApply`). The whole category is hidden under the Tolk override.

What a voice list needs:

- `SpeechManager.SystemVoices(languageCode)`: the voices for the game's language code (all of them when none matches), each a `VoiceOffer` with `Label`, `Name`, `Language`, `Pick`.
- `SpeechManager.PreviewVoice(offer)`: speak in that voice from now on without saving, so each row is heard in its own voice. `PreviewVoice(null)` goes back.
- `SpeechManager.Default.KeepVoice(offer)`: save it.
- `SpeechManager.CurrentVoiceLabel`: the voice in use, "name, language".
- `SpeechManager.SpeakingThrough`: the name of what is really speaking, for the output row: the screen reader's name, "streamed" or "AVSpeech queue, pauses between lines" on the Mac (the two existing strings), "SAPI" on Windows.

## What speaks, and when

The rules are `SpeechRouting.Choose`, read at each utterance from live facts:

- The Tolk override, when the host found one. Nothing else is opened.
- On the Mac, while the player's choice is the screen reader: Macaw through Loadstar; else VoiceOver through the direct Prism backend.
- On the Mac, a system voice (chosen, or because no reader runs): the gapless stream.
- Otherwise Loadstar, when it is open.
- Otherwise the direct Prism backend, when it is open.

Details that matter:

- The saved voice, rate and volume apply whenever a system voice speaks, also in screen reader mode with no reader running, as in 1.8.2.
- The Mac stream does not depend on Loadstar. It finds the saved voice by hashing each AVSpeech identifier to Loadstar's id, so it works when Loadstar failed to load.
- The Mac backend's own fallback to AVSpeech's queue is gone. If the stream cannot be set up or stops rendering, that is logged as an error and the line goes to Loadstar's plain AVSpeech (or to Prism when Loadstar is not there).
- Loadstar is given up for the direct Prism backend when the host could not load it, when it will not open, when it could not load Prism although it should have, or when its best voice is nothing or the clipboard (ATS's test). This is a warning with the reason, and `Describe()` says it. The player is told once, through the fallback itself: "Fallback speech: Prism" is queued as the first line after speech opens, and not again if speech is restarted in the same module. If the fallback cannot speak either, that is the "nothing can speak" error. On Linux the switch is an info line and nothing is spoken, since there is no Loadstar for Linux and nothing went wrong.
- A reader started or stopped during play: Loadstar re-probes every 10 seconds by itself. On the Mac the mod asks macOS once a second which reader runs, and opens or closes the direct Prism backend from that.
- VoiceOver is detected by its application running (`com.apple.VoiceOver`), not by `NSWorkspace.isVoiceOverEnabled`. Measured on the owner's Mac: Macaw sets the flag behind that property while it runs, so the property is true with VoiceOver off.

### The Mac arrangement: one constant

`SpeechRouting.MacReadersThroughLoadstar`, in `SpeechRouting.cs`.

- `true` (as built): Loadstar opens Prism and carries Macaw. The direct Prism backend, a second Prism context in the process, is opened only while the player's choice is the screen reader, Loadstar shows no running reader, and VoiceOver is running. It is closed again within a second of any of those changing.
- `false`: Loadstar opens without Prism on the Mac. The direct Prism backend carries Macaw and VoiceOver as in 1.8.2 and is the only Prism context. It is opened while either reader runs.

Nothing else has to change to switch. Both are covered by the routing tests.

The orchestrator has confirmed VoiceOver through the direct backend (it is what 1.8.2 does), so `true` stands unless the game shows that two contexts cannot live together.

What to check to decide (see the tester's list): with Macaw off and VoiceOver on, does the game speak through VoiceOver, without a crash or a hang, including after VoiceOver is switched off and on a few times and after a module reload. If yes, keep `true`. If not, set `false` and repeat the Macaw and VoiceOver checks.

`Describe()` (the `/speechinfo` route) proves it without ears. The lines to read:

- `speaking through: prism (VoiceOver)`: the route, and the backend's own name for what it holds.
- `loadstar: open, ..., prism inside it: v0.18.3 @ ...`: Loadstar's own Prism context exists.
- `direct prism: open as the route to a screen reader, its backend: VoiceOver (screen reader), lines handed to it: N`: the second context, what Prism's best backend is in it, and a count that goes up with every utterance sent through it.
- `second prism context: open`: both contexts exist at once. It says `no` in every other state.
- `direct prism's last error: none`: otherwise the last failure to open it or to speak through it, kept after it closes.
- `mac readers through loadstar: yes, voiceover: on, macaw: not running`: what the mod read from macOS.

One side effect to know: with `true`, the moment Macaw starts while Loadstar has not noticed it yet (up to 10 seconds), nothing opens the direct backend for it; the system voice speaks until Loadstar's next probe.

## Line review

- Keys: Alt+Down (`speech.review_next`) and Alt+Up (`speech.review_previous`) in `InputCategory.UI`, Command on the Mac through `AddBinding`. Both carry the existing help string `HELP.REVIEW_LINES`, so the generated help lists the same line twice, once per key. The old help had one line for both keys. Two new strings would read better; I did not add them because the brief says to reuse.
- "Ignored when any Ctrl is also held" holds by itself: a binding matches its modifiers exactly.
- `LineReview.Step(content, focusKey, direction)` is the old logic unchanged. `Next()` and `Previous()` feed it from the two hooks.

## The 0.05 second duplicate rule

Not kept. The old pipeline dropped an interrupting line identical to the previous interrupting line within 0.05 seconds, because two handlers could announce the same thing in one frame. The handlers are gone, each focus move has one announcer, and a duplicate inside one frame would now be plainly visible in the dev server's speech log as the same text twice in one utterance. Keeping the rule would hide exactly the bug it would be evidence of. If doubled lines do turn up, the place for a guard is `SpeechBatch.Add`.

## Errors and warnings

By the rule in the brief: no way to speak, and a lost line, are errors; the switch to the Prism fallback is a warning.

Errors (`Log.Error`):

- `SpeechManager.Initialize`: nothing can speak.
- `SpeechManager.Send`: a line was lost. The backend refused it, threw, or no route was left. The text is in the message.
- `SpeechManager.LostToLoadstar`: Loadstar accepted a line and its worker cancelled it. Found by asking each handed-over line's state once per frame (one call per waiting line, no blocking). An interrupt or a silence forgets the lines first, so a line the mod cut itself is never reported.
- `SpeechManager.UpdatePrism`: the player's screen reader is running and cannot be reached through Prism; or, after start-up, the direct backend was wanted as the fallback and could not be opened.
- `SpeechManager.MacVoiceFailed`: the Mac stream cannot be set up or stopped rendering. The player loses the gapless voice. (1.8.2: error.)
- `SpeechManager.ApplyVoice` and `LoadstarSystemVoice`: the configured voice is not installed, the default stands in. (1.8.2: error.)
- `SpeechManager.StopRoute`: silencing threw. (ATS: error.)
- `PrismBackend.BuildRegistryWithPlugin`: Macaw's plugin is present and will not load, and the two registry failures beside it. Unchanged from 1.8.2.
- `MacSpeechStream`: unchanged from 1.8.2 (a stalled render, unusable rendered audio, no renderer).
- `MacSystemVoiceBackend.Stop`: stop threw. Unchanged.

Warnings (`Log.Warn`):

- `SpeechManager.SelectBackend`: Loadstar is not in use, with the reason; the direct Prism backend speaks, and says so once ("Fallback speech: Prism").
- `SpeechManager.SystemRate`: the Windows speech rate could not be read. The slider starts at 50; nothing is lost.
- `SpeechManager.Shutdown` and `CloseBackends`: a failure while closing.
- `PrismBackend`: a requested backend (SAPI) is unavailable and the best one stands in; a failed stop; failed voice list reads. Unchanged from 1.8.2.
- `TolkBackend`: a failed stop or unload. Unchanged.

Changed from the copied code:

- `PrismBackend.Say` and `TolkBackend.Say` no longer log a warning for a failed line. They return the reason and `SpeechManager.Send` logs the lost line as an error.
- `PrismBackend.Initialize`, `TolkBackend.Initialize`, `MacSystemVoiceBackend.Initialize` no longer log their own failure. They return the reason; the manager decides whether it is the fallback (a warning), a missing reader (an error) or nothing at all (an error).
- WOTR's `EnsureContext` logged an error and left the mod mute. Here that case is the warning plus the fallback, and an error only when the fallback fails too.
- ATS's "loadstar refused a line" and "(fallback) refused a line" were warnings; they are errors here.

## ATS commits, as applied

`src/Speech/*.cs`:

- 6af5804d (speech layer with a plain-Prism fallback): the backend choice, the single chokepoint, `Describe`: applied. ATS's `PrismBackend.cs` and `PrismNative.cs`: not needed, ONI's own `PrismBackend` is the fallback. The environment variable and marker file that force a backend: not needed, the Tolk override is the only forced backend ONI has. Dropping the events queue and positional speech: applied.
- 1dc0b694 (review findings): the mute exists only in Debug builds, and the moment it goes on queued speech is cut (`MuteWatch`): applied.
- 8e88ef6d (mod menu, speech fallbacks): one shape for every backend that is not Loadstar: applied as `ISpeechBackend` (name, a reason on failure, a line's error returned). Voice settings shown only while they apply: applied. `LastRoute` for the dev tooling: not needed, `Describe()` computes the route live. The SAPI-over-COM and clipboard backends and `ComDispatch.cs`: specific to ATS. The settings rows and the voice list screen: for the settings thread.
- 606e2a2c (review fixes): a reset under a fallback chooses again from the top: not needed, there is no reset key and the route is chosen again at every utterance. The SAPI parts: specific to ATS.
- d0da0d75 (the reset restores the volume): not needed, no reset key.
- 4552015d (unused members removed): `ResetToAutomatic` rename: not needed. `Shutdown` clears `Default`: applied.
- 26010b06 (one speech configuration): applied.
- 7e87d0b0, 23b25630, a62da0a6, fba56bd9, 5d9d6cac (rewrites of ATS's spoken text): specific to ATS.
- 9d02ab1b (one frame is one utterance): applied (`SpeechBatch`, `Flush`, `Silence` clearing the frame, `Shutdown` flushing first).

`src/Tts.cs`:

- 6af5804d and ce600e30: already in F1's `Tts.cs`.

`src/Audio/Loadstar/*.cs`:

- 6af5804d (`Speech.cs` trimmed, `Status.cs`): applied, as the two files in `OniAccess/Speech/Loadstar/`.
- 241bcf00 (`Audio.cs`, `Geometry.cs`): specific to ATS.

WOTR pieces not taken: `SpeechConfigRegistry.cs`, `SpeechVoicePicker.cs`, the events queue, `SpeakEventAt`, the spoken "voice changed" line, the reset key.

## What changed for players against 1.8.2

- A Mac player in screen reader mode with no reader running hears the gapless system voice with their saved voice. 1.8.2 spoke Prism's AVSpeech with pauses.
- A reader started during play is picked up. 1.8.2 looked once.
- Under Loadstar a screen reader is handed one utterance at a time, so the reader's own stop key silences the current utterance and a later frame's line still arrives. The owner's check by ear, below.
- An unset rate on Windows under Loadstar is the control panel's rate read at start-up, not SAPI's own live value.
- A frame's lines are one utterance, joined with a full stop where a line does not end in punctuation.

## Tests

In `OniAccess.Tests/Speech/`, 107 test cases; all pass under Mono in a scratch project that links the speech layer, the settings layer, the strings and the host (the module itself does not build yet, see below).

- Carried onto the `[Fact]` runner: `PrismMarshalTests.cs` (8), `SpeechOutputTests.cs` (20), `LineReviewTests.cs` (14, now through the manager's way out), `TextFilterTests.cs` (25, copied out of the old `Program.cs`, which is untouched).
- New: 31 tests, 40 cases. The manager's chokepoint (what interrupts, one utterance per frame, filtering, silence, the mod switched off, the dev server's record), the batch's joining, the utterance watch, the routing rules with both Mac arrangements, Loadstar's id hash pinned to values measured against the library, pick lookup by hash and by name, the voice list's language filter, the 1.8.2 import, and the two navigator hooks of line review.
- A helper `Lines.Same` in `SpeechManagerTests.cs` compares two lists of lines; the shim's `Equal` takes single values.
- `SpeechManager.SendOverride` is the test seam: the way out, replaceable, as `SpeechPipeline.SpeakAction` was.

Also measured outside the game, under Mono with the vendored libraries: the binding opens Loadstar, reads the tree (Macaw; 181 AVSpeech voices), resolves the automatic voice to Macaw as a screen reader and `auto:avspeech` to the owner's Spoken Content voice, and disposes cleanly. Nothing was spoken.

## The build

`rewrite-f1` did not build when I finished (last merged at its commit of 2026-12-10 with `PauseMenuScreen.cs`): `Input/InputManager.cs(56)` (`Screen` is ambiguous with `UnityEngine.Screen`), `Screens/Screen.cs(31)` (`ElementAction` missing), `Settings/BindingSetting.cs(15)` (`IsDefault` not implemented). None is in my files. So `./test.sh` could not be run on the real projects; the scratch project stands in, with a stand-in for `InputManager.Register` and `ModToggle`.

## For the tester, in the game

`GET /speechinfo` prints `Describe()`: what speaks, what is open and why, the Mac's readers, the voice. `GET /speech` is the record of every line.

On the Mac:

1. Macaw running, default settings. Expect `speaking through: loadstar (Macaw)`, `direct prism: closed`, `mac stream: not opened yet`. Lines are heard through Macaw.
2. Hold an arrow key in a menu. Each line must cut the one before. (Loadstar's interrupt on a reader was only read in code.)
3. Quit Macaw. Within about 11 seconds `/speechinfo` must say `macvoice`, and lines are heard in the system voice. Start Macaw again: back to `loadstar (Macaw)` within about 10 seconds.
4. Macaw off, VoiceOver on. Expect `direct prism: open as the route to a screen reader, VoiceOver` and speech through VoiceOver. This is the two-contexts question: watch for a crash, a hang, or silence. Switch VoiceOver off and on five times; each time the route must follow within a second or two. Reload the module (`POST /reload`) with VoiceOver on.
5. If 4 fails: set `SpeechRouting.MacReadersThroughLoadstar` to false, rebuild, and repeat 1 to 4. `/speechinfo` then shows `prism inside it: not loaded` for Loadstar and the direct backend carrying whichever reader runs.
6. Output set to the system voice. Expect `macvoice (streamed)`. Control silences speech. The rate is the Spoken Content rate until the slider is moved.
7. First run with a 1.8.2 `oni-access-config.yml` holding a system voice (and no `settings.json`): `/speechinfo` must name that voice, and it must be heard.
8. `POST /reload` in each mode: speech goes on, nothing is doubled, `/speechinfo` is sane.
9. The mod's off key: "off" is heard, then nothing; on again: "on".
10. With Loadstar's library renamed away: a warning in the log, "Fallback speech: Prism" is the first thing spoken (and in `/speech`), `/speechinfo` says the direct Prism backend is the fallback, and speech works as in 1.8.2.
11. Line review, once the navigator's hooks are wired.

On Windows, at the end:

- Loadstar with ONI's 0.18.2 `prism.dll`; NVDA: queueing, interrupting, NVDA's own Ctrl.
- No reader: SAPI at the control panel's rate while the rate is untouched (`WindowsSpeechRate` reads `HKCU\Software\Microsoft\Speech\Voices\DefaultTTSRate`; unverified).
- A 1.8.2 file with a saved SAPI voice: found again by its name.
- The Tolk override: speech through Tolk, no Speech settings, nothing of Loadstar or Prism touched.

## For the owner, by ear

- The system voice through the stream, with a frame's lines joined: the pause the voice makes at each full stop, against 1.8.2's fixed 50 ms between lines.
- Macaw through Loadstar against 1.8.2: lines arriving one utterance at a time, and what happens when a key silences Macaw while a later line is waiting.

VoiceOver, with Macaw quit and VoiceOver on, output set to the screen reader. Listen for:

1. The voice is VoiceOver's own voice at VoiceOver's own rate, not the system voice from Spoken Content. If the two are set to the same voice, change one first.
2. Moving through a menu with the arrows: each new item cuts the one before, with no leftover tail of the old line and no doubled word.
3. A notification arriving while an item is being read: as in 1.8.2, VoiceOver does not queue, so the later line may cut the earlier one. That is VoiceOver's own limit and the reason the guide recommends the system voice; it should be no worse than 1.8.2.
4. Nothing is said twice, once by VoiceOver and once by the system voice. Two voices at once would mean both routes are speaking.
5. Control stops VoiceOver as it does everywhere; the mod does nothing with Control in this mode.
6. Switching VoiceOver off (Command+F5) during play: within about two seconds the next line comes in the system voice. Switching it on again: back to VoiceOver's voice.
7. The output setting switched to the system voice while VoiceOver runs: the system voice speaks, gapless, and VoiceOver stays silent for the game.
8. No stutter or freeze of the game when VoiceOver is switched on or off (that is the moment the second Prism context opens and closes).

## Undecided or unverified

- Whether two Prism contexts live together (the tester's point 4). The arrangement itself is decided: VoiceOver through the direct backend stays.
- The Windows rate read and everything else on Windows.
- Two help lines with the same text for the two review keys.
- "SAPI" in `SpeakingThrough` is a literal, as Prism's own backend name was in 1.8.2.
- The dev mute is "the dev server is enabled and the driver is quiet". The brief said `DriverQuiet` alone, but that flag starts true and only the enabled server ever clears it, so a Debug build without the dev server would be mute for good.
