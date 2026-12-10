using OniAccess.Speech;
using OniAccess.Util;

namespace OniAccess.Events {
	/// <summary>
	/// The event dispatcher's wiring to the rest of the mod. It is not an area:
	/// <see cref="ModuleMain"/> prepares it before any area registers its
	/// settings, starts it before any area starts, ticks it after the areas and
	/// disposes it after them, so an area may register an event in its own
	/// <c>RegisterSettings</c> and raise one from its own <c>Start</c>, <c>Tick</c>
	/// or <c>Dispose</c> wherever the area stands in <see cref="Areas"/>.
	/// </summary>
	internal static class EventsCore {
		/// <summary>Before any area's RegisterSettings: events can be registered from here on.</summary>
		public static void Prepare() {
			EventRegistry.Settings = new EventSettings();
			EventDispatcher.Now = () => UnityEngine.Time.unscaledTimeAsDouble;
			EventDispatcher.Speak = text => Tts.Speak(text, SpeechKind.Event);
			EventDispatcher.Answer = text => Tts.Speak(text, SpeechKind.KeyAnswer);
			// While the mod is off or the crash dialog is up, nothing is spoken. The game's flag is up
			// from the Update that asks for a scene to the end of that frame: no
			// tick sees it, but what the game raises in the rest of that frame does,
			// and is dropped. The swap itself is heard from LoadGate.BeforeSceneLoad.
			EventDispatcher.Loading = () => ModToggle.StandsAside || App.isLoading;
			// From a load until the game has run for a second: an event that the
			// game's replay of the save would raise is dropped (gatedAtLoad), one
			// the player must still hear waits (heldAtLoad), every other is spoken.
			EventDispatcher.Settling = () => !LoadGate.IsReady;
		}

		/// <summary>After the saved settings have loaded, before any area starts: the
		/// pipeline.</summary>
		public static void Start() {
			EventDispatcher.Start();
			LoadGate.BeforeSceneLoad += EventDispatcher.SceneLoading;
		}

		public static void Tick() => EventDispatcher.Tick();

		public static void Dispose() {
			LoadGate.BeforeSceneLoad -= EventDispatcher.SceneLoading;
			EventDispatcher.Dispose();
			EventRegistry.Clear();
			EventRegistry.Settings = null;
			EventDispatcher.Now = null;
			EventDispatcher.Speak = null;
			EventDispatcher.Answer = null;
			EventDispatcher.Loading = null;
			EventDispatcher.Settling = null;
		}
	}
}
