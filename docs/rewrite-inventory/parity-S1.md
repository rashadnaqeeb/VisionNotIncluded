# Parity: S1 Side screens one (plain sliders, checkboxes, thresholds, logic settings)

S1 owns the typed configuration sections for 30 side screen classes: ActiveRange, Alarm, Automatable, ButtonMenu, CapacityControl, CheckboxListGroup, CometDetector, ConfigureConsumer, Counter, CritterSensor, DoorToggle, DualSlider, FewOption, HighEnergyParticleDirection, IntSlider, LimitValve, LogicBitSelector, LogicBroadcastChannel, MultiSlider, NToggle, PlayerControlledToggle, ProgressBar, SingleCheckbox, SingleSlider, TemperatureSwitch, ThresholdSwitch, TimeRange, Timer, TurboMode and Valve, plus the patch that stops the switch screen's own Return handling. Per-class detail (fields, old reader, quirks) is in F2's `side-screens.md`; this list is what a player can do and hear.

## Where these screens live

- Each active side screen in the details screen's Configuration tab is one section, headed by the screen's `GetTitle()`. (legacy/OniAccess/Handlers/Screens/Details/ConfigSideTab.cs:31)
- A title that starts with "MISSING" is replaced by the screen's first visible text; the radbolt generator's progress bar screen needs this. (legacy/OniAccess/Handlers/Screens/Details/ConfigSideTab.cs:40; commit 7010884)
- Several screens can show for one building, each its own section: a Critter Sensor shows the threshold screen and the critter and egg toggles; a Radbolt Generator shows direction, threshold slider and progress bar. (game IsValidForTarget methods)
- Changes: each class gets a typed section and the generic walker goes; Workshop side screens get a small generic reader that says it is unverified. (rewrite-end-state.md "Details and side screens")

## Keys inside a side screen section

- Up and Down move between controls. (legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs:202; README "Details screen")
- Tab and Shift+Tab cycle within the current details section; Ctrl+Tab and Ctrl+Shift+Tab jump between sections. (README "Details screen")
- Changes: Tab and Shift+Tab move between the parts of a screen, and each details tab is a Tab stop. (rewrite-end-state.md "Menus", "Details and side screens")
- Enter on a toggle, checkbox or button presses it; the new state is spoken on the next frame, after the game has updated. (DetailsScreenHandler.cs:165 to :176, :458; commit 12464a5)
- Enter on a slider re-reads it. (DetailsScreenHandler.cs:178)
- Enter on a picker (a collapsed radio group) moves to the next option. (DetailsScreenHandler.cs:194)
- Enter on a text or number field starts editing and says "editing" and the current text; Enter again confirms; Escape cancels and says "cancelled" with the old text. (DetailsScreenHandler.cs:182; legacy/OniAccess/Input/TextEditHelper.cs:20, :131, :142)
- Left and Right on a slider change it by a step (see Sliders). (DetailsScreenHandler.cs:226, :246)
- Left and Right on a picker select the previous or next option, wrapping at both ends; the option is pressed through its own control, and the new value is spoken on the next frame. (DetailsScreenHandler.cs:289 to :306; README "Dropdowns and radio groups")
- Enter on a disabled control plays the game's "Negative" sound and says "unavailable". (DetailsScreenHandler.cs:159; changes.md "Disabled buttons and toggles are now navigable")
- Escape closes the details screen. (DetailsScreenHandler.cs:362)

## Sliders (README "Sliders")

