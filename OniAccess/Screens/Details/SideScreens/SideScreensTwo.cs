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
			SideScreens.Register(new ComplexFabricatorSection());
			SideScreens.Register(new DispenserSection());
			SideScreens.Register(new FilterSection());
			SideScreens.Register(new FlatTagFilterSection());
			SideScreens.Register(new IncubatorSection());
			SideScreens.Register(new LureSection());
			SideScreens.Register(new OwnablesSection());
			SideScreens.Register(new PlanterSection());
			SideScreens.Register(new ReceptacleSection());
			SideScreens.Register(new SealedDoorSection());
			SideScreens.Register(new SingleItemSelectionSection());
			// Adds only the folding away of its description while occupied.
			SideScreens.ReadByBase<SpecialCargoBayClusterSideScreen>();
			SideScreens.Register(new SuitLockerSection());
			SideScreens.NeverShown<TagFilterScreen>("not among the details screen's side screens; only ScreenPrefabs holds its prefab");
			SideScreens.Register(new TreeFilterableSection());

			SecondaryScreens.Register<SelectedRecipeQueueScreen>(view => new RecipeQueueScreen(view));
			SecondaryScreens.Register<OwnablesSecondSideScreen>(view => new OwnablesSlotScreen(view));
		}
	}
}
