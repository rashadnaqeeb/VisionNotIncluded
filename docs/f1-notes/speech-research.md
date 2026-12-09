# Speech research for the foundation

Written 2026-12-10 by the research helper of F1. No code was changed. Everything below was read from source or measured outside the game; nothing was heard. Where a point needs the owner's ear or the tester's game, it says so.

Paths used below:

- ONI's old speech: `legacy/OniAccess/Speech/` in this checkout.
- Loadstar: `/Users/rashadnaqeeb/Documents/access-mods/wotr-access/external/loadstar`, written here as `loadstar/`. Its checkout is at commit f8a3227 with no local changes, so what was read is that commit.
- WOTR: `/Users/rashadnaqeeb/Documents/access-mods/wotr-access`, written as `wotr/`.
- ATS: `/Users/rashadnaqeeb/Documents/access-mods/ats-accessibility-mod`, written as `ats/`.

## Short answers

- Gapless Mac system voice: keep ONI's. Loadstar speaks each line as its own AVSpeech utterance, which is the gap ONI's stream was written to remove, and it does not bring the voice up to the game's loudness.
- Macaw: Loadstar replaces ONI's. Same plugin, same Prism calls, and it also finds a reader started after the game.
- VoiceOver: Loadstar has none. It leaves Prism's VoiceOver backend out on purpose. Speech through VoiceOver exists only in ONI's direct Prism backend. Whether to keep it is the owner's decision.
- Voice lookup by identifier: Loadstar replaces it. Its voice id is a hash of the same AVSpeech identifier ONI saves. A six-line hash in the mod turns an old saved identifier into the new id.
- Tolk override: Loadstar has nothing like it. Keep ONI's as a forced backend, if the owner still wants the feature.
- Output modes, rate, volume: ONI's two modes map cleanly onto Loadstar's voice picks. Loadstar has no "unset" rate, so the mod has to supply the operating system's rate itself; ONI's `MacSpokenContent` already does that on the Mac.
- Direct Prism as the fallback: keep ONI's `PrismBackend`, under ATS's selection logic.

Four things the foundation has to act on, found on the way:

1. The vendored `loadstar/native/osx/libloadstar.dylib` cannot be found by `DllImport("loadstar")` as it is. Its install name is an absolute build path. Measured: after loading it by full path, asking for `libloadstar.dylib` by name fails; a copy with the install name changed to `libloadstar.dylib` resolves. WOTR's build script does exactly that rename. Details under "Finding the libraries".
2. `release.sh` copies only the Prism libraries into `native/` (line 177). `build.sh` copies both. The release would ship without Loadstar.
3. A line Loadstar's worker fails to speak is cancelled without a word to the caller. Neither WOTR nor ATS looks. Under ONI's rule that is a silent failure. The utterance id makes it detectable; see "Queues, interrupts, utterance ids".
4. `CLAUDE.md` says anything that falls back to something worse is `Log.Error`, which ends the session. The end state asks for a fallback from Loadstar to Prism. Both cannot be fully true. See "Undecided".

## 1. The gapless Mac system voice

### What ONI's does, and why

Files: `MacSystemVoiceBackend.cs`, `MacSpeechStream.cs`, `SpeechSamples.cs`, `ObjC.cs`, `SpeechTicker.cs`.