- Left and Right adjust. Plain is level 0, Shift level 1, Ctrl level 2, Ctrl+Shift level 3. (legacy/OniAccess/Input/InputUtil.cs:93; README "Sliders")
- On Mac the Ctrl of these steps is Option. (legacy/OniAccess/Input/InputUtil.cs:30, :94; changes.md "Option replaces Ctrl only with arrow keys and Space")
- A whole-number slider steps 1, 10, 100 or 1000. (InputUtil.cs:72, :78; legacy/OniAccess/Widgets/SliderWidget.cs:38)
- Any other slider steps 1%, 10%, 25% or 50% of its range. (InputUtil.cs:73, :85; SliderWidget.cs:41)
- The result is clamped to the slider's minimum and maximum. (SliderWidget.cs:46)
- After every press one of three game sounds plays: "Slider_Boundary_Low" when at the minimum moving down, "Slider_Boundary_High" when at the maximum moving up, otherwise "Slider_Move". (SliderWidget.cs:57; DetailsScreenHandler.cs:262; README "A boundary sound plays at minimum and maximum values")
- When the value changed, the slider line is spoken again, interrupting, without its tooltip. Nothing is spoken when it did not change. (DetailsScreenHandler.cs:264 to :269)
- The mod sets the slider's value and then invokes its `onMove`, because most of these screens apply a value only from `onMove`, `onDrag` or `onReleaseHandle`: SingleSlider, IntSlider, DualSlider, MultiSlider (through `SliderSet`), CapacityControl, Valve, LimitValve, ThresholdSwitch. (DetailsScreenHandler.cs:250 to :260; commit 23681a7; game SliderSet.SetupSlider)
- ActiveRange, Timer, TimeRange and TemperatureSwitch apply through `onValueChanged`, which setting the value fires; `onMove` is harmless there. (game sources)
- Changes: `onMove` is the end state's named allowed bypass for sliders. (rewrite-end-state.md "Where calling the game directly is allowed")
- Generic slider line: "label, value, slider". The label is re-read live, with `ForceMeshUpdate` first. (legacy/OniAccess/Widgets/SideScreenWalker.cs:218; commit f626dab)
- Generic value format: an integer for a whole-number slider; a game-formatted percent when the range is within 0 to 100 and the maximum is above 1; otherwise one decimal place. (legacy/OniAccess/Widgets/WidgetOps.cs:246; commit 6e40493)
- The guess is wrong for the threshold and meter valve sliders (spoken as slider position, not the setting) and for the timer in cycles mode (spoken as a percent). The typed sections must format from the game's own value and units. (see "Gaps carried as known faults")

## Spoken words for states

- Toggles: "label, on" or "label, off". (SideScreenWalker.cs:243 to :248)
- A MultiToggle with four states: "selected", "disabled", "selected, disabled" or "off"; with two or three states: "off", "on" or "mixed". (WidgetOps.cs:221)
- Pickers: "group label, selected option", sometimes with a description after. (SideScreenWalker.cs:865)
- Number and text fields: "label, value units, input field". (SideScreenWalker.cs:302, :332)
- A disabled control has "unavailable" appended. (WidgetOps.cs:16)
- Tooltips are spoken with the item on arrival, except where a reader suppresses them, and a tooltip sentence that repeats the item's text is dropped. (DetailsScreenHandler.cs:129; WidgetOps.cs:79 to :127)
- With the Verbose setting on, a role word is added ("slider", "toggle", "picker"); sliders then say "slider" twice. (legacy/OniAccess/Widgets/WidgetSpeech.cs:27; SideScreenWalker.cs:221)
- Changes: role words stay behind the verbosity setting with today's default; tooltips stay spoken with the item. (rewrite-end-state.md "Speech, events, settings", "Menus")

## Single sliders and slider sets

- Buffer and Filter gates, Sick Bay, Manual Generator, Space Heater, radbolt thresholds and the like: one slider and one number field per slider set; the min, max and units labels are not spoken separately. (legacy/OniAccess/Widgets/SideScreenOverrides.cs:2748; commit 58b4989)
- Single slider line: game slider title, value, "slider". (SideScreenOverrides.cs:2758)
- Single slider number field: units, value, "input field", for example "%, 50, input field". (SideScreenOverrides.cs:2772)
- Valve: slider line "flow per second in grams, slider", for example "500 g/s, slider", formatted with the game's mass formatter. (SideScreenOverrides.cs:2868 to :2876; commit f4957e6; changes.md "Fix valve side screen reading flow rate as a percentage")
- Valve: number field line "value units, input field"; the field is in grams per second. (SideScreenOverrides.cs:2880 to :2889; commit efdfce4)
- Storage capacity (storage bins, fridges, ration boxes, tanks): generic slider and number field; changing the slider updates the field through `onMove`. (SideScreenWalker.cs:202, :284; DetailsScreenHandler.cs:251)
- Meter valves (Liquid and Gas Meter Valve, Conveyor Meter): generic reading of the amount line, the reset button, the slider, min and max lines and the number field. (SideScreenWalker.cs; game LimitValveSideScreen)
- Smart Battery, smart reservoirs, Smart Storage Bin, massage table: two generic sliders and two number fields with their game labels. (SideScreenWalker.cs; commit 78e5e01)
- IntSlider, DualSlider: no building in the game uses them; MultiSlider only the debug light generator. (game source search)

## Threshold and logic sensors

