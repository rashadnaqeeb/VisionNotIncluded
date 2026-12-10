using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HarmonyLib;
using OniAccess.Modularity;
using OniAccess.Util;
using UnityEngine;

[assembly: InternalsVisibleTo("OniAccess.Tests")]

namespace OniAccess {
	/// <summary>
	/// The permanent HOST: the DLL ONI's mod loader Assembly.LoadFrom's from the
	/// mod root and keeps locked for the life of the process. It owns only what
	/// can never hot-reload: this entry point, the native speech library preload,
	/// the per-frame tick, the dev server socket, and the module loader. Every
	/// feature lives in the byte-loaded module (Module/OniAccess.Module.dll,
	/// deliberately in a subfolder the loader never scans), which a rebuilt copy
	/// hot-swaps via POST /reload. Changing host code still needs a game restart,
	/// so keep this assembly minimal and its public surface stable.
	/// </summary>
	public sealed class Mod: KMod.UserMod2 {
		public static Mod Instance { get; private set; }
		public static string ModDir { get; private set; }
		public static string DataDir { get; private set; }
		public static string Version { get; private set; }

		/// <summary>True when the Windows Tolk override is in place; the module
		/// picks its speech backend from this.</summary>
		public static bool UseTolk { get; private set; }

		/// <summary>True while the game's crash dialog is up. The host reads that
		/// dialog itself (<see cref="CrashDialog.CrashDialogReader"/>), so that it is
		/// read even when the module has failed; a live module stands aside: it
		/// reads no screen and takes no key until the dialog is gone.</summary>
		public static bool CrashDialogUp { get; internal set; }

		/// <summary>Whether the Prism library was loaded into the process. The
		/// module's direct Prism backend can only work when it was.</summary>
		public static bool PrismLoaded { get; private set; }

		/// <summary>Whether the Loadstar library was loaded into the process. The
		/// module speaks through Loadstar when it was, and falls back to Prism
		/// when it was not.</summary>
		public static bool LoadstarLoaded { get; private set; }

		/// <summary>Subfolder of the mod holding the module. ONI's loader only
		/// loads DLLs at the mod root. (The host's own dependency for the dev
		/// server, Mono.CSharp.dll, must sit AT the root: the loader calls
		/// GetTypes on the host before any mod code runs, which resolves every
		/// field type, so nothing we install can redirect that lookup.)</summary>
		public const string ModuleDir = "Module";
		public const string ModuleFile = "OniAccess.Module.dll";

