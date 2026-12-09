using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The sections of the tile readout, one instance each (they are stateless),
	/// and the profile of every overlay built from them.
	/// </summary>
	public static class Sections {
		public static readonly ICellSection Building = new BuildingSection();
		public static readonly ICellSection Element = new ElementSection();
		public static readonly ICellSection Entity = new EntitySection();
		public static readonly ICellSection Order = new OrderSection();
		public static readonly ICellSection Debris = new DebrisSection();
		public static readonly ICellSection Temperature = new TemperatureSection();
		public static readonly ICellSection Light = new LightSection();
		public static readonly ICellSection Radiation = new RadiationSection();
		public static readonly ICellSection Decor = new DecorSection();
		public static readonly ICellSection Disease = new DiseaseSection();
		public static readonly ICellSection Power = new NotBuilt();
		public static readonly ICellSection Plumbing = new NotBuilt();
		public static readonly ICellSection Ventilation = new NotBuilt();
		public static readonly ICellSection Conveyor = new NotBuilt();
		public static readonly ICellSection Automation = new NotBuilt();

		/// <summary>The default view's order: building, element, entity, order, debris.</summary>
		public static readonly IReadOnlyList<ICellSection> DefaultOrder = new[] { Building, Element, Entity, Order, Debris };

		// A section that has not been carried over yet says nothing.
		private sealed class NotBuilt: CellSection {
			public override void Read(int cell, CellContext ctx, List<string> into) { }
		}

		/// <summary>The line section of a utility network's overlay.</summary>
		public static ICellSection ForNetwork(UtilityType network) {
			if (network == UtilityNetworks.Power) return Power;
			if (network == UtilityNetworks.Liquid) return Plumbing;
			if (network == UtilityNetworks.Gas) return Ventilation;
			if (network == UtilityNetworks.Conveyor) return Conveyor;
			if (network == UtilityNetworks.Automation) return Automation;
			return null;
		}

		/// <summary>Register the profile of every overlay the game has a button
		/// for. An overlay without one (the harvest and priority tools' own
		/// views, heat flow and the like) reads as the default view.</summary>
		internal static void RegisterProfiles() {
			OverlayProfiles.SetDefault(new OverlayProfile(() => STRINGS.ONIACCESS.TILE_CURSOR.OVERLAY_NONE, DefaultOrder));

			// The overlay's own section first, then the default order.
			Lead(OverlayModes.Light.ID, () => STRINGS.UI.OVERLAYS.LIGHTING.BUTTON, Light);
			Lead(OverlayModes.Radiation.ID, () => STRINGS.UI.OVERLAYS.RADIATION.BUTTON, Radiation);
			Lead(OverlayModes.Decor.ID, () => STRINGS.UI.OVERLAYS.DECOR.BUTTON, Decor);
			Lead(OverlayModes.Disease.ID, () => STRINGS.UI.OVERLAYS.DISEASE.BUTTON, Disease);
			Lead(OverlayModes.Power.ID, () => STRINGS.UI.OVERLAYS.ELECTRICAL.BUTTON, Power);
			Lead(OverlayModes.LiquidConduits.ID, () => STRINGS.UI.OVERLAYS.LIQUIDPLUMBING.BUTTON, Plumbing);
			Lead(OverlayModes.GasConduits.ID, () => STRINGS.UI.OVERLAYS.GASPLUMBING.BUTTON, Ventilation);
			Lead(OverlayModes.SolidConveyor.ID, () => STRINGS.UI.OVERLAYS.CONVEYOR.BUTTON, Conveyor);
			Lead(OverlayModes.Logic.ID, () => STRINGS.UI.OVERLAYS.LOGIC.BUTTON, Automation);

			// Temperature reads what holds the heat first: the element before the building.
			OverlayProfiles.Register(OverlayModes.Temperature.ID, new OverlayProfile(
				() => STRINGS.UI.OVERLAYS.TEMPERATURE.BUTTON,
				new[] { Temperature, Element, Building, Entity, Debris, Order }));

			// The default sections under the overlay's own name.
			Named(OverlayModes.Oxygen.ID, () => STRINGS.UI.OVERLAYS.OXYGEN.BUTTON);
			Named(OverlayModes.Crop.ID, () => STRINGS.UI.OVERLAYS.CROPS.BUTTON);
			Named(OverlayModes.Rooms.ID, () => STRINGS.UI.OVERLAYS.ROOMS.BUTTON);
			Named(OverlayModes.Suit.ID, () => STRINGS.UI.OVERLAYS.SUIT.BUTTON);
			Named(OverlayModes.TileMode.ID, () => STRINGS.UI.OVERLAYS.TILEMODE.BUTTON);
		}

		private static void Lead(HashedString overlay, System.Func<string> name, ICellSection first) {
			var sections = new List<ICellSection>(DefaultOrder.Count + 1) { first };
			sections.AddRange(DefaultOrder);
			OverlayProfiles.Register(overlay, new OverlayProfile(name, sections));
		}

		private static void Named(HashedString overlay, System.Func<string> name) =>
			OverlayProfiles.Register(overlay, new OverlayProfile(name, DefaultOrder));
	}
}