- Threshold sensors (Atmo, Thermo, Hydro, wattage, germ, mass, light, radiation, radbolt, critter count, pipe sensors): the current value line, one picker for Above and Below, the slider and the number field. (SideScreenWalker.cs; game ThresholdSwitchSideScreen)
- The Above and Below picker reads the choice from the toggles' image state, because `isOn` is the opposite of the choice on this screen. (SideScreenWalker.cs:714; commit 907f252)
- The threshold screen's four mouse-only step buttons are not listed. (SideScreenWalker.cs:777; commit 8ff4907)
- Signal Counter: the default reading, with "Advanced Mode, on/off" read from the counter itself. (SideScreenOverrides.cs:1940; commit 30e7ea8)
- Timer Sensor: generic reading of the mode button, reset button, two duration sliders and fields, and labels. (SideScreenWalker.cs; commits 8ff4907, a946421)
- Cycle Sensor: two generic sliders, Activation Time and Active Duration, whose labels are re-read live. (SideScreenWalker.cs:219; commit f626dab)
- Critter Sensor: "Count Critters, on/off" and "Count Eggs, on/off", game labels, state from the sensor, tooltips not spoken. (SideScreenOverrides.cs:1244; commit e99492b)
- Ribbon Reader and Ribbon Writer: one row per bit, "Bit n", then "selected" for the chosen bit, then "Green" or "Red" for that bit's signal; Enter selects the bit. (SideScreenOverrides.cs:2296; commit 30e7ea8)
- Automation Receiver (Spaced Out): generic reading of the channel rows and their range text. (SideScreenWalker.cs; game LogicBroadcastChannelSideScreen)
- Automated Notifier: name and tooltip text fields, pause and zoom toggles, and one picker "Select the visual and aural style of the notification" with the options "Boing boing!", "Pop!", "AHH!" in that order. (SideScreenOverrides.cs:189 to :265; commit 24f1921)
- Automated Notifier: the selected type comes from the notifier itself; with no type set the picker says the first option and cycling starts from it. (SideScreenOverrides.cs:253; DetailsScreenHandler.cs:331 to :340)

## Checkboxes and switches

