using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using OniAccess.Events;
using OniAccess.Input;
using OniAccess.Modularity;
using OniAccess.Screens;
using OniAccess.Settings;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.Util;

namespace OniAccess {
	/// <summary>
	/// The module's entry: the host creates it, calls Load once, Tick every
	/// frame, and Dispose before a reload swaps in the next generation. Load may
	/// also run again on this same assembly after Dispose (the loader rolls back
	/// to the old generation when a new build fails to start), so Dispose
	/// returns every static it touches to its empty state.
	///
	/// Each area registers through its own file (<see cref="Areas"/>); nothing
	/// area-specific is here.
	/// </summary>
	public sealed class ModuleMain: IModModule {
		/// <summary>The game build the module was written and compiled against.</summary>
		public const string TestedBuild = "U60-766861";

		private Harmony _harmony;
		private string _settingsMessage;

		public void Load() {
			// Exceptions leave Load on purpose: the loader disposes a module whose
			// Load threw and keeps the previous generation running.

			// 1. Strings: everything after may read a label.
			TranslationLoader.Register();

			// 2. Keys. Before the settings, so the saved key bindings load onto them.
			CoreInput.Register();
			foreach (var area in Areas.All) area.RegisterInput();

			// 3. The settings tree, then the saved values over the defaults. On the
			// first run the released mod's speech choices and custom scanner
			// categories are taken over from its settings file, which is never written.
			var imported = LegacyImport.Read(Mod.DataDir);
			SpeechManager.Imported = imported?.Speech;
			BeforeAreaSettings();
			foreach (var area in Areas.All) area.RegisterSettings();
			CoreSettings.RegisterBindings(); // after every area's input, so every key gets a row
			_settingsMessage = ModSettings.LoadMessage(ModSettings.Initialize(Mod.DataDir, imported));

			// 4. Speech, after the settings so the saved voice applies from the first word.
			SpeechManager.Initialize();
			SpeechManager.PlayerJustActed = () => Events.PlayerInput.JustActed;
			TextFilter.HintKey = GameKeyHint.ForKey;

			// 5. Patches. One id per generation: Dispose removes by id, and a fixed
			// id would strip a newer generation's patches if an old Dispose ran late.
			_harmony = new Harmony("OniAccess.gen" + ModuleLoader.Generation);
			_harmony.PatchAll(typeof(ModuleMain).Assembly);

			// 6. Screens. None is active while the mod is switched off or the game's
			// crash dialog is up, which the host reads. A scene being swapped needs
			// nothing here: the game's screens of the scene left are gone from its
			// stack on the next tick, and the mod's with them.
			ScreenManager.Suspended = () => ModToggle.StandsAside;
			foreach (var area in Areas.All) area.RegisterScreens();
			EventsCore.Start(); // before the areas: one may raise an event as it starts
			foreach (var area in Areas.All) area.Start();
			App.OnPreLoadScene += SceneLoading;

#if DEBUG
			Dev.DevModuleRoutes.Register(_harmony);
			// A test hook for the loader's rollback: with this marker in the mod's
			// data folder a build that has never started refuses to, as a build
			// with a broken Load would. A generation that has run before still
			// starts, so the rollback to it can be watched.
			if (!_startedBefore && File.Exists(Path.Combine(Mod.DataDir, "devserver.fail-load")))
				throw new InvalidOperationException("devserver.fail-load marker present: failing Load on purpose");
			_startedBefore = true;
#endif

			if (ModuleLoader.Generation > 1) Reattach();
			if (_settingsMessage != null) Tts.Speak(_settingsMessage, SpeechKind.Event);
			WarnOnOtherBuild();
			Log.Info($"Oni-Access module gen {ModuleLoader.Generation} loaded ({typeof(ModuleMain).Assembly.GetName().Name}): "
				+ InputManager.Actions.Count + " keys");
		}

		// The game's call just before it swaps scenes, from its LateUpdate. Nothing
		// may escape from here: an exception would stop the game's own load.
		private static void SceneLoading() {
			try {
				LoadGate.SceneLoading();
				// A load has begun, as 1.8.2 said; the next screen's name ends it. Sent now:
				// the game is held up until the new scene is in.
				if (!ModToggle.StandsAside) {
					Tts.Speak(STRINGS.ONIACCESS.HANDLERS.LOADING, SpeechKind.ScreenChange);
					SpeechManager.Flush();
				}
			} catch (Exception e) {
				// Something of the scene being left was not dropped or not said.
				Log.Error("[scene load] " + e);
			}
		}

