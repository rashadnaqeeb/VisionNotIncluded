namespace OniAccess.Screens.Details {
	/// <summary>
	/// What the mod does with every side screen class of the game, and the
	/// secondary screens the side screens open. Run once per module load, and by
	/// the offline registration test. The order says nothing: a side screen is
	/// looked up by its class.
	/// </summary>
	internal static class SideScreenCatalog {
		public static void RegisterAll() {
			RegisterSettings();
			RegisterAutomation();
			RegisterStorage();
			RegisterProduction();
			RegisterAssignment();
			RegisterRockets();
			RegisterOtherBuildings();
			RegisterNotSections();
			RegisterSecondaryScreens();
		}

		// Sliders, switches and buttons that many kinds of building share.
		private static void RegisterSettings() {
			SideScreens.Register(new ActiveRangeSection());
			SideScreens.Register(new ButtonMenuSection());
			SideScreens.Register(new CapacityControlSection());
			SideScreens.Register(new CheckboxListGroupSection());
			SideScreens.Register(new FewOptionSection());
			SideScreens.Register(new NToggleSection());
			SideScreens.Register(new ProgressBarSection());
			SideScreens.Register(new SingleCheckboxSection());
			SideScreens.Register(new TurboModeSection());
			// The Buffer and Filter gates, Sick Bay, Manual Generator, Space Heater,
			// radbolt thresholds and the like.
			SideScreens.Register(new SliderSetsSection<SingleSliderSideScreen>(screen => screen.sliderSets));
			// Only the debug Dev Light Generator.
			SideScreens.Register(new SliderSetsSection<MultiSliderSideScreen>(screen => screen.sliderSets));
			// Nothing in the game uses these two: a Workshop mod may.
			SideScreens.Register(new SliderSetsSection<IntSliderSideScreen>(screen => screen.sliderSets));
			SideScreens.Register(new SliderSetsSection<DualSliderSideScreen>(screen => screen.sliderSets));
		}

		// Sensors, signals, switches and valves.
		private static void RegisterAutomation() {
			SideScreens.Register(new AlarmSection());
			SideScreens.Register(new AutomatableSection());
			SideScreens.Register(new ClusterLocationFilterSection());
			SideScreens.Register(new CometDetectorSection());
			SideScreens.Register(new CounterSection());
			SideScreens.Register(new CritterSensorSection());
			SideScreens.Register(new LimitValveSection());
			SideScreens.Register(new LogicBitSelectorSection());
			SideScreens.Register(new LogicBroadcastChannelSection());
			SideScreens.Register(new PlayerControlledToggleSection());
			SideScreens.Register(new TemperatureSwitchSection());
			SideScreens.Register(new ThresholdSwitchSection());
			SideScreens.Register(new TimeRangeSection());
			SideScreens.Register(new TimerSection());
			SideScreens.Register(new ValveSection());
		}

		// What a building stores, filters, holds or hands out.
		private static void RegisterStorage() {
			SideScreens.Register(new DispenserSection());
			SideScreens.Register(new FilterSection());
			SideScreens.Register(new FlatTagFilterSection());
			SideScreens.Register(new IncubatorSection());
			SideScreens.Register(new LureSection());
			SideScreens.Register(new PlanterSection());
			SideScreens.Register(new ReceptacleSection());
			SideScreens.Register(new SingleItemSelectionSection());
			// Adds only the folding away of its description while occupied.
			SideScreens.ReadByBase<SpecialCargoBayClusterSideScreen>();
			SideScreens.Register(new SuitLockerSection());
			SideScreens.Register(new TreeFilterableSection());
		}

		// Recipes, research and analysis.
		private static void RegisterProduction() {
			SideScreens.Register(new ArtifactAnalysisSection());
			SideScreens.Register(new ComplexFabricatorSection());
			SideScreens.Register(new ConfigureConsumerSection());
			SideScreens.Register(new GeneticAnalysisStationSection());
			SideScreens.Register(new GeoTunerSection());
			SideScreens.Register(new HighEnergyParticleDirectionSection());
			SideScreens.Register(new ResearchSection());
			SideScreens.Register(new TelescopeSection());
		}

		// Who may use a thing or pass a door, and a duplicant's own equipment.
		private static void RegisterAssignment() {
			SideScreens.Register(new AccessControlSection());
			SideScreens.Register(new AssignableSection());
			SideScreens.Register(new BionicSection());
			SideScreens.Register(new DoorToggleSection());
			SideScreens.Register(new OwnablesSection());
			SideScreens.Register(new SealedDoorSection());
		}

		// Rocket modules, launch and crew, rockets in flight, and the cluster map.
		private static void RegisterRockets() {
			SideScreens.Register(new AssignPilotAndCrewSection());
			SideScreens.Register(new CargoModuleSection());
			SideScreens.Register(new ClusterDestinationSection());
			SideScreens.Register(new ClusterGridWorldSection());
			SideScreens.Register(new CommandModuleSection());
			SideScreens.Register(new HarvestModuleSection());
			SideScreens.Register(new LaunchButtonSection());
			SideScreens.Register(new LaunchPadSection());
			SideScreens.Register(new ModuleFlightUtilitySection());
			SideScreens.Register(new RailGunSection());
			SideScreens.Register(new RocketInteriorSectionSection());
			SideScreens.Register(new RocketModuleSection());
			SideScreens.Register(new RocketRestrictionSection());
			SideScreens.Register(new SelfDestructButtonSection());
			SideScreens.Register(new SummonCrewSection());
			SideScreens.Register(new TemporalTearSection());
		}

		// Single buildings: art, the Printing Pod, story buildings and the rest.
		private static void RegisterOtherBuildings() {
			SideScreens.Register(new ArtableSelectionSection());
			SideScreens.Register(new AutoPlumberSection());
			SideScreens.Register(new BaseGameImpactorImperativeSection());
			SideScreens.Register(new GeneShufflerSection());
			SideScreens.Register(new LoreBearerSection());
			SideScreens.Register(new MissileSelectionSection());
			SideScreens.Register(new MonumentSection());
			SideScreens.Register(new PixelPackSection());
			SideScreens.Register(new SpaceCosmetics.PrinterceptorSection());
			SideScreens.Register(new RelatedEntitiesSection());
			SideScreens.Register(new RemoteWorkTerminalSection());
			SideScreens.Register(new TelepadSection());
			SideScreens.Register(new WarpPortalSection());
		}

		// The classes the configuration tab never reads.
		private static void RegisterNotSections() {
			SideScreens.ReadByTab<MinionTodoSideScreen>("Errands");

			SideScreens.NeverShown<NoConfigSideScreen>("IsValidForTarget is always false; the \"no configuration\" message is the details screen's own");
			SideScreens.NeverShown<ConditionListSideScreen>("IsValidForTarget is always false; only its static SetRowState is used, by the Status tab's process conditions");
			SideScreens.NeverShown<HabitatModuleSideScreen>("IsValidForTarget is always false");
			SideScreens.NeverShown<RoleStationSideScreen>("IsValidForTarget is always false");
			SideScreens.NeverShown<TagFilterScreen>("not among the details screen's side screens; only ScreenPrefabs holds its prefab");
		}

		// The panels the game opens beside the details screen.
		private static void RegisterSecondaryScreens() {
			ScreenManager.RegisterGame<SelectedRecipeQueueScreen>(view => new RecipeQueueScreen(view));
			ScreenManager.RegisterGame<OwnablesSecondSideScreen>(view => new OwnablesSlotScreen(view));
			ScreenManager.RegisterGame<AssignmentGroupControllerSideScreen>(view => new CrewAssignmentScreen(view));
			ScreenManager.RegisterGame<SelectModuleSideScreen>(view => new SelectModuleScreen(view));
		}
	}
}
