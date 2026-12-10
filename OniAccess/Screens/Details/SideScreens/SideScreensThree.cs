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
			SideScreens.Pending<GeoTunerSideScreen>("S3");
			SideScreens.Pending<RemoteWorkTerminalSidescreen>("S3");
			SideScreens.Pending<RelatedEntitiesSideScreen>("S3");
			SideScreens.Pending<GeneticAnalysisStationSideScreen>("S3");
			SideScreens.Pending<ArtifactAnalysisSideScreen>("S3");
			SideScreens.Pending<ArtableSelectionSideScreen>("S3");
			SideScreens.Pending<MonumentSideScreen>("S3");
			SideScreens.Pending<PixelPackSideScreen>("S3");
			SideScreens.Pending<TelepadSideScreen>("S3");
			SideScreens.Pending<GeneShufflerSideScreen>("S3");
			SideScreens.Pending<WarpPortalSideScreen>("S3");
			SideScreens.Pending<LoreBearerSideScreen>("S3");
			SideScreens.Pending<AutoPlumberSideScreen>("S3");
		}

		// The crew assignment and the module picker, and the reader for side screens of Workshop mods.
		private static void RegisterSecondary() {
			SecondaryScreens.Register<AssignmentGroupControllerSideScreen>(view => new CrewAssignmentScreen(view));
			SecondaryScreens.Register<SelectModuleSideScreen>(view => new SelectModuleScreen(view));
			SideScreens.Unknown = new WorkshopSideScreenSection();
		}
	}
}
