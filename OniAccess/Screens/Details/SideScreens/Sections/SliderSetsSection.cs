using System;
using System.Collections.Generic;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// A side screen that is a list of the game's <c>SliderSet</c>s: per set, the
	/// slider and its number field, named by the game's title over the slider
	/// (<see cref="ControlNodes.SliderSet"/>). The value is the target's setting
	/// with its units, so the minimum, maximum and units labels are not lines of
	/// their own. A set the game hides is left out.
	///
	/// Which class shows on what is said where they are registered
	/// (<see cref="SideScreenCatalog"/>). They have no base class in common, so
	/// each hands over its own list.
	/// </summary>
	internal sealed class SliderSetsSection<T>: SideScreenSection<T> where T : SideScreenContent {
		private readonly Func<T, List<SliderSet>> _sets;

		public SliderSetsSection(Func<T, List<SliderSet>> sets) => _sets = sets;

		protected override void Build(GraphBuilder b, T screen, GameObject target) {
			foreach (var set in _sets(screen))
				b.SliderSet(set, () => screen.GetTitle());
		}
	}
}
