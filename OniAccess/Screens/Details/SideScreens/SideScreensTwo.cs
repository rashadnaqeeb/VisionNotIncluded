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
			SideScreens.Register(new DispenserSection());
			SideScreens.Register(new FilterSection());
			SideScreens.Register(new FlatTagFilterSection());
			SideScreens.Register(new IncubatorSection());
			SideScreens.Register(new LureSection());
			SideScreens.Pending<OwnablesSidescreen>("S2");
			SideScreens.Register(new PlanterSection());
			SideScreens.Register(new ReceptacleSection());
			SideScreens.Register(new SealedDoorSection());
			SideScreens.Register(new SingleItemSelectionSection());
			// Adds only the folding away of its description while occupied.
			SideScreens.ReadByBase<SpecialCargoBayClusterSideScreen>();
			SideScreens.Register(new SuitLockerSection());
			SideScreens.NeverShown<TagFilterScreen>("not among the details screen's side screens; only ScreenPrefabs holds its prefab");
			SideScreens.Register(new TreeFilterableSection());

			SecondaryScreens.Pending<SelectedRecipeQueueScreen>("S2");
			SecondaryScreens.Pending<OwnablesSecondSideScreen>("S2");
		}
	}
}
