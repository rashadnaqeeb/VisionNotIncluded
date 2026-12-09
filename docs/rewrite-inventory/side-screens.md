# Side screens

Every side screen class in the game, with the old code that read it, what that code knew, and the buildings that show it, so the tester can place an example. Grouped into the families of threads S1, S2 and S3. F2 drafted this with one reader per family; each entry was checked against `~/oni-rig/game-source` (build U60-766861) and `legacy/`.

## Count

- 89 classes derive from `SideScreenContent`, directly or through another class. The end state's figure of 87 came from an older build.
- One is abstract: `SingleItemSelectionSideScreenBase` (the base of `FilterSideScreen` and `SingleItemSelectionSideScreen`).
- Four more derive through a concrete class: `IncubatorSideScreen`, `PlanterSideScreen` and `SpecialCargoBayClusterSideScreen` from `ReceptacleSideScreen`.
- Several are never shown in normal play: `NoConfigSideScreen`, `RoleStationSideScreen` (`IsValidForTarget` is always false), `TagFilterScreen`, `ConditionListSideScreen`, `HabitatModuleSideScreen`, and screens only debug or deprecated buildings use (see each entry). The registration test must allow for these, and for the abstract class.
- `MinionTodoSideScreen` is shown in the Errands tab, not Configuration.
- In the old code, 41 classes had a hand-written override in `legacy/OniAccess/Widgets/SideScreenOverrides.cs`, 42 relied on the generic walker in `legacy/OniAccess/Widgets/SideScreenWalker.cs` alone, and the rest were not read by either.

## Index

One line per class: family, then how the old code read it.

- `AccessControlSideScreen`: S2, hand-written override.
- `ActiveRangeSideScreen`: S1, generic walker only.
- `AlarmSideScreen`: S1, hand-written override.
- `ArtableSelectionSideScreen`: S3, hand-written override.
- `ArtifactAnalysisSideScreen`: S3, generic walker only.
- `AssignPilotAndCrewSideScreen`: S3, hand-written override.
- `AssignableSideScreen`: S2, hand-written override.
- `AutoPlumberSideScreen`: S3, generic walker only.
- `AutomatableSideScreen`: S1, generic walker only.
- `BaseGameImpactorImperativeSideScreen`: S3, hand-written override.
- `BionicSideScreen`: S2, hand-written override.
- `ButtonMenuSideScreen`: S1, generic walker only.
- `CapacityControlSideScreen`: S1, generic walker only.
- `CargoModuleSideScreen`: S3, generic walker only.
- `CheckboxListGroupSideScreen`: S1, hand-written override.
- `ClusterDestinationSideScreen`: S3, hand-written override.
- `ClusterGridWorldSideScreen`: S3, generic walker only.
- `ClusterLocationFilterSideScreen`: S3, generic walker only.
- `CometDetectorSideScreen`: S1, hand-written override.
- `CommandModuleSideScreen`: S3, hand-written override.
- `ComplexFabricatorSideScreen`: S2, hand-written override.
- `ConditionListSideScreen`: S3, hand-written override.
- `ConfigureConsumerSideScreen`: S1, hand-written override.
- `CounterSideScreen`: S1, hand-written override.
- `CritterSensorSideScreen`: S1, hand-written override.
- `DispenserSideScreen`: S2, hand-written override.
- `DoorToggleSideScreen`: S1, generic walker only.
- `DualSliderSideScreen`: S1, generic walker only.
- `FewOptionSideScreen`: S1, hand-written override.
- `FilterSideScreen`: S2, hand-written override.
- `FlatTagFilterSideScreen`: S2, generic walker only.
- `GeneShufflerSideScreen`: S3, generic walker only.
- `GeneticAnalysisStationSideScreen`: S3, hand-written override.
- `GeoTunerSideScreen`: S3, hand-written override.
- `HabitatModuleSideScreen`: S3, not read.
- `HarvestModuleSideScreen`: S3, generic walker only.
- `HighEnergyParticleDirectionSideScreen`: S1, hand-written override.
- `IncubatorSideScreen`: S2, hand-written override.
- `IntSliderSideScreen`: S1, generic walker only.
- `LaunchButtonSideScreen`: S3, generic walker only.
- `LaunchPadSideScreen`: S3, generic walker only.
- `LimitValveSideScreen`: S1, generic walker only.
- `LogicBitSelectorSideScreen`: S1, hand-written override.
- `LogicBroadcastChannelSideScreen`: S1, generic walker only.
- `LoreBearerSideScreen`: S3, generic walker only.
- `LureSideScreen`: S2, hand-written override.
- `MinionTodoSideScreen`: S2, read as the Errands tab, not the walker.
- `MissileSelectionSideScreen`: S2, generic walker only.
- `ModuleFlightUtilitySideScreen`: S3, hand-written override.
- `MonumentSideScreen`: S3, hand-written override.
- `MultiSliderSideScreen`: S1, generic walker only.
- `NToggleSideScreen`: S1, hand-written override.
- `NoConfigSideScreen`: S3, not read.
- `OwnablesSidescreen`: S2, hand-written override.
- `PixelPackSideScreen`: S3, hand-written override.
- `PlanterSideScreen`: S2, hand-written override.
- `PlayerControlledToggleSideScreen`: S1, generic walker only.
- `PrinterceptorSideScreen`: S3, generic walker only.
- `ProgressBarSideScreen`: S1, hand-written override.
- `RailGunSideScreen`: S3, generic walker only.
- `ReceptacleSideScreen`: S2, generic walker only.
- `RelatedEntitiesSideScreen`: S3, hand-written override.
- `RemoteWorkTerminalSidescreen`: S3, hand-written override.
- `ResearchSideScreen`: S3, generic walker only.
- `RocketInteriorSectionSideScreen`: S3, generic walker only.
- `RocketModuleSideScreen`: S3, hand-written override.
- `RocketRestrictionSideScreen`: S3, hand-written override.
- `RoleStationSideScreen`: S2, not read.
- `SealedDoorSideScreen`: S3, generic walker only.
- `SelfDestructButtonSideScreen`: S3, generic walker only.
- `SingleCheckboxSideScreen`: S1, generic walker only.
- `SingleItemSelectionSideScreen`: S2, hand-written override.
- `SingleItemSelectionSideScreenBase`: S2, abstract base, never shown itself.
- `SingleSliderSideScreen`: S1, hand-written override.
- `SpecialCargoBayClusterSideScreen`: S2, generic walker only.
- `SuitLockerSideScreen`: S2, generic walker only.
- `SummonCrewSideScreen`: S3, generic walker only.
- `TagFilterScreen`: S2, not read.
- `TelepadSideScreen`: S3, hand-written override.
- `TelescopeSideScreen`: S3, generic walker only.
- `TemperatureSwitchSideScreen`: S1, generic walker only.
- `TemporalTearSideScreen`: S3, generic walker only.
- `ThresholdSwitchSideScreen`: S1, generic walker only.
- `TimeRangeSideScreen`: S1, generic walker only.
- `TimerSideScreen`: S1, generic walker only.
- `TreeFilterableSideScreen`: S2, hand-written override.
- `TurboModeSideScreen`: S1, generic walker only.
- `ValveSideScreen`: S1, hand-written override.
- `WarpPortalSideScreen`: S3, generic walker only.

## S1: plain sliders, checkboxes, thresholds, logic settings

Thirty classes. Game sources are `~/oni-rig/game-source/Assembly-CSharp/<Class>.cs`. Old readers are `legacy/OniAccess/Widgets/SideScreenOverrides.cs` (an override, registered at lines 10 to 50) or `legacy/OniAccess/Widgets/SideScreenWalker.cs` (the generic walker). The details screen code that acts on what they emit is `legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs`.

How the generic walker reads a control, used below as "walker branch":

- Slider branch (`SideScreenWalker.cs:202`): any `KSlider` (including `NonLinearSlider`). Label is the first active child `LocText`, else a direct `LocText` on a preceding then following sibling, else the same search one level up. Speech is "label, value, slider", with `ForceMeshUpdate` on the label first (`:219`). Value is `WidgetOps.FormatSliderValue` (`WidgetOps.cs:246`): whole-number sliders as an integer; else a percentage through `GameUtil.GetFormattedPercent` when min is at least 0 and max is above 1 and at most 100; else one decimal place.
- Toggle branch (`:227`): `KToggle`, same label search, state "on" or "off" from `IsToggleActive` (`:714`): `ImageToggleState.GetIsActive()` on the toggle itself when present, else `isOn`.
- MultiToggle branch (`:254`): `MultiToggle`, same label search, state from `WidgetOps.GetMultiToggleState` (`WidgetOps.cs:221`): with 4 states, 1 or 3 is "selected" and 2 or 3 "disabled"; otherwise 0 "off", the last state "on", anything between "mixed". A `MultiToggle` is dropped as redundant when any active sibling contains a `KToggle` or an earlier active sibling has a `MultiToggle` (`:564`).
- Number field branch (`:284`): `KNumberInputField`, label from a sibling `LocText`, units from the first following sibling `LocText` that is not itself followed by a widget. Speech "label, text units, input field".
- Text field branch (`:317`): `KInputField`, sibling label, "label, text, input field".
- Button branch (`:342`): `KButton`, label from the child `LocText`, else the side screen's `GetTitle()` (`:749`). Has a special case for `PlayerControlledToggleSideScreen`.
- Label branch (`:384`): any other `LocText` with visible text becomes a plain line; labels claimed by a control are removed afterwards (`:79`).
- Skipped by name (`:769`): names containing "Scrollbar", "Drag", "Resize", or starting "increment", "decrement", "Inc ", "Dec ".
- Radio collapse (`:803`): two or more consecutive `KToggle` items with the same parent, exactly one active, become one picker labelled with the screen's `GetTitle()`; it speaks "title, selected member", then the first "orphan" `LocText` anywhere in the screen that no item claimed (`:895`).
- A second pass walks the screen's own children outside `ContentContainer`, skipping names containing "Title", "Header" or "CloseButton" (`:63`, `:786`).

### Single sliders and slider sets

#### SingleSliderSideScreen
- Shown for: any object with an `ISingleSliderControl` (component or state machine) whose `GetSliderMin(0) != GetSliderMax(0)`, except the Hydrogen, Natural Gas, Petroleum and Dev generators and a dead reactor. Implementers: `Clinic`, `ManualGenerator`, `EnergyGenerator`, `SpaceHeater`, `LogicGateBuffer`, `LogicGateFilter`, `OilWellCap`, `HighEnergyParticleSpawner`, `HEPBattery`, and dev buildings. Example: BUFFER Gate (base game), title "Buffer Time", 0.1 to 200 seconds.
- Old reader: override `WalkSingleSlider` (`SideScreenOverrides.cs:2748`), commit 58b4989.
- What the old code knew:
  - Reads each `SliderSet` in `sliderSets` directly, so the min, max and units labels are not spoken as stray lines (58b4989).
  - Slider line: `targetLabel` text (the game sets it from `SliderTitleKey`), the formatted value, "slider" (`:2758`).
  - Number field line: units label first, then the field text, then "input field" (`:2772`), for example "%, 50, input field".
  - Adjusting the slider invokes the slider's `onMove` (`DetailsScreenHandler.cs:250`), because `SliderSet` only listens to `onReleaseHandle`, `onDrag`, `onMove` and `onPointerDown`; setting `value` alone never reaches `ISliderControl.SetSliderValue`.
- Game controls: `sliderSets[i].valueSlider` (`KSlider`), `sliderSets[i].numberInput` (`KNumberInputField`, applies on `onEndEdit`), `sliderSets[i].targetLabel`, `unitsLabel`, `minLabel`, `maxLabel`; the handle's `ToolTip` holds `GetSliderTooltip(index)`. Target: private `target` (`ISingleSliderControl`), `SliderUnits`, `SliderDecimalPlaces(i)`, `GetSliderValue(i)`.
- Gaps:
  - The slider line has no units; the units are only on the number field line, and there before the value.
  - Values go through the percentage guess. Percent sliders (0 to 100, units "%") come out right; a radbolt threshold reads as a bare number with one decimal.
  - With the Verbose setting on, "slider" is said twice: once from the speech function, once as the role tag (`Widgets/WidgetSpeech.cs:29`).

#### IntSliderSideScreen
- Shown for: an `IIntSliderControl` component or state machine. No class in the game implements `IIntSliderControl` (grep of game source), so nothing shows it.
- Old reader: walker only: slider branch per `SliderSet` plus number field branch; min, max and units labels would be stray label lines (the problem 58b4989 fixed for SingleSlider).
- What the old code knew: nothing specific.
- Game controls: as SingleSlider; `OnSpawn` forces `valueSlider.wholeNumbers = true`.
- Gaps: untestable in the current game.

#### DualSliderSideScreen
- Shown for: an `IDualSliderControl` component. No implementer in the game.
- Old reader: walker only, as IntSlider.
- What the old code knew: nothing specific.
- Game controls: `sliderSets` as SingleSlider.
- Gaps: untestable in the current game.

#### MultiSliderSideScreen
- Shown for: an `IMultiSliderControl` with `SidescreenEnabled()`. Only `DevLightGenerator` implements it, a debug building.
- Old reader: walker only: slider branch and number field branch per runtime row; labels from neighbours.
- What the old code knew: nothing specific.
- Game controls: private `sliderSets` and `liveSliders`, built in `Refresh` from `target.sliderControls`; each row's `HierarchyReferences` has "Slider", "NumberInputField", "TargetLabel", "UnitsLabel", "MinLabel", "MaxLabel". Rows beyond the target's count are deactivated, not destroyed.
- Gaps: min and max labels would be stray lines; only reachable with debug buildings.

#### CapacityControlSideScreen
- Shown for: an `IUserControlledCapacity` (component or state machine) with `ControlEnabled()`: storage bins, refrigerators, ration boxes, fuel and oxidizer tanks, cargo bays, bottlers, Storage Tile, critter capacity trackers and others. Example: Storage Bin (base game).
- Old reader: walker only: slider branch on `slider`, number field branch on `numberInput` with `unitsLabel` as units.
- What the old code knew: `onMove` is invoked after an adjustment; the code comment there names this screen as the reason (`DetailsScreenHandler.cs:251`, commit 23681a7). Without it the capacity and the text field do not change.
- Game controls: private `slider` (`KSlider`, `onMove` calls `UpdateMaxCapacity`), private `numberInput` (`KNumberInputField`, one decimal, applies on `onEndEdit`), private `unitsLabel`; target `UserMaxCapacity`, `MinCapacity`, `MaxCapacity`, `CapacityUnits`.
- Gaps: the slider's label is whatever `LocText` the walker finds next to it (unconfirmed); the value is spoken without units; on a range above 100 it is a one-decimal number, and the plain step is 1% of the range unless the prefab marks it whole-number.

#### ValveSideScreen
- Shown for: a `Valve` component. Example: Gas Valve or Liquid Valve (base game).
- Old reader: override `WalkValve` (`SideScreenOverrides.cs:2850`), commits f4957e6 and efdfce4.
- What the old code knew:
  - The slider value is kilograms per second; the generic percentage guess read it as a percent (changelog "Fix valve side screen reading flow rate as a percentage instead of grams per second"; 6e40493 also stopped treating a max of 1 as a percent).
  - Slider line: `GameUtil.GetFormattedMass(value, PerSecond, Gram)`, then "slider" (`:2873`), for example "500 g/s, slider". No name.
  - Number field line: field text, units label, "input field" (`:2887`). The field is in grams per second (`numberInput.maxValue = MaxFlow * 1000`; `ReceiveValueFromInput` divides by 1000).
  - Discards anything else the walker found (`items.Clear()`, `:2864`).
  - The slider's `onMove` both sets the target flow and calls `OnReleaseHandle`, which calls `Valve.ChangeFlow`; that is what makes a keyboard step apply.
