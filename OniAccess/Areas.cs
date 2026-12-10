namespace OniAccess {
	/// <summary>
	/// The mod's areas, each with its own folder, registration file and strings
	/// file. <see cref="ModuleMain"/> runs every area's entry points in this
	/// order at each phase of the load, every frame, and in reverse on unload.
	/// An area thread works in its own registration file; this list changes
	/// only when an area is added.
	/// </summary>
	internal sealed class Area {
		public readonly string Name;
		public readonly System.Action RegisterInput, RegisterSettings, RegisterScreens, Start, Tick, Dispose;

		/// <summary>Whether the area's tick runs while the mod stands aside
		/// (<see cref="ModToggle.StandsAside"/>): only for an area that must stop
		/// something of its own then, or keep the speech engine's own keys.</summary>
		public readonly bool TicksWhileAside;

		public Area(string name, System.Action registerInput, System.Action registerSettings, System.Action registerScreens,
			System.Action start, System.Action tick, System.Action dispose, bool ticksWhileAside = false) {
			TicksWhileAside = ticksWhileAside;
			Name = name;
			RegisterInput = registerInput;
			RegisterSettings = registerSettings;
			RegisterScreens = registerScreens;
			Start = start;
			Tick = tick;
			Dispose = dispose;
		}
	}

	internal static class Areas {
		public static readonly Area[] All = {
			new Area("speech", Speech.SpeechRegistration.RegisterInput, Speech.SpeechRegistration.RegisterSettings, Nothing,
				Nothing, Speech.SpeechRegistration.Tick, Speech.SpeechRegistration.Dispose, ticksWhileAside: true),
			new Area("common", Screens.Common.CommonRegistration.RegisterInput, Screens.Common.CommonRegistration.RegisterSettings, Screens.Common.CommonRegistration.RegisterScreens,
				Screens.Common.CommonRegistration.Start, Screens.Common.CommonRegistration.Tick, Screens.Common.CommonRegistration.Dispose),
			new Area("front end", Screens.FrontEnd.FrontEndRegistration.RegisterInput, Screens.FrontEnd.FrontEndRegistration.RegisterSettings, Screens.FrontEnd.FrontEndRegistration.RegisterScreens,
				Screens.FrontEnd.FrontEndRegistration.Start, Screens.FrontEnd.FrontEndRegistration.Tick, Screens.FrontEnd.FrontEndRegistration.Dispose),
			new Area("map cursor", Map.Cursor.CursorRegistration.RegisterInput, Map.Cursor.CursorRegistration.RegisterSettings, Map.Cursor.CursorRegistration.RegisterScreens,
				Map.Cursor.CursorRegistration.Start, Map.Cursor.CursorRegistration.Tick, Map.Cursor.CursorRegistration.Dispose),
			new Area("tools", Map.Tools.ToolsRegistration.RegisterInput, Map.Tools.ToolsRegistration.RegisterSettings, Map.Tools.ToolsRegistration.RegisterScreens,
				Map.Tools.ToolsRegistration.Start, Map.Tools.ToolsRegistration.Tick, Map.Tools.ToolsRegistration.Dispose),
			new Area("building", Map.Building.BuildingRegistration.RegisterInput, Map.Building.BuildingRegistration.RegisterSettings, Map.Building.BuildingRegistration.RegisterScreens,
				Map.Building.BuildingRegistration.Start, Map.Building.BuildingRegistration.Tick, Map.Building.BuildingRegistration.Dispose),
			new Area("scanner", Map.Scanner.ScannerRegistration.RegisterInput, Map.Scanner.ScannerRegistration.RegisterSettings, Map.Scanner.ScannerRegistration.RegisterScreens,
				Map.Scanner.ScannerRegistration.Start, Map.Scanner.ScannerRegistration.Tick, Map.Scanner.ScannerRegistration.Dispose),
			new Area("map extras", Map.Extras.ExtrasRegistration.RegisterInput, Map.Extras.ExtrasRegistration.RegisterSettings, Map.Extras.ExtrasRegistration.RegisterScreens,
				Map.Extras.ExtrasRegistration.Start, Map.Extras.ExtrasRegistration.Tick, Map.Extras.ExtrasRegistration.Dispose),
			new Area("details", Screens.Details.DetailsRegistration.RegisterInput, Screens.Details.DetailsRegistration.RegisterSettings, Screens.Details.DetailsRegistration.RegisterScreens,
				Screens.Details.DetailsRegistration.Start, Screens.Details.DetailsRegistration.Tick, Screens.Details.DetailsRegistration.Dispose),
			new Area("management", Screens.Management.ManagementRegistration.RegisterInput, Screens.Management.ManagementRegistration.RegisterSettings, Screens.Management.ManagementRegistration.RegisterScreens,
				Screens.Management.ManagementRegistration.Start, Screens.Management.ManagementRegistration.Tick, Screens.Management.ManagementRegistration.Dispose),
			new Area("knowledge", Screens.Knowledge.KnowledgeRegistration.RegisterInput, Screens.Knowledge.KnowledgeRegistration.RegisterSettings, Screens.Knowledge.KnowledgeRegistration.RegisterScreens,
				Screens.Knowledge.KnowledgeRegistration.Start, Screens.Knowledge.KnowledgeRegistration.Tick, Screens.Knowledge.KnowledgeRegistration.Dispose),
			new Area("space and cosmetics", Screens.SpaceCosmetics.SpaceCosmeticsRegistration.RegisterInput, Screens.SpaceCosmetics.SpaceCosmeticsRegistration.RegisterSettings, Screens.SpaceCosmetics.SpaceCosmeticsRegistration.RegisterScreens,
				Screens.SpaceCosmetics.SpaceCosmeticsRegistration.Start, Screens.SpaceCosmetics.SpaceCosmeticsRegistration.Tick, Screens.SpaceCosmetics.SpaceCosmeticsRegistration.Dispose),
			new Area("events", Events.EventsRegistration.RegisterInput, Events.EventsRegistration.RegisterSettings, Events.EventsRegistration.RegisterScreens,
				Events.EventsRegistration.Start, Events.EventsRegistration.Tick, Events.EventsRegistration.Dispose),
			new Area("audio", Audio.AudioRegistration.RegisterInput, Audio.AudioRegistration.RegisterSettings, Audio.AudioRegistration.RegisterScreens,
				Audio.AudioRegistration.Start, Audio.AudioRegistration.Tick, Audio.AudioRegistration.Dispose, ticksWhileAside: true),
			new Area("mod menu", Screens.ModMenu.ModMenuRegistration.RegisterInput, Screens.ModMenu.ModMenuRegistration.RegisterSettings, Screens.ModMenu.ModMenuRegistration.RegisterScreens,
				Screens.ModMenu.ModMenuRegistration.Start, Screens.ModMenu.ModMenuRegistration.Tick, Screens.ModMenu.ModMenuRegistration.Dispose),
		};

		private static void Nothing() { }
	}
}
