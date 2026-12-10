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
			SideScreens.Pending<FilterSideScreen>("S2");
			SideScreens.Pending<FlatTagFilterSideScreen>("S2");
			SideScreens.Register(new IncubatorSection());
			SideScreens.Register(new LureSection());
			SideScreens.Pending<OwnablesSidescreen>("S2");
			SideScreens.Register(new PlanterSection());
			SideScreens.Register(new ReceptacleSection());
			SideScreens.Register(new SealedDoorSection());
			SideScreens.Pending<SingleItemSelectionSideScreen>("S2");
			// Adds only the folding away of its description while occupied.
			SideScreens.ReadByBase<SpecialCargoBayClusterSideScreen>();
			SideScreens.Register(new SuitLockerSection());
			SideScreens.Pending<TagFilterScreen>("S2");
			SideScreens.Pending<TreeFilterableSideScreen>("S2");

			SecondaryScreens.Pending<SelectedRecipeQueueScreen>("S2");
			SecondaryScreens.Pending<OwnablesSecondSideScreen>("S2");
		}
	}
}