- Game controls: private `flowSlider` (`KSlider`, 0 to `Valve.MaxFlow`), private `numberInput`, private `unitsLabel`, `minFlowLabel`, `maxFlowLabel`; target `Valve.DesiredFlow`, `MaxFlow`, `ChangeFlow`.
- Gaps: no name on the slider line; the plain step is 1% of the maximum (10 g/s on a gas valve, 100 g/s on a liquid valve).

#### LimitValveSideScreen
- Shown for: a `LimitValve` component. Examples: Liquid Meter Valve, Gas Meter Valve, Conveyor Meter (base game). The Conveyor Meter counts units (`displayUnitsInsteadOfMass`).
- Old reader: walker only: label branch on `amountLabel` ("Amount: {0}"), button branch on `resetButton`, slider branch on `limitSlider`, label branch on `minLimitLabel` and `maxLimitLabel`, number field branch on `numberInput` with `unitsLabel`.
- What the old code knew: `onMove` is invoked, and this screen's `onMove` sets the limit (`ReceiveValueFromSlider` then `OnReleaseHandle`).
- Game controls: private `limitSlider` (`NonLinearSlider`, value is 0 to 100 position; `GetValueForPercentage` gives the limit, rounded to a whole number), private `numberInput` (three decimals), private `resetButton` (`KButton`, calls `LimitValve.ResetAmount`), private `amountLabel` (updated by event -1722241721), private `unitsLabel`, `toolTip`; target `LimitValve.Limit`, `Amount`, `maxLimitKg`, `displayUnitsInsteadOfMass`, `GetRanges()`.
- Gaps:
  - The slider is spoken as its position through the percentage guess ("50%"), not as the limit in kilograms or units. Only the number field and the I key readout (`Handlers/Tiles/BuildingSettings.cs:203`) state the limit.
  - Min and max labels are spoken as separate lines.

#### ActiveRangeSideScreen
- Shown for: an `IActivationRangeTarget` component: `BatterySmart`, `SmartReservoir`, `StorageLockerSmart`, `MassageTable`. Example: Smart Battery (base game).
- Old reader: walker only: slider branch on `activateValueSlider` and `deactivateValueSlider`, labels from the neighbouring `activateLabel` and `deactivateLabel`; number field branch on `activateValueLabel` and `deactivateValueLabel` (they are `KNumberInputField`s despite the names).
- What the old code knew: commit 78e5e01 stopped the first number field taking the second group's label as its units suffix.
- Game controls: private `activateValueSlider`, `deactivateValueSlider` (`KSlider`, `wholeNumbers` from `UseWholeNumbers`, apply through `onValueChanged`, so setting `value` is enough), private `activateValueLabel`, `deactivateValueLabel` (`KNumberInputField`, `onEndEdit`), private `activateLabel`, `deactivateLabel` (texts `ActivateSliderLabelText`, `DeactivateSliderLabelText`); title `ActivationRangeTitleText`; slider tooltips are rebuilt in `RefreshTooltips`.
- Gaps:
  - The game refuses an activate value below the deactivate value (and a deactivate above the activate) by snapping the slider back inside `onValueChanged`. The old `Adjust` then sees no change and says nothing, though the move sound plays (`DetailsScreenHandler.cs:246` to `:269`). Confirm by probe.
  - `onMove` is invoked but does nothing here; harmless.

### Threshold and logic sensors

#### ThresholdSwitchSideScreen
- Shown for: an `IThresholdSwitch` component: pressure, temperature, light, wattage, mass, germ, radiation, radbolt and critter count sensors, the pipe sensors, `PressureSwitch`, and the deprecated `TemperatureControlledSwitch`. Example: Atmo Sensor (base game).
- Old reader: walker only: label branch on `currentValue`, toggle branch on `aboveToggle` and `belowToggle` collapsed into one picker, slider branch on `thresholdSlider`, number field branch on `numberInput` with `unitsLabel`.
- What the old code knew:
  - `aboveToggle.isOn` is false when "Above" is chosen and true when it is not; `ImageToggleState` shows the real choice, so `IsToggleActive` reads that first (907f252, `SideScreenWalker.cs:714`).
  - The four step buttons are mouse-only and named "Inc Minor", "Inc Major", "Dec Minor", "Dec Major"; they are skipped by name (8ff4907, `SideScreenWalker.cs:777`).
  - Labels are searched only on direct sibling `LocText`s so the "StateIndicator" container is not taken as a label (8ff4907).
  - `onMove` is invoked; this screen's `onMove` converts the position with `GetValueForPercentage`, runs `ProcessedSliderValue`, clamps to `RangeMin`/`RangeMax` and snaps the slider.
- Game controls: private `aboveToggle`, `belowToggle` (`KToggle`, `onClick`), private `thresholdSlider` (`NonLinearSlider`, 0 to 100 position, ranges from `GetRanges`; hidden when `LayoutType` is `InputField`), private `numberInput` (`KNumberInputField`, one decimal, `onEndEdit`, range `GetRangeMinInputField` to `GetRangeMaxInputField`), private `unitsLabel`, private `currentValue` and `thresholdValue` (`LocText`), private `incrementMinor`, `incrementMajor`, `decrementMinor`, `decrementMajor` (`GameObject`s with a `MultiToggle`, step `IncrementScale` and 10 times that). Target: `Threshold`, `ActivateAboveThreshold`, `CurrentValue`, `ThresholdValueName`, `Format(value, units)`, `ThresholdValueUnits()`, `AboveToolTip`, `BelowToolTip`, `Title`. `Render200ms` refreshes the current value line.
- Gaps:
  - The slider is spoken as its 0 to 100 position through the percentage guess, not as the threshold. After Left or Right the player hears "label, 37%, slider"; the threshold is only in the slider's tooltip (spoken on arrival, not after an adjustment, since `AdjustSlider` composes without a tooltip, `DetailsScreenHandler.cs:268`) and in the number field.
  - The number field's display text already carries the units (`Format(..., units: false) + ThresholdValueUnits()`), and the walker appends `unitsLabel` again. Confirm by probe.
  - The picker's appended "description" is whichever unclaimed `LocText` comes first in the screen. Unconfirmed which.

#### TemperatureSwitchSideScreen
- Shown for: a `TemperatureControlledSwitch`, only on the Thermo Switch, which is `Deprecated` and cannot be built (`TemperatureControlledSwitchConfig.cs:11`, `BuildingDef.IsAvailable`). Only an old save holds one. The same building also gets ThresholdSwitchSideScreen.
- Old reader: walker only: two `KToggle`s collapsed into a picker, slider branch on `targetTemperatureSlider`, label lines for `currentTemperature` and `targetTemperature`.
- What the old code knew: commit 907f252 says this screen's `isOn` is inverted too; the current code is not inverted here (`warmerToggle.isOn = true` when warmer is chosen). `ImageToggleState` is right either way.
- Game controls: private `coolerToggle`, `warmerToggle` (`KToggle`), private `targetTemperatureSlider` (`KSlider`, `onValueChanged` replaced in `OnSpawn`), private `currentTemperature`, `targetTemperature`; target `thresholdTemperature`, `activateOnWarmerThan`.
- Gaps: `SetTarget` never sets the slider's range or value from the switch, so the slider shows whatever it last held. A section can read `thresholdTemperature` instead.

#### CounterSideScreen
- Shown for: a `LogicCounter`. Example: Signal Counter (base game).
- Old reader: override `WalkCounter` (`SideScreenOverrides.cs:1940`): the default walk, then the advanced mode toggle's state replaced.
- What the old code knew:
  - `advancedModeToggle.isOn` is never set; the game shows the state only with `advancedModeCheckmark.enabled`. The override reads `targetLogicCounter.advancedMode` (30e7ea8).
  - Everything else comes from the walker: the current count label, the max count number field, the reset button, and whichever of the increment, decrement and mode buttons survive the name skip.
- Game controls: public `resetButton`, `incrementMaxButton`, `decrementMaxButton`, `incrementModeButton` (`KButton`; the mode button's handler `ToggleMode` is empty), public `advancedModeToggle` (`KToggle`), public `advancedModeCheckmark`, public `currentCount` (`LocText`, "{0} of " or "{0} % " with automation colour tags), private `maxCountInput` (`KNumberInputField`, 1 to 10). Target: `currentCount`, `maxCount`, `advancedMode`, `ResetCounter`.
- Gaps:
  - The max count buttons wrap: above 10 becomes 1 and below 1 becomes 10 (`SetMaxCount`). Not spoken as such.
  - Which buttons appear depends on their object names; unconfirmed.

#### TimerSideScreen
- Shown for: a `LogicTimerSensor`. Example: Timer Sensor (base game).
- Old reader: walker only: toggle branch on `modeButton`, button branch on `resetButton`, slider branch on `onDurationSlider` and `offDurationSlider`, number field branch on the two duration inputs, label lines for headers, values and `timeLeft`.
- What the old code knew:
  - Invisible zero-width `LocText`s were being taken as slider labels; `HasVisibleContent` rejects them (8ff4907).
  - The green duration field was taking "Red Duration" as its units; the units search now stops before a label that belongs to the next widget (a946421).
- Game controls: public `modeButton` (`KToggle` used as a button; its child text is "Mode: Seconds" or "Mode: Cycles"), public `resetButton` (`KButton`), public `onDurationSlider`, `offDurationSlider` (`KSlider`, not whole-number, apply through `onValueChanged`), private `onDurationNumberInput`, `offDurationNumberInput`, public `labelHeaderOnDuration` ("Green Duration"), `labelHeaderOffDuration` ("Red Duration"), `labelValueOnDuration`, `labelValueOffDuration`, `timeLeft`. Target: `onDuration`, `offDuration` (seconds), `displayCyclesMode`, `timeElapsedInCurrentState`, `IsSwitchedOn`, `ResetTimer`.
- Gaps:
  - The mode button is read as a toggle with an on or off state that means nothing; its label already names the mode.
  - In cycles mode the sliders run 0 to 10 cycles (class default `maxCycles = 10`), which falls in the percentage guess: 1 cycle is spoken "1%". In seconds mode (0 to 600) the value is one decimal with no unit.
  - The plain step is 1% of the range: 6 seconds, or 0.1 cycle.

#### TimeRangeSideScreen
- Shown for: a `LogicTimeOfDaySensor`. Example: Cycle Sensor (base game).
- Old reader: walker only: slider branch on `startTime` and `duration`, label lines for the headers and values.
- What the old code knew: the game rewrites the value label in the slider's `onValueChanged`, and `GetParsedText` lagged a frame behind; `ForceMeshUpdate` before reading fixed it (f626dab, the "cycle sensor" fix). This implies the slider's label is the value label, not the header.
- Game controls: public `startTime`, `duration` (`KSlider`, 0 to 1 of a cycle, apply through `onValueChanged`), public `labelHeaderStart` ("Activation Time"), `labelHeaderDuration` ("Active Duration"), `labelValueStart`, `labelValueDuration` (percent text). Target: `startTime`, `duration`.
- Gaps: the slider value is 0 to 1, which the guess formats with one decimal ("0.3") next to a label that says "25%". Confirm the exact line by probe.

#### CritterSensorSideScreen
- Shown for: a `LogicCritterCountSensor`. Example: Critter Sensor (base game). The same building also gets ThresholdSwitchSideScreen for the count.
- Old reader: override `WalkCritterSensor` (`SideScreenOverrides.cs:1244`), commit e99492b.
- What the old code knew:
  - Two toggles labelled with the game's `BUILDINGS.PREFABS.LOGICCRITTERCOUNTSENSOR.COUNT_CRITTER_LABEL` ("Count Critters") and `COUNT_EGG_LABEL` ("Count Eggs").
  - State from `targetSensor.countCritters` and `countEggs`, because the screen shows it only with `crittersCheckmark.enabled` and `eggsCheckmark.enabled` (e99492b).
  - Tooltips suppressed.
- Game controls: public `countCrittersToggle`, `countEggsToggle` (`KToggle`, `onClick`), public `crittersCheckmark`, `eggsCheckmark`, public `targetSensor`.
- Gaps: none seen.

#### LogicBitSelectorSideScreen
- Shown for: an `ILogicRibbonBitSelector`: `LogicRibbonReader`, `LogicRibbonWriter`. Examples: Ribbon Reader, Ribbon Writer (base game).
- Old reader: override `WalkLogicBitSelector` (`SideScreenOverrides.cs:2296`).
- What the old code knew:
  - One row per entry in `toggles_by_int`: "Bit {n}" (game string `LOGICBITSELECTORSIDESCREEN.BIT`), then "selected" if `GetBitSelection()` is that bit, then the bit's signal "Green" or "Red" (`STATE_ACTIVE`, `STATE_INACTIVE`) from `IsBitActive`.
  - On this screen `MultiToggle` state 0 is the selected bit and 1 the others (30e7ea8); the override reads the target instead.
  - Pressing clicks the row's `MultiToggle`.
- Game controls: public `toggles_by_int` (`Dictionary<int, MultiToggle>`), private `target`, public `readerDescriptionContainer`, `writerDescriptionContainer`, `inputDisplayIcon`, `outputDisplayIcon` (colour only). `RenderEveryTick` refreshes each row's state text.
- Gaps: the reader or writer description ("Selected Bit's Signal will be read by the Output Port") and the building's own input or output signal (shown only as an icon colour) are not read.

#### LogicBroadcastChannelSideScreen
- Shown for: a `LogicBroadcastReceiver`. Example: Automation Receiver (Spaced Out).
- Old reader: walker only: each row's "Toggle" `MultiToggle` through the MultiToggle branch, labelled from a neighbouring `LocText`; the "DistanceLabel" text ("In Range", "Out of Range") probably a separate line; `noChannelRow` text when no broadcaster exists.
- What the old code knew: nothing specific.
- Game controls: private `listContainer`, private `broadcasterRows` (`Dictionary<LogicBroadcaster, GameObject>`); each row's `HierarchyReferences` has "Label", "DistanceLabel", "Icon", "WorldIcon", "Toggle" (`MultiToggle`, state 1 is the chosen channel, `onClick` calls `sensor.SetChannel`). Private `sensor`, `noChannelRow`, `headerLabel`. `Build` destroys and recreates rows on every `SetTarget`.
- Gaps: the broadcaster's world is shown only as an icon, so the old code never said which asteroid a channel is on; range was a separate line, if read at all. The I key reads the chosen channel's name (`BuildingSettings.cs:331`).

#### AlarmSideScreen
- Shown for: a `LogicAlarm`. Example: Automated Notifier (base game).
- Old reader: override `WalkAlarm` (`SideScreenOverrides.cs:189`): the default walk, then `CollapseAlarmTypeButtons` (`:194`), commit 24f1921.
- What the old code knew:
  - The three type buttons are icon-only `MultiToggle`s; their only text is the tooltip: "Boing boing!", "Pop!", "AHH!" (`LOGICALARMSIDESCREEN.TOOLTIPS.BAD`, `NEUTRAL`, `DUPLICANT_THREATENING`). The redundant-MultiToggle rule had dropped two of the three (24f1921).
  - They are read from the private `toggles_by_type` and become one picker labelled with the game's `LOGICALARMSIDESCREEN.TOOLTIPS.TYPE` ("Select the visual and aural style of the notification"), in the game's order Bad, Neutral, DuplicantThreatening (`:222`).
  - The selected type is `targetAlarm.notificationType`, not the toggle state: on this screen state 0 is the selected type, and a new notifier's default type (enum value 0) matches none of the three, so `RefreshToggles` leaves every toggle in state 1 (`DetailsScreenHandler.cs:313` to `:340`).
  - When no type matches, the picker says the first one, "Boing boing!", and Left or Right starts from it.
  - The name and tooltip text fields come from the walker's text field branch; the pause and zoom toggles from the toggle branch.
- Game controls: public `targetAlarm` (`notificationName`, `notificationTooltip`, `notificationType`, `pauseOnNotify`, `zoomOnNotify`), private `nameInputField`, `tooltipInputField` (`KInputField`, 30 and 90 characters, apply on `onEndEdit`), private `pauseToggle`, `zoomToggle` (`KToggle`), private `pauseCheckmark`, `zoomCheckmark` (`Image`, the only visible state), private `toggles_by_type`. Every change clears the notifier's current notifications (`UpdateNotification(clear: true)`).
- Gaps:
  - Pause and zoom state is read from `ImageToggleState` or `isOn`, but the game shows it only through the checkmark images and never sets `isOn` in `SetTarget`. The spoken state is probably wrong. Confirm by probe.
  - With no type chosen, "Boing boing!" is spoken as selected though nothing is.

### Checkboxes and on/off toggles

#### SingleCheckboxSideScreen
- Shown for: an `ICheckboxControl` component or state machine: `ClusterTelescope.Instance` (Spaced Out telescopes, "Allow meteor shower identification") and `FixedCapturePoint.AutoWrangleCapture`. Example: Critter Drop-Off (base game), "Auto-Wrangle Surplus".
- Old reader: walker only: toggle branch on `toggle`, labelled by the neighbouring `label`.
- What the old code knew: nothing specific. The tooltip sits on the toggle's parent, which the tooltip lookup reaches (`WidgetOps.cs:62`).
- Game controls: public `toggle` (`KToggle`, `onValueChanged` calls `SetCheckboxValue`; `isOn` is set from `GetCheckboxValue` in `SetTarget`), public `toggleCheckMark`, public `label`; target `CheckboxLabel`, `CheckboxTooltip`, `CheckboxTitleKey`, `GetCheckboxValue`.
- Gaps: none seen in code.

#### AutomatableSideScreen
- Shown for: an `Automatable` component. Examples: Conveyor Loader, Conveyor Receptacle (base game).
- Old reader: walker only: toggle branch on `allowManualToggle`; `DescriptionText` as a label line. The walker's second pass outside `ContentContainer` was added for this screen (comment at `SideScreenWalker.cs:63`, commit 8fcd207).
- What the old code knew: nothing else.
- Game controls: public `allowManualToggle` (`KToggle`, `isOn` is "allow manual use", `onValueChanged` calls `SetAutomationOnly(!value)`), public `allowManualToggleCheckMark`, public `DescriptionText`; the tooltip `AUTOMATABLE_SIDE_SCREEN.ALLOWMANUALBUTTONTOOLTIP` is on the toggle's parent.
- Gaps: none seen in code.

#### TurboModeSideScreen
- Shown for: an `ITurboModeControl` with `IsTurboModeAvailable`: `SpaceHeater` when it heats liquid (Liquid Tepidizer, base game) and `AstronautTrainingCenter`.
- Old reader: walker only: MultiToggle branch on `toggle`, labelled by `label` ("TURBO MODE").
- What the old code knew: nothing specific.
- Game controls: public `toggle` (`MultiToggle`, state 1 is on, `onClick` flips `SetTurboModeActive`), public `label`; target `IsTurboModeActive`.
- Gaps: the state is the generic MultiToggle mapping; right only if the prefab has two states. Confirm by probe.

#### PlayerControlledToggleSideScreen
- Shown for: an `IPlayerControlledToggle` (`CircuitSwitch`, `LogicSwitch`), except an `OperationalControlledSwitch` that is wired to automation. Examples: Switch, Signal Switch, Power Shutoff when unwired (base game).
- Old reader: walker only, through a special case in the button branch (`SideScreenWalker.cs:347`), commit a34982e; plus the Harmony patch `PlayerControlledToggleSideScreen_RenderEveryTick_Patch` (`legacy/OniAccess/Patches/SideScreenPatches.cs:11`).
- What the old code knew:
  - The button is an animation with no text; its label falls back to the screen's `GetTitle()` (from `SideScreenTitleKey`) (a34982e).
  - State "on" or "off" is `ToggleRequested ? !ToggledOn() : ToggledOn()`, which is what the switch will be once a pending request applies (`SideScreenWalker.cs:357`).
  - Pressing clicks the `KButton` (`WidgetOps.ClickButton`: pointer-down sound, then `SignalClick`). The game's `ClickToggle` toggles at once when running and only flips `ToggleRequested` (with a status item) when paused.
  - The game's `RenderEveryTick` polls `Input.GetKeyDown(KeyCode.Return)` while the screen is active and toggles on its own; with the mod's Enter this toggled twice and cancelled out. The patch skips `RenderEveryTick` entirely while the mod is on (`SideScreenPatches.cs:13`).
- Game controls: public `toggleButton` (`KButton`), public `target` (`ToggledOn()`, `ToggleRequested`, `SideScreenTitleKey`).
- Gaps: none seen in code.

#### CheckboxListGroupSideScreen
- Shown for: any `ICheckboxListGroupControl` (component or state machine) with `SidescreenEnabled()`: `MajorFossilDigSite.Instance`, `MinorFossilDigSite.Instance`, `LonelyMinionHouse.Instance`, `GeothermalPlantComponent` (the fossil data comes from `FossilHuntInitializer`, the quest data from `QuestInstance`). These are story-trait and quest checklists, not settings. Example: a fossil dig site from the Fossil Hunt story trait (place with the sandbox story trait tool).
- Old reader: override `WalkCheckboxListGroup` (`SideScreenOverrides.cs:1684`), commits aec7e8a and 5bd415b.
- What the old code knew:
  - First the private `descriptionLabel` when it is enabled and has text.
  - Then one drillable line per active group in the private `activeChecklistGroups`, named by its "Text" reference.
  - Inside, one line per active item: "met" or "not met" from the "Check" image's `enabled`, then the item text, then the tooltip read through the "Tooltip" reference (which runs the game's tooltip callback).
