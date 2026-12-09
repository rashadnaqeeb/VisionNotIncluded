using System;

namespace OniAccess.Modularity {
	/// <summary>
	/// The reloadable feature module. The module references the host assembly
	/// directly (Mod statics, Log, the dev server are its services), while the
	/// host knows the module only through this interface. One implementor per
	/// module assembly: the loader creates it, calls <see cref="Load"/>, then
	/// <see cref="Tick"/> every frame on the Unity main thread.
	///
	/// <see cref="IDisposable.Dispose"/> must undo every lasting effect Load
	/// created: Harmony patches (an id per generation), subscriptions to game
	/// events, GameObjects and components, the handler in the game's input
	/// tree, native speech handles, translation registrations, dev server
	/// routes. Statics inside an old generation just become garbage; only hooks
	/// into the game or the host outlive it, and a missed one shows up as
	/// doubled speech after a reload.
	///
	/// Dispose must be safe after a Load that threw partway, and Load must work
	/// again on the same assembly after Dispose: the loader rolls back to the
	/// old generation when a new build fails to start.
	/// </summary>
	public interface IModModule: IDisposable {
		void Load();
		void Tick();
	}
}