		[DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
		private static extern IntPtr LoadLibrary(string lpFileName);

		[DllImport("libdl", EntryPoint = "dlopen")]
		private static extern IntPtr DlOpen(string path, int flags);

		const int RTLD_NOW = 2;

		public override void OnLoad(Harmony harmony) {
			Instance = this;
			ModDir = Path.GetDirectoryName(typeof(Mod).Assembly.Location);
			DataDir = Path.Combine(global::Util.RootFolder(), "mods", "OniAccess");
			Version = typeof(Mod).Assembly.GetName().Version.ToString();

			// Switch logging from Console (test default) to Unity's Debug.Log
			LogUnityBackend.Install();

			PreloadNativeSpeech();

			// The host carries no patches; the module applies its own with a
			// per-generation Harmony id so a reload can strip them.
			base.OnLoad(harmony);

			// Before the module: an error while it loads brings the dialog up.
			CrashDialog.CrashDialogReader.Install(harmony);

			var ticker = new GameObject("OniAccess_Host");
			UnityEngine.Object.DontDestroyOnLoad(ticker);
			ticker.AddComponent<Ticker>();
#if DEBUG
			Dev.DevServer.Instance.Start(harmony);
#endif

			ModuleLoader.LoadInitial(Path.Combine(ModDir, ModuleDir, ModuleFile));
			Log.Info($"Oni-Access host {Version} loaded");
		}

		// Native libraries cannot be unloaded, so they are the host's job: a dlopen
		// survives every module generation.
		private static void PreloadNativeSpeech() {
			// Check for Tolk override on Windows before loading Prism
			string tolkOverridePath = Path.Combine(DataDir, "tolk_override.dll");
			UseTolk = Application.platform == RuntimePlatform.WindowsPlayer
				&& File.Exists(tolkOverridePath);

			if (UseTolk) {
				Log.Info("Using Tolk override backend");
				string tempDir = Path.Combine(Path.GetTempPath(), "OniAccess");
				Directory.CreateDirectory(tempDir);

				// Copy all DLLs and INI files from DataDir to temp dir
				foreach (string file in Directory.GetFiles(DataDir, "*.dll")) {
					string fileName = Path.GetFileName(file);
					string destName = fileName.Equals("tolk_override.dll", StringComparison.OrdinalIgnoreCase)
						? "Tolk.dll"
						: fileName;
					File.Copy(file, Path.Combine(tempDir, destName), true);
				}
				foreach (string file in Directory.GetFiles(DataDir, "*.ini")) {
					File.Copy(file, Path.Combine(tempDir, Path.GetFileName(file)), true);
				}

				// Pre-load companion DLLs, then Tolk itself
				foreach (string dll in Directory.GetFiles(tempDir, "*.dll")) {
					if (Path.GetFileName(dll).Equals("Tolk.dll", StringComparison.OrdinalIgnoreCase))
						continue;
					LoadLibrary(dll);
				}
				if (LoadLibrary(Path.Combine(tempDir, "Tolk.dll")) == IntPtr.Zero)
					Log.Warn("Failed to pre-load Tolk.dll from temp dir");
				return;
			}

			// Pre-load the platform-specific Prism native library so that
			// PrismBackend's DllImport("prism") resolves correctly.
			string platform;
			string libName;
			switch (Application.platform) {
				case RuntimePlatform.WindowsPlayer:
					platform = "win-x64";
					libName = "prism.dll";
					break;
				case RuntimePlatform.LinuxPlayer:
					platform = "linux-x64";
					libName = "libprism.so";
					break;
				case RuntimePlatform.OSXPlayer:
					platform = "osx";
					libName = "libprism.dylib";
					break;
				default:
					Log.Error($"Unsupported platform: {Application.platform}");
					return;
			}
			PrismLoaded = LoadNative(Path.Combine(ModDir, "native", platform, libName));
			if (!PrismLoaded)
				Log.Warn($"Failed to pre-load Prism from native/{platform}/{libName}");

			// Loadstar sits beside Prism and loads it at run time, so Prism goes
			// first. There is no Loadstar build for Linux.
			string loadstarName = Application.platform == RuntimePlatform.WindowsPlayer ? "loadstar.dll"
				: Application.platform == RuntimePlatform.OSXPlayer ? "libloadstar.dylib" : null;
			if (loadstarName != null) {
				LoadstarLoaded = LoadNative(Path.Combine(ModDir, "native", platform, loadstarName));
				// Not an error here: the module falls back to Prism, and reports
				// an error itself when it ends up with no speech at all.
				if (!LoadstarLoaded)
					Log.Warn($"Failed to pre-load Loadstar from native/{platform}/{loadstarName}");
			}
		}

		private static bool LoadNative(string path) {
			if (!File.Exists(path)) return false;
			return Application.platform == RuntimePlatform.WindowsPlayer
				? LoadLibrary(path) != IntPtr.Zero
				: DlOpen(path, RTLD_NOW) != IntPtr.Zero;
		}

		/// <summary>The per-frame driver: the dev server's main-thread jobs, then
		/// the module's frame. The very negative execution order runs it before
		/// every game script in the frame, so a key the dev server injects is
		/// visible to the whole frame that follows.</summary>
		[DefaultExecutionOrder(-10000)]
		private sealed class Ticker: MonoBehaviour {
			private void Update() {
#if DEBUG
				// Apart from the module's tick, so the driver stays usable when no module is loaded.
				try {
					Dev.DevServer.Instance.Pump();
				} catch (Exception e) {
					WarnOnce("[dev pump] ", e);
				}
#endif
				// Apart from the module's tick: this must work when the module has failed.
				try {
					CrashDialog.CrashDialogReader.Tick();
				} catch (Exception e) {
					WarnOnce("[crash dialog] ", e);
				}
				ModuleLoader.Tick();
			}

			// The last failure of each step, so one that throws every frame is logged
			// once, not sixty times a second.
			private readonly Dictionary<string, string> _lastFailure = new Dictionary<string, string>();

			private void WarnOnce(string step, Exception e) {
				string message = e.GetType().Name + ": " + e.Message;
				if (_lastFailure.TryGetValue(step, out string last) && last == message) return;
				_lastFailure[step] = message;
				Log.Warn(step + e);
			}
		}
	}
}
