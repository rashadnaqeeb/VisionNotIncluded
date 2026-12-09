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
			// True while the mod is off, and from a scene load until the game has
			// run for a second: the dispatcher drops what is raised and empties the
			// history while it holds.
			EventDispatcher.Loading = () => !ModToggle.IsEnabled || !LoadGate.IsReady;
		}

		/// <summary>After the saved settings have loaded, before any area starts: the
		/// pipeline and the history.</summary>
		public static void Start() => EventDispatcher.Start();

		public static void Tick() => EventDispatcher.Tick();

		public static void Dispose() {
			EventDispatcher.Dispose();
			EventRegistry.Clear();
			EventRegistry.Settings = null;
			EventDispatcher.Now = null;
			EventDispatcher.Speak = null;
			EventDispatcher.Answer = null;
			EventDispatcher.Loading = null;
		}
	}
}
