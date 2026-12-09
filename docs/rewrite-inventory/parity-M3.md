# Parity: M3 Scanner

M3 owns the tile scanner: the four-level browse, its sources (backends and routers), the taxonomy, clustering, the Warnings category, search, custom categories with their manager and editor screens, and the timing target. The direction earcon itself belongs to A1; M3 owns when it is triggered.

Paths are under `legacy/OniAccess/` unless written in full. "Scanner/" means `legacy/OniAccess/Handlers/Tiles/Scanner/`.

## Keys on the map

All are read in `Handlers/Tiles/TileCursorHandler.cs:669-733`. On a Mac, Ctrl is Control, Alt is Command, and Ctrl+F is Command+F (`Input/InputUtil.cs`; changes.md 1.7.7).

- End, no modifier: full rescan of the active world. Speaks "scanned" and nothing else; the category is kept by name, subcategory, item and instance go back to the first. (TileCursorHandler.cs:675-683; Scanner/ScannerNavigator.cs:85-126)
- Changes: End as a manual rescan goes away if timing allows; only element clustering may keep it on a very large map. The scanner is rebuilt on each key press. (end state "The scanner")
- Shift+End: toggle auto-move. Speaks "auto-move on" or "auto-move off" and saves the setting at once. (TileCursorHandler.cs:676-679; ScannerNavigator.cs:271-278)
- Home, no modifier: teleport the cursor to the current instance and speak the tile cursor's readout of that cell. Arms the Backspace return point. (TileCursorHandler.cs:685-695; ScannerNavigator.cs:300-317)
- Shift+Home: orient. Speaks "{distance}, {item name}", or "here, {item name}" on the same cell, measured from the cursor even when auto-move is on. Does not move the cursor. (TileCursorHandler.cs:686-688; ScannerNavigator.cs:280-298; changes.md 1.4.2)
- Backspace, no modifier: return to the cell saved before the last scanner teleport (also shared with duplicant, bot, bookmark and fast-travel jumps). One position only; it is cleared when used. (TileCursorHandler.cs:697-710; README "Scanner")
- Ctrl+PageUp/PageDown: previous/next category. (TileCursorHandler.cs:712-731)
- Shift+PageUp/PageDown: previous/next subcategory, skipping empty ones. (same; ScannerNavigator.cs:193-219)
- PageUp/PageDown: previous/next item. (same)
- Alt+PageUp/PageDown: previous/next instance of the current item. (same)
- Modifier precedence on PageUp/PageDown is Ctrl, then Shift, then Alt, then plain, so Ctrl+Shift+PageDown cycles categories. (TileCursorHandler.cs:712-731)
- Ctrl+F: open the scanner search prompt (overwrites the game's Find action; see `docs/hotkey-reference.md`). (TileCursorHandler.cs:670-673)
- Any navigation key pressed with no snapshot only runs a scan and speaks "scanned"; the key does nothing else. (ScannerNavigator.cs:343-351)
- After End, nothing is spoken about the current entry, so the first PageDown lands on the second item and the first PageUp wraps to the last. (ScannerNavigator.cs:120-122, 234-235)
- Home with no snapshot, or with no current entry, does nothing and says nothing, but the Backspace return point is still armed. (ScannerNavigator.cs:300-304; TileCursorHandler.cs:691)
- Shift+Home with no snapshot says "no results" and does not scan. (ScannerNavigator.cs:281-285)

## Cycling and what is spoken

- Category cycle: speaks the category name (interrupt), then queues the first item's announcement from the "all" subcategory. (ScannerNavigator.cs:165-191)
- Subcategory cycle: speaks the subcategory name (interrupt), then queues the first item's announcement. (ScannerNavigator.cs:193-219)
- Item cycle and instance cycle: speak the announcement (interrupt). (ScannerNavigator.cs:221-269)
- Every cycle wraps. Wrapping past either end plays the game sound "HUD_Click", only when the level has more than one entry. (ScannerNavigator.cs:481-505; commit e9af42e)
- Changing category resets subcategory, item and instance to the first; changing subcategory resets item and instance; changing item resets instance. (ScannerNavigator.cs:177-179, 207-208, 238)
- Subcategory index 0 is always the synthetic "all" subcategory, which holds every item of the category. (Scanner/ScannerSnapshot.cs:122-134)
- Instance announcement: "{name}, {distance}, {i} of {n}"; with mass "{name}, {distance}, {mass}, {i} of {n}". When the entry is on the reference cell the distance part is left out. `{i} of {n}` is the instance's place among that item's instances. (Scanner/AnnouncementFormatter.cs:7-29; strings SCANNER.INSTANCE_*)
- Distance: vertical first, then horizontal, as "{rows} up|down {columns} right|left", for example "3 up 5 left". One axis alone when the other is zero. Exact tile offsets, no rounding. (AnnouncementFormatter.cs:56-92)
- The distance and the direction earcon are measured from the reference cell: the cursor, or with auto-move on, the cell where the scan was taken. (ScannerNavigator.cs:430-432)
- Before speaking, each entry is re-validated against the live game. A stale entry is removed without a word and the next one is tried, up to 200 times; then "no results". README: "Destroyed entities are silently pruned." (ScannerNavigator.cs:394-420)
- Validation also moves a cluster entry to its cell nearest the reference cell, and drops cells no longer holding the thing, so the spoken tile count shrinks live. (Scanner/GridUtil.cs:17-39)
- Removing the last instance of an item removes the item from every subcategory, removes subcategories left empty, and removes the category if it is left empty; the position is re-found by category and subcategory name, and item and instance indices are clamped. (ScannerSnapshot.cs:61-65, 371-388; ScannerNavigator.cs:434-466)
- Home and Shift+Home on a stale entry remove it and speak "gone". (ScannerNavigator.cs:287-290, 307-312)
- An empty scan speaks "no results". A scan that threw speaks "scan failed" and keeps the previous snapshot. (ScannerNavigator.cs:96-100, 507-510; commit a8420d7)
- Changes: positions are index-based today and survive only by name; the end state keeps focus on the same entry by key when the list changes. (end state "The scanner")

## Ordering

- Categories in taxonomy order (below), with custom categories first, alphabetical by name, case-insensitive. (ScannerSnapshot.cs:142-154; Scanner/CustomCategoryStore.cs:34-35; changes.md 1.5.3)
- Subcategories: "all" first, then taxonomy order; unknown keys last. (ScannerSnapshot.cs:118-134; Scanner/ScannerTaxonomy.cs:194-199)
- Items: by sort key (0 except in search), then by distance from the cursor at scan time to the item's nearest instance. (ScannerSnapshot.cs:364-369)
- Instances: nearest first, by Manhattan distance in tiles. (ScannerSnapshot.cs:102-104; GridUtil.cs:5-11)
- Before sorting, a full scan validates every entry against the cursor so a large region sorts by its nearest tile, not its first-scanned corner. (ScannerNavigator.cs:102-106; commit cd668a8; changes.md 1.6.0)
- Items group by exact name within a category and subcategory, so two things with the same spoken name are one item with several instances. (ScannerSnapshot.cs:74-89)
- Duplicants are left out of the browsable hierarchy, including Life > all. They are found by search and by custom categories. (ScannerSnapshot.cs:75-79; changes.md 1.6.10, 1.0.2)
- The snapshot is cleared when the active world changes, checked every frame; the next navigation key rescans. (ScannerNavigator.cs:70-79; TileCursorHandler.cs:332; README "Scanner search")

## Auto-move

- Setting "Auto-move cursor when cycling scanner entries", off by default. (ModConfig.cs:25; strings CONFIG.AUTO_MOVE_CURSOR)
- When on, every cycle moves the cursor to the entry after speaking. The cell readout is not spoken; the cell's earcons and the sonifier are updated. The Backspace point is not armed. (ScannerNavigator.cs:360-372)
- When on, distances and the earcon are measured from where the scan was taken, and clusters are pointed at their cell nearest that origin. (ScannerNavigator.cs:406-409, 430-432)
- Changes: the end state routes cursor moves through one "moved" event; auto-move's direct earcon and sonifier calls become that event. (end state "The map")

## Direction earcon (trigger only; the sound is A1's)

- After every category, subcategory, item and instance cycle that lands on an entry, `ScannerDirectionEarcon.Play(referenceCell, entry.Cell)` is called. It is not played on Home, Shift+Home, End or search. (ScannerNavigator.cs:353-358, 190, 218, 244, 268)
- Setting "Scanner direction earcons", off by default; "Scanner direction volume", 0.15, range 0 to 200 percent. (ModConfig.cs:39, 50; Handlers/ConfigHandler.cs:365-376)
- What A1 must keep: vertical tone (high up, low down) then horizontal tone panned left or right, 10 ms gap; volume falls from the base volume to 10 percent over 0 to 100 tiles; same cell plays one centred horizontal tone. (Audio/ScannerDirectionEarcon.cs:11-75)
- README "Scanner direction earcons" says Home plays it; the code does not. (README; ScannerNavigator.cs:300-317)

## Mass

- Setting "Scanner mass readout", on by default. (ModConfig.cs:26)
- Only element clusters (solids, liquids, gases, natural backwall) speak mass. Total mass for solids and liquids; for a gas cluster of more than one cell, "{per-cell average} average". No mass when the total is zero (vacuum). (Scanner/Backends/ElementClusterBackend.cs:49-63; changes.md 1.0.4)
- Mass format comes from K3's `ElementSection.FormatGlanceMass`: under 0.1 kg whole grams, up to 10 kg two decimals, under 5000 kg whole kilograms, above that tonnes with one decimal, using the game's unit suffixes. (Handlers/Tiles/Sections/ElementSection.cs:66-78)
- The mass is summed at scan time and is not updated when validation drops cells, so it goes stale. (GridScanner.cs:562-563, 580; GridUtil.cs:23-28)

## Taxonomy (keys exactly as saved in players' configs)

Keys are the C# constants in Scanner/ScannerTaxonomy.cs. A custom category's selectors save a category key and a subcategory key, or the literal lowercase "all" (CustomScannerCategory.cs:41-44). The spoken name is a `LocString` under `STRINGS.ONIACCESS.SCANNER.CATEGORIES` or `.SUBCATEGORIES` (ScannerNavigator.cs:540-617). Order below is the cycle order.

- Category "Solids", spoken "Solids". Subcategories: "all", "Ores", "Stone", "Consumables", "Organics", "Ice", "Refined", "Tiles".
- Category "Liquids". Subcategories: "all", "Waters", "Fuels", "Molten", "Misc".
- Category "Gases". Subcategories: "all", "Safe", "Unsafe".
- Category "Buildings". Subcategories: "all", "Oxygen", "Generators", "Farming", "Production", "Storage", "Refining", "Temperature", "Wellness", "Morale", "Infrastructure", "Rocketry", "Gravitas".
- Category "Networks". Subcategories: "all", "Power", "Liquid", "Gas", "Conveyor", "Transport".
- Category "Automation". Subcategories: "all", "Sensors", "Gates", "Controls", "Wires".
- Category "Debris". Subcategories: "all", "Materials", "Food", "Items", "Bottles".
- Category "Zones". Subcategories: "all", "Orders", "Rooms", "Biomes".
- Category "Geysers". Subcategories: "all", "Gas", "Liquid", "Molten", "Geothermal".
- Category "Life". Subcategories: "all", "Duplicants", "Robots", "Tame Critters", "Wild Critters", "Wild Plants", "Farm Plants".
- Category "Warnings" (last). Subcategories: "all", "Damage", "Power", "Plumbing", "Placement", "Living", "Unconfigured".
- Subcategory keys are scoped by category: "Power", "Liquid", "Gas" and "Molten" appear under more than one category.
- Key "Living" is spoken "Life" (`SUBCATEGORIES.LIVING`). Keys "Tame Critters", "Wild Critters", "Wild Plants" and "Farm Plants" contain a space; their LocStrings are `TAME_CRITTERS`, `WILD_CRITTERS`, `WILD_PLANTS`, `FARM_PLANTS`.
- The search category is not a key: it is the translated text of `SCANNER.CATEGORIES.SEARCH` ("Search"). (Scanner/ScannerSearch.cs:48)
- An unknown key is spoken as itself. (ScannerNavigator.cs:530-538)
- README "Scanner" lists the categories without Geysers; Geysers comes after Zones. (README; ScannerTaxonomy.cs:24-36; changes.md Pre-release)
- getting-started "Scanner" calls the metals subcategory "Metals"; it is "Ores". (getting-started.md; ScannerTaxonomy.cs:42)

## Sources: elements, backwall and tiles (grid clusters)

- Only cells of the active world with `Grid.Visible[cell] != 0` are read. (Scanner/GridScanner.cs:267-279)
- Element: every visible cell not covered by an object on the FoundationTile layer; contiguous cells (4-neighbour) of the same element form one cluster. Two separate pools of one liquid are two instances of one item. (GridScanner.cs:298-305, 473-483; README "Clustering")
- Element category by phase: solid to Solids, liquid to Liquids, everything else (including vacuum) to Gases. Vacuum lands in Gases > Unsafe; neutronium and other unbreakable solids are listed. (GridScanner.cs:544-553; commit 3d04ebb)
- Solids subcategory by the element's `materialCategory`: Metal, RefinedMetal, Alloy to Ores; BuildableRaw to Stone; ConsumableOre, Filter, CookingIngredient, Sublimating, Other to Consumables; Organics, Farmable, Agriculture to Organics; Liquifiable to Ice; BuildableProcessed, ManufacturedMaterial, RareMaterials to Refined; anything else to Consumables. (Scanner/Routing/ElementRouter.cs:13-31, 51-55)
- Liquids subcategory: Water, DirtyWater, SaltWater, Brine to Waters; CrudeOil, Petroleum, Naphtha, Ethanol to Fuels; Magma and the molten metals, glass, lead, steel, carbon, salt, uranium, syngas, sucrose, nickel, iridium, zinc to Molten; else Misc. (ElementRouter.cs:33-65; commit 838c584; changes.md 1.6.0)
- Gases subcategory: Breathable tag is Safe; otherwise the game's `GasLiquidExposureMonitor.customExposureRates`, 1.0 or more is Unsafe, unlisted gases count as 1.0. (ElementRouter.cs:72-101; commits 450c409, c994c81)
- Natural backwall: a cell that is not solid and has a backwall; contiguous same-element backwall forms a cluster under Solids, routed by the backwall element, named "{element} {game's Natural Backwall label}". (GridScanner.cs:309-314, 566-581; Sections/ElementSection.cs:54-58; commit d549b3b)
- Constructed tiles: a Building on the FoundationTile or LadderTile layer that is not a utility and is a `KAnimTile` (plain tiles). Contiguous tiles of one prefab form a cluster in Solids > Tiles, named by the tile's selectable name. Doors, farm tiles, ladders and other functional tiles go to the building table instead. (GridScanner.cs:318-332; Routing/TileRouter.cs; Backends/TileClusterBackend.cs; commit 9450436)
- Cluster label: "{count} {name}" when more than one tile, else the name. (ElementClusterBackend.cs:41-47; strings SCANNER.CLUSTER_LABEL)

## Sources: networks

- One row per network type: Power (Wire layer, WireConnectors bridges, electrical system), Liquid (LiquidConduit, LiquidConduitConnection), Gas (GasConduit, GasConduitConnection), Conveyor (SolidConduit, SolidConduitConnection), Transport (TravelTube, TravelTubeConnection) under Networks; Wires (LogicWire, LogicGate) under Automation. (Scanner/Routing/NetworkLayerConfig.cs:15-60)
- Segments: a utility Building on the segment layer, clustered by the game's network id plus the prefab, so all plain wire on one circuit is one instance and insulated wire on the same circuit is another. Bridge-joined runs merge. (GridScanner.cs:336-349, 600-624; commit 40cdb17; README "Clustering")
- Only `isUtility` buildings count on segment and bridge layers; the game registers ordinary buildings' ports there. (GridScanner.cs:343, 360; commits 9450436, 14bf0fd)
- Bridges: each utility bridge object is one entry, counted once though it covers several cells. (GridScanner.cs:353-372; Backends/NetworkSegmentBackend.cs:33-46; commit ff9a37c)
- Other network buildings (batteries, transformers, switches, pumps, valves, sensors, conveyor machines, transit tube entrances) come from the building table. (Routing/BuildingRouter.cs:133-159)

## Sources: buildings

- `Components.BuildingCompletes` of the world, skipping KAnimTiles and utilities, visible at the building's origin cell. (Backends/EntityBackend.cs:59-87)
- Name: the selectable name, but a building with a non-original facade uses its def name, so skins group under the base building. (EntityBackend.cs:48-57, 73-76; commits 45b0b67, 3912999)
- Routing is built once from the game's `TUNING.BUILDINGS.PLANORDER`: per-prefab overrides first, then whole game categories, then (game category, game subcategory) pairs. Game category strings come from `HashCache` in lowercase. (BuildingRouter.cs:177-227; commit 273b67a)
- Overrides to Buildings > Rocketry: HighEnergyParticleRedirector, HEPBridgeTile. (BuildingRouter.cs:20-21)
- Overrides to Buildings > Gravitas: GravitasDoor, GravitasBathroomStall, GravitasCreatureManipulator, GravitasLabLight, GravitasContainer, GravitasPedestal, HijackedHeadquarters, TeleportalPad, MassiveHeatSink, WarpConduitSender, WarpConduitReceiver, MegaBrainTank, MorbRoverMaker, FossilDig, TemporalTearOpener, LonelyMinionHouse, LonelyMailBox, FacilityBackWallWindow, POIFacilityDoor, POIDoorInternal, POIDlc2ShowroomDoor, POIBunkerExteriorDoor, PropGravitasLabWall, PropGravitasLabWindow, PropGravitasLabWindowHorizontal, PropGravitasWall, PropGravitasWallPurple, PropGravitasWallPurpleWhiteDiagonal, PropBeachChair. (BuildingRouter.cs:22-52; commits 4f14c83, 759cab6)
- Overrides: Headquarters to Infrastructure; ResetSkillsStation and RoleStation to Production. (BuildingRouter.cs:53-55)
- Whole game categories: oxygen to Oxygen; refining to Refining; medical to Wellness; rocketry and hep to Rocketry. (BuildingRouter.cs:60-67)
- Generators: power/generators, power/electrobankbuildings, equipment/industrialstation. (BuildingRouter.cs:74-76)
- Farming: farm/farming, farm/ranching, farm/ranchingaquatic, equipment/workstations. (BuildingRouter.cs:79-82)
- Production: food/cooking, equipment/research, equipment/manufacturing, equipment/archaeology, equipment/meteordefense, food/support, equipment/support, utilities/conveyancestructures (Marine Drill). (BuildingRouter.cs:85-94; commits 49e3c55, f18df78)
- Storage: base/storage, food/storage. Temperature: utilities/temperature. Refining: utilities/oil. (BuildingRouter.cs:97-104)
- Wellness: plumbing/washroom, furniture/beds. Morale: furniture/lights, furniture/dining, furniture/recreation, furniture/decor. (BuildingRouter.cs:107-114)
- Infrastructure: base/doors, base/printingpods, base/operations, base/tiles, base/ladders, utilities/sanitation, utilities/materials, equipment/equipment, equipment/operations. (BuildingRouter.cs:117-125)
- Rocketry additions: equipment/telescopes, plumbing/buildmenuports, hvac/buildmenuports, conveyance/buildmenuports. (BuildingRouter.cs:128-131)
- Networks > Transport: base/transport. Networks > Power: power/batteries, power/powercontrol, power/switches, power/wires. (BuildingRouter.cs:134-140)
- Networks > Liquid: plumbing/pumps, pipes, valves, sensors. Networks > Gas: hvac/pumps, pipes, valves, sensors. Networks > Conveyor: conveyance/conveyancestructures, automated, pumps, sensors, valves. (BuildingRouter.cs:143-159)
- Automation > Sensors: automation/sensors. Gates: automation/logicgates. Controls: automation/switches, logicmanager, logicaudio, transmissions. Wires: automation/wires. (BuildingRouter.cs:162-174)
- A PLANORDER building matching nothing logs a warning when the router is built and is never listed. A building absent from PLANORDER and the overrides (hidden or Workshop buildings) is dropped with no log at all. (BuildingRouter.cs:218-219; EntityBackend.cs:66-67)
- Changes: a building the tables do not know goes into a spoken catch-all group and is logged as a warning; it never disappears. (end state "The scanner")
- Gravitas props: objects on the Building layer with no Building component and the Gravitas tag, found by walking every cell of the world, one entry per object, to Buildings > Gravitas. (EntityBackend.cs:89-119; commit 8926720)
- Minnow quest sites (Unknown Duplicant POIs) from `Components.MinnowImperativePOIs`, filtered by world by hand, to Buildings > Gravitas. (EntityBackend.cs:121-145; commit b4c1d5f)

## Sources: debris

- `Components.Pickupables` of the world, not in any storage, visible. (EntityBackend.cs:147-168; commit 50d27f9)
- Excluded: duplicants (BaseMinion), creatures, robots, geyser features, plants still in a planter. (Routing/DebrisRouter.cs:21-34; commits 5658229, fc5e19a)
- Bottles: Liquid, Breathable or Unbreathable tag. Food: Edible. Items: Seed, Egg, Medicine, MedicalSupplies, Clothes, IndustrialProduct, IndustrialIngredient, TechComponents, Compostable, ChargedPortableBattery, BionicUpgrade, Dehydrated, StoryTraitResource, HighEnergyParticle, Artifact. Everything else Materials. Checked in that order. (DebrisRouter.cs:7-51)
- Item name is the selectable name, but the spoken name adds the mod's prefix: "Bottled {name}" for bottles, "Loose {name}" for an element chunk, "{name} branch" for a plant branch. So "Loose Sandstone" is spoken under an item grouped as "Sandstone", and search matches the unprefixed name. (EntityBackend.cs:48-57, 165; Util/DebrisNameHelper.cs:11-37; commits cb34f6f, f67fc75, c7223bc)

## Sources: life

- Duplicants: `Components.LiveMinionIdentities`, visible, Life > Duplicants (hidden from browsing). (EntityBackend.cs:170-185)
- Robots: brains tagged Robot, plus each `RemoteWorkerDock`'s remote worker, deduplicated, Life > Robots. (EntityBackend.cs:187-227; commit 68a542c)
- Critters: brains with a `CreatureBrain` and no Robot tag; Wild tag to Wild Critters, else Tame Critters. (EntityBackend.cs:229-251; Routing/LifeRouter.cs:9-11)
- Plants: `Components.Uprootables`, visible; a plant in a planter (or a branch whose trunk is in one) to Farm Plants, else Wild Plants. Branches are named "{name} branch". (EntityBackend.cs:253-273; LifeRouter.cs:16-21; commit 0815bd4; changes.md 1.8.0)

## Sources: geysers

- `Components.Geysers` by shape: Gas, Liquid, Molten (unknown shape to Gas). `Components.GeothermalVents` to Geothermal. (Backends/GeyserBackend.cs:12-28, 86-93)
- Buried geysers and vents (an `Uncoverable` not yet uncovered) are skipped until dug out. (GeyserBackend.cs:16-17, 25-26; commit 476e5d7)
- Oil reservoirs, Thermal Gas Fissures and Tidal Springs come from `Components.BuildingAttachPoints` by attachable tag: OilWell to Liquid, UnderwaterVentDrill to Gas, ReefGenerator to Liquid. (GeyserBackend.cs:30-59; commits 4c6b653, 759cab6)
- Name: the player's `UserNameable` name if set, else the selectable name. (GeyserBackend.cs:95-100)

## Sources: zones

- Rooms: `Game.Instance.roomProber.rooms` whose cavity has cells, whose first cavity cell is on this world and visible, and that are not the Neutral (Miscellaneous) type; named by room type; teleport goes to the cavity cell nearest the cursor. (Backends/RoomBackend.cs:11-60; commit dbdc7f9)
- Biomes: contiguous visible cells of one zone type, spoken "{name} Biome" or "{count} {name} Biome". The name is the game's `STRINGS.SUBWORLDS.<KEY>.NAME` with the mod's "{0} Biome" pattern stripped; CrystalCaverns and RocketInterior have no entry and are spoken as their English enum names with spaces. (Backends/BiomeBackend.cs:37-45; Routing/BiomeNameResolver.cs:16-74; commit a8233f6)
- Orders, clustered by type with one union-find per box order type, so a cell with dig and mop is in both. (GridScanner.cs:374-384)
- Dig: a Diggable on the DigPlacer layer; target is the solid tile if it will dig the tile, else the backwall if it will dig the backwall. Mop: a Moppable on MopPlacer; target is the cell's element. A cluster with differing targets is "mixed". (Routing/OrderRouter.cs:85-120; GridScanner.cs:687-724)
- Sweep: a pickupable in the cell's chain carrying the Garbage tag. Disinfect: a Disinfectable on the Building, FoundationTile or Pickupables layer showing MarkedForDisinfection. Neither has a target name. (OrderRouter.cs:122-155)
- Build: a Constructable on any of 15 building layers (Building, AttachableBuilding, FoundationTile, Backwall, Gantry, Wire, WireConnectors, the three conduits and their connections, LogicWire, LogicGate). Deconstruct: a Deconstructable marked for deconstruction on those layers. Replace: a Constructable on the 9 replacement layers. Harvest and Uproot: the Building-layer object marked for it. Clustered by order type plus prefab; the target is the building's name. (OrderRouter.cs:157-307; commits 483b489, 7c0747f, 329a156)
- One cell holds only the first same-type order found, in the order Build, Replace, Deconstruct, Harvest, Uproot. (GridScanner.cs:388-406; commit fc5e19a)
- A multi-cell building, bridge or tile counts once in its cluster's count. (GridScanner.cs:652-665; commit 483b489; changes.md 1.6.3)
- Attack (FactionAlignment targeted by the player) and Capture (Capturable marked) on pickupables, and Empty Pipe (conduit showing EmptyLiquidConduit, EmptyGasConduit or EmptySolidConduit) are single entries, not clustered. (GridScanner.cs:410-458; OrderRouter.cs:312-324)
- Order names: "{order} {target}" (for example "dig Sandstone"), "{count} {order} {target}", "{order}" or "{count} {order}" with no target, "attack {name}". Order words are mod strings `GLANCE.ORDER_*` in lowercase. (Backends/OrderBackend.cs:60-92; strings SCANNER.ORDER_*)
- Item grouping for orders is by "{order} {target}", so every dig cluster of sandstone is one item with several instances. (OrderBackend.cs:85-92)

## Warnings category

Each warning is re-tested and its name re-read at speech time. Spoken as "{warning name}, {what has it}". (Backends/WarningBackend.cs:69-91; strings SCANNER.WARNINGS.LABEL)

- Building statuses come from `Components.BuildingCompletes` visible at their origin: the status is in the building's status item group. Re-tested with `HasStatusItem`. (WarningBackend.cs:140-165, 184-210)
- On a wire, pipe or rail piece, a status is grouped per (status, layer, network) into one entry covering its cells, spoken "{status}, {piece name}" or "{status}, {count} {piece name}". (WarningBackend.cs:149-160, 212-224, 474-482)
- The grouping name is the status name with its `{...}` placeholders removed; the spoken name is the game's filled-in name for that instance, falling back to the plain name. (WarningBackend.cs:226-248)
- Damage: Overheated, Broken, Entombed, Flooded, LiquidPipeFrozenDamaged, LiquidPipeBoiledDamaged, GasPipeCondensedDamaged, PipeMayMelt, LogicOverloaded. (WarningBackend.cs:101-109)
- Power: NeedPower, NotEnoughPower, NoWireConnected, WireDisconnected, PowerLoopDetected. (WarningBackend.cs:110-114)
- Plumbing: NeedLiquidOut, NeedGasOut, NeedSolidOut, OutputPipeFull. (WarningBackend.cs:115-118)
- Placement: MissingFoundation, MissingFoundationBackwall, InvalidPortOverlap. (WarningBackend.cs:119-121)
- Unconfigured: NoFilterElementSelected, NoStorageFilterSet, NoLureElementSelected, NoLogicWireConnected, NoAvailableSeed. (WarningBackend.cs:122-129; commit c1f5f79; changes.md 1.8.1)
- Living (spoken "Life"): creature statuses WiltingDomestic, Entombed, Drowning, Scalding, on brains with a CreatureBrain and on Uprootables, visible. (WarningBackend.cs:131-137, 167-182)
- Overloaded circuit (Damage): named by the game's `MISC.NOTIFICATIONS.CIRCUIT_OVERLOADED.NAME`. Test: the circuit at the cell has a max safe wattage above zero and watts used above it plus `TUNING.POWER.FLOAT_FUDGE_FACTOR`. Spoken "{name}, {load} percent, {count} {wire name}". (WarningBackend.cs:288-296, 308-323)
- Mixed wire ratings (Power): mod string "Mixed wire ratings". Test: the circuit's wires and the wire bridges at their cells have more than one wattage rating. Spoken with the wire type names, weakest first. (WarningBackend.cs:298-304, 330-349)
- Dead battery (Power): mod string "Dead battery". Test: a visible battery that is not a power transformer with under 1 joule available. (WarningBackend.cs:351-369)
- No input or output (Plumbing): mod string. Test: a liquid, gas or rail network with no sinks and no sources. (WarningBackend.cs:410-416, 443-446)
- No intake (Plumbing): the game's LiquidPipeNetworkNoSink and GasPipeNetworkNoSink names, and the mod string "Conveyor Network Requires Building Intake" for rails. Test: no sinks but at least one source. Only when the network is not already "no input or output". (WarningBackend.cs:383-402, 417-423, 448-451)
- Flow Conflict (Damage): the game's `UI.OVERLAYS.CONDUITFLOW.CONFLICTED`. Test per cell of liquid and gas networks: the network has sinks, the cell is not a sink, and the conduit permits no flow direction. Only the conflicted cells form the entry. Rails are never tested. (WarningBackend.cs:425-435; legacy/OniAccess/Conduit/FlowRouting.cs:48-58)
- Network faults are tested once per network at scan time, at its first visible cell; at speech time the line must still be at the cell and the fault is re-tested at the chosen cell. (WarningBackend.cs:457-471, 78-81)
- The network cell lists come from the grid scan's visible cells per network; the game keeps no cell list for a pipe network. (WarningBackend.cs:272-282; GridScanner.cs:70-72, 618-623)

## Search

- Ctrl+F opens a prompt spoken "search". Enter with text runs a full scan and filters it; Enter with nothing typed closes the prompt silently; Escape cancels. IME-composed text is accepted. (Handlers/Tiles/SearchInputHandler.cs; Handlers/TextPromptHandler.cs; changes.md 1.6.5)
- Matching: lowercase and diacritics stripped on both sides, link markup stripped from the name. Rank 0 when the name starts with the query, 1 when the query is a whole word after a space, 2 when it starts a word after a space; anything else is no match. (Scanner/ScannerSearch.cs:57-101; commits 7ad22e3, 39a26f7)
- Results form one category "Search" whose subcategories are the original categories, plus "all". Items sort by rank, then distance. Duplicants are included. (ScannerSearch.cs:35-55; ScannerSnapshot.cs:74-79)
- On success: the query is spoken (interrupt), then the first result is queued. The "Search" category name is not spoken. (ScannerNavigator.cs:159-162)
- No match: "No match for {query}", and the previous snapshot stays. A failed scan: "scan failed". (ScannerNavigator.cs:138-151)
- The search result stays until the next End, world switch or search. (ScannerNavigator.cs:153)
- Within search, items with the same name in one original category merge, so a wild and a tame critter of one species become one item. (ScannerSearch.cs:43-51)
- Search subcategories are not in taxonomy order: their sort index is unknown for every one, so they keep an unstable sort. (ScannerSnapshot.cs:118-120; ScannerTaxonomy.cs:194-199)
- Search entries are not pre-validated, so clusters sort by their first-scanned cell, not their nearest. (ScannerNavigator.cs:137-153 against 102-106)
- The same matcher is used by custom-category keywords and by the cluster map scanner's search (S7). (ScannerSearch.cs:14-29; Handlers/Screens/ClusterMap/ClusterScanNavigator.cs:52)

## Custom categories

- Stored in the mod config as a list of {Id (GUID, "N" format), Name, Selectors (each Category and Subcategory key, or "all"), Keywords}. Global, not per save. (Scanner/CustomScannerCategory.cs; CustomCategoryStore.cs:42-50; ModConfig.cs:53)
- Changes: settings move to a new file; custom categories are imported once from `oni-access-config.yml`, which is never written. (end state "Speech, events, settings" and "Decisions from the owner")
- In the cycle: a custom category appears before the built-ins, alphabetical by name, and only when it matches something; its Id is its key, so position survives a rescan and renames. (ScannerSnapshot.cs:146-154, 194-235)
- Its subcategories: "all" (every matched item once), then one per keyword in the order added (spoken as typed), then one per selector in taxonomy order. An "all" selector is spoken as its source category's name; a named selector as the subcategory's name. (ScannerSnapshot.cs:202-228, 289-293, 346, 352-362)
- A keyword gathers every entry whose name matches it by the search matcher, ordered by match rank then distance. (ScannerSnapshot.cs:315-347)
- Selector "all" of Life, the Duplicants selector, or a keyword matching a duplicant's name includes duplicants. (ScannerSnapshot.cs:269-294; commit 997686b; changes.md 1.6.10)
- An item shared by a keyword and a selector is one item, so pruning it removes it everywhere. (ScannerSnapshot.cs:240-267)
- Selector rules: turning a category's All on replaces its named selectors; turning it off clears the category. A named subcategory reads on when its own selector or All is set. Toggling a named subcategory while All is on expands All into every named subcategory except the one turned off. (CustomCategoryStore.cs:151-209)
- Keyword rules: trimmed; blank refused; a duplicate (case-insensitive) refused. Removal is case-insensitive. (CustomCategoryStore.cs:87-117)
- Rename stores the name as typed (not trimmed); blank refused. (CustomCategoryEditorHandler.cs:204-216)
- Every edit takes effect on the next scan key. (CustomCategoryEditorHandler.cs:155, 163, 177, 190, 209, 221)
- Two selectors with the same subcategory key in different categories (for example Networks > Power and Warnings > Power) are both spoken "Power". (ScannerSnapshot.cs:292)

## Custom category manager screen

Opened from the Scanner section of settings, "Custom scanner categories". (Handlers/ConfigHandler.cs:377-379)

- Opens with the game sound "HUD_Click_Open", speaks "Custom scanner categories", then queues the focused row. (Scanner/CustomCategoryManagerHandler.cs:72-88)
- Rows: one per custom category, alphabetical by name; then "Create new". (CustomCategoryManagerHandler.cs:52-66)
- Enter on a category opens its editor. Enter on "Create new" makes "Custom category {N}" with the lowest free N and opens its editor; on return, focus is on the new category. (CustomCategoryManagerHandler.cs:109-135)
- After a delete the manager speaks "Deleted {name}" instead of its title. (CustomCategoryManagerHandler.cs:41-46, 84-86)
- Type-ahead covers the categories, not "Create new". (CustomCategoryManagerHandler.cs:29-33)
- Escape speaks "closed", plays "HUD_Click_Close" and closes. (CustomCategoryManagerHandler.cs:90-103)
- Help: the drill keys, Enter "Edit category", Escape "Close". (CustomCategoryManagerHandler.cs:34-38)

## Custom category editor screen

- Opens with "HUD_Click_Open", speaks the category's name (or a pending confirmation), then queues the focused row. (Scanner/CustomCategoryEditorHandler.cs:121-128)
- Top rows: each keyword (Enter removes it, speaks "Removed {keyword}", plays "HUD_Click_Close", then reads the row focus lands on); "Add search keyword"; the 11 taxonomy categories; "Rename"; "Delete". (CustomCategoryEditorHandler.cs:61-90, 188-198)
- Inside a taxonomy category: "all, on" or "all, off", then each named subcategory as "{name}, on" or "{name}, off", read live. Enter toggles, plays "HUD_Click", and re-reads the row. (CustomCategoryEditorHandler.cs:92-115, 153-166)
- "Add search keyword" opens a prompt spoken "Search keyword". On return: "Added {keyword}" or "{keyword} already added". (CustomCategoryEditorHandler.cs:172-186)
- "Rename" opens a prompt spoken "Rename custom category", prefilled with the name. On return: "Renamed to {name}". (CustomCategoryEditorHandler.cs:204-216)
- "Delete" deletes at once with no confirmation, plays "HUD_Click_Close" and returns to the manager. (CustomCategoryEditorHandler.cs:218-229)
- If the category vanished, rename and delete speak "gone" instead of a false confirmation. (CustomCategoryEditorHandler.cs:29-38, 212-226; commit a8420d7)
- Escape inside a category goes back up; at the top it speaks "closed" and closes. (CustomCategoryEditorHandler.cs:130-147)
- Type-ahead covers the keyword and taxonomy rows, not the command rows, and always searches the top level. (CustomCategoryEditorHandler.cs:42-49)
- Help: the drill keys, Enter "Toggle filter", Escape "Close". (CustomCategoryEditorHandler.cs:50-54)

## Settings read

- `AutoMoveCursor` (false), `ScannerMassReadout` (true), `ScannerDirectionEarcons` (false), `ScannerDirectionVolume` (0.15, slider 0 to 2), `CustomScannerCategories`. (ModConfig.cs:25-26, 39, 50, 53)
- The settings section is titled "Scanner Settings", in this order: auto-move, mass readout, direction earcons, direction volume, custom categories. (ConfigHandler.cs:347-381)
- Changing auto-move in settings applies to the running scanner at once. (ConfigHandler.cs:351-358)

## Game quirks worked around (brief; details in mnl proposals)

- Power-consuming buildings sit on the Wire layer at their port cells, and every building with a port sits on the bridge layers: filter by `isUtility`. (GridScanner.cs:343, 360)
- Functional tiles share the FoundationTile layer with plain tiles: `isKAnimTile` tells them apart. (GridScanner.cs:327-328)
- Hidden buildings are not in PLANORDER and need overrides. (BuildingRouter.cs:18-56)
- `customExposureRates` is initialised lazily by the game. (ElementRouter.cs:81-101)
- Minnow POIs are state machine instances; `Cmps.GetWorldItems` would throw on them. (EntityBackend.cs:121-131)
- `Components.Pickupables` includes stored items, duplicants and critters. (EntityBackend.cs:149; DebrisRouter.cs:21-34)
- A room can stay in the prober list while its cavity is torn down. (RoomBackend.cs:38-41)
- The game keeps no cell list for a pipe network. (WarningBackend.cs:272-275)
- Status names carry placeholders such as "{Reasons}". (WarningBackend.cs:229-235)
- `Grid.IsVisible` is true everywhere when fog of war is disabled, but the grid scan reads `Grid.Visible` directly. (GridScanner.cs:271 against entity backends' `Grid.IsVisible`; game Grid.cs:1821-1825)

## Known faults of the old scanner the rebuild should not copy

- Entity entries keep a reference and only re-check visibility, so debris picked up into storage after a scan is still listed. (EntityBackend.cs:39-46)
- Attack and Capture entries keep the cell from scan time, so Home goes where the critter was. (OrderBackend.cs:94-113)
- An Empty Pipe entry only checks that the conduit still has the workable, which every conduit has, so it stays after the pipe is emptied. (OrderBackend.cs:110-112)
- A same-type order cluster's cells are re-tested for any order of that type, not the same prefab. (OrderBackend.cs:162-175)
- Transit tubes (TravelTube layer) are not in the build and deconstruct layer list. (OrderRouter.cs:163-179)
- The warning status tables are built once and kept in static fields. (WarningBackend.cs:39, 97-138)
- Order labels are compared as translated strings to tell order types apart. (OrderBackend.cs:98-174)

## Mod strings used

- `STRINGS.ONIACCESS.SCANNER.*` (results, formats, directions, categories, subcategories, warnings, auto-move, orient, help), `STRINGS.ONIACCESS.SEARCH.NO_MATCH`, `STRINGS.ONIACCESS.CUSTOM_CATEGORY.*`, `STRINGS.ONIACCESS.GLANCE.ORDER_*`, `GLANCE.WIRE_LOAD_PERCENT`, `GLANCE.PLANT_BRANCH`, `CONFIG.SECTION_SCANNER` and the five scanner setting labels.
- `SCANNER.HERE`, `SCANNER.BOTTLE_NAME`, `SCANNER.LOOSE_NAME` and `SCANNER.BACKWALL_NAME` are also used outside the scanner (pathability, building ports, debris and element readouts), so they stay under the SCANNER key wherever their file goes.
