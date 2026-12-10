using System;
using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The registration point for sections other areas add to the Properties
	/// tab: lists the mod composes for the selected thing, which no panel of the
	/// game holds (the Auto-Sweeper's and the support buildings' "In Range").
	///
	/// A section is a function called on every render with the selected thing.
	/// It declares through the <see cref="TabWriter"/>: <c>w.Section(id, header)</c>,
	/// then its lines. It declares nothing for a thing it does not apply to, and
	/// keeps nothing between calls. Registered sections come last in the tab, in
	/// the order they were registered. Register from the owning area's
	/// <c>RegisterScreens</c>.
	/// </summary>
	public static class PropertiesSections {
		private static readonly List<Action<TabWriter, GameObject>> _sections = new List<Action<TabWriter, GameObject>>();

		public static void Register(Action<TabWriter, GameObject> declare) => _sections.Add(declare);

		internal static void Build(TabWriter w, GameObject target) {
			foreach (var declare in _sections) declare(w, target);
		}

		internal static void Reset() => _sections.Clear();
	}
}
