using System;
using OniAccess.Modularity;
using OniAccess.Util;

namespace OniAccess {
	/// <summary>
	/// The reloadable module's entry. The host byte-loads this assembly from
	/// Module/OniAccess.Module.dll and drives it through IModModule: Load once,
	/// Dispose to undo every hook into the game or the host so a fresh
	/// generation can swap in without a restart.
	/// </summary>
	public sealed class ModuleMain: IModModule {
		public void Load() {
			// Private members of the game, read as ordinary code through the
			// publicized reference.
			var manager = Global.Instance.modManager;
			Log.Info("[private access] KMod.Manager.mod_load_in_progress=" + manager.mod_load_in_progress
				+ " current_version=" + manager.current_version);
#if DEBUG
			Dev.DevServer.Instance.RegisterRoute("/probe", (method, body, query) =>
				Dev.DevServer.Instance.OnMain(() =>
					"KScreenManager.screenStack.Count=" + KScreenManager.Instance.screenStack.Count + "\n"));
#endif
			Log.Info($"Oni-Access module gen {ModuleLoader.Generation} loaded ({typeof(ModuleMain).Assembly.GetName().Name})");
		}

		public void Dispose() {
#if DEBUG
			Dev.DevServer.Instance.UnregisterRoute("/probe");
#endif
		}
	}
}
