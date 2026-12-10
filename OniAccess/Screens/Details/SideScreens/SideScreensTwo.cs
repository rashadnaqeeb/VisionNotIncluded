namespace OniAccess.Screens.Details {
	/// <summary>
	/// Thread S2's side screens: storage, filters, receptacles, recipes, assignment and access control.
	/// A class still listed as pending has no section yet. Its owner replaces the
	/// line with <c>SideScreens.Register(new ...Section())</c> (or, for a secondary
	/// screen, <c>SecondaryScreens.Register</c>) as each one is written, until
	/// no pending line is left.
	/// </summary>
	internal static class SideScreensTwo {
		public static void Register() {
			SideScreens.Register(new AccessControlSection());
			SideScreens.Register(new AssignableSection());
			SideScreens.Register(new BionicSection());
			SideScreens.Pending<ComplexFabricatorSideScreen>("S2");
			SideScreens.Pending<DispenserSideScreen>("S2");
			SideScreens.Pending<FilterSideScreen>("S2");
			SideScreens.Pending<FlatTagFilterSideScreen>("S2");
			SideScreens.Pending<IncubatorSideScreen>("S2");
			SideScreens.Pending<LureSideScreen>("S2");
			SideScreens.Register(new OwnablesSection());
			SideScreens.Pending<PlanterSideScreen>("S2");
			SideScreens.Pending<ReceptacleSideScreen>("S2");
			SideScreens.Pending<SealedDoorSideScreen>("S2");
			SideScreens.Pending<SingleItemSelectionSideScreen>("S2");
			SideScreens.Pending<SpecialCargoBayClusterSideScreen>("S2");
			SideScreens.Pending<SuitLockerSideScreen>("S2");
			SideScreens.Pending<TagFilterScreen>("S2");
			SideScreens.Pending<TreeFilterableSideScreen>("S2");

			SecondaryScreens.Pending<SelectedRecipeQueueScreen>("S2");
			SecondaryScreens.Register<OwnablesSecondSideScreen>(view => new OwnablesSlotScreen(view));
		}
	}
}