- Critter Drop-Off auto-wrangle and Spaced Out telescope checkboxes: generic toggle with the game's label and tooltip. (SideScreenWalker.cs:227; game SingleCheckboxSideScreen)
- Conveyor Loader and Receptacle "Allow Manual Use": generic toggle; the description line is read too. (SideScreenWalker.cs:63, :227; commit 8fcd207)
- Liquid Tepidizer turbo mode: generic MultiToggle "TURBO MODE, on/off". (SideScreenWalker.cs:254)
- Switch, Signal Switch, unwired Power Shutoff: one toggle named by the screen title, "on" or "off" as the switch will be once any request made while paused applies; Enter presses the game's button. (SideScreenWalker.cs:342 to :366; commit a34982e)
- The switch screen's own per-frame Return polling is switched off while the mod is on, so Enter toggles once, not twice. (legacy/OniAccess/Patches/SideScreenPatches.cs:11; commit a34982e; rewrite-end-state.md "Kept": "the side-screen Enter double toggle")
- Story and quest checklists (fossil dig sites, the hermit's house, geothermal plant): the description, then one drillable line per group; inside, "met" or "not met", the item, and its tooltip. (SideScreenOverrides.cs:1684; commits aec7e8a, 5bd415b)
- Changes: "drillable" lines become submenus or table rows on the graph. (rewrite-end-state.md "From ATS": submenus)

## Pick one of a few

- Ice Maker, Water Cooler: one picker, "title, option, option's tooltip". (SideScreenOverrides.cs:626; commit f892a1f)
- Spice Grinder: one picker "Select spice, spice name", or the game's "No recipe selected" when none; then a line with the chosen spice's description. (SideScreenOverrides.cs:2790; commits 62d4f14, a068b20; changes.md "Add Spice Grinder recipe selection screen")
- Space Scanner: one picker over "Meteor Showers", rockets, and in Spaced Out "Interplanetary Payloads". (SideScreenOverrides.cs:2196; commit c934ee8)
- Doors: one picker over Open, Auto, Lock with the game's state description after it; Auto is absent when the door does not allow it. (SideScreenWalker.cs:803, :895; commits 5b559ff, dd82a38)
- Radbolt direction: eight buttons "up", "up left", "left", "down left", "down", "down right", "right", "up right", in the game's order; the chosen one is "selected, direction". (SideScreenOverrides.cs:1277 to :1309; commits e99492b, b0d72c1)
- NToggle: "selected, name" or "queued, name" per option, then the description. No building uses it today. (SideScreenOverrides.cs:2241; commit c934ee8)

## Buttons and readouts

- Button menus (rocket modules, Gravitas lockers, story traits, the Mini-Pod): one button each with the game's text and tooltip; disabled ones say "unavailable". (SideScreenWalker.cs:368; WidgetOps.cs:16; commit e7407d8)
- Radbolt Generator progress: one line "stored/threshold", read live. (SideScreenOverrides.cs:2781; commit 7010884)

## Game quirks the code works around

- Setting `KSlider.value` does not fire `onMove`; most of these screens apply only from it. (DetailsScreenHandler.cs:250)
- Threshold switch: `KToggle.isOn` is inverted; use the image state or the target. (commit 907f252)
- Counter advanced mode, critter sensor, notifier pause and zoom: state is a checkmark image, not `isOn`. (commits 30e7ea8, e99492b)
- Ribbon bit and notifier type MultiToggles: state 0 is the selected one. (commits 30e7ea8, 24f1921)
- Notifier default type is none of the three. (commit 24f1921)
- Notifier type buttons, radbolt direction buttons and the switch button have no text. (commits 24f1921, e99492b, a34982e)
- `GetParsedText` of a label the game rewrote this frame is stale until `ForceMeshUpdate`. (commit f626dab)
- The switch screen polls Return itself. (commit a34982e)
- Progress bar screen's title key is missing. (commit 7010884)
- Spice Grinder's title is the generic "Configure Building". (commit a068b20)
- Valve flow is kilograms per second on the slider and grams per second in the field. (game ValveSideScreen; commit f4957e6)

## Gaps carried as known faults (not to reproduce)

- Threshold sensors and meter valves speak the slider's 0 to 100 position as a percent, not the threshold or limit; after an adjustment the real value is not spoken. (SideScreenWalker.cs:221; WidgetOps.cs:253; game NonLinearSlider)
- Timer Sensor in cycles mode speaks 1 cycle as "1%". (WidgetOps.cs:253; game TimerSideScreen `maxCycles = 10`)
- Cycle Sensor speaks the slider as a 0 to 1 decimal. (WidgetOps.cs:257)
- Single sliders speak no units on the slider line, and units before the value on the field line. (SideScreenOverrides.cs:2761, :2775)
- Smart Battery and similar: a step the game refuses (activate below deactivate) is silent. (DetailsScreenHandler.cs:264; game ActiveRangeSideScreen)
- Notifier pause and zoom state is probably misread. (SideScreenWalker.cs:714; game AlarmSideScreen)
- Notifier with no type says "Boing boing!" as selected.
- Automation Receiver never says which asteroid a channel is on.
- Ribbon screens do not read the reader or writer description or the building's own signal.
- Doors do not mark a pending change in the picker value, and cycling queues a change at each step.
- Changes: disabled controls are listed and say why when the game gives a reason. (rewrite-end-state.md "Menus")

## Related readout owned elsewhere

- The I key and the entity picker read a building's settings in one line from the same components: threshold with direction, activation range, single slider with units, valve flow, meter valve limit (units or mass), radbolt fuel capacity, Storage Tile item and fill, counter max and advanced mode, timer on and off durations, cycle sensor start and duration as percents, critter and egg counting, ribbon bits that are on, notifier name, broadcast channel, radbolt direction, automation only. A section and this readout should agree on formatting. (legacy/OniAccess/Handlers/Tiles/BuildingSettings.cs:68 to :385; changes.md "Building settings now read after the building's tooltip readout")

## Mod strings used

- `ONIACCESS.STATES`: ON, OFF, SELECTED, QUEUED, MIXED, DISABLED, CONDITION_MET, CONDITION_NOT_MET, SLIDER, INPUT_FIELD. (legacy/OniAccess/OniAccessStrings.cs:338)
- `ONIACCESS.FABRICATOR.UNAVAILABLE`. (WidgetOps.cs:19)
- `ONIACCESS.SIDESCREENS.SELECT_SPICE`. (SideScreenOverrides.cs:2821)
- `ONIACCESS.SCANNER.DIRECTION_UP` and its seven siblings, for radbolt direction. (SideScreenOverrides.cs:1278)
- Game strings used directly: `LOGICALARMSIDESCREEN.TOOLTIPS.TYPE`, `BUILDINGS.PREFABS.LOGICCRITTERCOUNTSENSOR.COUNT_CRITTER_LABEL` and `COUNT_EGG_LABEL`, `LOGICBITSELECTORSIDESCREEN.BIT`, `STATE_ACTIVE`, `STATE_INACTIVE`, `FABRICATORSIDESCREEN.NORECIPESELECTED`.