- Each message is rendered with `writeUtterance:toBufferCallback:` instead of spoken, then played from an `AVAudioPlayerNode` in an `AVAudioEngine` of the mod's own, one buffer scheduled straight after the other (`MacSpeechStream.cs:373`).
- The reason is in commit 446b806: AVSpeech's own queue stops and restarts the audio output around every utterance, about 120 ms of silence per line for the compact voices and 250 ms for Eloquence. Four short lines took 1612 ms to play 602 ms of speech.
- Each rendered line is trimmed of silence, brought to one loudness (minus 10 dBFS RMS through a look-ahead limiter, `SpeechSamples.cs:20`; the voices render at minus 17 to minus 24 dBFS, far below the game's mix, and each at its own level), and faded in over 2 ms and out over 4 ms so a line ending mid-waveform does not click (commit 2c28668). 50 ms of silence follows each line (`MacSpeechStream.cs:70`).
- An interrupt stops the player node and retires the render in flight.
- Commit 4c6c58b: AVSpeech renders a text longer than about 200 characters in pieces and sends a zero-frame buffer after each piece. Ending the render at the first one dropped the rest of the line (a 365-character line kept 12.3 s of 19.5 s). The render now ends when the synthesizer's delegate reports `didFinishSpeechUtterance`, with a quiet period as the fallback until the delegate has been heard once.
- A stalled render is abandoned after 30 s (the first render in a process can take 8 s). If the stream cannot be set up, the backend speaks through AVSpeech's own queue and the settings row says so.
- It needs one call per frame (`Update`), made from `LateUpdate` so the frame's lines are all queued first.

### What Loadstar does for the same job

- Flat speech on a Mac voice is `speakUtterance` on an `AVSpeechSynthesizer`, one utterance at a time (`loadstar/crates/loadstar-speech/src/backends/avspeech.rs:206-226`).
- The sequential queue starts the next line only after the worker has seen `isSpeaking` go false, asked every 10 ms (`avspeech.rs:272-284`, `worker.rs:715-727`). That is one AVSpeech start and stop per line, the same thing ONI measured, plus up to 10 ms of polling.
- Volume is the utterance's own volume, 0 to 1 (`avspeech.rs:123`). Nothing brings the voice up to a common loudness.
- Loadstar does have a rendered path, `lv_speak_at`, which plays through Loadstar's own audio device. It is not a substitute:
  - it needs Loadstar's audio device opened, which nothing else in ONI wants;
  - its render ends at the first zero-length buffer (`avspeech.rs:387-390`), which is the bug ONI fixed in 4c6c58b: a long text loses everything after its first piece;
  - no loudness step and no edge fades (it trims at a threshold and keeps a 50 ms tail);
  - a render that times out is reported as failed and the line is dropped.

### Verdict

Keep ONI's. Loadstar does not do this job as well.

One thing softens the gap problem, and only the owner's ear can weigh it: with "one frame's speech as one utterance", the usual ONI readout (element, temperature, building, all said in one frame) reaches the voice as a single utterance, so there is no gap inside it under any backend. The pauses between its parts are then whatever the voice makes of a full stop, not ONI's fixed 50 ms. Gaps remain between lines from different frames. The loudness difference remains in every case: through Loadstar the system voice would be 7 to 14 dB quieter than what 1.8.2 players hear.

### Where it plugs in

- As a route inside the new `SpeechManager`, beside Loadstar, not below it. When the game runs on a Mac and the voice in use is a system voice (the resolved Loadstar leaf is in category `avspeech`), the line goes to `MacSystemVoiceBackend` with that voice's identifier, rate and volume instead of to `Context.Speak`.
- The link between a Loadstar leaf and an AVSpeech identifier is the hash under point 3. `MacSystemVoiceBackend` already lists every voice with its identifier.
- Its `Update` goes in the module's last tick stage, straight after the per-frame flush.
- Its own fallback (AVSpeech's queue, `Utter`, `MacSystemVoiceBackend.cs:156`) can go: if the stream cannot be set up, Loadstar's plain AVSpeech is the same thing. The existing string `CONFIG.SYSTEM_VOICE_AVSPEECH_QUEUE` still describes that state, and `CONFIG.SYSTEM_VOICE_STREAMED` the normal one.
- The stream already survives a module reload (the delegate class's methods are repointed on each load, blocks are never freed).

Confidence: high on the mechanism, from reading both. What only the owner can check by ear: how the system voice sounds through Loadstar alone against the stream, for gaps between lines and for loudness against the game; and whether a joined frame sounds right on the stream (the pause the voice makes at each full stop).

## 2. Macaw on the Mac, and VoiceOver

### Macaw

What ONI's does: `PrismBackend` builds a Prism registry of the compiled-in backends plus Macaw's plugin at `~/Library/Application Support/Macaw/prism/libMacawPrismPlugin.dylib` (`PrismBackend.cs:42`, `261-284`), then takes Prism's best backend. The plugin's backend is ranked above VoiceOver and reports itself supported only while Macaw runs (commit cb9e39b). A plugin that is present but fails to load is logged as an error.

What Loadstar does: the same, since commit f8a3227 (`loadstar/crates/loadstar-speech/src/backends/prism.rs:338-381`). The backend named "Macaw" becomes a screen reader leaf (`prism.rs:95`, `579`). The root automatic voice picks a running reader first (`tree.rs:230-234`). Loadstar re-probes every 10 seconds (`prism.rs:626-632`), so Macaw started after the game is picked up; ONI's backend looks once, when speech starts.

Measured on this Mac, outside the game, with ONI's own `libprism.dylib` (0.18.2):

- Prism with the plugin lists Macaw at priority 110 with speak, output, is-speaking and stop; VoiceOver at 102 with the same four; AVSpeech at 97.
- Loadstar opened with that Prism publishes its first tree after 93 ms: screen readers with one leaf, Macaw; `avspeech` with 181 voices. The automatic voice resolves to Macaw.

Verdict: Loadstar replaces ONI's Macaw support. WOTR ships it this way on the Mac (commit a509e27). The plugin code stays inside ONI's `PrismBackend` anyway, for the fallback.

Differences the owner would have to judge by ear, as a Macaw user:

- Under 1.8.2 every queued line is handed to Macaw at once and waits in Macaw's own queue, so a key press that silences Macaw drops all of it. Under Loadstar, because the plugin reports is-speaking, Loadstar keeps the queue and hands Macaw one line at a time (`worker.rs:812-823`, `875-889`). A key press silences the line being spoken, and Loadstar then hands over the next. ATS met exactly this with NVDA and answered it with the per-frame flush (commit 9d02ab1b). Lines from later frames still arrive after the key press.
- Loadstar's interrupt is "stop the reader, then speak", and it sends the stop only while it believes its own line is still being spoken (`worker.rs:475-486`, `669-674`). ONI's is Prism's speak with the interrupt flag. The tester should confirm that an interrupting line cuts speech under Macaw through Loadstar.
- Loadstar logs nothing. A plugin that is present but will not load is silent there; the mod can only notice that Macaw is installed and no Macaw leaf ever appears.

Confidence: high that it works (WOTR, and the tree above). Medium that it feels the same.

### VoiceOver

What ONI's does: in "screen reader" mode with no Macaw, Prism's best backend is VoiceOver while it runs, else Prism's AVSpeech. This is the default mode for a new Mac player. `getting-started.md` then tells Mac players to switch to the system voice, because VoiceOver cannot queue speech.

What Loadstar does: nothing. Prism's VoiceOver backend is on an exclusion list (`prism.rs:225-229`: "proved too unreliable in Blindfold to offer"). The spec says the same (`loadstar/docs/speech-spec.md:234`). With VoiceOver running and no Macaw, Loadstar's automatic voice is the system voice. A likely reason beyond reliability: Prism reported VoiceOver as supported at run time on this Mac while VoiceOver was not running, so Loadstar's "is it available" test would pick it when it cannot speak.

Verdict: speech through VoiceOver survives only if ONI's direct Prism backend is used for it. That is a second use of that backend beyond "Loadstar failed to load": on a Mac, when the player's choice is the screen reader, Loadstar shows no running reader, and ONI's Prism backend's best is VoiceOver, speak through ONI's Prism backend. Everything else on the Mac stays as above.

Not known, and needed before building that:

- Whether two Prism contexts can live in one process (Loadstar's and ONI's). ATS closes Loadstar before opening plain Prism and says "one Prism context at a time" (`ats/src/Speech/SpeechManager.cs:450`), without saying what happens otherwise. Loadstar itself opens two on Linux (`context.rs:165-177`). If two do not work, the other arrangement is to open Loadstar without Prism on the Mac (`SpeechContext.Open(loadPrism: false)`) and let ONI's Prism backend carry Macaw as well, exactly as in 1.8.2.
- What Prism's best backend is with VoiceOver off and Macaw off. The tester can read `PrismBackend.Name` in that state.

Only the owner can decide whether VoiceOver speech is worth this. Without it, a Mac player with VoiceOver and no Macaw hears the system voice from the first line, which is what the guide tells them to switch to anyway. That is a change of behaviour and the end state lists VoiceOver under "to prove", so it is listed under "Undecided".

## 3. Voice lookup by identifier, name and language

What ONI's does: the settings store `SystemVoiceIdentifier` (AVSpeech's own id; Prism has none, so it is empty on Windows), `SystemVoice` (name) and `SystemVoiceLanguage` (`legacy/OniAccess/ModConfig.cs:9-20`). `FindVoice` looks by identifier first, then by name and language (`SpeechOutputSelector.cs:138`). The reason: the operating system's voice list reorders, so an index is useless, and macOS ships one name in a dozen languages.

What Loadstar does: every voice has a 64-bit id that is a hash of the backend's own identifier for it: the AVSpeech identifier on the Mac (`avspeech.rs:196`), the SAPI token id on Windows. The hash is FNV-1a over `voice:<backend>/<identifier>` (`ids.rs:5`, `30`; `tree.rs:149`). WOTR saves a pick as `v:<hex id>` (`wotr/src/Speech/SpeechVoices.cs`). Name and language come with each voice (`lv_voice_name`, `lv_voice_language`). A voice that is gone falls back to its category's default, then to the automatic voice (`tree.rs:249-274`).

Verdict: Loadstar replaces it.

What the mod still needs, small:

- The hash, in C#, to turn an old `SystemVoiceIdentifier` into the new id for the settings import, and to match a Loadstar leaf to the identifier the Mac stream needs. FNV-1a, 64-bit: start at `0xcbf29ce484222325`, for each UTF-8 byte xor then multiply by `0x100000001b3`, and a result of 0 becomes 1.
- Values measured against the built library on this Mac, usable as test pins:
  - `voice:avspeech/com.apple.eloquence.en-US.Reed` gives `596e810192eaeefd`
  - `voice:avspeech/com.apple.voice.compact.en-US.Samantha` gives `a27d171729c2f480`
  - `auto:avspeech` gives `eaa7964dfe651685`, `auto:sapi5` gives `ebded7ecdc910de6`, `auto:screen_readers` gives `9cbdfc5758ee50a7`
- On Windows the old settings hold only a name and a language. The import matches them once against the `sapi5` voices by name, then language. ONI's `FindVoice` and `PrimaryLanguage` logic does this and has tests. Loadstar's SAPI language comes from the token's `Language` attribute turned into a tag (`sapi.rs:137-142`); its exact form against Prism's was not compared, so match the name first.
- The voice picker's filter by the game's language (`VoicesForLanguage`, `SpeechOutputSelector.cs:166`) is settings-screen logic and works the same on Loadstar's name and language.

Confidence: high. The hash and the ids were checked against the library.

One loose end: this Mac's AVSpeech reported 211 voices to a script and 181 through Loadstar in another process. Not explained. Inside the game both lists come from the same call in the same process, so it should not matter, but a saved voice missing from Loadstar's list would fall back to the default voice.

## 4. The Tolk override on Windows

What ONI's does: if `tolk_override.dll` is in the mod's data folder on Windows, the host copies every DLL and INI from there to a temporary folder, renames the override to `Tolk.dll`, loads the companions and then Tolk, and skips Prism (`OniAccess/Mod.cs:77-104`). The module then speaks through `TolkBackend` (`Tolk_Load`, `Tolk_Output`, `Tolk_Silence`), and the settings hide the speech section. The change log gives the reason: "drop in a custom Tolk replacement to use additional screen reader drivers" (1.0.3), brought back after the move to Prism "to use Tolk instead of Prism". The file lives in the data folder so that it survives Workshop updates.

What Loadstar does: nothing of the kind. It reaches readers through Prism's registry and has its own SAPI and clipboard. It loads a plugin only for Macaw, only on the Mac. Prism 0.18 knows more readers than Tolk did (NVDA, JAWS, Narrator through UIA, ZDSR, ZoomText, Boy PC Reader, PC-Talker, SenseReader, System Access, Window-Eyes: `prism.rs:210-223`), but not Dolphin SuperNova, and a player's own Tolk build is by nature outside any list.

Verdict: Loadstar does not replace it. If the feature stays, keep `TolkBackend.cs` and the host's preload as they are, as a forced backend: when the host says `UseTolk`, `SpeechManager` opens Tolk, never opens Loadstar or Prism, and offers no voice settings. ATS's selection code already has a "forced" path (`ats/src/Speech/SpeechManager.cs:433-447`) that this fits.

Confidence: high that Loadstar lacks it. Whether anyone still uses it is something only the owner knows. It is about 100 lines to keep and nothing in the normal path touches it.

## 5. Output modes, rate and volume

### ONI today

- `SpeechOutput`: `ScreenReader` (default) or `SystemVoice`.
- Voice: empty means the operating system's voice.
- Rate: 0 to 100, or `Unset` (minus 1), which keeps the operating system's rate. On Windows SAPI simply starts at the Speech control panel's rate. On the Mac the mod reads the Spoken Content voice and its rate itself (`MacSpokenContent.cs`), because nothing public hands over the rate.
- Volume: 0 to 100, default 100. It never follows the system, because the system's reading volume can be too low to hear over the game.
- The backends take 0 to 1, with 0.5 as the voice's default rate.
- The voice, rate and volume rows show only while the voice can be controlled. The output row also says what is really speaking.
- Control silences the system voice, as it silences a screen reader (`legacy/OniAccess/Input/KeyPoller.cs:35-43`).

### Loadstar, as WOTR and ATS use it

- One pick over a tree of voices: `auto` (the running screen reader, else the default voice of the first synthesizer category), `auto:<category>` (that category's default voice), or `v:<hex>` (one voice).
- Rate, pitch and volume are 0 to 100 in the settings and 0 to 1 in the profile, 50 being the voice's default rate and pitch. WOTR and ATS default to rate 60, pitch 50, volume 100. Each row shows only when the resolved voice has that feature. A screen reader takes none of them.
- There is no "unset": every utterance carries a rate.

### How ONI's settings map

- `ScreenReader` is `auto`. Same meaning as ONI's own description of the mode, apart from VoiceOver (point 2).
- `SystemVoice` with no saved voice is `auto:avspeech` on the Mac and `auto:sapi5` on Windows. Measured on this Mac: `auto:avspeech` resolves to Reed, which is the owner's Spoken Content voice, so Loadstar's default voice agrees with `NSSpeechSynthesizer.defaultVoice` here. On Windows Loadstar's default is SAPI's default token (`sapi.rs:119`), the control panel's voice.
- `SystemVoice` with a saved voice is `v:<hash>`, from point 3.
- Rate on the Mac carries over one to one. Loadstar maps 0 to 1 piecewise around AVSpeech's default (`avspeech.rs:81-96`), and AVSpeech's minimum, default and maximum are 0, 0.5 and 1 (measured), so the mapping is the identity, which is ONI's scale.
- Rate on Windows: Loadstar sends `round(rate * 20 - 10)` to SAPI (`sapi.rs:176`). Prism's SAPI mapping could not be read (its source is not on this machine); both put the voice's default at 0.5 and the ends at 0 and 1.
- Unset rate on the Mac: keep `MacSpokenContent` and pass its rate. On this Mac the stored rate is 0.85; Loadstar's own default of 0.5 would be far slower than the player expects.
- Unset rate on Windows: Loadstar always sets a rate, so 0.5 would override the control panel's rate with SAPI's neutral one. To keep "unset keeps the system's rate" the mod has to read the control panel's rate itself. For the Windows check at the end.
- Volume: default 100 in both. On the Mac stream it is the player node's volume after the loudness step; through Loadstar alone it is the utterance's volume with no loudness step.
- Pitch: Loadstar has it, ONI has no setting. Pass 0.5.
- Control silencing the system voice: keep it, as "when the resolved voice is not a screen reader, Control calls `Silence`". The key registration belongs to the input layer.
- "What is really speaking": `Context.Resolve` gives the leaf that would speak and whether it fell back; `GetVoice(id).Name` names it.

Whether the settings screen keeps ONI's two-mode row and voice list or takes WOTR's voice tree is the settings layer's choice. The existing strings (`CONFIG.SPEECH_OUTPUT`, `SPEECH_OUTPUT_SCREEN_READER`, `SPEECH_OUTPUT_SYSTEM_VOICE`, `SYSTEM_VOICE`, `SYSTEM_VOICE_RATE`, `SYSTEM_VOICE_VOLUME`, `HELP_KEEP_VOICE`, `SPEECH.VOICE_PICKER`) and the README describe the two-mode form, and it maps onto the picks without loss, so keeping it costs no translations.

Confidence: high for the Mac numbers (measured). Windows is unmeasured.

## 6. ONI's direct Prism backend as the fallback

### The Prism calls ONI's backend makes

From `legacy/OniAccess/Speech/PrismBackend.cs`:

- Start and stop: `prism_init` with a `PrismConfig` of version 3 built by hand (only the version and the registry set), `prism_shutdown`.
- The Macaw registry on the Mac: `prism_registry_builder_new`, `prism_registry_builder_add_library`, `prism_registry_freeze`, `prism_registry_builder_free`, `prism_registry_release`.
- Choosing a backend: `prism_registry_acquire_best`; for a named system voice `prism_registry_acquire` followed by `prism_backend_initialize`; `prism_backend_free`.
- Speaking: `prism_backend_speak` with the text as null-terminated UTF-8 bytes and the interrupt flag; `prism_backend_stop`.
- Reading: `prism_backend_name`, `prism_backend_get_features`, `prism_error_string`.
- Voice control: `prism_backend_set_volume`, `prism_backend_set_rate`, `prism_backend_get_rate`, `prism_backend_count_voices`, `prism_backend_get_voice_name`, `prism_backend_get_voice_language`, `prism_backend_set_voice`, `prism_backend_get_voice`.

It never calls `prism_backend_output`, so no braille. ATS's fallback uses output where the backend has it (`ats/src/Speech/PrismBackend.cs:83-90`). Worth one line in ONI's `Say`.

Two fixes in its history that must survive the move: text goes as UTF-8 bytes, not through the ANSI code page (commit faddfea), and the config struct's layout is pinned by a test (commit cb9e39b, `legacy/OniAccess.Tests/PrismMarshalTests.cs`).

### What "Loadstar cannot load or speak" looks like

- The library does not load: `DllNotFoundException` at the first call (`lv_create`). Causes: the file is missing, the wrong architecture, the install name problem on the Mac described below, or on Windows a system DLL it imports is missing. The Windows build links the C runtime statically.
- The library is older than the binding: `EntryPointNotFoundException`.
- `lv_create` returns a status other than Ok (a panic inside is turned into status 100): the binding throws `LoadstarException`.
- It opens but has nothing to speak through: the automatic voice resolves to nothing, or only to the clipboard. This is the case ATS tests for (`LoadstarCannotSpeak`, `ats/src/Speech/SpeechManager.cs:514-527`). On a Mac it cannot happen while AVSpeech has a voice.
- It opens but Prism did not load inside it: `PrismVersion` is empty and no reader is listed, so it speaks through SAPI or AVSpeech beside a running reader. ATS only logs this. For ONI, passing Prism's full path to `SpeechContext.Open` removes the search as a cause.
- A call is refused: `Speak` returns `VoiceUnavailable`, `NotSupported`, or `DeviceUnavailable` when the worker is gone.
- The worker fails to speak a line it accepted: the utterance becomes `Cancelled` and nothing is returned to anyone (`worker.rs:904-908`). See point 3 of the list at the top.

### How ATS's fallback decides

All in `ats/src/Speech/SpeechManager.cs`:

- Once, when speech opens (`EnsureContext`, line 118). An environment variable or a marker file can force one backend, for testing (`ReadForcedBackend`, line 407).
- Otherwise it opens Loadstar: preload by full path so a failure names the Win32 error, open the context with Prism's full path, wait up to 2 seconds for the first probe (`OpenLoadstar`, line 482).
- If Loadstar opened but its automatic voice is nothing or the clipboard, it closes Loadstar and tries plain Prism, then SAPI over COM, then the clipboard (`SelectBackend`, line 433). The reason for each failure is kept and logged.
- The choice is made again only when the player asks (`ResetToAutomatic`, line 376) while a fallback is active.
- Under a fallback every line goes through `IFallbackBackend.Output(text, interrupt, rate, volume)`.

For ONI: take that selection logic, with ONI's `PrismBackend` as the Prism fallback in place of ATS's `PrismBackend` and `PrismNative` (ONI's has voice control, the Macaw plugin and the tests). ATS's SAPI-over-COM and clipboard fallbacks are not in the end state's list and ONI's Prism backend already reaches SAPI; they are marked "not needed" below.

## Finding the libraries

### How Loadstar finds Prism at run time

`loadstar/crates/loadstar-speech/src/backends/prism.rs:244-268`. File name: `prism.dll` on Windows, `libprism.dylib` on the Mac. It tries, in order:

1. the path given to `lv_create` (the binding's `SpeechContext.Open(prismPath)`), if any;
2. the folder Loadstar's own library was loaded from (Windows: `GetModuleFileNameW` on itself; Mac: `dladdr` on itself);
3. the folder of the game's executable;
4. the bare name, left to the system's search.

The first one that loads and has every required export is used (`prism.rs:155-196`). Then `prism_init`: on the Mac with a registry that includes the Macaw plugin, elsewhere with a null config.

When Prism is missing or lacks a required export: no error and no log. Loadstar simply has no reader leaves and speaks through its own SAPI or AVSpeech. The mod can tell from `PrismVersion`, which is then empty. Note that `PrismVersion` prints the tag Loadstar was written against ("v0.18.3"), not the version of the file it loaded; with ONI's 0.18.2 it still says 0.18.3.

With `native/osx/libloadstar.dylib` beside `native/osx/libprism.dylib`, and the same on Windows, step 2 finds it. Measured: Loadstar opened against ONI's 0.18.2 `libprism.dylib`, loaded the Macaw plugin and listed Macaw.

### What the host must preload, and in what order

The game's process finds native libraries only by full path, so the host loads each one before any P/Invoke:

- Mac: `dlopen` the full path of `libprism.dylib`, then the full path of `libloadstar.dylib` (WOTR passes the flags for "now" and "global", `wotr/src/MacNative.cs:36`).
- Windows: `LoadLibrary` the full path of `prism.dll`, then of `loadstar.dll`.
- The order between the two does not matter to either library: Loadstar does not link Prism, it opens it by path when the speech context is created, and that returns the image the host already loaded. Prism first is only the natural order because the direct backend's `DllImport("prism")` needs it whatever happens to Loadstar.
- With the Tolk override in place the host loads only Tolk, as today, and the module must not touch Loadstar or Prism.
- Pass Prism's full path to `SpeechContext.Open` as ATS does, so nothing depends on the search.

The Mac needs one more thing. Mono asks the system for `libloadstar.dylib` by bare name. The system answers a bare name with an already loaded library only when that library's install name is the bare name or `@rpath/` plus it. Measured outside the game with the vendored files:

- `libprism.dylib` (install name `@rpath/libprism.dylib`): loaded by full path, then found by bare name. This is why Prism works in 1.8.2.
- `libloadstar.dylib` as vendored (install name `/Users/rashadnaqeeb/Documents/access-mods/wotr-access/external/loadstar/target/.../libloadstar.dylib` in both halves): loaded by full path, then not found by bare name.
- A copy after `install_name_tool -id libloadstar.dylib` and `codesign --force --sign -`: found. The same with `@rpath/libloadstar.dylib`.

So the vendored Mac library needs its install name set and to be signed again, as `wotr/scripts/macos/build-loadstar.sh` does. Changing the install name breaks the Apple Silicon half's signature, so the signing step is not optional. The same file is in `~/oni-rig/loadstar/macos`.

Other facts about the vendored libraries:

- The Mac library holds both architectures and contains the Macaw plugin path, so it is built from f8a3227 or later.
- The Windows library is byte for byte WOTR's `vendor/loadstar.dll`, which WOTR last changed on 2026-10-15, before f8a3227. That commit changed only Mac code in `prism.rs`, so the Windows library behaves as f8a3227 would, but `loadstar/NOTICE` saying both were built from f8a3227 is not exact.
- ONI's Prism is 0.18.2 on both systems. Loadstar was checked by its author against 0.18.3. The Mac pairing worked in the probe above; the Windows pairing is untested. WOTR's and ATS's `prism.dll` are different files from ONI's.
- No Loadstar library exists for Linux. Linux gets the direct Prism backend only.

### The binding

- Library name: `"loadstar"`. Calling convention: `CallingConvention.Cdecl` on every import (`wotr/src/Audio/Loadstar/Speech.cs:152-153`, and the same two constants in `Native.cs` and `Audio.cs`).
- Text in: a plain `string` marshalled as null-terminated UTF-8 through `UnmanagedType` 48 (`LPUTF8Str`), which the reference assembly lacks but Mono marshals. Text out: a two-call buffer pattern, wrapped in `ReadString`.
- C `bool` is one byte (`UnmanagedType.U1`); `size_t` is `UIntPtr`; the profile is a 24-byte sequential struct passed by reference; the context is a `SafeHandle` whose release calls `lv_destroy`, which joins the worker.
- WOTR's three binding files are Loadstar's own `bindings/csharp/Loadstar.Net` files with a four-line header added, and match f8a3227.
- ATS's `Speech.cs` is the same binding with rendering and positional speech removed and written in the older namespace style. That trimmed form is the right one for ONI: `lv_speak_at` drags in the audio types.

## Queues, interrupts, utterance ids

### Queues and interrupts

- Queue 0 always exists and is sequential: one utterance at a time, no gap setting by default (`worker.rs:24-31`). WOTR and ATS put all interface speech on it.
- A speak call returns at once. It copies the text, takes an utterance id and posts one message to the worker; the worker talks to the backends (`context.rs:362-419`). Messages are handled in call order.
- No flag: the line goes to the end of the queue.
- `Interrupt`: the worker stops what this queue is speaking, drops what it has pending, then queues this line (`worker.rs:465-486`).
- `Front`: the line goes to the head of the queue and cuts nothing.
- `BrailleToo` (the binding's `Output`): speech plus braille where the reader has both. On a voice without braille it just speaks.
- `Stop(queue)` cuts what is speaking and keeps the rest. `Flush(queue)` drops what is pending and keeps what is speaking. WOTR's and ATS's `Silence` is both, in that order. `StopAll` does every queue and every backend.
- A screen reader is one channel. Where the reader can say whether it is speaking, Loadstar waits for each line to finish before handing over the next (asked every 20 ms, `prism.rs:706-731`). Where it cannot, the line counts as done when handed over, and the next follows at once.
- The backend's own interrupt flag is never used. Loadstar always calls the backend's speak with interrupt off (`worker.rs:865-872`) and does its own stop first.

### Utterance ids and polling

- Each speak call returns a 64-bit id, counting up, never reused.
- `State(id)` answers Pending, Speaking, Done, Cancelled, or Unknown. The table remembers the last 1024 ids (settable when the context is opened); older ones answer Unknown.
- `UtteranceVoice(id)` says which voice really spoke it, after any fallback.
- There are no callbacks. Nothing needs a per-frame call from the mod.
- Empty text is not an error: it returns an id that is already Done.
- WOTR and ATS throw every id away.

Use for ONI: a line is Cancelled either because the mod interrupted or silenced it, or because the backend failed to speak it. The manager knows which lines it cut. A line that turns Cancelled with no interrupt or silence after it is a lost line, which under ONI's rule must be logged as an error, not passed over. Keeping the last few ids and checking them at the next flush is enough.

### What the per-frame flush needs

ATS's version is in `ats/src/Speech/SpeechManager.cs:200-289`:

- `Output` no longer speaks. It filters the text, records it for the dev server, and adds it to the frame's batch. An interrupting line first empties the batch and marks the batch as interrupting.
- `Flush`, called once per frame as the last tick stage (`ats/src/ModuleMain.cs:141`), joins the batch into one text and makes one `Speak` call, with the interrupt flag if any line asked for it. Lines are joined with a full stop and a space, or a space alone after a line that already ends in punctuation.
- `Silence` clears the batch. `Shutdown` flushes first.

From the binding it needs nothing beyond `Speak(queue, profile, text, flags, out id)`. Loadstar has no call for an atomic batch, and none is needed: the join is done in the mod. From the module it needs a tick stage that runs after everything else in the frame.

ONI-specific points for whoever ports it:

- The chokepoint takes `TextFilter.FilterForSpeech` where WOTR and ATS strip rich text.
- `SpeechPipeline`'s other duties need a home there: the on and off gate for the mod toggle, the dev tap and the dev mute, and the 50 ms window that drops a repeated interrupting line.
- The Mac stream's `Update` goes right after the flush.
- Joined lines are longer, so they pass 200 characters more often. ONI's stream handles that since 4c6c58b.

## Audio

Loadstar's speech does not need Loadstar's audio engine.

- Opening the speech context starts two threads, the worker and a render thread, and opens no audio device (`context.rs:204-258`).
- Live speech is played by the speaking party itself: the screen reader, SAPI's own output on Windows, AVSpeech's own on the Mac.
- An audio device is opened only by `la_device_open`, which only positional speech (`lv_speak_at`) needs. Do not call either. ATS opens the device for its footsteps (commit 241bcf00); that is ATS's own choice and ONI's sounds stay on the game's engine.
- Loading the library pulls in system frameworks (AVFoundation, AudioToolbox on the Mac; `ole32`, `avrt` on Windows) and does nothing with them.
- COM is initialised on Loadstar's own two threads on Windows, never on the game's thread.
- The render thread stays idle: nothing renders unless asked, and the warm-up after a probe does nothing for AVSpeech.

So nothing here touches FMOD or the game's output. ONI's own Mac stream opens an `AVAudioEngine` of its own, as it does in 1.8.2. Confidence: high, from the code.

## ATS commits on the speech files

WOTR's copies are the base. For these files the copy from WOTR did not arrive in 16b3e461 or 80a154dc but in 6af5804d, already adapted, so that commit is on the list. Only `src/Tts.cs` came in 16b3e461, as a placeholder.

### `src/Speech/*.cs`

- 6af5804d (2026-12-07), "Speech layer: Loadstar over Prism with a plain-Prism fallback". Ports WOTR's `SpeechManager`, `SpeechConfig`, `SpeechConfigRegistry`, `SpeechVoices`; adds the backend choice (`SpeechBackend`, `EnsureContext`, `SelectBackend`, `OpenLoadstar`, `LoadstarCannotSpeak`, the forced backend, `Describe`), a single chokepoint that strips rich text, taps the dev server and honours mute, and `PrismBackend` with `PrismNative`. Suggested: apply the selection logic, the chokepoint, `Describe` and the logging of refused lines. ATS's `PrismBackend.cs` and `PrismNative.cs`: not needed, ONI's own Prism backend takes that place. Dropping WOTR's events queue and positional speech: apply, ONI has no use for them.
- 1dc0b694 (2026-12-07), "Fix every review finding". The dev mute exists only in debug builds (`Muted`), and the moment it goes on, queued speech is cut (`MuteWatch`); `Context` becomes internal. Suggested: apply. ONI's dev server has the same automatic mute.
- 8e88ef6d (2026-12-07), "Mod menu: ... speech fallbacks ...". Adds `IFallbackBackend`, the SAPI-over-COM and clipboard fallbacks (`FallbackBackends.cs`, `ComDispatch.cs`), `FallbackFor`, the voice list's offers under a fallback, `LastRoute` for the dev tooling, each voice setting shown only when it applies; removes the spoken "voice changed" line. Suggested: apply the interface idea (one shape for every backend that is not Loadstar), `LastRoute`, and the "shown only when it applies" rule. The SAPI and clipboard backends and `ComDispatch.cs`: not needed, ONI's Prism backend reaches SAPI itself and they are not on the end state's list. The settings rows and the voice list screen belong to the settings layer.
- 606e2a2c (2026-12-07), "Mod menu: review fixes". SAPI with no voices installed counts as unavailable; a voice that refuses a setting still speaks; `Reacquire` removed, a reset under a fallback chooses again from the top. Suggested: apply the last one (it is part of the selection logic). The SAPI parts: not needed, with the SAPI backend.
- d0da0d75 (2026-12-07), "F9 restores the volume". The reset to the automatic voice also puts the volume back to its default, so a volume turned to nothing cannot keep the mod silent. Suggested: apply, if ONI gets the reset key.
- 4552015d (2026-12-07), "unused input members removed". Trims unused parts of `ComDispatch` and `PrismNative`; renames `ResetToPrism` to `ResetToAutomatic`; `Shutdown` clears `Default`. Suggested: apply the rename and the `Shutdown` line. The rest: not needed.
- 26010b06 (2026-12-08), "one speech configuration". Removes `SpeechConfigRegistry`, the events queue and the inherit logic; `SpeechConfig` becomes one config over the Speech settings; the fallback always uses output. Suggested: apply. ONI speaks through one voice.
- 7e87d0b0, 23b25630, a62da0a6 (2026-12-08). Rewrites of spoken text for ATS's goods, counts and timers, called from the chokepoint. Specific to ATS. ONI's `TextFilter` sits in that place.
- fba56bd9 and 5d9d6cac (2026-12-08). Brackets dropped from speech, then restored. They cancel out. Specific to ATS.
- 9d02ab1b (2026-12-09), "what one frame says is one utterance". The batch and `Flush` described above. Suggested: apply. It is on the end state's list.

### `src/Tts.cs`

- 16b3e461: the placeholder. Nothing to apply.
- 6af5804d: the facade calls `SpeechManager.Output` and `Silence`; stripping moved into the chokepoint. Suggested: apply.
- ce600e30 (2026-12-07): the comment now states the rule, interrupt only for a line that answers a key the player just pressed. Suggested: apply. It is ONI's rule word for word.

### `src/Audio/Loadstar/*.cs`

- 6af5804d: `Speech.cs` is WOTR's binding with rendering and positional speech removed; `Status.cs` holds the status enum, the exception and the check helper taken out of WOTR's `Native.cs`. Suggested: apply both. ONI needs neither navigation nor audio from Loadstar.
- 241bcf00 (2026-12-09): `Audio.cs` and `Geometry.cs`, for footsteps through Loadstar's output. Specific to ATS.

## Recommended files for `OniAccess/Speech/`

From WOTR, as the base:

- `SpeechManager.cs`, with the ATS pieces marked "apply" above, the Mac stream route, the Tolk forced backend, and the utterance check.
- `SpeechConfig.cs`, in ATS's single-config form.
- `SpeechVoices.cs`, plus the hash helper for ids.
- `Tts.cs` (WOTR keeps it at the source root).
- The binding: ATS's trimmed `Speech.cs` and `Status.cs`. WOTR and ATS keep them in `Audio/Loadstar`; in ONI `Audio` is the sonification folder, so a `Loadstar` folder under `Speech` reads better. The namespaces stay `Loadstar` and `Loadstar.Speech`.

From WOTR, not taken:

- `SpeechConfigRegistry.cs`: ATS deleted it, ONI has one voice.
- `SpeechVoicePicker.cs`: a settings screen piece, for the settings layer.
- `Native.cs` and `Audio.cs` of the binding, and `MacNative.cs` (the host does the preload in ONI).

From ONI's `legacy/`, carried with `git mv`:

- `TextFilter.cs` and `LineReview.cs`. `LineReview` calls `SpeechPipeline.SpeakInterrupt` in three places; those become `Tts.Speak(text, interrupt: true)`.
- `PrismBackend.cs`, as the fallback and, if the owner wants VoiceOver, as the VoiceOver route.
- `MacSystemVoiceBackend.cs`, `MacSpeechStream.cs`, `SpeechSamples.cs`, `ObjC.cs`: the gapless voice.
- `MacSpokenContent.cs`: the operating system's rate on the Mac.
- `TolkBackend.cs`, if the override stays.
- `IVoiceControl.cs`: the Prism backend and the Mac backend share it.
- `ISpeechBackend.cs`: the one shape for every backend that is not Loadstar. ATS's `IFallbackBackend` adds a name and a reason on failure; fold those in and keep one interface, not two.
- `SpeechOutputSelector.cs`, cut down to what is still used: `SpeechOutputMode` (the old settings file uses it), `Unset`, `VolumeDefault`, `ToUnit`, `ToPercent`, `PrimaryLanguage`, `VoicesForLanguage`, `FindVoice`, and `ApplySettings` for the two backends with voice control. Its `Start` becomes part of the manager's selection.
- Tests: `legacy/OniAccess.Tests/PrismMarshalTests.cs`, `SpeechOutputTests.cs`, `LineReviewTests.cs`, and the `TextFilter` tests inside `legacy/OniAccess.Tests/Program.cs`.

From ONI's `legacy/`, dropped:

- `SpeechEngine.cs`: the manager replaces it.
- `SpeechPipeline.cs`: the chokepoint and `Tts` replace it. Its duties to re-home are listed under the per-frame flush.
- `SpeechTicker.cs`: the module's tick stage replaces it.

For the host (`OniAccess/Mod.cs`, F1's own): load Loadstar beside Prism on the Mac and Windows; keep the Tolk branch.

## Log sites in the copied code, against ONI's rule

A suggestion for whoever ports `SpeechManager`; each is theirs to decide.

- WOTR `EnsureContext` catches (library missing, too old, failed to open) log an error and leave the mod mute. In ONI: no backend at all is an error. With a working fallback, see "Undecided".
- ATS "loadstar refused a line" and "(fallback) refused a line" are warnings, and the line is lost. In ONI a lost line is an error.
- ATS "speaking failed" and "silencing failed" are errors and carry on. Error in ONI too.
- ATS "reading the voice tree failed", "resolving the default voice failed", "naming the voice failed": the settings list or a log line is affected, speech is not. Warning.
- ATS "could not read (marker file)" and the unknown forced backend name: a testing aid. Warning.
- ATS dispose and close failures at shutdown: warning.
- ONI's own `PrismBackend` logs speak and stop failures as warnings (`PrismBackend.cs:358-377`). A failed speak is a lost line; by the rule it should be an error.

## Undecided

For the owner:

- VoiceOver. Keep speech through it (through ONI's Prism backend, with the open questions under point 2), or let a VoiceOver player hear the system voice from the start.
- The Tolk override. Keep or retire.
- By ear, on the Mac: the system voice through Loadstar alone against ONI's stream; Macaw through Loadstar against 1.8.2, especially silencing with a key while several lines are waiting.

For the orchestrator:

- The fallback against the error rule. If switching from Loadstar to Prism is `Log.Error`, the session ends and the fallback never serves the player. If it is `Log.Warn`, a broken Loadstar install can go unnoticed, as the install name problem above would have. A possible reading: the switch is a warning, and "no backend at all" and "a line was lost" are errors.
- Whether ONI gets WOTR's reset-to-automatic key.

For the tester, when Loadstar is in the game:

- `DllImport("loadstar")` resolves on the Mac after the install name fix.
- An interrupting line cuts speech under Macaw.
- Two Prism contexts in one process, if VoiceOver stays.
- What Prism's best backend is with VoiceOver on and off, Macaw off.
- At the Windows check: Loadstar with ONI's 0.18.2 `prism.dll`, NVDA's queue and interrupts, the unset rate against the control panel's rate.
