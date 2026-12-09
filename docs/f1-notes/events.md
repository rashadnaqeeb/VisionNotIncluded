# Events core: notes for F1

The event dispatcher core, in `OniAccess/Events/`. Core only: no game hooks, no Harmony patches, no concrete events, no keys. 38 tests in `OniAccess.Tests/Events/`.

## What is here

- `ModEvent.cs`: WOTR's event model. One instance per thing that happened.
- `EventDispatcher.cs`: WOTR's dispatcher. `Raise` collects, `Tick` takes up once per frame. ATS's pipeline, history, load gate and hush are attached here.
- `EventRegistry.cs`: WOTR's name for the class that builds the events' settings and answers "is this event on". The layout is ATS's (`EventSettings.cs`). It also holds the settings seam, `IEventSettings`.
- `EventPipeline.cs`: ATS's pipeline. Batching, collapsing, order, repeats.
- `EventTypes.cs`: ATS's types. `EventPlace`, `EventGroup`, `EventDef`, `EventLine`, `EventRecord`.
- `EventHistory.cs`: ATS's history.
- `EventsRegistration.cs`: the area's entry points. Empty except `Start`, `Tick` and `Dispose`, which run the dispatcher.
- `OniAccess/Strings/EventCoreStrings.cs`: two new strings, both settings labels. `STRINGS.ONIACCESS.EVENTS.SETTINGS` is "Game events" and `STRINGS.ONIACCESS.EVENTS.ANNOUNCE` is "Announce". Both texts are the ones ATS uses.

The pipeline, the types and the history use no Unity and no game type. The dispatcher and the registry use only the mod's own `STRINGS.ONIACCESS` strings. `EventsRegistration.Start` is the one place that touches Unity, for the clock.

## How WOTR and ATS were combined

None of these files exists in both mods. ATS deleted WOTR's `src/Events` in commit 80a154dc and wrote its own, so there was no ATS fix to carry onto a WOTR file. The combination is by design:

- From WOTR: the static `EventDispatcher` with `Raise(ModEvent)` and `Tick()`, the abstract `ModEvent` with `GetMessage()` and `Visible`, the registry that resolves an event's setting, the snapshot of the raised list in `Tick`, and the catch around one event's dispatch.
- From ATS: the pipeline, `EventDef`, `EventLine`, `EventPlace`, the history, the settings layout `events.<group>.<event>.enabled`, the hush.
- An event's line is asked for on the tick after it was raised (WOTR), then waits in the pipeline for the batch window (ATS).
- The switch is checked in the dispatcher before the line is asked for (WOTR's place for it). The pipeline no longer has an `Enabled` callback.

Left out of WOTR's files as game-specific: event sources (party, enemy, neutral), `Unit`, `Position` and positional playback, speech configurations per event, the maximum distance, the two-node settings layout with inheritance, discovery of event classes by reflection over an attribute, `EventBusAdapter`.

Changes from the originals that are not just names:

- `GetMessage()` returns a `string`, not WOTR's `Message`. I do not know whether `Message` is being ported. Mod text is a `LocString` here, so nothing needs lazy resolution.
- An event's kind is an `EventDef` passed to the `ModEvent` constructor, not an attribute on the class. An attribute cannot carry the label, and one class can then serve several kinds (ATS's `SayAs`).
- Labels are `Func<string>`, not a string key and not a `LocString`. The game replaces the object in a `LocString` field when a translation loads (`Localization.cs` line 588, `fieldInfo.SetValue`), so a `LocString` captured at registration goes stale. The function reads the field each time.
- `EventPlace` is a world id and a cell, not x and y.
- A group is an `EventGroup` object with its own label and order, not a string looked up in a fixed list.
- A history line is an `EventRecord`: text, time, place. The time is the dispatcher's clock when the line was spoken.
- The pipeline keys collapsing and repeats on the `EventDef` object, not on its key string. Two events with the same key in two groups were one event to ATS's pipeline.
- The batch window is 0.2 seconds (ATS has 0.25), from `rewrite-must-not-lose.md`.
- The pipeline's window test is `now < start + window`, not `now - start < window`. With 0.2 the second form is off by a rounding error at the exact boundary.
- The history does not strip rich text (ATS does). A history line is spoken again through the speech layer, where `TextFilter` sits.
- Everything is `public`. The module has no `InternalsVisibleTo` for the tests (only the host has), and adding one is not my file.
- WOTR's `Position` and ATS's `Place` are not the same thing (a world position for audio, a tile to jump to). I kept `Place`.