		/// <summary>What must be ready before the first area registers its settings:
		/// the settings no area owns, and the events core, since each area
		/// registers its own events with its settings. The offline test of the
		/// areas' registration runs this same step.</summary>
		internal static void BeforeAreaSettings() {
			CoreSettings.Register();
			EventsCore.Prepare();
		}

#if DEBUG
		// True once this assembly's Load has completed at least once.
		private static bool _startedBefore;
#endif

		// A reload lands mid-session: the one-time game events the first generation
		// hooked (the input system starting, the language loading) will not fire
		// again, so their work is redone here.
		private static void Reattach() {
			ModInputRouter.Register();
			TranslationLoader.Apply();
			Tts.Speak(string.Format(STRINGS.ONIACCESS.SPEECH.MOD_LOADED, Mod.Version), SpeechKind.Event);
		}

		// The module names private game members directly, so it only fits the
		// build it was compiled against. Another build may still work; the log
		// says where to look first if it does not.
		private static void WarnOnOtherBuild() {
			string build = BuildWatermark.GetBuildText();
			if (!build.StartsWith(TestedBuild))
				Log.Warn($"Game build '{build}' is not the build this mod was compiled against ({TestedBuild})");
		}

		public void Tick() {
			// Each stage is contained: one that throws must not take the others down
			// with it (a bad screen must not silence the keys).
			Stage("stand aside", StandAside);
			Stage("load gate", LoadGate.Tick);
			Stage("input", InputManager.Tick);
			Stage("screens", ScreenManager.Tick);
			Stage("typeahead", Navigation.TickTypeahead); // typed letters, after dispatch
			bool aside = ModToggle.StandsAside;
			foreach (var area in Areas.All)
				if (!aside || area.TicksWhileAside) Stage(area.Name, area.Tick);
			Stage("event dispatcher", EventsCore.Tick);   // after the areas: what they raised this frame
			Stage("typed text", TypedText.EndFrame);     // drop characters nothing read this frame
#if DEBUG
			Stage("dev", Dev.DevModuleRoutes.Tick);       // last: a key queued now is seen by the next frame
#endif
			Stage("speech", SpeechManager.Flush);        // everything said this frame, as one utterance
		}

		private static bool _wasAside;

		// The frame the mod stands aside (switched off, the crash dialog up), the
		// mouse is given back: the map cursor and a focused menu control lock it
		// to what they read, and neither ticks again until the mod is back.
		private static void StandAside() {
			bool aside = ModToggle.StandsAside;
			if (aside && !_wasAside) KInputManager.isMousePosLocked = false;
			_wasAside = aside;
		}

		// The last failure of each stage, so a stage that throws every frame is
		// logged once, not sixty times a second.
		private static readonly Dictionary<string, string> _stageErrors = new Dictionary<string, string>();

		private static void Stage(string what, System.Action run) {
			try {
				run();
			} catch (Exception e) {
				string message = e.GetType().Name + ": " + e.Message;
				if (_stageErrors.TryGetValue(what, out string last) && last == message) return;
				_stageErrors[what] = message;
				// The player has lost whatever the stage does.
				Log.Error("[tick] " + what + ": " + e);
			}
		}

		/// <summary>Undo everything Load did, each step guarded so one failure
		/// cannot skip the rest, and leave every static empty so Load can run again.</summary>
		public void Dispose() {
#if DEBUG
			Step("dev routes", Dev.DevModuleRoutes.Unregister);
#endif
			Step("harmony", () => _harmony?.UnpatchAll(_harmony.Id)); // first: nothing of this generation runs while it is torn down
			Step("scene load hook", () => App.OnPreLoadScene -= SceneLoading);
			for (int i = Areas.All.Length - 1; i >= 0; i--) Step(Areas.All[i].Name, Areas.All[i].Dispose);
			Step("event dispatcher", EventsCore.Dispose); // after the areas: one may raise an event as it goes
			Step("screens", ScreenManager.Reset);
			Step("navigation", Navigation.Reset);
			Step("input router", ModInputRouter.Unregister);
			Step("input", InputManager.Reset);
			Step("settings", ModSettings.Reset);
			Step("core settings", CoreSettings.Reset);
			Step("speech", SpeechManager.Shutdown);
			Step("speech's key signal", () => SpeechManager.PlayerJustActed = null);
			Step("key hints", () => TextFilter.HintKey = null);
			Step("mod toggle", ModToggle.Reset);
			Step("load gate", LoadGate.Reset);
			Step("translation registry", TranslationLoader.Unregister);
			_stageErrors.Clear();
			_wasAside = false;
		}

		private static void Step(string what, System.Action undo) {
			try {
				undo();
			} catch (Exception e) {
				// A hook left behind doubles speech or keys after the reload.
				Log.Error("[dispose] " + what + ": " + e);
			}
		}
	}
}
