using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.CrashDialog {
	/// <summary>
	/// Speech the host can make by itself, for the crash dialog only. It must
	/// work when the module has failed, so it uses no module type: it calls the
	/// native libraries the host preloaded, directly. Loadstar where it loaded
	/// (it speaks through the running screen reader, else the system voice),
	/// else plain Prism, and Tolk on Windows where the Tolk override is in
	/// place. It opens a speech context of its own on first use and keeps it:
	/// the session is ending.
	///
	/// Everything spoken is default voice and default rate: the player's speech
	/// settings live in the module.
	/// </summary>
	internal static class HostSpeech {
		// ---- Loadstar (the same entry points the module's binding declares) ----
		[StructLayout(LayoutKind.Sequential)]
		private struct LoadstarConfig {
			public IntPtr PrismPath;
			public uint LoadPrism;
			public uint UtteranceHistory;
		}

		// LsSpeechProfile, 24 bytes. Voice 0 is the automatic voice.
		[StructLayout(LayoutKind.Sequential)]
		private struct LoadstarProfile {
			public ulong Voice;
			public float Rate;
			public float Pitch;
			public float Volume;
			public uint Flags;
		}

		private const uint LoadstarInterrupt = 1;
		private const uint LoadstarBrailleToo = 8;
		private const UnmanagedType Utf8 = (UnmanagedType)48; // LPUTF8Str: not in the reference assembly, marshalled by Mono

		[DllImport("loadstar", CallingConvention = CallingConvention.Cdecl)]
		private static extern int lv_create(in LoadstarConfig cfg, out IntPtr ctx);
		[DllImport("loadstar", CallingConvention = CallingConvention.Cdecl)]
		private static extern int lv_tree_generation(IntPtr ctx, out ulong generation);
		[DllImport("loadstar", CallingConvention = CallingConvention.Cdecl)]
		private static extern int lv_speak(IntPtr ctx, uint queue, in LoadstarProfile profile, [MarshalAs(Utf8)] string text, uint flags, out ulong utterance);

		// ---- Prism ----
		[StructLayout(LayoutKind.Sequential)]
		private struct PrismConfig {
			public byte version;
			public IntPtr registry;
			public IntPtr availability_callback;
			public IntPtr availability_userdata;
			public uint availability_poll_interval_ms;
			public uint availability_debounce_samples;
			public uint availability_backoff_max_ms;
			[MarshalAs(UnmanagedType.I1)] public bool availability_auto_power_manage;
		}

		private const byte PrismConfigVersion = 3;
		private const int PrismOk = 0;
		private const int PrismAlreadyInitialized = 15;

		[DllImport("prism", CallingConvention = CallingConvention.Cdecl)]
		private static extern IntPtr prism_init(ref PrismConfig cfg);
		[DllImport("prism", CallingConvention = CallingConvention.Cdecl)]
		private static extern IntPtr prism_registry_acquire_best(IntPtr ctx);
		[DllImport("prism", CallingConvention = CallingConvention.Cdecl)]
		private static extern int prism_backend_initialize(IntPtr backend);
		[DllImport("prism", CallingConvention = CallingConvention.Cdecl)]
		private static extern int prism_backend_speak(IntPtr backend, byte[] text, [MarshalAs(UnmanagedType.I1)] bool interrupt);

		// ---- Tolk ----
		[DllImport("Tolk.dll", CallingConvention = CallingConvention.Cdecl)]
		private static extern void Tolk_Load();
		[DllImport("Tolk.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
		[return: MarshalAs(UnmanagedType.I1)]
		private static extern bool Tolk_Output(string text, [MarshalAs(UnmanagedType.I1)] bool interrupt);

		private enum Way { Unopened, Loadstar, Prism, Tolk, None }

		private static Way _way = Way.Unopened;

		/// <summary>Which library the host speaks through, for the dev server's health line.</summary>
		public static string Describe() => _way.ToString().ToLowerInvariant();
		private static IntPtr _loadstar;
		private static IntPtr _prismBackend;
		private static float _openedAt;
		private static string _waiting;
		private static bool _waitingInterrupts;

		/// <summary>Speak a line. Loadstar publishes its voices a moment after it
		/// opens; until then the line waits, and <see cref="Tick"/> sends it.</summary>
		public static void Speak(string text, bool interrupt) {
			if (string.IsNullOrEmpty(text)) return;
			try {
				if (_way == Way.Unopened) Open();
#if DEBUG
				// The tester's game is muted, but the line is recorded and the speech
				// library has been opened, so both can be checked without a sound.
				Dev.DevServer.Instance.TapSpeech(text);
				if (Dev.DevServer.Instance.Enabled && Dev.DevServer.Instance.DriverQuiet) return;
#endif
				if (_way == Way.Loadstar && !LoadstarReady()) {
					// A later line replaces a waiting one when it interrupts, and follows it otherwise.
					_waitingInterrupts = interrupt || _waiting == null || _waitingInterrupts;
					_waiting = interrupt || _waiting == null ? text : _waiting + ". " + text;
					return;
				}
				Send(text, interrupt);
			} catch (Exception e) {
				// The crash dialog is already up: there is nothing further to fall back to.
				Log.Warn("Crash dialog: the host could not speak: " + e);
				_way = Way.None;
			}
		}

		/// <summary>Every frame while the crash dialog is up: send the line that waited for Loadstar.</summary>
		public static void Tick() {
			if (_waiting == null || _way != Way.Loadstar) return;
			try {
				if (!LoadstarReady()) return;
				string text = _waiting;
				_waiting = null;
				Send(text, _waitingInterrupts);
			} catch (Exception e) {
				Log.Warn("Crash dialog: the host could not speak: " + e);
				_way = Way.None;
				_waiting = null;
			}
		}

		private static void Open() {
			_way = Way.None;
			if (Mod.UseTolk) {
				Tolk_Load(); // harmless when the module loaded it already
				_way = Way.Tolk;
				return;
			}
			if (Mod.LoadstarLoaded) {
				IntPtr path = IntPtr.Zero;
				try {
					string prism = PrismPath();
					if (prism != null) {
						var bytes = Encoding.UTF8.GetBytes(prism + "\0");
						path = Marshal.AllocHGlobal(bytes.Length);
						Marshal.Copy(bytes, 0, path, bytes.Length);
					}
					var cfg = new LoadstarConfig { PrismPath = path, LoadPrism = 1, UtteranceHistory = 0 };
					int status = lv_create(cfg, out _loadstar);
					if (status == 0) {
						_openedAt = Time.realtimeSinceStartup;
						_way = Way.Loadstar;
						return;
					}
					Log.Warn("Crash dialog: Loadstar did not open (status " + status + "); trying Prism");
				} finally {
					if (path != IntPtr.Zero) Marshal.FreeHGlobal(path);
				}
			}
			if (Mod.PrismLoaded) {
				var config = new PrismConfig { version = PrismConfigVersion };
				IntPtr context = prism_init(ref config);
				if (context == IntPtr.Zero) throw new InvalidOperationException("prism_init returned no context");
				_prismBackend = prism_registry_acquire_best(context);
				if (_prismBackend == IntPtr.Zero) throw new InvalidOperationException("Prism has no backend");
				int status = prism_backend_initialize(_prismBackend);
				if (status != PrismOk && status != PrismAlreadyInitialized)
					throw new InvalidOperationException("Prism's backend did not initialize (error " + status + ")");
				_way = Way.Prism;
				return;
			}
			Log.Warn("Crash dialog: no speech library is loaded in the host; the dialog cannot be read");
		}

		// Loadstar finds its voices on a thread of its own; a line sent before the
		// first result has nothing to speak through. Two seconds is the longest it
		// is given.
		private static bool LoadstarReady() {
			if (Time.realtimeSinceStartup - _openedAt > 2f) return true;
			return lv_tree_generation(_loadstar, out ulong generation) == 0 && generation != 0;
		}

		private static void Send(string text, bool interrupt) {
			switch (_way) {
				case Way.Loadstar: {
					var profile = new LoadstarProfile { Voice = 0, Rate = 0.5f, Pitch = 0.5f, Volume = 1f };
					int status = lv_speak(_loadstar, 0, profile, text, LoadstarBrailleToo | (interrupt ? LoadstarInterrupt : 0), out _);
					if (status != 0) Log.Warn("Crash dialog: Loadstar refused a line (status " + status + ")");
					break;
				}
				case Way.Prism: {
					int status = prism_backend_speak(_prismBackend, Encoding.UTF8.GetBytes(text + "\0"), interrupt);
					if (status != PrismOk) Log.Warn("Crash dialog: Prism refused a line (error " + status + ")");
					break;
				}
				case Way.Tolk:
					if (!Tolk_Output(text, interrupt)) Log.Warn("Crash dialog: Tolk refused a line");
					break;
			}
		}

		private static string PrismPath() {
			string file;
			string platform;
			switch (Application.platform) {
				case RuntimePlatform.WindowsPlayer: platform = "win-x64"; file = "prism.dll"; break;
				case RuntimePlatform.OSXPlayer: platform = "osx"; file = "libprism.dylib"; break;
				default: return null;
			}
			string path = Path.Combine(Mod.ModDir, "native", platform, file);
			return File.Exists(path) ? path : null;
		}
	}
}
