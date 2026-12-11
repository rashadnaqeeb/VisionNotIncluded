using System.Text;
using OniAccess.Util;

namespace OniAccess.Speech {
	/// <summary>What the direct Prism backend is wanted for.</summary>
	internal enum PrismUse {
		None,
		/// <summary>The route to a screen reader on the Mac.</summary>
		Reader,
		/// <summary>The whole fallback, when Loadstar is not in use.</summary>
		Fallback,
	}

	/// <summary>
	/// The direct Prism backend while it is wanted, and what became of opening
	/// it. Open only then, so a second Prism context beside Loadstar's exists
	/// only while a reader Loadstar does not reach is running.
	/// </summary>
	internal sealed class DirectPrism {
		/// <summary>The open backend, or null.</summary>
		public PrismBackend Backend { get; private set; }

		/// <summary>Whether what is open is a screen reader, not a system voice.</summary>
		public bool IsReader { get; private set; }

		/// <summary>Why it could not be opened, when it was wanted; or whatever else left nothing to speak through.</summary>
		public string Why { get; set; }

		private PrismUse _use;
		private ulong _id;
		private string _tried; // the last state it was opened for, so a failure is not retried every second
		private string _lastError;
		private int _lines;

		/// <summary>
		/// Open, keep or close it. <paramref name="id"/> is the Prism backend asked
		/// for, <paramref name="readers"/> the readers running, whose change is
		/// worth another try. True when it has just been opened, and its voice
		/// settings are still to be applied.
		/// </summary>
		public bool Want(PrismUse use, ulong id, string readers, bool reportFallback) {
			if (use == PrismUse.None) {
				_tried = null; // wanted again later, it is tried again
				Close();
				return false;
			}
			if (Backend != null && use == _use && id == _id) return false;

			Close();
			string state = use + " " + id.ToString("X") + " " + readers;
			if (state == _tried) return false;
			_tried = state;

			Backend = Open(use, id, out string why);
			Why = why;
			if (Backend != null) {
				_use = use;
				_id = id;
				IsReader = Backend.IsScreenReader;
				return true;
			}
			_lastError = why;
			// The player's screen reader is running and cannot be spoken through.
			if (use == PrismUse.Reader) Log.Error("Speech: the screen reader cannot be reached through Prism: " + why);
			else if (reportFallback) Log.Error("Speech: the direct Prism backend could not be opened: " + why);
			return false;
		}

		private static PrismBackend Open(PrismUse use, ulong id, out string why) {
			if (!Mod.PrismLoaded) {
				why = "the host could not load the Prism library";
				return null;
			}
			// On a Mac the Macaw screen reader's Prism plugin joins the registry, so
			// the best backend is Macaw while it runs and VoiceOver or AVSpeech otherwise.
			var prism = new PrismBackend(id, SpeechManager.IsMac ? PrismBackend.MacawPluginPath() : null);
			if (!prism.Initialize(out why)) return null;
			if (use != PrismUse.Reader || prism.IsScreenReader) return prism;
			why = "Prism's best backend is " + prism.Name + ", not a screen reader";
			prism.Shutdown();
			return null;
		}

		public void Close() {
			Backend?.Shutdown();
			Backend = null;
			IsReader = false;
			_lines = 0;
		}

		/// <summary>A line was handed to it, with what went wrong or null.</summary>
		public void Spoke(string error) {
			_lines++;
			if (error != null) _lastError = error;
		}

		public void Describe(StringBuilder into) {
			into.Append("\ndirect prism: ");
			if (Backend != null) into.Append("open as ").Append(_use == PrismUse.Reader ? "the route to a screen reader" : "the fallback")
				.Append(", its backend: ").Append(Backend.Name).Append(IsReader ? " (screen reader)" : " (system voice)")
				.Append(", lines handed to it: ").Append(_lines);
			else into.Append("closed").Append(Why == null ? "" : ", " + Why);
			into.Append("\ndirect prism's last error: ").Append(_lastError ?? "none");
		}
	}
}
