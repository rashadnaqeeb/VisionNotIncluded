using System;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// What the supply closet's pages share: finding which of the game's pooled
	/// grid items stands for which thing, the galleries' subcategories and
	/// filters, and whether a control the game fades in and out can be seen.
	/// </summary>
	internal static class ClosetControls {
		/// <summary>
		/// The objects a pool has lent out, in the order the game laid them out.
		/// Every borrow is moved to the end of its parent, so for a pool whose
		/// objects stay under one parent this is the order the game borrowed them.
		/// </summary>
		internal static List<GameObject> Borrowed(UIPrefabLocalPool pool) {
			var list = new List<GameObject>(pool.checkedOutInstances.Values);
			list.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
			return list;
		}

		/// <summary>
		/// The game fills a pooled grid with one object per thing, in the order of
		/// its list, and keeps the thing only in the object's click handler. This
		/// pairs the list with the objects. A list that does not match the grid
		/// would give lines the wrong things, so it throws.
		/// </summary>
		internal static List<KeyValuePair<TThing, TObject>> Pair<TThing, TObject>(IReadOnlyList<TThing> things, IReadOnlyList<TObject> objects) {
			if (things.Count != objects.Count)
				throw new InvalidOperationException("The game's grid has " + objects.Count + " items for " + things.Count + " things");
			var pairs = new List<KeyValuePair<TThing, TObject>>(things.Count);
			for (int i = 0; i < things.Count; i++) pairs.Add(new KeyValuePair<TThing, TObject>(things[i], objects[i]));
			return pairs;
		}

		/// <summary>Whether a control the game fades in and out is drawn at all:
		/// every canvas group above it lets some of it through.</summary>
		internal static bool Visible(Component control) {
			if (!Press.Shown(control)) return false;
			for (Transform t = control.transform; t != null; t = t.parent) {
				var group = t.GetComponent<CanvasGroup>();
				if (group == null || !group.enabled) continue;
				if (group.alpha <= 0.01f) return false;
				if (group.ignoreParentGroups) break;
			}
			return true;
		}

		/// <summary>A close button, named by its text or tooltip, or by the game's
		/// "Close" where it is only a picture.</summary>
		internal static NodeVtable CloseButton(GraphBuilder b, KButton button) =>
			b.Button(button, () => ControlNodes.NameOf(button, () => STRINGS.UI.TOOLTIPS.CLOSETOOLTIP));

		/// <summary>
		/// A gallery's subcategory: a group under the game's heading, which opens
		/// and closes with the game's own button. While it is open,
		/// <paramref name="item"/> declares each toggle the game shows in its grid
		/// (the grid's padding cells have none).
		/// </summary>
		internal static void Subcategory(GraphBuilder b, KleiInventoryUISubcategory sub, Action<MultiToggle> item) {
			var header = GraphNodes.Group(() => Spoken.Text(sub.label));
			header.OnExpand = () => Press.Click(sub.expandButton);
			header.OnCollapse = () => Press.Click(sub.expandButton);
			header.Target = sub.expandButton;
			b.BeginGroup(ControlId.Referenced(sub.gameObject, "subcategory:" + sub.subcategoryID), header, expanded: sub.IsOpen);
			if (sub.IsOpen)
				foreach (Transform cell in sub.gridLayout.transform) {
					var toggle = cell.GetComponent<MultiToggle>();
					if (toggle != null && cell.gameObject.activeSelf) item(toggle);
				}
			b.EndGroup();
		}

		/// <summary>
		/// A gallery's DLC filter (<c>KleiInventoryDLCFilter</c>) as a picker:
		/// "Collection: all". Left and Right open the game's list with its own
		/// button and click the neighbouring entry in it, going round, which sets
		/// the filter and closes the list.
		/// </summary>
		internal static void DlcFilter(GraphBuilder b, KleiInventoryDLCFilter filter) {
			b.Add(filter.dropdownButton, () => {
				var node = GraphNodes.Picker(() => null, () => InventoryHelper.DlcFilterLabel(filter.SelectedDLCID),
					sign => StepDlcFilter(filter, sign), () => Press.Enabled(filter.dropdownButton));
				node.Target = filter.dropdownButton;
				return node;
			});
		}

		private static void StepDlcFilter(KleiInventoryDLCFilter filter, int sign) {
			var order = InventoryHelper.DlcFilterOrder(DlcManager.GetActiveDLCIds());
			string target = order[ControlNodes.PickerStep(order.IndexOf(filter.SelectedDLCID), sign, order.Count)];
			if (!filter.IsDropdownVisible()) Press.Click(filter.dropdownButton);
			var entry = DlcFilterEntry(filter, target);
			if (!Press.Click(entry))
				throw new InvalidOperationException("The DLC filter's list did not open, so its entry could not be clicked");
		}

		// The game's entry for one choice. The list holds more objects than its
		// entries, and an entry carries no id, so it is known by its logo, which
		// the game sets from the choice (KleiInventoryDLCFilter.MakeButton).
		private static KButton DlcFilterEntry(KleiInventoryDLCFilter filter, string dlcId) {
			var logo = dlcId == null ? Assets.GetSprite("ONI_mini_logo") : Assets.GetSprite(DlcManager.GetDlcSmallLogo(dlcId));
			// The last one made: a list the game filled twice holds the latest last.
			KButton found = null;
			foreach (Transform child in filter.dlcFilterButtonContainer) {
				var refs = child.GetComponent<HierarchyReferences>();
				if (refs == null || !child.gameObject.activeSelf || !refs.HasReference("Logo")) continue;
				if (refs.GetReference<UnityEngine.UI.Image>("Logo").sprite == logo) found = refs.GetReference<KButton>("Button");
			}
			if (found != null) return found;
			throw new InvalidOperationException("The DLC filter has no entry for " + (dlcId ?? "all"));
		}
	}
}
