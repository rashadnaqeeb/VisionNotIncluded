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
			SideScreens.Pending<AccessControlSideScreen>("S2");
			SideScreens.Pending<AssignableSideScreen>("S2");
			SideScreens.Pending<BionicSideScreen>("S2");
			SideScreens.Pending<ComplexFabricatorSideScreen>("S2");
			SideScreens.Pending<DispenserSideScreen>("S2");
			SideScreens.Register(new FilterSection());
			SideScreens.Register(new FlatTagFilterSection());
			SideScreens.Pending<IncubatorSideScreen>("S2");
			SideScreens.Pending<LureSideScreen>("S2");
			SideScreens.Pending<OwnablesSidescreen>("S2");
			SideScreens.Pending<PlanterSideScreen>("S2");
			SideScreens.Pending<ReceptacleSideScreen>("S2");
			SideScreens.Pending<SealedDoorSideScreen>("S2");
			SideScreens.Register(new SingleItemSelectionSection());
			SideScreens.Pending<SpecialCargoBayClusterSideScreen>("S2");
			SideScreens.Pending<SuitLockerSideScreen>("S2");
			SideScreens.NeverShown<TagFilterScreen>("not among the details screen's side screens; only ScreenPrefabs holds its prefab");
			SideScreens.Register(new TreeFilterableSection());

			SecondaryScreens.Pending<SelectedRecipeQueueScreen>("S2");
			SecondaryScreens.Pending<OwnablesSecondSideScreen>("S2");
		}
	}
}
