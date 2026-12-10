using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The three parts of the game's details screen that show at once: the main
	/// panel with its tab strip, the side screen panel with its tab strip, and
	/// the user menu. Tab cycles the tabs of the part focus is in; Ctrl+Tab
	/// moves between the parts.
	/// </summary>
	public enum TabGroup {
		Main,
		Side,
		Actions,
	}

	/// <summary>
	/// One tab of the details screen. A tab holds no state: it says whether the
	/// game offers it for the selected thing, whether the game is showing it,
	/// how to press the game's own tab button, and what it contains. Each tab is
	/// a Tab stop of the screen, declared only while the game shows it.
	/// </summary>
	public abstract class DetailsTab {
		/// <summary>The Tab stop's key. Stable: the player's place in the tab is kept under it.</summary>
		public abstract string Key { get; }

		public abstract TabGroup Group { get; }

		/// <summary>The tab's name, as the game names it.</summary>
		public abstract string Name { get; }

		/// <summary>Whether sections are lines the player goes into (Status, Bio,
		/// Errands, Properties), or headings over lines that are reached directly.</summary>
		public virtual bool SectionsAreGroups => false;

		/// <summary>The game offers this tab for the selected thing.</summary>
		public abstract bool Available(DetailsScreen view);

		/// <summary>The game is showing this tab's body now.</summary>
		public abstract bool Showing(DetailsScreen view);

		/// <summary>Press the game's own tab button. False when it could not be pressed.</summary>
		public abstract bool Select(DetailsScreen view);

		/// <summary>Declare the tab's content from the live game.</summary>
		public abstract void Build(TabWriter w, DetailsScreen view, GameObject target);

		/// <summary>The one line of a tab that has nothing to show.</summary>
		public virtual string EmptyText => Name;
	}

	/// <summary>A tab of the main panel: one of the game's <c>DetailTabHeader</c> tabs.</summary>
	public abstract class MainTab: DetailsTab {
		/// <summary>The game's id for the tab ("SIMPLEINFO").</summary>
		protected abstract string GameId { get; }

		public override string Key => "tab:" + GameId;
		public override TabGroup Group => TabGroup.Main;
		public override bool SectionsAreGroups => true;

		// The game hides the tab's button when its panel is not valid for the target.
		public override bool Available(DetailsScreen view) => view.tabHeader.tabs[GameId].gameObject.activeSelf;

		public override bool Showing(DetailsScreen view) => view.tabHeader.selectedTabID == GameId;

		public override bool Select(DetailsScreen view) => Press.Click(view.tabHeader.tabs[GameId]);

		/// <summary>The game's panel behind the tab.</summary>
		protected T Panel<T>(DetailsScreen view) where T : TargetPanel => (T)view.tabHeader.tabPanels[GameId];
	}

	/// <summary>A tab of the side screen panel: one of the game's <c>SidescreenTab</c>s.</summary>
	public abstract class SideTab: DetailsTab {
		protected abstract DetailsScreen.SidescreenTabTypes Type { get; }

		public override string Key => "side:" + Type;
		public override TabGroup Group => TabGroup.Side;

		protected DetailsScreen.SidescreenTab GameTab(DetailsScreen view) => view.GetTabOfType(Type);

		public override bool Available(DetailsScreen view) => GameTab(view).IsVisible;

		public override bool Showing(DetailsScreen view) {
			var tab = GameTab(view);
			return tab.IsVisible && tab.IsSelected;
		}

		public override bool Select(DetailsScreen view) => Press.Click(GameTab(view).tabInstance);
	}

	/// <summary>Identities for the details screen's lines.</summary>
	public static class DetailsIds {
		/// <summary>The identity of a line that stands for one game object. The
		/// object's instance id makes the key unique in the screen, so two panels
		/// may both declare a "header" part.</summary>
		public static ControlId For(Object gameObject, string part = null) =>
			ControlId.Referenced(gameObject, (gameObject.GetInstanceID(), part));
	}
}
