using OniAccess.GameHelpers;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;
using PIXEL_PACK = STRINGS.ONIACCESS.PIXEL_PACK;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>PixelPackSideScreen</c> (the Pixel Pack): a "color palette, N colors"
	/// group of swatches, each named, "selected" for the painting colour and
	/// "in use" for a colour on a pixel; then the "active colors" and "standby
	/// colors" groups, "pixel N, colour" each; then the copy and swap buttons.
	/// Enter on a swatch picks the painting colour, Enter on a pixel paints it
	/// with that colour. All of these are buttons the game draws as colours.
	///
	/// The pixels' colours are read from the Pixel Pack itself. A colour is in
	/// use when a pixel has it: the game marks only one of its two black
	/// swatches.
	/// </summary>
	internal sealed class PixelPackSection: SideScreenSection<PixelPackSideScreen> {
		protected override void Build(GraphBuilder b, PixelPackSideScreen screen, GameObject target) {
			var pack = screen.targetPixelPack;
			var palette = screen.colorSwatchContainer.transform;
			var paletteHeader = GraphNodes.Group(() => (string)PIXEL_PACK.PALETTE)
				.WithValue(() => Counted.Of(ShownChildren(palette), PIXEL_PACK.PALETTE_COUNT_ONE, PIXEL_PACK.PALETTE_COUNT), live: false);
			paletteHeader.Target = palette;
			b.BeginGroup(ControlId.ForObject(screen.colorSwatchContainer), paletteHeader);
			for (int i = 0; i < palette.childCount; i++) {
				var swatch = palette.GetChild(i).gameObject;
				var button = swatch.GetComponent<KButton>();
				if (!Press.Shown(button)) continue;
				var color = swatch.GetComponent<Image>().color;
				b.AddItem(ControlNodes.Id(button),
					ControlNodes.Choice(button, () => screen.selectedSwatchEntry == swatch, () => ColorNameUtil.Name(color))
						.WithValue(() => InUse(pack, color) ? (string)PIXEL_PACK.IN_USE : null));
			}
			b.EndGroup();

			Pixels(b, screen.activeColorsContainer, screen.activeColors, pack, active: true);
			Pixels(b, screen.standbyColorsContainer, screen.standbyColors, pack, active: false);

			// Pictures with no text or tooltip.
			b.Button(screen.copyActiveToStandbyButton, () => PIXEL_PACK.COPY_ACTIVE_TO_STANDBY);
			b.Button(screen.copyStandbyToActiveButton, () => PIXEL_PACK.COPY_STANDBY_TO_ACTIVE);
			b.Button(screen.swapColorsButton, () => PIXEL_PACK.SWAP_COLORS);
		}

		private static void Pixels(GraphBuilder b, GameObject container, List<GameObject> slots, PixelPack pack, bool active) {
			var header = GraphNodes.Group(() => active ? (string)PIXEL_PACK.ACTIVE_COLORS : (string)PIXEL_PACK.STANDBY_COLORS);
			header.Target = container.transform;
			b.BeginGroup(ControlId.ForObject(container), header);
			for (int i = 0; i < pack.colorSettings.Count; i++) {
				var button = slots[i].GetComponent<KButton>();
				if (!Press.Shown(button)) continue;
				int slot = i;
				System.Func<string> colour = () => ColorNameUtil.Name(active ? pack.colorSettings[slot].activeColor : pack.colorSettings[slot].standbyColor);
				b.AddItem(ControlNodes.Id(button),
					ControlNodes.Button(button, () => string.Format(PIXEL_PACK.PIXEL_SLOT, slot + 1)).WithValue(colour));
			}
			b.EndGroup();
		}

		private static bool InUse(PixelPack pack, Color color) {
			foreach (var pair in pack.colorSettings)
				if (pair.activeColor == color || pair.standbyColor == color) return true;
			return false;
		}

		private static int ShownChildren(Transform parent) {
			int count = 0;
			for (int i = 0; i < parent.childCount; i++)
				if (parent.GetChild(i).gameObject.activeSelf) count++;
			return count;
		}
	}
}
