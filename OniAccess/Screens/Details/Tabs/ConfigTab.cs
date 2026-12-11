using System;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The configuration tab: the side screens the game shows for the selected
	/// thing, each read by the section registered for its class
	/// (<see cref="SideScreens"/>), in the order the game shows them.
	///
	/// The game makes a side screen the first time it is valid for a target and
	/// keeps it, hidden when it is not. Only the instances the game is showing
	/// are read; nothing is made or shown for the player.
	/// </summary>
	internal sealed class ConfigTab: SideTab {
		protected override DetailsScreen.SidescreenTabTypes Type => DetailsScreen.SidescreenTabTypes.Config;

		public override string Name => global::STRINGS.UI.DETAILTABS.CONFIGURATION.NAME;

		public override string EmptyText => global::STRINGS.UI.UISIDESCREENS.NOCONFIG.LABEL;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) {
			// The game's own order: sorted by GetSideScreenSortOrder at the last refresh.
			foreach (var pair in view.sortedSideScreens) {
				var shown = pair.Key;
				if (shown.tab != DetailsScreen.SidescreenTabTypes.Config) continue;
				var screen = shown.screenInstance;
				if (screen == null || !screen.gameObject.activeSelf) continue;
				if (DeclareScreen(w.Graph, screen, target)) w.Counted();
			}
		}

		// False when nothing was declared for the side screen.
		private static bool DeclareScreen(GraphBuilder b, SideScreenContent screen, GameObject target) {
			var type = screen.GetType();
			var entry = SideScreens.Find(type);
			var section = entry == null ? SideScreens.Unknown : entry.Section;
			if (section == null) {
				// The player is shown a side screen the registry says cannot be here.
				GraphErrors.Report("The game shows the side screen " + type.Name + ", which is registered as "
					+ (entry.Kind == SideScreens.Kind.NeverShown ? "never shown" : "read by the " + entry.Note + " tab")
					+ ": only its title is read");
				b.AddLabel(ControlNodes.Id(screen), () => screen.GetTitle());
				return true;
			}
			if (!Declares(section, screen, target)) return false;

			string title = section.TitleOf(screen);
			// A title key with no string in the game: the section has to give the title itself.
			bool missing = title != null && title.StartsWith("MISSING.", StringComparison.Ordinal);
			if (missing) GraphErrors.Report("The side screen " + type.Name + " has no title string (" + title + "): its section must override Title");
			bool headed = !missing && !string.IsNullOrWhiteSpace(title);
			if (headed) b.PushContext(title);
			section.BuildFor(b, screen, target);
			if (headed) b.PopContext();
			return true;
		}

		// A section declares into the graph itself, so it is first run against a
		// builder of its own. That answers whether it declares anything (a side
		// screen that shows nothing gets no heading), and a section that throws
		// is left out without taking the rest of the details screen with it.
		private static bool Declares(SideScreenSection section, SideScreenContent screen, GameObject target) {
			var probe = new GraphBuilder();
			try {
				section.BuildFor(probe, screen, target);
				return probe.NodeCount > 0;
			} catch (Exception e) {
				GraphErrors.Report("the section for the side screen " + screen.GetType().Name + " threw", e);
				return false;
			}
		}
	}
}