## ATS commit checklist

`src/Events/Core/EventPipeline.cs`:

- ee8be40f, the pipeline: applied.
- d19742e6, the repeat rule is per place: applied.
- 0cdd1e01, `DropPending`: applied. Its caller, the hush, is `EventDispatcher.Hush`.
- c8b673fd, `Raise` answers whether the line was taken: specific to ATS. It serves the autopause notice that ATS wraps around a waiting line. Here `Raise` returns nothing.

`src/Events/Core/EventTypes.cs`:

- ee8be40f, the types: applied, with the changes listed above.
- c8b673fd, `EventLine.Text` can be set while the line waits: specific to ATS, same reason. Here `Text` is read-only.

`src/Events/EventHistory.cs` (before f64d46f9 it was `EventHistoryBuffer.cs`):

- ee8be40f, the history buffer: applied in its final form.
- d19742e6, the cursor after a buffer switch: not needed. There are no buffers to switch between any more.
- 1fafec95, the jump goes to the newest event with a place: applied (`JumpPlace`).
- f1e97901, the history starts at the newest line: applied.
- f64d46f9, the line stepped to is kept until a new event: applied. This is the form ported.

`src/Events/EventSettings.cs`:

- ee8be40f, the layout, the group order, an event refused twice: applied, as `EventRegistry.Register` over `IEventSettings`.
- 66b1ad46, `AddOption` for a further setting of an event: applied in part. `EventRegistry.Path(def)` gives the event's category path. `AddOption` itself takes a `Setting`, which this checkout does not have. See "What F1 must wire". The `Counted` helper of the same commit was removed again by f160c81d and is not needed.
- f160c81d, removes `Counted`: not needed.

`src/Events/GameEvents.cs` (ATS's dispatcher; the base here is WOTR's):

- ee8be40f: applied in part. Applied: the pipeline and the history made in `Start`, queued speech, the registration of an event adding its switch. Specific to ATS: sessions that follow the game's services object, `EventScope` with `On`, `Every` and `Defer`, the two seconds of silence after a visit starts. ONI's events come from Harmony patches, which the events thread registers and undoes.
- d19742e6, `Quiet` while the game builds a town under its loading screen: applied as the load gate. Logging one failure once (`Forget`): not needed, because an error here ends the session.
- 0cdd1e01, `Hush`: applied.
- c8b673fd, `Say` answers the waiting line: specific to ATS.
- a1cf05d2, `evenAtStart` removed: specific to ATS.
- 4552015d, the `Main.Enabled` check removed from `Raise`: applied, in that there is no such check. See "Undecided".
- 29164ba3, the count text is a plural entry: not needed. The text is the existing `STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT`, "{0} x{1}".
- 5c7a61c0, a reload of the mod does not say standing alerts again: specific to ATS's sessions. The concern is real for ONI and belongs to the events thread: after a module reload the notification event must not announce the notifications already standing.
- f64d46f9, the history's type: applied.

`src/Events/EventsRegistration.cs`:

- ee8be40f, the entry points: applied as the shape of the file, plus `RegisterScreens` from the brief.
- fb3435ec, 1fafec95, f1e97901, 23721819, b2bb302e, 47a904c1, ad7d5293, f64d46f9: all about the history's keys (step back and on, jump to the place). Not in the core. The events thread registers them on the input layer.
- a1cf05d2, `GameFeeds.Reset`: specific to ATS.

Tests, `tests/EventPipelineTests.cs` and `tests/EventHistoryTests.cs`: every test is carried except one. "A waiting line can still be reworded" is specific to ATS (c8b673fd). The three tests about the switch and empty lines moved to the dispatcher's tests, where that rule now lives. Of the four settings tests, the path, the order and the refusal are carried against a fake `IEventSettings`; the `AddOption` test goes with F1's glue.

## Log sites

One catch in the whole core.

- `EventDispatcher.Dispatch`: an event's `Visible`, `GetMessage`, `Detail` or `Place` throws, or the event was never registered. `Log.Error`. The player loses that announcement. WOTR logs an error here and carries on, which under this mod's rule is the same call. The other events of the frame are still taken up.

Not caught, on purpose:

- `EventDispatcher.Start` throws when `Speak`, `Now` or `Loading` is not set. A wiring mistake should stop the module's load.
- `EventDispatcher.Raise(null)` throws at the caller, so the stack names who raised it.
- `EventRegistry.Register` throws on an event registered twice (ATS does the same).
- `EventRegistry.Enabled` throws on an event that was never registered. ATS treats that as "on".
- A `Speak` or settings delegate that throws is not caught. It leaves `Tick`.

## What F1 must wire

1. The settings seam. Write `OniAccess/Events/EventSettings.cs` once `OniAccess/Settings` is merged. This is a sketch against WOTR's names and is not compiled:

```csharp
using System;
using OniAccess.Settings;

namespace OniAccess.Events {
	internal sealed class EventSettings: IEventSettings {
		public void EnsureCategory(string path, Func<string> label, int sortPriority) {
			int dot = path.LastIndexOf('.');
			var parent = dot < 0 ? ModSettings.Root : ModSettings.GetCategory(path.Substring(0, dot));
			string key = path.Substring(dot + 1);
			if (parent.GetByKey(key) != null) return;
			parent.Add(new CategorySetting(key, key) { LabelProvider = label, SortPriority = sortPriority });
		}

		public Func<bool> AddBool(string categoryPath, string key, Func<string> label, bool defaultValue) {
			var setting = new BoolSetting(key, key, defaultValue) { LabelProvider = label };
			ModSettings.GetCategory(categoryPath).Add(setting);
			return () => setting.Value;
		}

		/// A further setting of one event, beside its switch (ATS's AddOption).
		public static T AddOption<T>(EventDef def, T setting) where T : Setting {
			ModSettings.GetCategory(EventRegistry.Path(def)).Add(setting);
			return setting;
		}
	}
}
```

   The path passed in is the full saved path, so the implementation must add nothing to it. The reader that `AddBool` returns must read the live setting on every call.

2. In `EventsRegistration.RegisterSettings`, before the first event registers: `EventRegistry.Settings = new EventSettings();`. As in ATS, `EventsRegistration.RegisterSettings` runs before `ModSettings.Initialize`, so saved switches load onto the registered ones.

3. In `EventsRegistration.Start`, before `EventDispatcher.Start()`:
   - `EventDispatcher.Speak = text => ...` the speech manager's queued event kind. It must queue and never interrupt.
   - `EventDispatcher.Loading = () => ...` the load gate. True while a save loads. The old rule is in `legacy/OniAccess/Util/LoadGate.cs`: closed from entering the game until the first unpause plus one second. The events thread owns the real gate; until then the delegate can be the old class or `() => false`.
   - `EventDispatcher.Now` is already set there, to `UnityEngine.Time.unscaledTimeAsDouble`.

4. From `ModuleMain`: `EventsRegistration.RegisterInput()`, `RegisterSettings()`, `RegisterScreens()` in their phases, `Start()` after the settings have loaded, `Tick()` every frame, `Dispose()` on unload. `Start` throws until item 3 is done, so do not call it before.

