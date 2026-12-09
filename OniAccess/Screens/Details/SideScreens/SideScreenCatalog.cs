namespace OniAccess.Screens.Details {
	/// <summary>
	/// Every registration of a side screen section and of a secondary screen,
	/// run once per module load and by the offline registration test. Each
	/// family of side screens has its own file with its own <c>Register</c>.
	/// </summary>
	internal static class SideScreenCatalog {
		public static void RegisterAll() {
			RegisterFramework();
			SideScreensOne.Register();
			SideScreensTwo.Register();
			SideScreensThree.Register();
			SideScreensSpace.Register();
		}

		// The classes the details framework accounts for itself.
		private static void RegisterFramework() {
			SideScreens.Register(new ProgressBarSection());
			SideScreens.Register(new SingleCheckboxSection());
			SideScreens.Register(new ButtonMenuSection());

			SideScreens.ReadByTab<MinionTodoSideScreen>("Errands");

			SideScreens.NeverShown<SingleItemSelectionSideScreenBase>("abstract base of FilterSideScreen and SingleItemSelectionSideScreen");
			SideScreens.NeverShown<NoConfigSideScreen>("IsValidForTarget is always false; the \"no configuration\" message is the details screen's own");
			SideScreens.NeverShown<ConditionListSideScreen>("IsValidForTarget is always false; only its static SetRowState is used, by the Status tab's process conditions");
			SideScreens.NeverShown<HabitatModuleSideScreen>("IsValidForTarget is always false");
			SideScreens.NeverShown<RoleStationSideScreen>("IsValidForTarget is always false");
		}
	}
}
