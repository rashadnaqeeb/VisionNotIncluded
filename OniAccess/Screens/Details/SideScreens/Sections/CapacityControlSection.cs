using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using CAPACITY = STRINGS.UI.UISIDESCREENS.CAPACITY_CONTROL_SIDE_SCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>CapacityControlSideScreen</c> (Storage Bin, Refrigerator, Ration Box,
	/// the fuel and oxidizer tanks, cargo bays, bottlers, Storage Tile, the
	/// critter capacity trackers and the like): the capacity slider and its
	/// number field.
	///
	/// The screen applies the slider only from its <c>onMove</c>, <c>onDrag</c>
	/// and <c>onPointerDown</c>, and writes the number field from there; a step
	/// sends the move (<see cref="Set.Slider"/>).
	/// </summary>
	internal sealed class CapacityControlSection: SideScreenSection<CapacityControlSideScreen> {
		protected override void Build(GraphBuilder b, CapacityControlSideScreen screen, GameObject target) {
			b.Slider(screen.slider, () => CAPACITY.MAX_LABEL, () => {
				var capacity = screen.target;
				// As the game writes it into the number field, with the units it shows
				// beside it. Most units carry their own leading space; a few (the
				// data banks) do not, and are laid out apart on screen.
				string units = capacity.CapacityUnits;
				return capacity.UserMaxCapacity.ToString() + (units.StartsWith(" ") ? units : " " + units);
			});
			SliderLines.NumberField(b, screen.numberInput, () => CAPACITY.MAX_LABEL, () => Spoken.Text(screen.unitsLabel));
		}
	}
}