5. The mod menu needs ATS's rule that a category holding only one switch named "enabled" is shown as that switch under the category's name (`OnlySwitch` in ATS's `src/Screens/Mod/SettingNodes.cs`; `SettingsReset.cs` has the matching line). WOTR's menu does not have it. Without it every event is a group holding one "Announce" switch.

6. `test.sh` is not executable in git (mode 644). I ran it with `bash test.sh`.

## What the load gate does

Two delegates, set in `EventsCore.Prepare`:

- `Loading`: a scene is loading (`App.isLoading`) or the mod is switched off. Everything raised is dropped, answers to keys included; on every `Tick` what waits is dropped and the history is emptied. Places belong to one colony.
- `Settling`: from a load until the game has been unpaused for a second (`LoadGate`). An event raised now is dropped, unless its `EventDef` says `heldAtLoad: true`: then it waits, and is asked for its line and spoken once the game runs, batched and collapsed like any other. `RaiseAsAnswer` is not gated by it: a loaded save starts paused, and the keys the player presses then are answered.
- This follows 1.8.2: its patches for discoveries, diagnostics, world and trapped duplicants returned while the gate was closed, its notification announcer held what stood at load and spoke it one second after the first unpause, and its pause, speed and overlay lines were never gated.

## How to add an event

For the framework guide.

Declare the group once per topic and the event once, where your area's `RegisterSettings` runs (before the saved settings load):

```csharp
public static readonly EventGroup Colony = new EventGroup("colony", () => STRINGS.ONIACCESS.EVENTS.GROUP_COLONY, 1);

public static EventDef Saved;

public static void RegisterSettings() {
	Saved = EventRegistry.Register(new EventDef("saved", Colony, () => STRINGS.ONIACCESS.EVENTS.SAVED));
}
```

- The group's key and the event's key are the saved settings path, `events.colony.saved.enabled`. Do not rename either once released.
- The labels are functions that read the `LocString` field. Never pass the `LocString` itself; see above.
- The group's number is its place in the menu, lower first.
- Optional arguments of `EventDef`: `defaultOn: false` for an event that is off until the player wants it. `priority`: lower is spoken first among events that happen together; 0 is normal. `repeatSeconds`: the same text about the same place is not said again within that time.

That is the event's setting. Nothing else is needed for it: the switch appears under "Game events" in its group.

Raise it from your patch or your poll. When the text is known at that moment:

```csharp
EventDispatcher.Raise(Saved, STRINGS.ONIACCESS.EVENTS.SAVED_LINE);
EventDispatcher.Raise(Trapped, text, new EventPlace(worldId, cell), detail: tooltip);
```

When the text has to be worked out, or the event has a rule of its own, write a class:

```csharp
internal sealed class WorldDiscoveredEvent: ModEvent {
	private readonly WorldContainer _world;
	public WorldDiscoveredEvent(WorldContainer world) : base(MapEvents.WorldDiscovered) { _world = world; }
	public override string GetMessage() => string.Format(STRINGS.ONIACCESS.EVENTS.WORLD_DISCOVERED, _world.GetProperName());
	public override EventPlace? Place => new EventPlace(_world.id, Grid.PosToCell(_world.transform.position));
}

EventDispatcher.Raise(new WorldDiscoveredEvent(world));
```

- `GetMessage` runs on the dispatcher's next tick, not inside the game method that raised the event, so it reads the game after the game has finished. Hold a reference to the live object and read it there. Return null or an empty string to say nothing.
- `Visible` false drops the event. `Detail` is kept in the history after the line and is not spoken. `Silent` keeps the line without speaking it. `Unrecorded` speaks it without keeping it.
- `GetMessage` is not called for an event that is switched off.

What happens to the line:

- Batching: lines wait 0.2 seconds from the first one, so what the game fires together is said together.
- Collapsing: identical lines of one event in a batch become one line with a count, "Stress x3", in the words of `STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT`. The first place and the first detail among them are kept. For a notification, make the text its title and it collapses by title.
- Order: by priority, then by arrival.
- Speech: queued. An event never cuts off what is being said.
- Location: pass an `EventPlace` (world id and cell) when the event happened somewhere.
- History: every spoken line is kept, the last 200, with its time and its place. `EventDispatcher.History` has `Step(-1)` and `Step(1)`, `Current` and `JumpPlace`. The first step reads the newest line. The line stepped to stays the player's until a new event comes. `JumpPlace` is the place of the line stepped to, else the newest line with a place.

Rules:

- Never speak from a patch directly. `EventDispatcher.Raise` is the only way out, so every event queues, has a switch and is in the history.
- Nothing is announced while a save loads. Do not check for it yourself.
- Use the game's wording when it has one.
- Do not announce what a screen says. If a screen is about to say what waiting lines lead up to, `EventDispatcher.Hush(seconds)` drops them and keeps events quiet for that long.
- A patch is hooked and undone in the area's registration file. The dispatcher holds no hook.

## For the events thread

- The history's keys and the jump are not registered. ATS has them in `src/Events/EventsRegistration.cs`: step back, step on, jump the map cursor to `JumpPlace`. The strings for an empty history and for a line with no place come with them.
- The old announcer used a quiet window: each new notification restarted the 0.2 seconds, and the first batch after a load waited one second. The pipeline has ATS's rule, a fixed window from the first line, so a steady stream cannot hold speech back for ever.
- The old announcer read the tracker's standing groups at flush time, so "x3" was the number standing. The pipeline counts the identical lines of one batch.
- ATS's `Resumed`: see commit 5c7a61c0 above.

## Undecided

- The mod's on and off toggle. WOTR's dispatcher drops events while the mod is disabled. This host has no such flag yet. If speech is silent while the mod is off, events are still kept in the history. If they should not be, `Raise` needs the check.
- `string` or `Message` for `GetMessage`, if F1 ports `Message`.
- Whether the history's time should be the real clock (as now) or the game's cycle time. It is whatever `EventDispatcher.Now` is; a second delegate would be needed for both.
