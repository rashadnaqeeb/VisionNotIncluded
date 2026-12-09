using System;
using System.Collections.Generic;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The building Errands tab, over the game's <c>BuildingChoresPanel</c>: one
	/// section per errand the panel shows, and in it the panel's rows, one per
	/// duplicant, each a button over the row's own button (the game moves the
	/// camera to the duplicant).
	///
	/// The panel refreshes itself every frame it is active. It keeps a pool of
	/// errand entries and a pool of rows, hands them out in order on each
	/// refresh and switches off the ones left over, so the entries it shows are
	/// the active ones of <c>choreEntries</c>, in that order.
	///
	/// An entry does not keep its chore. The panel gives entry number n to the
	/// n-th chore of the building, in the order of
	/// <c>BuildingChoresPanel.RefreshDetails</c>: the world's chores, then the
	/// world's fetch chores (<see cref="CollectChores"/>). The same walk is made
	/// here, and each entry takes the next chore that has the name the game wrote
	/// on the entry (<see cref="TakeChore"/>). The chore gives the section its
	/// identity, so focus follows the errand when the list changes, and its
	/// header: the game's name for the errand, with the item being delivered or
	/// the recipe being made.
	/// </summary>
	internal sealed class ChoresTab: MainTab {
		protected override string GameId => "BUILDINGCHORES";

		public override string Name => global::STRINGS.UI.DETAILTABS.BUILDING_CHORES.NAME;

		public override string EmptyText => STRINGS.ONIACCESS.DETAILS.NO_ERRANDS;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) {
			var panel = Panel<BuildingChoresPanel>(view);
			// The panel's own target: the building its entries were made for.
			var chores = CollectChores(panel.selectedTarget);
			int next = 0;
			foreach (var entry in panel.choreEntries) {
				if (!entry.gameObject.activeSelf) continue;
				var label = entry.GetReference<LocText>("ChoreLabel");
				var chore = TakeChore(chores, ref next, label.text);
				if (chore != null)
					w.Section(ControlId.Referenced(chore, ("building-errand", chore.id)), () => Header(chore, label));
				else
					// The chore ended after the panel's last refresh: the entry is read as the game left it.
					w.Section(DetailsIds.For(entry, "section"), () => Spoken.Text(label));
				// An errand with no duplicant rows is still an errand the game shows.
				w.ShowSection();

				var container = entry.GetReference<RectTransform>("DupeContainer");
				// The rows of every errand come from one pool, in the order they were handed out.
				foreach (var row in panel.dupeEntries) {
					if (!row.gameObject.activeSelf || row.transform.parent != container) continue;
					var shown = row;
					var id = chore != null
						? ControlId.Structural(("building-errand-row", chore.id, row.choreConsumer.GetInstanceID()))
						: DetailsIds.For(row.gameObject);
					w.Line(id, ControlNodes.Button(shown.button, label: () => Spoken.Text(shown.label))
						.WithTooltip(() => Spoken.Tooltip(shown.toolTip)));
				}
			}
		}

		/// <summary>
		/// The chore an entry shows: the next one, in the panel's order, with the
		/// name the game wrote on the entry. While the building's chores are as
		/// they were at the panel's last refresh that is simply the next chore.
		/// When one has ended or begun since, the names keep the entries after it
		/// on their own chores. Null when no chore is left for the entry.
		/// </summary>
		private static Chore TakeChore(List<Chore> chores, ref int next, string shown) {
			for (int i = next; i < chores.Count; i++) {
				if (!SameName(GameUtil.GetChoreName(chores[i], null), shown)) continue;
				next = i + 1;
				return chores[i];
			}
			return null;
		}

		// A label restyles the links in the text it is given, so the two are compared as spoken.
		private static bool SameName(string name, string shown) =>
			name == shown || string.Equals(TextFilter.FilterForSpeech(name), TextFilter.FilterForSpeech(shown), StringComparison.Ordinal);

		/// <summary>
		/// The header of an errand: the game's name for it, and after it, for a
		/// delivery, the item (the one picked up once a duplicant holds it, else the
		/// one asked for), and for a fabricator's own work errand, the recipe.
		/// </summary>
		private static string Header(Chore chore, LocText shown) {
			// The building is gone, and the chore's name with it: the entry still shows the name.
			if (chore.isNull) return Spoken.Text(shown);
			string name = GameUtil.GetChoreName(chore, null);
			string detail = chore is FetchChore fetch ? FetchedItem(fetch) : RecipeName(chore);
			return string.IsNullOrEmpty(detail) ? name : string.Format(STRINGS.ONIACCESS.DETAILS.ERRAND_DETAIL, name, detail);
		}

		private static string FetchedItem(FetchChore fetch) {
			// Set only once a duplicant has picked the item up.
			var held = fetch.fetchTarget;
			if (held != null) {
				string name = held.GetProperName();
				if (!string.IsNullOrEmpty(name)) return name;
			}
			return fetch.tagsFirst.ProperName();
		}

		// The recipe of a fabricator's own work errand: the order it is working
		// on, or will work on next. Null for any other errand (a repair, a
		// disinfection), and for a fabricator with no order.
		private static string RecipeName(Chore chore) {
			var fabricator = chore.gameObject.GetComponent<ComplexFabricator>();
			if (fabricator == null || !ReferenceEquals(fabricator.chore, chore)) return null;
			var recipe = fabricator.CurrentWorkingOrder ?? fabricator.NextOrder;
			return recipe?.GetUIName(includeAmounts: false);
		}

		/// <summary>The building's chores, in the order
		/// <c>BuildingChoresPanel.RefreshDetails</c> gives them entries: the chores
		/// of the building's world, then that world's fetch chores.</summary>
		private static List<Chore> CollectChores(GameObject building) {
			var result = new List<Chore>();
			int world = building.GetMyParentWorldId();
			// A world has no list until its first chore.
			if (GlobalChoreProvider.Instance.choreWorldMap.TryGetValue(world, out var chores)) {
				foreach (var chore in chores)
					if (!chore.isNull && chore.gameObject == building) result.Add(chore);
			}
			if (GlobalChoreProvider.Instance.fetchMap.TryGetValue(world, out var fetches)) {
				foreach (var fetch in fetches)
					if (!fetch.isNull && fetch.gameObject == building) result.Add(fetch);
			}
			return result;
		}
	}
}