- Game controls: private `activeChecklistGroups` (`CheckboxContainer.container` and `checkboxUIItems`, each a `HierarchyReferences` with "Text", "Check", "Tooltip"), private `descriptionLabel`, private `targets` (`GetData()` returns the `ListGroup`s with `checkboxItems[].isOn`, `text`, `tooltip`). The screen refreshes on event 1980521255.
- Gaps: none seen; the checkboxes are read-only, nothing to press.

### Pick one of a few

#### FewOptionSideScreen
- Shown for: an `IFewOptionSideScreen` component: `IceMachine`, `WaterCooler`. Example: Ice Maker (base game).
- Old reader: override `WalkFewOption` (`SideScreenOverrides.cs:267`): the default walk, then `CollapseFewOptionRows` (`:626`), commit f892a1f.
- What the old code knew:
  - The redundant-MultiToggle rule kept only the first row; the override rebuilds all rows from the public `rows` dictionary as one picker (f892a1f).
  - Member label is the row's "label" reference.
  - Picker label is `GetTitle()`, or the first member's label when the title is empty.
  - Selected member is the one whose tag equals the private `targetFewOptions.GetSelectedOption()`.
  - Speech is "title, selected option, selected row's tooltip" (`:693` to `:702`).
- Game controls: public `rows` (`Dictionary<Tag, GameObject>`, each with a `MultiToggle`, state 1 selected, and a `ToolTip` with the option's `tooltipText`), public `rowContainer`, private `targetFewOptions` (`GetOptions`, `GetSelectedOption`, `OnOptionSelected`).
- Gaps: none seen.

#### ConfigureConsumerSideScreen
- Shown for: an `IConfigurableConsumer`: only `SpiceGrinderWorkable`. Example: Spice Grinder (base game).
- Old reader: override `WalkConfigureConsumer` (`SideScreenOverrides.cs:2790`), commits 62d4f14 and a068b20.
- What the old code knew:
  - Labels and toggles are separate references in each row's `HierarchyReferences` ("Label", "Toggle"), which the walker could not pair (62d4f14).
  - One picker labelled with the mod string `ONIACCESS.SIDESCREENS.SELECT_SPICE` ("Select spice"), because the game's title is the generic "Configure Building" (a068b20).
  - Picker speech: "Select spice, spice name", or the game's `FABRICATORSIDESCREEN.NORECIPESELECTED` when none is chosen.
  - Selection is matched by `targetProducer.GetSelectedOption() == settings[i]`, rows and settings by index.
  - A second line with the selected spice's `GetDetailedDescription()`, tooltip-cleaned; nothing when none is selected.
  - Discards the default walk (`items.Clear()`).
- Game controls: private `settingToggles` (`List<HierarchyReferences>`: "Label", "Image", "Toggle" `MultiToggle` with state 1 selected), private `settings` (filled from the first target only, `if (settings == null)`), private `targetProducer`, private `selectedOptionNameLabel`, private `descriptor`.
- Gaps: the description line's internal label is the hardcoded English "description" (`:2841`).

#### CometDetectorSideScreen
- Shown for: base game, a `CometDetector.Instance`; Spaced Out, a `ClusterCometDetector.Instance`. Example: Space Scanner.
- Old reader: override `WalkCometDetector` (`SideScreenOverrides.cs:2196`), commit c934ee8.
- What the old code knew:
  - One picker over the active rows of `rowContainer`, labelled with `GetTitle()`; member labels from each row's "label" reference.
  - Selected is the row whose `MultiToggle` is in state 1; none found falls back to the first.
- Game controls: public `rowContainer` (rows reused by index; extra rows deactivated), each row's `MultiToggle` (`onClick` sets the detector) and "label". Rows: base game, "Meteor Showers" then one per rocket; Spaced Out, "Meteor Showers", "Interplanetary Payloads", then one per `Clustercraft`. Private `detector` and `clusterDetector`.
- Gaps: none seen; the member list is captured at build time, so a rocket added or removed while focused is not seen until the section rebuilds.

#### DoorToggleSideScreen
- Shown for: a `Door` component. Example: Pneumatic Door (base game).
- Old reader: walker only: the three `KToggle`s collapsed into one picker (5b559ff), with the `description` text appended as the orphan label (dd82a38).
- What the old code knew:
  - The picker is labelled with the screen's `GetTitle()` and speaks the active member, which is the requested state.
  - After a change, speech waits a frame so the description has been rewritten (dd82a38).
- Game controls: private `openButton`, `autoButton`, `closeButton` (`KToggle`, `onClick` calls `Door.QueueStateChange`), private `description` (`LocText`). Target: `Door.CurrentState`, `RequestedState`, `allowAutoControl` (Auto hidden when false), `isSealed` (whole content hidden), and `AccessControl.Online`. The POI internal door hides all three and says `POI_INTERNAL`.
- Gaps:
  - Pending versus current is only in the description text ("Awaiting Duplicant to lock door."), not in the picker value.
  - Cycling with Left or Right queues a state change at each step it passes.

#### NToggleSideScreen
- Shown for: an `INToggleSideScreenControl` component. No class in the game implements it, so nothing shows it today.
- Old reader: override `WalkNToggle` (`SideScreenOverrides.cs:2241`), commit c934ee8.
- What the old code knew:
  - One button per active entry of the private `buttonList`, labelled from its child `LocText`.
  - "selected, name" when `SelectedOption` and `QueuedOption` both equal the index; "queued, name" when only `QueuedOption` does.
  - Then `target.Description` as a line when not empty.
- Game controls: private `buttonList` (`KToggle`, `onClick` calls `QueueSelectedOption`), private `description`, private `target` (`Options`, `Tooltips`, `SelectedOption`, `QueuedOption`).
- Gaps: untestable in the current game.

#### HighEnergyParticleDirectionSideScreen
- Shown for: a direction-controllable `HighEnergyParticleRedirector`, or a `HighEnergyParticleSpawner`, `ManualHighEnergyParticleSpawner` or `DevHEPSpawner`, with an `IHighEnergyParticleDirection`. Examples: Radbolt Generator, Radbolt Reflector (Spaced Out).
- Old reader: override `WalkHEPDirection` (`SideScreenOverrides.cs:1289`), commits e99492b and b0d72c1.
- What the old code knew:
  - The eight buttons in `Buttons` are icon-only, in the game's order N, NW, W, SW, S, SE, E, NE (index times 45 degrees). They are labelled with the mod's direction words (`ONIACCESS.SCANNER.DIRECTION_UP`, `DIRECTION_UP_LEFT` and so on, `:1278`), chosen over the game's compass letters (b0d72c1).
  - The chosen direction is the button that is not interactable; it is spoken "selected, direction", with "selected" first (b0d72c1).
  - Interactability is forced on so the chosen button is not announced "unavailable" (`:1300`, e7407d8).
- Game controls: public `Buttons` (`List<KButton>`, `onClick` sets `target.Direction` and forces an overlay update), public `directionLabel` ("Selected direction: {0}"), private `target`.
- Gaps: pressing the chosen button again does nothing (`SignalClick` ignores a non-interactable button) and says nothing new.

### Buttons and readouts

#### ButtonMenuSideScreen
- Shown for: any `ISidescreenButtonControl` (components and state machines) with `SidescreenEnabled()`. Implementers include `Activatable`, `BuildingInternalConstructor`, `ExcavateButton`, `FossilBits`, `GravitasLocker`, `SetLocker`, `CryoTank`, `MorbRoverMaker`, `TemporalTearOpener`, `GeothermalController`, `Studyable`, `POITechItemUnlocks`, `SidescreenViewObjectButton`, `ClusterMapMeteorShower`, `MinnowImperativePOIStates`. Example: Rover's Module (Spaced Out), or the Mini-Pod (Spaced Out).
- Old reader: walker only: button branch on each live button.
- What the old code knew:
  - Label is the button's child `LocText` (`SidescreenButtonText`); the tooltip (`SidescreenButtonTooltip`) is spoken on arrival.
  - A button whose `isInteractable` is false is still listed, with "unavailable" appended (`WidgetOps.cs:18`); Enter on it plays the "Negative" sound and says "unavailable" (`DetailsScreenHandler.cs:159`, e7407d8).
- Game controls: private `liveButtons` (one per target, possibly reparented into horizontal groups), private `targets`; each button's `KButton` (`onClick` runs `OnSidescreenButtonPressed` then `Refresh`), `LocText`, `ToolTip`. Title is the first target's non-null `SidescreenTitle`.
- Gaps: the old code never said why a button is disabled beyond the tooltip.

#### ProgressBarSideScreen
- Shown for: an `IProgressBarSideScreen` component: only `HighEnergyParticleSpawner`. Example: Radbolt Generator (Spaced Out).
- Old reader: override `WalkProgressBar` (`SideScreenOverrides.cs:2781`), commit 7010884.
- What the old code knew:
  - One line, `targetObject.GetProgressBarLabel()` ("stored/threshold", read live).
  - The screen's `titleKey` has no string, so `GetTitle()` returns "MISSING..."; the config tab then uses the screen's first active `LocText` as the header (`Handlers/Screens/Details/ConfigSideTab.cs:40`, `:53`, commit 7010884).
- Game controls: public `label` (title, `GetProgressBarTitleLabel`: "Radbolt Generation"), public `progressBar` (`GenericUIProgressBar`), public `targetObject` (`GetProgressBarLabel`, `GetProgressBarFillPercentage`, `GetProgressBarTooltip`). `Render1000ms` refreshes.
- Gaps: the tooltip ("The building will emit a Radbolt in the chosen direction when fully charged") is spoken only if the tooltip lookup on the screen object happens to find it.

## S2: storage, filters, receptacles, recipes, assignment, access control

Twenty-one classes (one abstract). Game sources are `~/oni-rig/game-source/Assembly-CSharp/<Class>.cs`. Old readers are in `legacy/OniAccess/Widgets/SideScreenOverrides.cs` (overrides) and `legacy/OniAccess/Widgets/SideScreenWalker.cs` (generic walker). All overrides read private fields with `Traverse`; with the publicized assembly every one of those is a plain member read.

How the old details screen used these items (K2's framework, stated once here): each active Config-tab side screen became one section headed by `GetTitle()` (`legacy/OniAccess/Handlers/Screens/Details/ConfigSideTab.cs:31-51`); an item with children drills with Right; at depth 1 or deeper Enter on a toggle item presses it even when it has children (`legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs:141-153`); after a press the item is re-spoken on the next frame after a rebuild (`DetailsScreenHandler.cs:166-175, 458-461`), which hides the one-frame-late visual updates noted below; an item that is not interactable gets ", unavailable" and Enter plays the Negative sound (`legacy/OniAccess/Widgets/WidgetOps.cs:16-21`, `DetailsScreenHandler.cs:159-164`). `SuppressTooltip = true` on an item means its game tooltip was never spoken.

### Family A: storage and item filters

#### TreeFilterableSideScreen
- Shown for: a building with `TreeFilterable` whose `showUserMenu` is true, that has no `FlatTagFilterable`, whose `Storage` (if any) has `showInUI`, and that is not a Storage Tile (`IsValidForTarget`). Example: Storage Bin (base game). Also Refrigerator, Ration Box, conveyor loaders, Bottle Emptier.
- Old reader: override `WalkTreeFilter` with `AddTreeFilterRow` and `RowStateToString` (`legacy/OniAccess/Widgets/SideScreenOverrides.cs:274-473`).
- What the old code knew:
  - Reading order: nothing-discovered message, All toggle, Sweep Only toggle, Seasoned Food Only toggle, then one item per category row in `rowGroup` child order (`SideScreenOverrides.cs:281-391`).
  - Nothing discovered: when `noDiscoveredTagsContainer` is active it speaks `noDiscoveredTagsLabel` and skips the three toggles because `configurationRowsContainer` is inactive (`:281-296`). A read failure here was a `Log.Error`.
  - All toggle: label from `allCheckBoxLabel` (falls back to the game's `TREEFILTERABLESIDESCREEN.ALLBUTTON`), state from the MultiToggle (0 off, 1 mixed, 2 on), tooltip spoken (`:298-321`; tooltips enabled in commit 8582a94).
  - Sweep Only and Seasoned Food Only: only when their rows are active; labels are the game's `ONLYALLOWTRANSPORTITEMSBUTTON` and `ONLYALLOWSPICEDITEMSBUTTON`; state from the MultiToggle (0 off, 1 on); tooltips spoken (`:323-367`).
  - Category row: "name, on|off|mixed" with state from `TreeFilterableSideScreenRow.GetState()`, which is computed live from the filter, not the checkbox visual (`:450-473`). Enter presses `checkBoxToggle`.
  - Elements: the row is forced open with `row.SetArrowToggleState(true)` before reading, because a row in state Off is collapsed on enable and its elements are out of the hierarchy (`:411-420`, commit 7cb7ec7).
  - Element: "name, mass, on|off" where mass is `GetAmountInStorage(tag)` formatted with `GameUtil.GetFormattedMass` and read live (only when `IsStorage`); "name, on|off" otherwise; state from `IsSelected` (checkbox state 1) (`:423-447`). The game's own element label freezes the mass at `SetTag` time, so the live read is better than the label.
  - The search field is deactivated on spawn by `TreeFilterableSideScreen_OnSpawn_Patch` (`legacy/OniAccess/Patches/SideScreenPatches.cs:18-40`, commit e568a2d).
- Game controls: `allCheckBox` (MultiToggle), `allCheckBoxLabel`, `onlyAllowTransportItemsCheckBox` and `onlyallowTransportItemsRow`, `onlyAllowSpicedItemsCheckBox` and `onlyallowSpicedItemsRow`, `specialItemsHeader`, `rowGroup`, `tagRowMap` (Tag to `TreeFilterableSideScreenRow`), `titlebar` (shows the storage name when `storage.showSideScreenTitleBar`), `inputField` (KInputTextField), `clearButton`, `noDiscoveredTagsContainer`, `noDiscoveredTagsLabel`, `configurationRowsContainer`, `IsStorage`, `GetAmountInStorage(Tag)`, `GetAllCheckboxState()`. Row (`TreeFilterableSideScreenRow`): `elementName`, `checkBoxToggle`, `arrowToggle`, `ArrowExpanded`, `rowElements`, `standardCommodity`, `GetState()`. Element (`TreeFilterableSideScreenElement`): `GetElementTag()`, `GetCheckboxToggle()`, `IsSelected`.
- Gaps:
  - The row is opened by calling `SetArrowToggleState`, not by pressing `arrowToggle`. A row with no discovered elements has an arrow that plays the Negative sound (`ArrowToggleDisabledClick`).
  - The All toggle and row checkboxes repaint in `Update()` from `visualDirty`, so a MultiToggle state read on the same frame as a press is stale. The old code reads the All toggle's MultiToggle; `GetAllCheckboxState()` is the live value.
  - A row checkbox does nothing while the search field holds text (`TreeFilterableSideScreenRow.OnPrefabInit`: `if (parent.CurrentSearchValue == "")`). The old code never exposes the search field, so a stray character left there makes every row press silent.
  - The special items header (rows from `STORAGEFILTERS.SPECIAL_STORAGE`, placed after it) and the storage name title bar are not spoken.
  - Row checkbox tooltip (`CATEGORYBUTTONTOOLTIP`) is suppressed.
  - BuildingSettings (the I key) deliberately leaves storage filters out (`legacy/OniAccess/Handlers/Tiles/BuildingSettings.cs:19-24`).

#### SingleItemSelectionSideScreenBase (abstract)
- Shown for: never directly. Base of `FilterSideScreen` and `SingleItemSelectionSideScreen`.
- Old reader: none of its own. Its search bar is deactivated by `SearchBar_OnSpawn_Patch` (`legacy/OniAccess/Patches/SideScreenPatches.cs:42-65`). The walker also has a generic branch for its rows and categories (`legacy/OniAccess/Widgets/SideScreenWalker.cs:166-200, 460-464`), used before the two subclasses got overrides.
- What the old code knew:
  - `SingleItemSelectionRow` wires `button.onClick` in `OnSpawn`. A row inside a folded category never spawned, so pressing it does nothing; the overrides unfold every visible category first (`SideScreenOverrides.cs:2431-2440`, commit c62ecc6).
  - Category items are read from the private `Category.items`; visibility from `Category.IsVisible` (header object active); `GameTags.Void` is the "none" pseudo-category and is skipped.
- Game controls: `searchbar` (SearchBar; its `inputField` and `clearButton`), `categories` (SortedDictionary Tag to `Category`), `CurrentSelectedItem`, `SetSelectedItem`. `Category`: `CategoryTag`, `IsVisible`, `IsProhibited`, `items`, `hierarchyReferences` with references `Label`, `Entries`, `Toggle` (MultiToggle, state 0 folded, 1 unfolded), `ToggleUnfoldedState()`. `SingleItemSelectionRow`: `tag`, `labelText`, `button` (KButton), `IsSelected`, `IsVisible`.
- Gaps:
  - The overrides unfold with `Category.SetUnfoldedState`, not by pressing the category `Toggle`.
  - While the search bar is editing, `OnKeyDown` and `OnKeyUp` consume every key and `GetSortKey` returns 50.

#### SingleItemSelectionSideScreen
- Shown for: a building with the `StorageTile.Instance` state machine and a `TreeFilterable`. Example: Storage Tile (base game).
- Old reader: override `WalkSingleItemSelection` (`SideScreenOverrides.cs:2479-2611`; commits 29fe9f2, b5287a8).
- What the old code knew:
  - Nothing discovered: when `noElementsDiscoveredContainer` is active, speaks the game's `TREEFILTERABLESIDESCREEN.NO_DISCOVERED_ELEMENTS` and stops (`:2501-2513`).
  - Current selection: "Storing: {item}" (mod string `SIDESCREENS.STORING`) from `selectedItemLabel.contentText` (`:2515-2536`). With nothing chosen the content text is the game's "Select an item for storage below.".
  - None row: the game's `SINGLEITEMSELECTIONSIDESCREEN.NO_SELECTION` ("None"), "selected, None" when chosen (`:2538-2551`).
  - Categories: one drillable item per visible category, "category name, N items" (mod string `RECEPTACLE.ITEM_COUNT`), children "selected, item" or "item" by `row.IsSelected` (`:2553-2610`).
- Game controls: `selectedItemLabel` (`SingleItemSelectionSideScreen_SelectedItemSection`: `title`, `contentText`, `Item`), `noElementsDiscoveredContainer`, `selectedItemSectionContainer`, `selectionListSectionContainer`, `noneOptionRow`, `CurrentTarget` (`StorageTile.Instance`, `TargetTag`), plus the base class members.
- Gaps:
  - The game's section title ("Current Selection" or "No Item Selected") is replaced by the mod's "Storing:". The game string could be used instead.
  - `OnDiscover` re-runs `SetTarget`, which rebuilds rows under the player.

#### FilterSideScreen
- Shown for: with `isLogicFilter` false, a `Filterable` building with `ElementFilter`, `RocketConduitStorageAccess` or `DevPump`; with `isLogicFilter` true, a `Filterable` building with `ConduitElementSensor` or `LogicElementSensor`. Two prefabs of the same class. Examples: Gas Filter, and Gas Element Sensor (base game).
- Old reader: override `WalkFilterSideScreen` (`SideScreenOverrides.cs:2387-2477`; commits 4ab8f44, c62ecc6).
- What the old code knew:
  - Reading order: `currentSelectionLabel` (the game's "Filtered Gas Output: Oxygen" style text, or "None"), the None row (`voidRow`, label `FILTERSIDESCREEN.NO_SELECTION`), then every visible item of every category as one flat list sorted by `Tag.ProperName()` (`:2406-2476`). The flat list replaced folded categories on purpose (changes.md: "flat alphabetical list").
  - Each item "selected, name" or "name" by `row.IsSelected`; Enter presses `row.button`.
  - Folded categories are unfolded first so rows are spawned and clickable (`:2431-2440`).
  - BuildingSettings speaks the chosen element for filters and says "no filter" only for filters, since an empty sensor raises its own status item (`BuildingSettings.cs:110-130`).
- Game controls: `currentSelectionLabel`, `voidRow`, `everythingElseHeaderLabel` (UNFILTEREDELEMENTS text), `outputElementHeaderLabel`, `selectElementHeaderLabel`, `isLogicFilter`, `targetFilterable` (`Filterable.SelectedTag`, `filterElementState`, `GetTagOptions()`), plus the base class members.
- Gaps:
  - Category names are lost in the flat list (deliberate).
  - The header labels for the unfiltered output ("Gas Output: All") are not read.

#### FlatTagFilterSideScreen
- Shown for: a building with `FlatTagFilterable` whose `currentlyUserAssignable` is true. Example: Meteor Blaster (base game; target selection, only while Blastshot is allowed as ammunition, `MissileLauncher.cs:179, 219, 609`), and Solid Oxidizer Tank (base game) or its Spaced Out variants.
- Old reader: walker only. The row root has a HierarchyReferences with `Label`, `Icon`, `Toggle` but no `Entries` or `Check`, so no compound branch matches; the walker recurses and emits the `Toggle` MultiToggle as a toggle labelled by a sibling LocText, "label, on|off" (`SideScreenWalker.cs:254-282`), plus `headerLabel` as a plain label and `noDiscoveredTagsLabel` when shown.
- What the old code knew: nothing specific.
- Game controls: `headerLabel`, `listContainer`, `rows` (Tag to row GameObject; row references `Label`, `Icon`, `Toggle`), `noDiscoveredTagsContainer`, `noDiscoveredTagsLabel`, `tagFilterable` (`selectedTags`, `tagOptions`, `displayOnlyDiscoveredTags`). Toggle state 1 means selected. `GetTitle()` is the building's name. Sort order 50.
- Gaps:
  - Whether the label is found depends on prefab layout the code cannot show (probe).
  - `Build()` destroys and recreates every row on each `SetTarget` and on every discovery.

#### TagFilterScreen
- Shown for: `IsValidForTarget` is true for any `TreeFilterable`, but the old code's note says no vanilla building shows it; it exists as a prefab in `ScreenPrefabs` (`SideScreenOverrides.cs:272-273`, commit c50ee13).
- Old reader: not read. An override for its `KTreeControl` was written and reverted (commits fd279d9, 58d5d65).
- What the old code knew: that it is unused.
- Game controls: `treeControl` (KTreeControl), `rootItem`, `acceptedTags`, `targetFilterable`.
- Gaps: none known. The registration test still needs a section for it; a minimal one that says nothing is right if the probe confirms it never shows.

### Family B: receptacles

#### ReceptacleSideScreen
- Shown for: an enabled `SingleEntityReceptacle` that is not a `PlantablePlot`, `EggIncubator` or `SpecialCargoBayClusterReceptacle`. Example: Pedestal (base game). Also Display Shelf, Artifact Transport Module (Spaced Out), Gravitas Pedestal (Spaced Out POI).
- Old reader: walker only, with two receptacle branches: `TryAddCategoryContainer` for a HierarchyReferences with `HeaderLabel` and `GridLayout` whose children carry `ReceptacleToggle` (`SideScreenWalker.cs:448-529`), and the `ReceptacleToggle` compound branch checked before any other (`:125-164`). The rest (subtitle, description, request button, descriptor panels, the occupant label) comes out as plain labels and a button.
- What the old code knew:
  - Category: one drillable item "category, N items" (mod string `RECEPTACLE.ITEM_COUNT`, count of active entries); the `GridLayout` is forced active with `SetActive(true)` so entries can be reached and pressed (`:493-496`, commit 3357337).
  - Entry: "name, N available, selected, description" (`:146-161`). Name from `title.text`, not `GetParsedText()`, because the parsed text is empty while the TMP mesh is stale (commit 5b0c73c). "N available" from the `amount` label. "selected" when the MultiToggle is in state 1 or 3. Description is the second paragraph of the entry's tooltip, with rich text stripped (`GetReceptacleDescription`, `:531-552`). Tooltip otherwise suppressed.
  - The four MultiToggle states: 0 can deposit, 1 selected, 2 cannot deposit, 3 selected and cannot deposit (`ReceptacleSideScreen.SetToggleState`). The shared helper speaks 2 as "disabled" (`WidgetOps.cs:221-232`, commit b569652); the entry branch only speaks "selected".
- Game controls: `requestSelectedEntityBtn` (KButton; label switches between deposit, cancel deposit, remove, cancel remove), `subtitleLabel`, `descriptionLabel`, `activeEntityContainer` (references `Label`, `Icon`; shown when occupied or awaiting delivery), `requestObjectListContainer` (the picker; hidden in those states), `contentContainers` (Tag to category GameObject; references `HeaderLabel`, `HeaderToggle` MultiToggle with 0 open and 1 closed, `GridLayout`), `categoryExpandedStatus`, `entityToggles`, `depositObjectMap` (ReceptacleToggle to `SelectableEntity` with `tag`, `direction`, `lastAmount`), `selectedEntityToggle`, `selectedDepositObjectTag`, `targetReceptacle` (`Occupant`, `GetActiveRequest`, `Direction`), `descriptorPanels`, `GetTitle()` (formats the receptacle's name). `ReceptacleToggle`: `title`, `amount`, `toggle`, `image`.
- Gaps:
  - The entry label checked at walk time uses `GetParsedText()` (`:134-139`), the very call that returns empty on a stale mesh; an entry with an empty parsed label is dropped with a warning. The entity name from `depositObjectMap[toggle].tag` is the robust read.
  - "cannot deposit" (states 2 and 3) is never spoken for an entry; a wrong-orientation entry with stock reads like an available one.
  - The category is opened by `SetActive`, not by pressing `HeaderToggle`, so `categoryExpandedStatus` disagrees with what is shown.
  - The amount label is `availableAmount.ToString()`, a raw count of rounded-up pickupable amounts (`GetAvailableAmount`).
  - Entries for undiscovered items are hidden when `hideUndiscoveredEntities` (serialized, value not visible in code), and a category with no visible entries is hidden.
  - Order of the non-category items follows the prefab hierarchy, which the code cannot show (probe).

#### PlanterSideScreen
- Shown for: a building with `PlantablePlot`. Example: Planter Box or Farm Tile (base game).
- Old reader: override `WalkPlanter` (`SideScreenOverrides.cs:2657-2747`), which runs the walker first and adds one line; commits c943762, ada1031, f34d930.
- What the old code knew:
  - Entries as for `ReceptacleSideScreen`; the entry name is the plant's name (`GetEntityName` returns the plant, not the seed), the description is the seed's `domesticatedDescription` (second paragraph of `PLANT_TOGGLE_TOOLTIP`).
  - Extent line, only when the plot is empty, has no active request, and a seed is chosen: "extends {directions}, clear" or "extends {directions}, blocked" (mod strings `RECEPTACLE.EXTENT_CLEAR`, `RECEPTACLE.EXTENT_BLOCKED`; directions from `BUILD_MENU.EXTENT_UP|DOWN|LEFT|RIGHT`), inserted before the request button (`:2667-2746`).
  - The footprint is the seed's preview prefab (`PlantableSeed.PreviewID`) `OccupyArea`, not the plant's, because `ValidPlant` checks the preview (commit ada1031). Growth extent is the highest y offset plus one, since the preview origin is one cell out from the plot (commit f34d930). A ceiling plot (`ReceptacleDirection.Bottom`) flips up to down and left to right. Blocked is `!plot.ValidPlant`, read at speech time.
  - Mutation options (Spaced Out, once any non-original subspecies is discovered) come out through the walker's generic MultiToggle branch.
  - TextFilter strips the "(Original)" mutation suffix from plant names (`legacy/OniAccess/Speech/TextFilter.cs:58-91, 129-131`, commit f727d87).
- Game controls: base class members plus `mutationPanel`, `mutationContainer`, `subspeciesToggles` (option GameObject to subspecies Tag; MultiToggle states 0 available, 1 selected, 2 unavailable, 3 selected and unavailable; label "name (count)"), `selectSpeciesPrompt`, `RequirementsDescriptorPanel`, `HarvestDescriptorPanel`, `EffectsDescriptorPanel`, `selectedSubspecies`.
- Gaps:
  - The walker drops every mutation option after the first: `IsRedundantMultiToggle` treats any preceding sibling MultiToggle as the row's own toggle (`SideScreenWalker.cs:564-585`), and the options are siblings in `mutationContainer`. Needs a probe to confirm.
  - Mutation options are destroyed and recreated on every `UpdateState` (`RefreshSubspeciesToggles`), so identity must be the subspecies Tag.
  - A side-facing plot (`ReceptacleDirection.Side`) is treated as upward in the extent line.
  - The extent line uses its own mod strings; the game's rotation warnings ("Requires upward plot orientation.") reach the player only through the description label.

#### IncubatorSideScreen
- Shown for: a building with `EggIncubator`. Example: Incubator (base game).
- Old reader: override `WalkIncubator` (`SideScreenOverrides.cs:1906-1938`), which runs the walker and replaces the continuous toggle item; commit 30e7ea8.
- What the old code knew:
  - Entries as for `ReceptacleSideScreen` (eggs); `RequiresAvailableAmountToDeposit` is false, so every egg is selectable whatever the stock.
  - `continuousToggle` state 0 means on (inverted). The old code labels it with the game's `UI.CRAFT_CONTINUOUS` and reads `EggIncubator.autoReplaceEntity` for on or off.
- Game controls: base class members plus `continuousToggle` (MultiToggle; its `onClick` flips `autoReplaceEntity`).
- Gaps: the replacement only happens if the walker emitted an item for the toggle's GameObject; if the generic branch dropped it (blank label, or redundant sibling), the toggle is silently missing.

#### SpecialCargoBayClusterSideScreen
- Shown for: a building with `SpecialCargoBayClusterReceptacle`. Example: Critter Cargo Bay (Spaced Out). It is a rocket module but its screen is a receptacle, so it stays in this family.
- Old reader: walker only (overrides are keyed by exact type), as for `ReceptacleSideScreen`.
- What the old code knew: nothing specific.
- Game controls: base class members plus `descriptionContent`; `RequiresAvailableAmountToDeposit` is false; the description is blanked when occupied.
- Gaps: as for `ReceptacleSideScreen`.

### Family C: small pickers and buttons

#### LureSideScreen
- Shown for: a building with `CreatureLure`. Example: Airborne Critter Lure (base game).
- Old reader: override `WalkLure` (`SideScreenOverrides.cs:2146-2194`); commit c934ee8 ("misleading MultiToggle states").
- What the old code knew: one item per active toggle in `toggle_container`, label from the row's `Label` reference (the bait element's name), "selected, name" when `target_lure.activeBaitSetting` equals the row's tag (found by reverse lookup in `toggles_by_tag`); tooltip suppressed.
- Game controls: `toggle_container`, `toggles_by_tag` (Tag to MultiToggle; state 2 selected, 1 not), `target_lure` (`activeBaitSetting`, `baitTypes`). Pressing the selected bait clears it (`SelectToggle` sets `Tag.Invalid`).
- Gaps: the tooltip naming the critter each bait attracts (`LURE.ATTRACTS`) is suppressed. `toggles_by_tag` only grows across targets.

#### DispenserSideScreen
- Shown for: a building with `IDispenser`. The only implementer is `PajamaDispenser`, on the Pajama Cubby (`GravitasContainerConfig`, a Gravitas facility prop, not buildable).
- Old reader: override `WalkDispenser` (`SideScreenOverrides.cs:1848-1904`); commit 0851a1e.
- What the old code knew: the dispense button first (label from its child LocText, which the game switches between `DISPENSERSIDESCREEN.BUTTON_DISPENSE` and `BUTTON_CANCEL`), then item rows as display-only labels, "selected, name" when the row's MultiToggle is in state 0.
- Game controls: `dispenseButton`, `itemRowContainer`, `rows` (Tag to row; references `Icon`, `Label`), `targetDispenser` (`DispensedItems()`, `SelectedItem()`, `HasOpenChore()`). The rows have no `onClick`: `SelectTag` is never wired, so they really are display only.
- Gaps: none seen.

#### MissileSelectionSideScreen
- Shown for: a building or state machine implementing `IMissileSelectionInterface`. The only implementer is `MissileLauncher.Instance`. Example: Meteor Blaster (base game).
- Old reader: walker only, same row shape as `FlatTagFilterSideScreen` (`Label`, `Icon`, `Toggle`); "label, on|off" from the generic MultiToggle branch.
- What the old code knew: nothing specific.
- Game controls: `headerLabel` (never set in code), `listContainer`, `rows` (Tag to row; `Toggle` state 1 allowed), `targetMissileLauncher` (`AmmunitionIsAllowed`, `ChangeAmmunition`, `GetValidAmmunitionTags`). `GetTitle()` is `MISSILESELECTIONSIDESCREEN.TITLE`. The long-range Blastshot row appears only in Spaced Out or when the Large Impactor event exists (`UpdateLongRangeMissiles`). Sort order 500.
- Gaps: a row press calls `DetailsScreen.Instance.Refresh`, which can show or hide the Meteor Blaster's `FlatTagFilterSideScreen` in the same tab; nothing tells the player.

#### SuitLockerSideScreen
- Shown for: a building with `SuitLocker`. Example: Atmo Suit Dock (base game).
- Old reader: walker only: the active panel's LocText as a label and its KButtons as buttons, each with its tooltip (found in children) and ", unavailable" when `isInteractable` is false.
- What the old code knew: nothing specific.
- Game controls: `initialConfigScreen` with `initialConfigLabel`, `initialConfigRequestSuitButton`, `initialConfigNoSuitButton`; `regularConfigScreen` with `regularConfigLabel` (the dock's Main status item name, tooltip its description), `regularConfigRequestSuitButton` (request or cancel request), `regularConfigDropSuitButton`; `suitLocker` (`smi.sm.isConfigured`, `smi.sm.isWaitingForSuit`, `GetStoredOutfit()`).
- Gaps: the panel swap, the request button's label and both buttons' interactable state are set in `Update()`, one frame after a press.

### Family D: recipes

#### ComplexFabricatorSideScreen
- Shown for: an enabled `ComplexFabricator`. Example: Microbe Musher (base game). Every fabricator in the game uses the `ListQueueHybrid` style.
- Old reader: override `WalkComplexFabricator` (`SideScreenOverrides.cs:475-624`); commits abdcc6d, 0851a1e, 09fe370. The queue screen it opens is `SelectedRecipeQueueScreen`, read by `legacy/OniAccess/Handlers/Screens/RecipeQueueHandler.cs` (see the parity file).
- What the old code knew:
  - Reading order: `currentOrderLabel` ("Current order: ..."), `nextOrderLabel`, then either `noRecipesDiscoveredLabel` alone (the walk stops there) or `subtitleLabel` (the game's subtitle with the "(found/total)" discovery count), then one item per recipe row (`:482-623`).
  - Recipe row: "name, queue status[, unavailable]". Name from the row's `Label` reference. Queue status from row references: `InfiniteIcon` active gives "continuous"; else `CountLabel` empty or "0" gives "not queued"; else "{n} queued" (mod strings `FABRICATOR.CONTINUOUS`, `NOT_QUEUED`, `QUEUED`). "unavailable" (`FABRICATOR.UNAVAILABLE`) when `TechRequired` is active, else when the label's colour has red above 0 (the game paints it grey when no variant has its ingredients); the two are exclusive so it is not said twice (commit 09fe370). Tooltip suppressed. Enter presses the row's KToggle, which opens the queue screen.
- Game controls: `recipeToggles` (row GameObjects in order), `recipeCategoryToggleMap` (row to its `ComplexRecipe` list; all share one `recipeCategoryID`), `selectedToggle`, `selectedRecipeCategory`, `currentOrderLabel`, `nextOrderLabel`, `subtitleLabel`, `subtitleTooltip` (lists undiscovered recipes), `noRecipesDiscoveredLabel`, `targetFab` (`GetRecipeCategoryQueueCount`, `GetRecipeQueueCount`, `QUEUE_INFINITE` = -1), `HasAllRecipeRequirements(recipe)`, `CycleRecipe(int)`, `recipeScreen`. Row references: `Label`, `CountLabel`, `InfiniteIcon`, `TechRequired` (a KButton that opens the research screen at the required tech), `QueueBoxButton` (KButton: opens the queue screen, or on the open row selects the next queued variant), `DotContainer` (one dot per queued variant when more than one, up to five), `QueueTooltip` (the queue breakdown), `ButtonTooltip` (name, description, `runTimeDescription`, "additional ingredient options").
- Gaps:
  - Unavailability is guessed from label colour; the game's state is `HasAllRecipeRequirements` for any recipe in the row's category (`RefreshIngredientAvailabilityVis`), which also sets the KToggle flourish to `Disabled` or `DisabledActive`.
  - `CountLabel` is the category total; the per-variant breakdown in `QueueTooltip` is never spoken.
  - The `TechRequired` button (open research) and the `QueueBoxButton` are not offered.
  - The recipe description and `runTimeDescription` in `ButtonTooltip` are suppressed here.
  - `Initialize` destroys and recreates every row on `SetTarget`; identity must be the `recipeCategoryID`.

### Family E: assignment and ownership

#### AssignableSideScreen
- Shown for: an `Assignable` with `CanBeAssigned` and no `AssignmentGroupController`. Example: Cot (base game). Rocket crew assignment (`AssignmentGroupControllerSideScreen`, a secondary screen of `AssignPilotAndCrewSideScreen`) is not this class.
- Old reader: override `WalkAssignable` and `AddAssignableRow` (`SideScreenOverrides.cs:968-1047`); commit 7321578.
- What the old code knew: `currentOwnerText` is always the game's "Unassigned" placeholder and is skipped (`:975`). One button per active `AssignableSideScreenRow` in `rowGroup` sibling order: "name, state", name from `targetIdentity.GetProperName()`, state by `currentState`: Selected gives "assigned", Unassigned gives "unassigned", Disabled gives the game's `ASSIGNABLESIDESCREEN.DISABLED`, AssignedToOther gives the row's `assignmentText` (the name of the item of this kind that the duplicant already owns). Tooltip suppressed.
- Game controls: `rowGroup`, `identityRowMap` (IAssignableIdentity to row), `dupeSortingToggle` and `generalSortingToggle` (MultiToggles; sort by name or by assignment, a second press reverses), `currentOwnerText`, `targetAssignable` (`assignee`, `CanAssignTo`, `canBePublic`, `customAssignablesUITooltipFunc`). Row: `targetIdentity`, `currentState`, `assignmentText`, MultiToggle (state equals `currentState`). Rows include a "Public" group row first when `canBePublic`, or a single room row when the room's primary constraint is not met.
- Gaps:
  - Tooltips suppressed, including the Disabled reason and the Bionic booster tooltip (`BionicUpgradeComponent.GetTooltipForMinionAssigment`: how many of this booster the duplicant has and free slots).
  - The two sort toggles are not offered.
  - Every refresh destroys and recreates the rows (`rowPool.DestroyAll`); identity must be the IAssignableIdentity.

#### OwnablesSidescreen
- Shown for: an object with `IAssignableIdentity` that is not a `MinionAssignablesProxy`; in practice a duplicant. Example: any duplicant (base game).
- Old reader: override `WalkOwnables` and `AddOwnableItemRow` (`SideScreenOverrides.cs:926-966, 1082-1099`); commit 18e0725. The slot picker it opens is `OwnablesSecondSideScreen`, read by `legacy/OniAccess/Handlers/Screens/OwnablesSecondHandler.cs`.
- What the old code knew: one drillable label per active category row ("Suits", "Amenities", from `titleLabel`), children one button per active item row: the row's `textLabel` ("Slot: item", "Slot: Assign", or "Slot: Ineligible"), then ", locked" when `IsLocked`, else ", assigned" when `SlotIsAssigned`. Tooltip suppressed. Enter presses the row's MultiToggle, which opens the slot picker.
- Game controls: `categoryRows` (`OwnablesSidescreenCategoryRow`: `titleLabel`, `itemRows`), item row (`OwnablesSidescreenItemRow`: `textLabel`, `toggle` MultiToggle with 1 shown as selected, `IsLocked`, `SlotIsAssigned`, `SlotInstance`, `Slot`, `tooltip`), `titleSection` (shown for bionic duplicants only), `SetSelectedSlot(AssignableSlotInstance)`, `OnSlotInstanceSelected`.
- Gaps: ", locked" repeats the game's "Ineligible"; the item description in the tooltip (`ITEM_ASSIGNED`) is suppressed; which row is selected (open in the picker) is not said.

#### BionicSideScreen
- Shown for: a duplicant with `BionicBatteryMonitor` (Bionic Booster Pack). Example: a Bionic duplicant.
- Old reader: override `WalkBionic` (`SideScreenOverrides.cs:1049-1080`); commit 75563d3.
- What the old code knew: one button per active slot in `bionicSlots`: "locked" when `upgradeSlot.IsLocked` (the slot label itself is dropped); "{installed booster}, {label}" when installed; "{assigned booster}, {label}" when assigned; else the label. Tooltip suppressed. Enter presses the slot's MultiToggle.
- Game controls: `bionicSlots` (`BionicSideScreenUpgradeSlot`: `toggle`, `label`, `tooltip`, `upgradeSlot` with `IsLocked`, `HasUpgradeInstalled`, `HasUpgradeComponentAssigned`, `installedUpgradeComponent`, `assignedUpgradeComponent`, `GetAssignableSlotInstance()`), `lastSlotSelected`, `ownableSidescreen` (the sibling `OwnablesSidescreen`, found in `OnSpawn`), `ownableSecondSideScreenPrefab`. A slot press goes through `ownableSidescreen.SetSelectedSlot` when that sibling exists, else opens `OwnablesSecondSideScreen` itself; pressing the open slot again, or a locked slot, closes it.
- Gaps: a slot whose booster is being unassigned (`IsUnassigning`) still reads as assigned; the game shows it as empty. The installed booster's effects (`TOOLTIP.SLOT_INSTALLED` with `GenerateTooltipForBooster`) and the locked reason (Skill Points) are suppressed. Selected state is not said.

### Family F: access control

#### AccessControlSideScreen
- Shown for: a building with `AccessControl` whose `controlEnabled` is true. Example: Pneumatic Door (base game).
- Old reader: override `WalkAccessControl`, `AddAccessSection`, `AddAccessRow`, `GetRowEntityName` (`SideScreenOverrides.cs:708-924`); commits a26ef6d, cb92585, 634ccbe, 7cb7ec7.
- What the old code knew:
  - Locked door (`target.overrideAccess == Door.ControlState.Locked`, which also shows the game's `disabledOverlay`): one line, "Door locked, access control disabled" (mod string `ACCESS_CONTROL.LOCKED`), nothing else (`:722-729`).
  - Rotation: `Building.Orientation != Orientation.Neutral` means a horizontal door, where left reads as up and right as down (`:731-733`, commit 634ccbe). This matches `Grid.HasPermission`: for a horizontal restriction, moving up counts as the Left direction.
  - Sections in order: standard duplicants, bionic duplicants, robots (`:735-739`). A section whose header is inactive is skipped (the bionic header is inactive unless DLC3 is active for the save).
  - Section item: a toggle labelled by `CategoryLabel`, speaking "category, {left direction} allowed|blocked, {right direction} allowed|blocked" from the header's `ToggleLeft` and `ToggleRight` (state 0 allowed). Its children are two default toggles first ("default, passing from right to left, allowed"), then each entity row (`:786-855`). Enter on the section item presses `CollapseToggle`.
  - The section content is forced active with `SetActive(true)` because robots stay collapsed until first opened (`:816-823`, commit 7cb7ec7).
  - Entity row: "name, Using default|Using custom" (the game's `USING_DEFAULT` and `USING_CUSTOM`) from `UseDefaultButton` state 1 meaning default; Enter presses `UseDefaultButton`. Then, only when `DirectionToggles` is active (custom), two toggles "passing from right to left, allowed|blocked" and "passing from left to right, ..." (`:858-913`). Names: duplicants from `Portrait.identityObject.GetProperName()`, robots from `NameLabel` (`:915-924`).
  - Direction words are mod strings `PASS_LEFT`, `PASS_RIGHT`, `PASS_UP`, `PASS_DOWN` and `DEFAULT_PASS_*` (changes.md: "passing from right to left instead of just left").
- Game controls: `standardMinionSectionHeader` and `standardMinionSectionContent`, `bionicMinionSectionHeader` and `bionicMinionSectionContent`, `robotSectionHeader` and `robotSectionContent` (header references `CategoryLabel`, `ToggleLeft`, `ToggleRight`, `CollapseToggle` with 1 open and 0 closed, `HeaderTooltip`, `EmptyRow`, `Content`), `minionIdentityRows` (MinionAssignablesProxy to row), `robotRows` (robot model Tag to row; Flydo `FetchDrone` with DLC3, Rover `ScoutRover` with Spaced Out, Biobot `MorbRover` always), row references `Portrait`, `Icon`, `NameLabel`, `UseDefaultButton`, `AccessSettingLabel`, `ToggleLeft`, `ToggleRight`, `DirectionToggles`, `DittoMark`; `disabledOverlay`; `target` (`AccessControl`: `GetDefaultPermission`, `GetSetPermission`, `IsDefaultPermission`, `overrideAccess`); `robotsHasEverBeenOpened`.
- Gaps:
  - Sections are opened by `SetActive`, not by pressing `CollapseToggle`; Enter on the section item does press it, which closes the content the walk had forced open.
  - Rows are pooled and reassigned on every `Refresh` (`ClearOldRows`, `InstantiateIndentityRow`): a row GameObject can belong to another duplicant after a change. Identity must be the MinionAssignablesProxy or robot Tag.
  - `EmptyRow` sits inside the content and is active when a section is empty; whether the old walk speaks or skips it depends on its components (probe).
  - Tooltips suppressed (`MINION_SELECT_TOOLTIP`, which notes permissions apply only when the door is set to auto).

### Family G: not configuration side screens

#### MinionTodoSideScreen
- Shown for: a living duplicant (`MinionIdentity`, not `Dead`). It sits in the Errands tab, not Configuration. Example: any duplicant.
- Old reader: not the walker. `legacy/OniAccess/Handlers/Screens/Details/ErrandsSideTab.cs` reads it as the Errands tab (K2's tab).
- What the old code knew: a "Schedule" section with `currentShiftLabel`; a "Current task" section with `currentTask`; one section per active priority group headed by its `Title`, entries from `EntriesContainer` keyed by the chore id (`targetChore.id`). Entry speech: label, sub-label unless the label already ends with it, priority label, `moreLabel`, then the tooltip from "Total Priority:" on (`ErrandsSideTab.cs:131-163`).
- Game controls: `currentTask`, `currentShiftLabel`, `currentScheduleBlockLabel`, `taskEntryContainer`, `priorityGroups` (class, personal priority, HierarchyReferences with `Title`, `EntriesContainer`), `choreEntries`. `PopulateElements` reschedules itself every 0.1 seconds while shown.
- Gaps: `GetPriorityTooltip` searches for the English "Total Priority:" (`ErrandsSideTab.cs:160`), so in every other language the priority breakdown is lost.

#### RoleStationSideScreen
- Shown for: nothing. `IsValidForTarget` always returns false.
- Old reader: not read.
- What the old code knew: nothing.
- Game controls: `content`, `DescriptionText`.
- Gaps: none. The registration test still needs a section for it.

## S3: rockets, cluster and launch, telescopes, artifacts, the rest

38 classes. Game source is `~/oni-rig/game-source/Assembly-CSharp/<Class>.cs`. Old overrides are in `legacy/OniAccess/Widgets/SideScreenOverrides.cs` (registered at lines 10 to 51). "Walker only" means the class has no override and was read by `legacy/OniAccess/Widgets/SideScreenWalker.cs` `WalkDefault` (line 54).

Facts that apply to the whole family:

- The old Configuration tab (`legacy/OniAccess/Handlers/Screens/Details/ConfigSideTab.cs:32`) makes one section per active screen in the `DetailsScreen.sideScreens` list order, not the order the game displays them in. The game sorts by `GetSideScreenSortOrder()` descending (`DetailsScreen.cs:775`). Rocket screens all have distinct orders, so the old order differs from the visual one: Interior 105, RocketModule 104, ClusterDestination 103, AssignPilotAndCrew 102, SummonCrew 101, LaunchPad 100, most others 0, SelfDestruct and AutoPlumber -150, LaunchButton -1000.
- A section whose walk found no items is dropped silently (`ConfigSideTab.cs:48`). A title starting "MISSING" is replaced by the first LocText or the class name (`ConfigSideTab.cs:40`, `:53`).
- Item identity was `GameObject.GetInstanceID()` (`ConfigSideTab.cs:46`).
- Disabled buttons and toggles are listed with ", unavailable"; pressing one plays the game's "Negative" sound and says "unavailable" (`legacy/OniAccess/Widgets/WidgetOps.cs:16`, `legacy/OniAccess/Handlers/Screens/DetailsScreenHandler.cs:156`). A `ToggleWidget` over a `KButton` never reports disabled (`legacy/OniAccess/Widgets/ToggleWidget.cs`, `IsInteractable` checks only `KToggle`).
- Tooltips are spoken after the item from the first enabled `ToolTip` on the object, its children or its parents (`WidgetOps.cs:62`), unless the item sets `SuppressTooltip`.
- The game's `DropDown` builds its rows only on the first `Open()`, moves its row list to `GameScreenManager.ssOverlayCanvas` (outside the side screen), and sets each row's `button.isInteractable` in the refresh action at open time (`DropDown.cs:114`, `:163`, `:203`). The old code never opened a game dropdown; it called the selection callback itself.
- `BuildingSettings` (the I key's settings readout, `legacy/OniAccess/Handlers/Tiles/BuildingSettings.cs`) reads none of this family's components.

### Rocket modules and crew

Shown on a rocket module, a Rocket Platform or a Rocket Control Station. All Spaced Out.

#### RocketModuleSideScreen
- Shown for: any building with `ReorderableBuilding`, that is every rocket module. Example: a Solo Spacefarer Nosecone on a Rocket Platform (Spaced Out).
- Old reader: override WalkRocketModule (legacy/OniAccess/Widgets/SideScreenOverrides.cs:1779).
- What the old code knew:
  - Order: module name, module description, Add module, Change module, Deconstruct or Cancel deconstruct, Move up, Move down (`:1782` to `:1845`).
  - Name is `ReorderableBuilding.GetProperName()` and description `Building.Desc`, read from the building, because `moduleNameLabel` and `moduleDescriptionLabel` read back blank or as the prefab placeholder (commits a7fd026, 52d635b).
  - The remove button's label is read live from `removeButtonLabel`, which the game switches between remove and cancel (`:1819`).
  - Move up and Move down are icon-only, so the walker named both after the screen title; the override uses the mod strings `BUTTONS.MOVE_UP` and `BUTTONS.MOVE_DOWN` (commit 228adca, `:1829`).
  - Add and Change open `SelectModuleSideScreen` as a secondary screen (see parity file, select module).
- Game controls: `addNewModuleButton`, `changeModuleButton`, `removeModuleButton` with `removeButtonLabel`, `moveModuleUpButton`, `moveModuleDownButton` (all `KButton`); state from the private `reorderable` (`CanChangeModule`, `CanRemoveModule`, `CanSwapUp`, `CanSwapDown`); each button's tooltip carries the reason when it is disabled (`UpdateButtonStates`).
- Gaps: reads `reorderable` by `Traverse` with no guard (`:1780`). The disabled reasons are only heard through the tooltip.

#### LaunchButtonSideScreen
- Shown for: any `RocketModuleCluster`, or a `LaunchPad` whose landed rocket has a command module. Example: any module of a built rocket (Spaced Out).
- Old reader: walker only: the `KButton` branch (label from the button's child LocText) and the `LocText` branch for `statusText`.
- What the old code knew: nothing specific. The button's label and tooltip are rewritten by the game every second (`Update`, `Refresh`), and the walker reads them live.
- Game controls: `launchButton` (`KButton`, label `GetComponentInChildren<LocText>()`, tooltip `GetComponentInChildren<ToolTip>()`), `statusText` (`LocText`). Private `acknowledgeWarnings`.
- Gaps: two-press flow: with launch warnings the first press only sets `acknowledgeWarnings` and relabels the button; the next press launches; a press while a launch is requested cancels it (`TriggerLaunch`). The walker speaks the new label only if the player re-reads the item. Automation-controlled launch disables the button (reason in its tooltip).

#### ClusterDestinationSideScreen
- Shown for: a passenger or robo-pilot module, a Rocket Control Station whose rocket is not launching, or any object with an assignable `ClusterDestinationSelector` (the rocket itself, the Interplanetary Launcher, the Meteor Blaster in Spaced Out). Example: Spacefarer Module (Spaced Out).
- Old reader: override WalkClusterDestination (legacy/OniAccess/Widgets/SideScreenOverrides.cs:1459), which runs `WalkDefault` and then fixes up.
- What the old code knew:
  - Removes the standalone `landingPlatformInfoLabel` item, which repeated the pad (commit 594919f, `:1463`).
  - Replaces the dropdown's open button with a cyclable radio group: "first available" (game string `FIRSTAVAILABLE`), then every pad from `LaunchPad.GetLaunchPadsForDestination(selector.GetDestination())` (`:1478` to `:1500`).
  - Pads where `Clustercraft.CanLandAtPad` returns `CanNeverLand` are left out of the cycle, and their names and fail reasons are appended to the dropdown's speech (`:1490`, `:1513`).
  - The dropdown speaks `landingPlatformInfoLabel` live (`:1525`).
  - The rest (destination label, Change and Clear destination, round trip label and button) comes from the walker.
- Game controls: `destinationInfoLabel`, `changeDestinationButton` (enters the cluster map's select-destination mode), `clearDestinationButton`, `landingPlatformInfoLabel`, `launchPadDropDown` (`DropDown`, `openButton`, `selectedLabel`), `roundTripInfoLabel`, `roundTripButtonLabel`, `repeatButton`; private properties `targetSelector`, `targetRocketSelector`.
- Gaps:
  - Picking a pad called `RocketClusterDestinationSelector.SetDestinationPad` directly, not the dropdown's row (`:1484`, `:1497`).
  - "Unavailable: " is hardcoded English (`:1513`).
  - The game lists the never-land pads as disabled rows with the reason as tooltip (`PadDropDownEntryRefreshAction`); the old code hid them from the cycle.
  - The game's `Refresh` runs only on show and on the selector's destination events; labels are read live from those LocTexts.
  - The clear button's label may come from the walker's fallback to the screen title if it has no text (probe).

#### AssignPilotAndCrewSideScreen
- Shown for: a passenger or robo-pilot module, or a Rocket Control Station not in flight or launching. Example: Spacefarer Module (Spaced Out).
- Old reader: override WalkAssignPilotAndCrew (legacy/OniAccess/Widgets/SideScreenOverrides.cs:2613): `WalkDefault`, then the `infoLabel` item's speech gains ", Copilot: Robo-Pilot" (mod string `SIDESCREENS.COPILOT_ROBO`) while `copilotImage` is active (commit 3d81b38).
- What the old code knew: the copilot is shown only as a sprite; `copilotImage` is active exactly when there is both a robo-pilot module and a duplicant pilot (`Refresh`).
- Game controls: `infoLabel`, `editCrewButton` (opens `AssignmentGroupControllerSideScreen` as a secondary screen, disabled with tooltip `editCrewTooltip` when there is no passenger module), `copilotImage`, `pilotImage`.
- Gaps: none seen beyond the general walker risks.

#### SummonCrewSideScreen
- Shown for: same targets as AssignPilotAndCrew. Example: Spacefarer Module (Spaced Out).
- Old reader: walker only: `LocText` branch for `infoLabel`, `KButton` branch for `button` (label from `buttonLabel`).
- What the old code knew: nothing specific.
- Game controls: `infoLabel` with `infoLabelTooltip`, `button` with `buttonLabel` and `buttonTooltip`. The state machine is private (`CurrentState`), rebuilt by `Refresh` every 1000 ms only while awaiting crew.
- Gaps: none seen; the info label carries "boarded x of y" while waiting.

#### RocketInteriorSectionSideScreen
- Shown for: a rocket module, a Rocket Control Station, a `ClustercraftInteriorDoor`, or a `Clustercraft`. Example: any rocket module (Spaced Out).
- Old reader: walker only: `KButton` branch, label from `buttonLabel`.
- What the old code knew: nothing specific.
- Game controls: `button`, `buttonLabel` (View interior or View exterior), `tooltip` (reason when disabled).
- Gaps: pressing switches the active world and selects another entity (the control station or interior door, or the passenger module going out), so the details screen retargets under the player.

#### RocketRestrictionSideScreen
- Shown for: a Rocket Control Station (`RocketControlStation.StatesInstance`). Example: Rocket Control Station inside a Spacefarer Module (Spaced Out).
- Old reader: override WalkRocketRestriction (legacy/OniAccess/Widgets/SideScreenOverrides.cs:2633): `WalkDefault`, whose radio collapse turns the two `KToggle`s into one cyclable dropdown named by the screen title, with the selected member's tooltip spoken (changes.md "Side screen dropdown options ... now speak their tooltip"). When `automationControlled` is active, the item under it becomes a label speaking the game strings `AUTOMATION` and `AUTOMATION_TOOLTIP` (commit cb3c552).
- What the old code knew: with a logic wire connected the game hides both toggles and shows `automationControlled` (`UpdateButtonStates`).
- Game controls: `unrestrictedButton`, `spaceRestrictedButton` (`KToggle`, `isOn` set by the game), `automationControlled` (`GameObject`); private `controlStation` (`RestrictWhenGrounded`, `IsLogicInputConnected()`).
- Gaps: the radio collapse depends on exactly one toggle reading as on (`SideScreenWalker.cs:844`).

#### SelfDestructButtonSideScreen
- Shown for: a `CraftModuleInterface` tagged `RocketInSpace`. Example: a rocket in flight, selected on the cluster map (Spaced Out).
- Old reader: walker only: `KButton` branch for `button`, `LocText` branch for `statusText`.
- What the old code knew: nothing specific.
- Game controls: `button` (label and tooltip on children), `statusText`; private `acknowledgeWarnings`.
- Gaps: two-press confirm: the first press only relabels the button to its confirm text; the second destroys the rocket (`TriggerDestruct`). The relabel is heard only if the player re-reads.

#### LaunchPadSideScreen
- Shown for: a `LaunchPad`. Example: Rocket Platform (Spaced Out).
- Old reader: walker only. `DescriptionText` by the `LocText` branch, `startNewRocketbutton` by the `KButton` branch, each waiting-to-land row as a separate craft-name label and a "Land" or "Cancel landing" button, `nothingWaitingRow` as a label.
- What the old code knew: nothing specific.
- Game controls: `startNewRocketbutton` (opens `SelectModuleSideScreen`; disabled with a tooltip when the pad is not operational or has a rocket), `devAutoRocketButton` (instant build mode only), `landableRowContainer` rows in `waitingToLandRows` (each with a craft-name LocText and a `KButton`; disabled with the `CanLandAtPad` fail reason as tooltip), `nothingWaitingRow`.
- Gaps: a row's button is not tied to its craft name, so two waiting rockets give two identical "Land" buttons. Rows are rebuilt only on the pad's event (`RefreshWaitingToLandList`).

### Clustercraft and cluster map entities

Shown when a rocket or an asteroid is selected, usually from the cluster map. All Spaced Out.

#### ModuleFlightUtilitySideScreen
- Shown for: a `Clustercraft` with a module carrying an `IEmptyableCargo` SMI, or a Rocket Control Station in such a rocket. Example: a rocket with a Rover's Module, Trailblazer Module or Orbital Cargo Module (Spaced Out).
- Old reader: override WalkModuleFlightUtility (legacy/OniAccess/Widgets/SideScreenOverrides.cs:1535).
- What the old code knew:
  - One drillable group per module panel, named by the module's proper name; duplicate names are numbered "Name 1", "Name 2" (commit d7c3c51, `:1546`, `:1667`).
  - Children: the action button labelled live by `IEmptyableCargo.GetButtonText` (`:1563`); the repeat toggle only when `CanAutoDeploy`, state from `AutoDeploy`, labelled with the game string `REPEAT_BUTTON_TOOLTIP` (`:1573`); Select target only when `CanTargetClusterGridEntities`, spoken from the button's own LocText, which the game sets to the target's name once chosen (`:1591`); Clear target only when `EntityClusterDestinationSelector.GetClusterEntityTarget()` is set (commit 0851a1e, `:1610`); the duplicant dropdown only when `ChooseDuplicant` (`:1623`).
  - The duplicant dropdown is a cyclable radio group: "None" (game `UI.DROPDOWN.NONE`), then `DropDown.Entries`; current state from `ChosenDuplicant`; speech is `selectedLabel` (commit d7c3c51).
- Game controls: private `modulePanels` (`Dictionary<IEmptyableCargo, HierarchyReferences>`); per panel references `button`, `repeatButton`, `targetButtons`, `selectTargetButton`, `clearTargetButton`, `dropDown`, `selectedPortrait`, `label`.
- Gaps:
  - Duplicant choice called the dropdown's private `onEntrySelectedAction` directly (`:1631`), skipping the game's row refresh that disables a duplicant already chosen by another module (`DropDownEntryRefreshAction`). The same duplicant could be put on two modules.
  - The dropdown's open button is disabled once the module is deployed (`openButton.isInteractable = !module.ModuleDeployed`); the old radio group still cycled.
  - Select target is disabled once a target is set; the action button is disabled when `CanEmptyCargo()` is false, with `GetButtonToolip` as tooltip.

#### CargoModuleSideScreen
- Shown for: a `Clustercraft` with an `IHexCellCollector` module (Research Module; Artifact Transport Module and Critter Cargo Bay implement it too). Example: a rocket with a Research Module, selected on the cluster map (Spaced Out).
- Old reader: walker only: each panel's `label` and both progress bars' `label` LocTexts as flat labels.
- What the old code knew: nothing specific.
- Game controls: private `modulePanels` (`Dictionary<IHexCellCollector, GameObject>`), per panel `label`, `gatheringProgressBar`, `capacityProgressBar` (`GenericUIProgressBar.label`). Live data: `IHexCellCollector.CheckIsCollecting()`, `GetMassStored()`, `GetCapacity()`, `GetCapacityBarText()`.
- Gaps: labels are not grouped per module. The game refreshes the bars only when `ClusterMapSelectTool`'s selection is valid for this screen (`RefreshProgressBars`), so read the collector directly.

#### HarvestModuleSideScreen
- Shown for: a `Clustercraft` with a `ResourceHarvestModule` (Drillcone). Example: a rocket with a Drillcone (Spaced Out).
- Old reader: walker only: module `label`, `progressBar.label`, `diamondProgressBar.label` as labels.
- What the old code knew: nothing specific.
- Game controls: references on the screen's own `HierarchyReferences`: `label`, `progressBar`, `diamondProgressBar`. Live data: the module SMI's `sm.canHarvest`, its `Storage.MassStored()` and `Capacity()`.
- Gaps: none seen.

#### TemporalTearSideScreen
- Shown for: a `Clustercraft` at the Temporal Tear's location. Example: a rocket parked on the Temporal Tear (Spaced Out, late game).
- Old reader: walker only: `KButton` branch for the `button` reference, `LocText` for `label`.
- What the old code knew: nothing specific.
- Game controls: the screen's own `HierarchyReferences`: `button` (`KButton`, disabled unless the tear is open and a duplicant is aboard), `label` (one of three game strings).
- Gaps: none seen; the reason is in the label text.

#### ClusterGridWorldSideScreen
- Shown for: an `AsteroidGridEntity` (an asteroid on the cluster map). Example: select the home asteroid on the cluster map (Spaced Out).
- Old reader: walker only: `KButton` branch for `viewButton`.
- What the old code knew: nothing specific.
- Game controls: `viewButton` (switches the active world; disabled for an undiscovered world, reason in tooltip), `icon`.
- Gaps: none seen.

#### HabitatModuleSideScreen
- Shown for: nothing. `IsValidForTarget` always returns false.
- Old reader: not read (never active).
- Game controls: would be the screen's `HierarchyReferences` `button` and `label`.
- Gaps: none. Needs a "never shown" registration for the end state's section test.

### Condition checklists

#### CommandModuleSideScreen
- Shown for: a `LaunchConditionManager` (base game Command Capsule). Example: Command Capsule on a base game rocket (base game only; forbidden in Spaced Out).
- Old reader: override WalkCommandModule (legacy/OniAccess/Widgets/SideScreenOverrides.cs:162).
- What the old code knew:
  - Walks `conditionListContainer` directly to avoid doubled rows from nested scroll children (commit ac54057).
  - Each row is a `HierarchyReferences` with `Label` and `Check`; spoken "met" or "not met" (mod strings `STATES.CONDITION_MET`, `CONDITION_NOT_MET`), then the label (`SideScreenWalker.cs:410`). The row's tooltip (`GetStatusTooltip`) follows.
  - `destinationButton` (`MultiToggle`, opens the starmap) is spoken with its child LocText and a MultiToggle on or off state (`:165`).
- Game controls: `conditionListContainer` rows (private `conditionTable`), `destinationButton`, `debugVictoryButton` (instant build mode only). The game refreshes conditions every 1 s and hides a row whose parent condition fails.
- Gaps: `Check` is active only for `Ready`; a `Warning` condition reads "not met". The on or off state on the starmap button means nothing.

#### ConditionListSideScreen
- Shown for: nothing. `IsValidForTarget` always returns false. Its static `SetRowState` fills the process condition rows of the Status tab (`SimpleInfoScreen.cs:1588`).
- Old reader: override WalkConditionList (legacy/OniAccess/Widgets/SideScreenOverrides.cs:185), never reached.
- Game controls: `rowContainer`, private `rows`.
- Gaps: none. Needs a "never shown" registration.

### Telescopes, research and space-facing buildings

#### TelescopeSideScreen
- Shown for: a `Telescope` (base game Telescope). Example: Telescope (base game only).
- Old reader: walker only: `KButton` branch for `selectStarmapScreen`, `LocText` for `DescriptionText` (rich text, colour tags stripped by `GetParsedText`).
- What the old code knew: nothing specific. The starmap handler opens on the analysed destination when there is one (commit 887c361, in the starmap handler, not here).
- Game controls: `selectStarmapScreen` (opens the starmap), `DescriptionText`.
- Gaps: none seen.

#### ResearchSideScreen
- Shown for: a `ResearchCenter` or `NuclearResearchCenter`. Example: Research Station (base game and Spaced Out).
- Old reader: walker only: `KButton` for `selectResearchButton`, `LocText` for `DescriptionText` (active research name and per-type points, multi-line).
- What the old code knew: nothing specific.
- Game controls: `selectResearchButton` (toggles the research screen), `DescriptionText`. Live data: `Research.Instance.GetActiveResearch()` and its `progressInventory`.
- Gaps: the description is one multi-line label.

#### ClusterLocationFilterSideScreen
- Shown for: a `LogicClusterLocationSensor`. Example: Starmap Location Sensor (Spaced Out).
- Old reader: walker only. `headerLabel` by the `LocText` branch. Each row is a `HierarchyReferences` with `Label`, `Icon`, `Toggle`; which generic branch catches the `Toggle` and which label it takes depends on the prefab's child order (probe). A 2-state `MultiToggle` is spoken "on" or "off" (`WidgetOps.cs:221`).
- What the old code knew: nothing specific. `BuildingSettings` deliberately leaves cluster location lists out (`BuildingSettings.cs:19`).
- Game controls: `headerLabel`, private `emptySpaceRow` and `worldRows` (`Dictionary<AxialI, GameObject>`), each with `Toggle` (`MultiToggle`, state 1 means enabled). Live data: `sensor.ActiveInSpace`, `sensor.CheckLocationSelected(location)`.
- Gaps: rows for worlds not yet `Visible` are hidden by the game. Labels may be misattributed.

#### RailGunSideScreen
- Shown for: a `RailGun`. Example: Interplanetary Launcher (Spaced Out).
- Old reader: walker only: `KSlider` branch for `slider` (label guessed from child or sibling LocText), `KNumberInputField` branch for `numberInput` with `unitsLabel` as units, `LocText` for `DescriptionText` and `hepStorageInfo`.
- What the old code knew: the generic slider adjust invokes `onMove` after setting the value (`DetailsScreenHandler.cs:256`), which is what makes the rail gun store `launchMass`. Range 2 to 200 kg, so it is not formatted as a percentage (`WidgetOps.cs:246`).
- Game controls: `slider` (`KSlider`, its `onMove`, `onDrag`, `onPointerDown` all call `UpdateMaxCapacity`), `numberInput` (`KNumberInputField`, `onEndEdit`), `unitsLabel`, `hepStorageInfo` (radbolt cost, game string `SIDESCREEN_HEP_REQUIRED`), `DescriptionText`.
- Gaps: the slider value is spoken without unit; its label may be a neighbouring description (probe).

#### BaseGameImpactorImperativeSideScreen
- Shown for: a `MissileLauncher` SMI allowed to fire `MissileLongRange`, while the Demolior large impactor event is running, in a game without Spaced Out. Example: Meteor Blaster during the Demolior event (base game, Prehistoric Planet Pack).
- Old reader: override WalkBaseGameImpactorImperative (legacy/OniAccess/Widgets/SideScreenOverrides.cs:2343).
- What the old code knew: the values exist only in the two bar tooltips, so each item speaks the full tooltip text of `healthBarTooltip` and `timeBarTooltip` (commit 5bd415b).
- Game controls: private `healthBarLabel`, `timeBarLabel`, `healthBarTooltip`, `timeBarTooltip`, `healthBarFill`, `timeBarFill`; live data from the private `StatusMonitor` (`Health`, `def.MAX_HEALTH`, `TimeRemainingBeforeCollision`).
- Gaps: the game computes the tooltips only in `Build()` at `SetTarget`, so they are stale while the screen stays open. Read `StatusMonitor` and format with the game's two tooltip strings. Belongs with the Meteor Blaster's other screen, `MissileSelectionSideScreen`, which is in another family.

### Row pickers

One row per candidate; the game reuses rows by index, so a row object can stand for a different thing after a refresh.

#### GeoTunerSideScreen
- Shown for: a `GeoTuner.Instance`. Example: Geotuner (base game and Spaced Out).
- Old reader: override WalkGeoTuner (legacy/OniAccess/Widgets/SideScreenOverrides.cs:2104).
- What the old code knew: iterates `rowContainer` children with `HierarchyReferences` `label` and `amount`, and the row's `MultiToggle`; speaks name, "selected" when state is 1, and "N tuners" (mod string `GEOTUNER.TUNER_COUNT`) when the amount's parent is active (commit 6274db3). Done this way because the walker's redundant-MultiToggle rule dropped the rows.
- Game controls: `rowContainer`; per row `label`, `icon`, `amount`, the row's `MultiToggle` (`onClick`, `onDoubleClick` focuses the camera on the geyser) and its tooltips. Live data: `GeoTuner.Instance.GetFutureGeyser()`, `Components.Geysers`, `Studyable.Studied`.
- Gaps:
  - Tooltips are suppressed (`SuppressTooltip`), so unstudied geysers and the five-tuner limit message (`GEOTUNER_LIMIT_TOOLTIP`) are never heard, and pressing such a row does nothing without a word.
  - Unstudied geysers are only marked by a dimmed text style.
  - First row is the game's "nothing" option.

#### RemoteWorkTerminalSidescreen
- Shown for: a `RemoteWorkTerminal`. Example: Remote Controller (Bionic Booster Pack).
- Old reader: override WalkRemoteWorkTerminal (legacy/OniAccess/Widgets/SideScreenOverrides.cs:1966): row `label` and "selected" when `MultiToggle.CurrentState == 1` (commit 6274db3).
- Game controls: `rowContainer`; per row `label`, `icon`, `MultiToggle` (`onDoubleClick` focuses the camera on the dock). Live data: `RemoteWorkTerminal.FutureDock`, `Components.RemoteWorkerDocks` on the terminal's world. First row is "nothing selected".
- Gaps: tooltips suppressed (only `DOCK_TOOLTIP`, no loss).

#### RelatedEntitiesSideScreen
- Shown for: an `IRelatedEntities` component (`GeothermalPlantComponent`). Example: Geothermal Heat Pump (Frosty Planet Pack).
- Old reader: override WalkRelatedEntities (legacy/OniAccess/Widgets/SideScreenOverrides.cs:2064): row `label` with link formatting stripped, then the `status` LocText when active (commit 6274db3).
- Game controls: `rowContainer`, public `rows` (`Dictionary<KSelectable, GameObject>`); per row `KButton` (selects and focuses the entity), `label` (bold when that entity is the current selection), `status` (the entity's Main status item, refreshed every 1000 ms).
- Gaps: reads `.text`, which keeps the game's `<b>` tag for the selected entity until the speech filter. Pressing a row retargets the details screen.

#### GeneticAnalysisStationSideScreen
- Shown for: `GeneticAnalysisStation.StatesInstance`. Example: Botanical Analyzer (Spaced Out).
- Old reader: override WalkGeneticAnalysis (legacy/OniAccess/Widgets/SideScreenOverrides.cs:1999): `message` label when active, then each row as a toggle: `Label`, then `ProgressLabel` (allowed, forbidden, or no mutants).
- Game controls: private `message`, `contents`, `rowContainer`, `rows`; per row `Label`, `Icon`, `ProgressLabel`, the row's `KToggle` (`isOn = !forbidden`). Live data: `target.GetSeedForbidden(seedId)`.
- Gaps: none seen. Rows are reused by index.

#### ArtifactAnalysisSideScreen
- Shown for: `ArtifactAnalysisStation.StatesInstance`. Example: Artifact Analysis Station (Spaced Out).
- Old reader: walker only: each row has a `KButton` on its root, so the `KButton` branch reads it with the label from its child LocText (artifact name). The "no artifacts discovered" row is read the same way.
- What the old code knew: nothing specific. Title is formatted with the station's name (`GetTitle`).
- Game controls: private `rowContainer`, `rows` (by artifact id), `undiscoveredRow`; each row's `KButton` opens the game's event popup describing the artifact (`OpenEvent`).
- Gaps: none seen. The popup is a different screen.

### Art and decor

#### ArtableSelectionSideScreen
- Shown for: an `Artable` with `allowUserSelection` whose `CurrentStage` is not "Default", that is a finished artwork. Example: a painted Blank Canvas or a carved Sculpting Block (base game).
- Old reader: override WalkArtableSelection (legacy/OniAccess/Widgets/SideScreenOverrides.cs:1101).
- What the old code knew:
  - One toggle per active style from the private `buttons` (`Dictionary<string, MultiToggle>`), named from `Db.GetArtableStages()` (`:1118`).
  - Selected when the stage id equals the private `selectedStage`; then the decor as "+N Decor" (game `DUPLICANTS.STATS.DECOR.NAME`) (`:1140`, `:1149`).
  - Apply is labelled with the game's graphics-options "Apply" string, because the button's own text did not name its function (commit 0080990, `:1160`). Clear reads its own LocText (commit 6e40493).
- Game controls: `applyButton`, `clearButton`, private `buttons`, `selectedStage`, `target`.
- Gaps:
  - Picking a style only marks it; Apply commits and calls `SelectTool.Instance.Select(null)`, which closes the details screen. Clear also deselects.
  - The game hides styles of another quality tier (status item type) and locked ones.
  - The game adds a new click handler to each style toggle on every refresh (`RefreshButtons`); harmless.

#### MonumentSideScreen
- Shown for: a `MonumentPart`. Example: Great Monument base, middle or top (base game).
- Old reader: override WalkMonument (legacy/OniAccess/Widgets/SideScreenOverrides.cs:1183): one button per part style, name from `Db.GetMonumentParts().GetParts(part)` paired by index with the private `buttons`, "selected" when the part's private `chosenState` matches; then the flip button by its LocText.
- Game controls: private `buttons` (`List<GameObject>` with `KButton`), `flipButton`, `debugVictoryButton` (instant build mode, top part only, skipped).
- Gaps: none seen.

#### PixelPackSideScreen
- Shown for: a `PixelPack`. Example: Pixel Pack (base game).
- Old reader: override WalkPixelPack (legacy/OniAccess/Widgets/SideScreenOverrides.cs:53).
- What the old code knew:
  - Palette group ("color palette, N colors"), one button per swatch named by `ColorNameUtil.GetColorName(Image.color)`, with "selected" from the swatch's `selected` reference and "in use" from its `used` reference.
  - Active colors and standby colors groups, one button per pixel "pixel N, colour".
  - The three copy and swap buttons by their LocText.
  - Colour names are mod strings matched to the game's exact swatch colours (`legacy/OniAccess/Widgets/ColorNameUtil.cs`).
- Game controls: `colorSwatchContainer` children (`KButton`, `Image.color`, references `selected` and `used`), `activeColors` and `standbyColors` (`List<GameObject>`, `KButton`, `Image.color`), `copyActiveToStandbyButton`, `copyStandbyToActiveButton`, `swapColorsButton`, `paintingColor`, `targetPixelPack.colorSettings`.
- Gaps:
  - The palette has two identical black swatches; the game's colour dictionary keeps the second, so only it shows "in use".
  - `ColorNameUtil` names 52 of the 55 distinct colours. The last three pastel swatches (RGB 184,248,216; 0,252,252; 216,216,216) have no entry and are spoken by their object name.
  - Live state is cleaner from `paintingColor` and `targetPixelPack.colorSettings` than from the reference objects.
  - The game adds a click handler to every slot on each `SetTarget`; harmless.

### Story, printing pod and single-button buildings

#### TelepadSideScreen
- Shown for: a `Telepad`. Example: Printing Pod (base game and Spaced Out).
- Old reader: override WalkTelepad (legacy/OniAccess/Widgets/SideScreenOverrides.cs:1311).
- What the old code knew:
  - Buttons named from game strings because they are icon-only: `IMMIGRANTSCREEN.IMMIGRANTSCREENTITLE`, `TELEPADSIDESCREEN.SUMMARY_TITLE`, `TELEPADSIDESCREEN.SKILLS_BUTTON` (commit e99492b).
  - Badges appended: "new achievements" while `newAchievementsEarned` is active, "skill points available" while `skillPointsAvailable` is active (mod strings `TELEPAD.*`).
  - Victory conditions: one group per achievement from `victoryConditionsContainer`, rows "met" or "not met" from the row's `Check` image `enabled`, then the label (`:1440`).
- Game controls: private `viewImmigrantsBtn`, `viewImmigrantsBtnText`, `immigrantBtnAttentionIcon`, `viewColonySummaryBtn`, `newAchievementsEarned`, `openRolesScreenButton`, `skillPointsAvailable`, `viewResearchBtn`, `researchAttentionIcon`, `victoryConditionsContainer`.
- Gaps:
  - The override reads a field `timeLabel` (`:1326`) that the game class does not have (also absent from both older decompiles in the main checkout). Nothing is emitted for it, so the time until the next printing was never spoken. The game writes that time into `viewImmigrantsBtnText`, on the immigrants button, which is disabled while waiting; the old code labels that button with a fixed string.
  - `viewResearchBtn` and the research attention icon are not read.
  - The game hides the whole screen (`gameObject.SetActive(false)`) while the pod is not operational or the game is over (`Update`).
  - Victory rows' tooltips carry the progress text (`UpdateVictoryConditions`).

#### PrinterceptorSideScreen
- Shown for: a `HijackedHeadquarters.Instance` in its operational state. Example: Printerceptor (the Hijacked Headquarters story trait).
- Old reader: walker only: `KButton` branch for `printButton` and `interceptButton`, `LocText` for `interceptStateLabel`, `databankCountLabel` and whatever text `lockedSection` holds.
- What the old code knew: nothing specific.
- Game controls: private `printButton` (opens the printerceptor screen), `interceptButton`, `interceptStateLabel`, `databankCountLabel`, `progressIndicators`, `meterSection`, `lockedSection`. Refreshed every frame in `ScreenUpdate`; both buttons carry their disabled reasons in tooltips.
- Gaps: probably belongs with S7, which owns the printerceptor screen.

#### GeneShufflerSideScreen
- Shown for: a `GeneShuffler`. Example: Neural Vacillator (a world feature, base game and Spaced Out).
- Old reader: walker only: `label` by `LocText`, `button` by `KButton` (label `buttonLabel`). When idle the game hides `contents`, the walk finds nothing and the section is dropped.
- Game controls: private `label`, `button`, `buttonLabel`, `contents`. The button completes the work or requests or cancels a recharge.
- Gaps: none seen.

#### WarpPortalSideScreen
- Shown for: a `WarpPortal`. Example: Teleporter Transmitter (a world feature, Spaced Out).
- Old reader: walker only: `label`, `button` (start), `cancelButton`, `progressLabel` (recharge percent).
- Game controls: private `label`, `button`, `buttonLabel`, `cancelButton`, `cancelButtonLabel`, `progressBar`, `progressLabel`.
- Gaps: none seen.

#### SealedDoorSideScreen
- Shown for: every `Door`. The game hides `ContentContainer` unless `Door.isSealed`. Example: a sealed door in a Gravitas facility (base game and Spaced Out).
- Old reader: walker only: `label` and `button` (unseal) when sealed. On an ordinary door the walker falls back to the screen's own transform (`SideScreenWalker.cs:57`); whether anything outside the container is read is a probe.
- Game controls: private `label`, `button` (`Door.OrderUnseal()`), `target`.
- Gaps: belongs with the door screens of another family.

#### LoreBearerSideScreen
- Shown for: a `LoreBearer` that is not hidden and has lore (Gravitas desks, computers and the like). Example: a Gravitas desk in a world's ruins (base game and Spaced Out).
- Old reader: walker only: `KButton` branch for `button`.
- Game controls: `button` (label `target.SidescreenButtonText`, tooltip `SidescreenButtonTooltip`, interactable `SidescreenButtonInteractable()`).
- Gaps: none seen.

### Debug and never shown

#### AutoPlumberSideScreen
- Shown for: any `Building`, only in instant build (debug) mode.
- Old reader: walker only: five `KButton`s by their child LocText.
- Game controls: `activateButton`, `powerButton`, `pipesButton`, `solidsButton`, `minionButton`.
- Gaps: a developer tool; a plain section is enough.

#### NoConfigSideScreen
- Shown for: nothing (`IsValidForTarget` returns false). The details screen's "no configuration" title is set by `DetailsScreen.RefreshTitle` from `UI.UISIDESCREENS.NOCONFIG.TITLE`, not by this class.
- Old reader: not read.
- Gaps: needs a "never shown" registration.

### The old generic walker, for a side screen it has never seen

This is what the end state replaces with a small generic reader for Workshop side screens, announced as unverified.

- Root: `ContentContainer` if set and active, else the screen's own transform (`SideScreenWalker.cs:57`). After the root, active children of the screen outside the container are also walked, skipping names containing "Title", "Header" or "CloseButton" (`:63`, `:786`).
- Skipped by name: "Scrollbar", "Drag", "Resize", names starting "increment", "decrement", "Inc ", "Dec " (`:769`).
- Inactive objects (`activeSelf` false) are skipped with their children.
- Per node, the first match wins and its children are not walked (`:122`):
  - `HierarchyReferences` with `Label` and `Check`: a condition row, "met" or "not met", label (`:410`).
  - `HierarchyReferences` with `HeaderLabel` and `GridLayout` holding `ReceptacleToggle`s, or `Label` and `Entries` holding `SingleItemSelectionRow`s: a drillable group "header, N items"; the container is forced active so its rows can be clicked (`:454`, `:496`).
  - `ReceptacleToggle`: name, amount "available", "selected" for states 1 and 3, description from the tooltip's second paragraph (`:128`).
  - `SingleItemSelectionRow`: label, "selected" (`:169`).
  - `KSlider` (and `NonLinearSlider`): label from the first visible child LocText, then a preceding or following sibling LocText, then the parent's siblings; spoken "label, value, slider"; `ForceMeshUpdate` before reading because the label lags a frame (`:203`, commit f626dab).
  - `KToggle`: same label search; on or off from `ImageToggleState.GetIsActive()` when present, else `isOn` (`:228`, `:714`).
  - `MultiToggle`: skipped as redundant when a sibling holds a `KToggle` or an earlier sibling is a `MultiToggle` (expand arrows); else labelled the same way; four-state toggles read selected and disabled, others off, mixed, on (`:256`, `:564`, `WidgetOps.cs:221`).
  - `KNumberInputField`: label from a sibling LocText; a following sibling LocText is taken as units unless the next sibling holds a control (`:285`, `:671`).
  - `KInputField`: label from a sibling LocText (`:318`).
  - `KButton`: inside `PlayerControlledToggleSideScreen` it is an on or off toggle; else a button labelled by its child LocText, falling back to the screen title for icon-only buttons (`:344`, `:749`).
  - `LocText` with visible text: a label (`:384`).
- After the walk, labels claimed by a control are removed (`:79`).
- Radio collapse: two or more consecutive `KToggle`s under one parent with exactly one on become one dropdown named by the screen title, speaking the selected member and an "orphan" description LocText found anywhere in the screen (`:803`, `:895`). Left and Right cycle it by clicking the next member (`DetailsScreenHandler.cs:289`).
- A control with no visible label is dropped with a `Log.Warn` (for example `:137`).
- What it misses, in general: icon-only buttons (all named after the screen title), sprite-only state (badges, checkmarks other than `Check`), values held only in tooltips or fill images, controls whose label is not a sibling or child, dropdown rows (they live outside the screen), anything that appears only after a click, and grouping of repeated rows. A screen where it finds nothing is silently absent.
