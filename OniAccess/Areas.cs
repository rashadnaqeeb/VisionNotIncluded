namespace OniAccess {
	/// <summary>
	/// One area of the mod, with its own folder, registration file and strings
	/// file. The registration file is the area's subclass, and overrides only the
	/// entry points the area has something for. Everything the area registers is
	/// registered there, so no shared file changes when the area grows.
	/// </summary>
	internal abstract class Area {
		/// <summary>What the log calls the area when one of its steps fails.</summary>
		public abstract string Name { get; }

		/// <summary>Whether the area's tick runs while the mod stands aside
		/// (<see cref="ModToggle.StandsAside"/>): only for an area that must stop
		/// something of its own then, or keep the speech engine's own keys.</summary>
		public virtual bool TicksWhileAside => false;

		/// <summary>The area's keys, and its own input categories.</summary>
		public virtual void RegisterInput() { }

		/// <summary>The area's settings, before the saved settings load.</summary>
		public virtual void RegisterSettings() { }

		/// <summary>The area's screens.</summary>
		public virtual void RegisterScreens() { }

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public virtual void Start() { }

		/// <summary>Every frame, after the screens.</summary>
		public virtual void Tick() { }

		/// <summary>Undo what the area hooked into the game or the host, or a module
		/// reload doubles it. Harmony patches declared with attributes are removed
		/// by the module itself.</summary>
		public virtual void Dispose() { }
	}

	/// <summary>
	/// The mod's areas. <see cref="ModuleMain"/> runs every area's entry points in
	/// this order at each phase of the load, every frame, and in reverse on unload.
	/// </summary>
	internal static class Areas {
		public static readonly Area[] All = {
			new Speech.SpeechRegistration(),
			new Screens.Common.CommonRegistration(),
			new Screens.FrontEnd.FrontEndRegistration(),
			new Map.Cursor.CursorRegistration(),
			new Map.Tools.ToolsRegistration(),
			new Map.Building.BuildingRegistration(),
			new Map.Scanner.ScannerRegistration(),
			new Map.Extras.ExtrasRegistration(),
			new Screens.Details.DetailsRegistration(),
			new Screens.Management.ManagementRegistration(),
			new Screens.Knowledge.KnowledgeRegistration(),
			new Screens.SpaceCosmetics.SpaceCosmeticsRegistration(),
			new Events.EventsRegistration(),
			new Audio.AudioRegistration(),
			new Screens.ModMenu.ModMenuRegistration(),
		};
	}
}
