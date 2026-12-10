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
			SideScreens.Pending<RocketModuleSideScreen>("S3");
			SideScreens.Pending<LaunchButtonSideScreen>("S3");
			SideScreens.Pending<ClusterDestinationSideScreen>("S3");
			SideScreens.Pending<AssignPilotAndCrewSideScreen>("S3");
			SideScreens.Pending<SummonCrewSideScreen>("S3");
			SideScreens.Pending<RocketInteriorSectionSideScreen>("S3");
			SideScreens.Pending<RocketRestrictionSideScreen>("S3");
			SideScreens.Pending<SelfDestructButtonSideScreen>("S3");
			SideScreens.Pending<LaunchPadSideScreen>("S3");
		}

		// Rockets in flight, the cluster map, telescopes, research and the Meteor Blaster.
		private static void RegisterSpace() {
			SideScreens.Pending<ModuleFlightUtilitySideScreen>("S3");
			SideScreens.Pending<CargoModuleSideScreen>("S3");
			SideScreens.Pending<HarvestModuleSideScreen>("S3");
			SideScreens.Pending<TemporalTearSideScreen>("S3");
			SideScreens.Pending<ClusterGridWorldSideScreen>("S3");
			SideScreens.Pending<CommandModuleSideScreen>("S3");
			SideScreens.Pending<TelescopeSideScreen>("S3");
			SideScreens.Pending<ResearchSideScreen>("S3");
			SideScreens.Pending<ClusterLocationFilterSideScreen>("S3");
			SideScreens.Pending<RailGunSideScreen>("S3");
			SideScreens.Pending<BaseGameImpactorImperativeSideScreen>("S3");
			SideScreens.Pending<MissileSelectionSideScreen>("S3");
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
			SecondaryScreens.Pending<AssignmentGroupControllerSideScreen>("S3");
			SecondaryScreens.Pending<SelectModuleSideScreen>("S3");
		}
	}
}
