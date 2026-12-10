using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The loose items on the cell, by name (<see cref="DebrisNameHelper"/>);
	/// their mass is never read. The Pickupables layer holds only the first
	/// item: the rest are reached through its linked list. Duplicants and
	/// critters are on that list too and belong to <see cref="EntitySection"/>.
	/// An item an earlier section has claimed is not said again.
	///
	/// In the Temperature overlay an item also says its own temperature when
	/// it is a degree or more off the cell's (or the cell is a vacuum, which
	/// has none), and its warnings near a change of state.
	/// </summary>
	public sealed class DebrisSection: CellSection {
		// One readout's scratch.
		private static readonly List<string> _warnings = new List<string>();

		public override void Read(int cell, CellContext ctx, List<string> into) {
			var head = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (head == null) return;

			bool temperatures = ctx.Overlay == OverlayModes.Temperature.ID;
			for (var item = head.GetComponent<Pickupable>().objectLayerListItem; item != null; item = item.nextItem) {
				var go = item.gameObject;
				if (go.GetComponent<MinionIdentity>() != null || go.GetComponent<CreatureBrain>() != null) continue;
				if (ctx.IsClaimed(go)) continue;
				string name = DebrisNameHelper.GetDisplayName(go);
				into.Add(temperatures ? WithTemperature(name, item.pickupable.PrimaryElement, Grid.Temperature[cell]) : name);
			}
		}

		/// <summary>An item's name with its temperature and state-change warnings,
		/// as the Temperature overlay says them; also used by the sweep tool's
		/// readout, which claims the items marked for sweeping.</summary>
		internal static string WithTemperature(string name, PrimaryElement item, float cellKelvin) {
			float kelvin = item.Temperature;
			if (cellKelvin <= 0f || System.Math.Abs(kelvin - cellKelvin) >= 1f)
				name = string.Format(STRINGS.ONIACCESS.GLANCE.ITEM_TEMPERATURE, name, GameUtil.GetFormattedTemperature(kelvin));
			_warnings.Clear();
			TemperatureWarnings.AppendPhaseWarnings(item, _warnings);
			for (int i = 0; i < _warnings.Count; i++)
				name = string.Format(STRINGS.ONIACCESS.GLANCE.ITEM_WARNING, name, _warnings[i]);
			return name;
		}
	}
}
