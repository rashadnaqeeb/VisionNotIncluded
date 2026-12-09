using System;
using OniAccess.Modularity;
using OniAccess.Util;

namespace OniAccess {
	/// <summary>
	/// The reloadable module's entry. The host byte-loads this assembly from
	/// Module/OniAccess.Module.dll and drives it through IModModule: Load once,
	/// Tick every frame, Dispose to undo every hook into the game or the host so
	/// a fresh generation can swap in without a restart.
	/// </summary>
	public sealed class ModuleMain: IModModule {
		public void Load() {
			Log.Info($"Oni-Access module gen {ModuleLoader.Generation} loaded ({typeof(ModuleMain).Assembly.GetName().Name})");
		}

		public void Tick() { }

		public void Dispose() { }
	}
}
