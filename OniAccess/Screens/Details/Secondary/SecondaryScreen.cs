using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// A screen over one of the game's secondary side screens. Register the class
	/// with <see cref="SecondaryScreens.Register{T}"/>.
	///
	/// The details screen stays under it, so nothing has to be done to come
	/// back: when the game hides the secondary screen, focus returns to the
	/// control of the details screen that opened it, and that control alone is
	/// read.
	///
	/// The game clears the secondary screen before every open, and reuses one
	/// instance per prefab. So when the player cycles (the next recipe, the
	/// module picker reopened after Build) the same instance is hidden and shown
	/// again within a frame: this screen is not closed and opened again, and
	/// nothing is stacked. Return what the instance is showing from
	/// <see cref="GameScreen{T}.Subject"/> (the recipe, the module slot), and the
	/// screen starts afresh in place when it changes: focus goes to the top and
	/// that line is read, without the screen's name again. Where the details
	/// screen has a line for each thing the secondary screen can show (a recipe
	/// row for each recipe), say which one stands for the current subject with
	/// <see cref="ReturnsTo"/>: focus goes back to that line, not to the one
	/// that first opened the screen.
	///
	/// Where the game selects another thing while the secondary screen is up
	/// (the module picker's Build selects the new module), the details screen
	/// starts afresh for the new subject when focus comes back: it says the new
	/// name and lands on the control the player opened the secondary screen
	/// from, where the game shows that same control for the new subject, else
	/// at the top of that tab.
	///
	/// The instance keeps its rows from the last time it was shown: declare from
	/// the game's data for the current subject, not from rows that may be stale
	/// on the frame it opens.
	/// </summary>
	public abstract class SecondaryScreen<T>: GameScreen<T> where T : KScreen {
		protected SecondaryScreen(T view) : base(view) { }

		/// <summary>The game's details screen, which hosts the secondary screen.</summary>
		protected static DetailsScreen Details => DetailsScreen.Instance;

		// Only while it is the secondary screen the details screen is showing. An
		// instance left active while the details screen is hidden or torn down is
		// not showing.
		protected override bool Shown(T view) {
			var details = DetailsScreen.Instance;
			return details != null && details.isActiveAndEnabled && ReferenceEquals(details.activeSideScreen2, view);
		}

		// Over the details screen, whatever sort key the game gave the prefab.
		// (The details screen is gone once the colony unloads, while the manager
		// may still ask where a screen that just left was.)
		public override int Layer {
			get {
				var details = DetailsScreen.Instance;
				return Layers.Game + (details == null ? 0 : (int)details.GetSortKey()) + 1;
			}
		}

		/// <summary>The title the game shows over the secondary screen.</summary>
		public override string ScreenName => ControlNodes.Read(DetailsScreen.Instance.sideScreen2Title);

		// The game has no Escape for a secondary screen: the mod closes it, by
		// pressing the control the game closes it with.
		public override bool BackGoesToGame => false;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => Close(View));
		}

		/// <summary>Close the secondary screen by pressing the game's own control
		/// for it (the selected recipe's toggle, the screen's close button).</summary>
		protected abstract void Close(T view);

		/// <summary>The identity of the details screen's line that stands for what
		/// this screen shows now, as the side screen section declares it. Focus
		/// returns there when this screen closes. Null (the default): focus
		/// returns to the line that opened it.</summary>
		protected virtual ControlId ReturnsTo(T view) => null;

		public override void OnUpdate() {
			base.OnUpdate();
			// Read while the screen is up: once the game has closed it, what it
			// showed last may be gone.
			EntityDetailsScreen.Instance.ReturnTo(ReturnsTo(View));
		}

		// A change of subject starts the screen afresh in place: it leaves and
		// enters the stack within one frame. The player has not left the screen,
		// so its name is not said again; the top line, read as focus lands,
		// says what it shows now.
		private int _leftFrame = -1;
		private bool _subjectChanged;

		public override void OnPop() {
			base.OnPop();
			_leftFrame = Time.frameCount;
		}

		public override void OnPush() {
			base.OnPush();
			_subjectChanged = _leftFrame == Time.frameCount;
		}

		public override void OnFocus() {
			if (_subjectChanged) {
				_subjectChanged = false;
				return;
			}
			base.OnFocus();
		}
	}
}
