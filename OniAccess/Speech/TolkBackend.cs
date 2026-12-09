using System;
using System.Runtime.InteropServices;
using OniAccess.Util;

namespace OniAccess.Speech {
	public class TolkBackend: ISpeechBackend {
		[DllImport("Tolk.dll", CallingConvention = CallingConvention.Cdecl)]
		private static extern void Tolk_Load();

		[DllImport("Tolk.dll", CallingConvention = CallingConvention.Cdecl)]
		private static extern void Tolk_Unload();

		[DllImport("Tolk.dll", CallingConvention = CallingConvention.Cdecl)]
		private static extern bool Tolk_HasSpeech();

		[DllImport("Tolk.dll", CallingConvention = CallingConvention.Cdecl)]
		private static extern void Tolk_TrySAPI(bool trySAPI);

		[DllImport("Tolk.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
		private static extern IntPtr Tolk_DetectScreenReader();

		[DllImport("Tolk.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
		private static extern bool Tolk_Output(string text, bool interrupt);

		[DllImport("Tolk.dll", CallingConvention = CallingConvention.Cdecl)]
		private static extern bool Tolk_Silence();

		private bool _available = false;

		public bool IsAvailable => _available;

		/// <summary>Tolk's name for what it speaks through. Null when unavailable.</summary>
		public string Name { get; private set; }

		public bool Initialize(out string reason) {
			reason = null;
			if (_available) return true;

			try {
				Tolk_Load();
				Tolk_TrySAPI(true);
				if (!Tolk_HasSpeech()) {
					reason = "Tolk found no speech output";
					Tolk_Unload();
					return false;
				}
				IntPtr namePtr = Tolk_DetectScreenReader();
				Name = namePtr != IntPtr.Zero ? Marshal.PtrToStringUni(namePtr) : "unknown";
				_available = true;
				Log.Info($"Tolk backend initialized with: {Name}");
				return true;
			} catch (DllNotFoundException ex) {
				reason = "Tolk.dll was not found: " + ex.Message;
			} catch (Exception ex) {
				reason = "Tolk failed to start: " + ex;
			}
			return false;
		}

		public void Shutdown() {
			if (!_available) return;
			_available = false;
			Name = null;
			try {
				Tolk_Unload();
				Log.Info("Tolk backend shutdown");
			} catch (Exception ex) {
				Log.Warn($"Tolk shutdown error: {ex}");
			}
		}

		public string Say(string text, bool interrupt) {
			if (!_available) return "Tolk is not open";
			try {
				return Tolk_Output(text, interrupt) ? null : "Tolk_Output returned false";
			} catch (Exception ex) {
				return "Tolk: " + ex;
			}
		}

		public void Update() { }

		public void Stop() {
			if (!_available) return;

			try {
				Tolk_Silence();
			} catch (Exception ex) {
				Log.Warn($"Tolk stop error: {ex}");
			}
		}
	}
}
