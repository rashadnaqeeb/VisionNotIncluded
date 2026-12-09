using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OniAccess.Util;

namespace OniAccess.Tests {
	/// <summary>Collects what the code under test logs as warnings and errors, and puts the log
	/// back as it was when disposed.</summary>
	public sealed class SettingsLogCapture: IDisposable {
		public readonly List<string> Warnings = new List<string>();
		public readonly List<string> Errors = new List<string>();
		private readonly Action<string> _warn = Log.WarnFn;
		private readonly Action<string> _error = Log.ErrorFn;

		public SettingsLogCapture() {
			Log.WarnFn = Warnings.Add;
			Log.ErrorFn = Errors.Add;
		}

		public void Dispose() {
			Log.WarnFn = _warn;
			Log.ErrorFn = _error;
		}
	}

	/// <summary>A folder of its own for one test, standing in for the mod's data folder.</summary>
	public sealed class SettingsTestFolder: IDisposable {
		public readonly string Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "oni-settings-" + Guid.NewGuid().ToString("N"));

		public SettingsTestFolder() {
			Directory.CreateDirectory(Path);
		}

		public string File(string name) => System.IO.Path.Combine(Path, name);
		public string Text(string name) => System.IO.File.ReadAllText(File(name));
		public void Write(string name, string text) => System.IO.File.WriteAllText(File(name), text);

		/// <summary>A JSON file as it is on disk: text that looks like a date stays text.</summary>
		public JObject Json(string name) {
			using (var reader = new JsonTextReader(new StringReader(Text(name))) { DateParseHandling = DateParseHandling.None })
				return JObject.Load(reader);
		}

		public void Dispose() {
			if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
		}
	}
}
