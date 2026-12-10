namespace OniAccess.Screens.Details {
	/// <summary>
	/// Thread S3's side screens: rockets, cluster and launch, telescopes, artifacts and the rest.
	/// A class still listed as pending has no section yet. Its owner replaces the
	/// line with <c>SideScreens.Register(new ...Section())</c> (or, for a secondary
	/// screen, <c>SecondaryScreens.Register</c>) as each one is written, until
	/// no pending line is left.
	/// </summary>
	internal static class SideScreensThree {
		public static void Register() {
			RegisterRockets();
			RegisterSpace();
			RegisterRest();
			RegisterSecondary();
		}

		// Rocket modules, launch and crew.
		private static void RegisterRockets() {
			SideScreens.Register(new RocketModuleSection());
			SideScreens.Register(new LaunchButtonSection());
			SideScreens.Register(new ClusterDestinationSection());
			SideScreens.Register(new AssignPilotAndCrewSection());
			SideScreens.Register(new SummonCrewSection());
			SideScreens.Register(new RocketInteriorSectionSection());
			SideScreens.Register(new RocketRestrictionSection());
			SideScreens.Register(new SelfDestructButtonSection());
			SideScreens.Register(new LaunchPadSection());
		}

		// Rockets in flight, the cluster map, telescopes, research and the Meteor Blaster.
		private static void RegisterSpace() {
			SideScreens.Register(new ModuleFlightUtilitySection());
			SideScreens.Register(new CargoModuleSection());
			SideScreens.Register(new HarvestModuleSection());
			SideScreens.Register(new TemporalTearSection());
			SideScreens.Register(new ClusterGridWorldSection());
			SideScreens.Register(new CommandModuleSection());
			SideScreens.Register(new TelescopeSection());
			SideScreens.Register(new ResearchSection());
			SideScreens.Register(new ClusterLocationFilterSection());
			SideScreens.Register(new RailGunSection());
			SideScreens.Register(new BaseGameImpactorImperativeSection());
			SideScreens.Register(new MissileSelectionSection());
		}

		// Row pickers, art, the Printing Pod, story buildings and the debug plumber.
		private static void RegisterRest() {
			SideScreens.Register(new GeoTunerSection());
			SideScreens.Register(new RemoteWorkTerminalSection());
			SideScreens.Register(new RelatedEntitiesSection());
			SideScreens.Register(new GeneticAnalysisStationSection());
			SideScreens.Register(new ArtifactAnalysisSection());
			SideScreens.Register(new ArtableSelectionSection());
			SideScreens.Register(new MonumentSection());
			SideScreens.Register(new PixelPackSection());
			SideScreens.Register(new TelepadSection());
			SideScreens.Register(new GeneShufflerSection());
			SideScreens.Register(new WarpPortalSection());
			SideScreens.Register(new LoreBearerSection());
			SideScreens.Register(new AutoPlumberSection());
		}

		// The crew assignment and the module picker, and the reader for side screens of Workshop mods.
		private static void RegisterSecondary() {
			SecondaryScreens.Register<AssignmentGroupControllerSideScreen>(view => new CrewAssignmentScreen(view));
			SecondaryScreens.Register<SelectModuleSideScreen>(view => new SelectModuleScreen(view));
			SideScreens.Unknown = new WorkshopSideScreenSection();
		}
	}
}
