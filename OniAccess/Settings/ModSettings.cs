using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OniAccess.Util;

namespace OniAccess.Settings {
	/// <summary>What <see cref="ModSettings.Load"/> found. <see cref="ModSettings.LoadMessage"/> gives
	/// the line to speak for the two cases the player has to hear about.</summary>
	public enum LoadOutcome {
		/// <summary>There is no settings file: a first run, everything at its default.</summary>
		NoFile,
		/// <summary>The file was read and its values applied.</summary>
		Loaded,
		/// <summary>The file could not be read or is not valid JSON. It was copied to
		/// <see cref="ModSettings.BadFileName"/> and everything is at its default.</summary>
		Unreadable,
		/// <summary>The file is of another <see cref="ModSettings.SchemaVersion"/>. It was copied to
		/// <see cref="ModSettings.OldFileName"/> and everything is at its default.</summary>
		OtherVersion,
	}

	/// <summary>
	/// The mod's settings tree + JSON persistence. Build the <see cref="Root"/> tree, then
	/// <see cref="Initialize"/> with the mod's data folder: it loads <c>settings.json</c> (a flat
	/// <c>{ fullPath: value }</c> map), applies saved values over the in-code defaults, and saves back
	/// the normalized file. Every <c>Set</c> auto-saves (<see cref="MarkDirty"/>).
	///
	/// Only settings that differ from their default are written (<see cref="Setting.IsDefault"/>), so
	/// a default changed in a later version reaches every player who never changed that setting. A
	/// file that still lists defaults loads normally and is trimmed by the next save. Saved keys with
	/// no setting (another build's, or an area not registered yet) are kept across saves, and held
	/// for <see cref="ReapplyUnknown"/> (subtrees built after load). A value that fails to load is
	/// logged and skipped; the rest still load.
	///
	/// A file that is not valid JSON is copied to <c>settings.bad.json</c>, everything starts from
	/// defaults, and Initialize leaves the original in place (the first real change overwrites it).
	/// Writes go to a temporary file that then replaces the original, so a crash mid-write never
	/// leaves a truncated file. Stored in the mod's data folder, which a mod update does not touch.
	///
	/// No migrations: a file from another <see cref="SchemaVersion"/> is set aside as
	/// <c>settings.old.json</c> and everything starts from defaults. Bump the version only when old
	/// values would break; a new or renamed key needs no bump.
	/// </summary>
	public static class ModSettings {
		public const string FileName = "settings.json";
		public const string BadFileName = "settings.bad.json";
		public const string OldFileName = "settings.old.json";

		public static RootCategorySetting Root { get; } = new RootCategorySetting();

		// A serializer of this layer's own: JsonConvert's default settings are process-wide, and
		// another mod may have changed them.
		internal static readonly JsonSerializer Serializer = JsonSerializer.Create();

		private static bool _dirty;
		private static string _path;
		// True when a file that had to be set aside could not be copied: nothing is written then, so
		// the only copy of the player's file is not lost.
		private static bool _keepOriginal;
		private static readonly Dictionary<string, Setting> _byPath = new Dictionary<string, Setting>();
		private static readonly Dictionary<string, JToken> _unknownKeys = new Dictionary<string, JToken>();

		/// <summary>The settings file format. A saved file with any other version is discarded.</summary>
		public const int SchemaVersion = 1;
		private const string VersionKey = "settings_version";

		/// <summary>
		/// Read the file in <paramref name="settingsDir"/> over the registered tree. Call after every
		/// area has registered its settings. <paramref name="imported"/> is what
		/// <see cref="LegacyImport.Read"/> returned for the same folder (null when there was nothing to
		/// import): on a first run its custom scanner categories are stored under
		/// <see cref="LegacyImport.CustomCategoriesKey"/>. The outcome says whether the player has to
		/// be told something (<see cref="LoadMessage"/>).
		/// </summary>
		public static LoadOutcome Initialize(string settingsDir, LegacyImport.Result imported) {
			try { Directory.CreateDirectory(settingsDir); }
			catch (Exception e) { Log.Error("Settings: could not create the folder " + settingsDir + ": " + e.Message); }
			_path = Path.Combine(settingsDir, FileName);
			Reindex();
			var outcome = Load();
			if (outcome == LoadOutcome.NoFile && imported != null && imported.CustomScannerCategories.Count > 0)
				Apply(LegacyImport.CustomCategoriesKey, imported.CustomScannerCategories);
			// Normalize the file (changed values and preserved unknown keys), unless it could not be
			// read: then the original stays as it is, beside its settings.bad.json copy.
			if (outcome != LoadOutcome.Unreadable) Save();
			Log.Info("Settings: " + outcome + " at " + _path);
			return outcome;
		}

		/// <summary>The line that tells the player what happened to their settings file, or null when
		/// there is nothing to tell.</summary>
		public static string LoadMessage(LoadOutcome outcome) {
			switch (outcome) {
				case LoadOutcome.Unreadable:
					return string.Format(STRINGS.ONIACCESS.SETTINGS.FILE_UNREADABLE, BadFileName);
				case LoadOutcome.OtherVersion:
					return string.Format(STRINGS.ONIACCESS.SETTINGS.FILE_OTHER_VERSION, OldFileName);
				default:
					return null;
			}
		}

		/// <summary>Save pending changes, then forget the whole tree and the file path. Called from
		/// module Dispose, so the next Load builds the tree fresh instead of adding to it.</summary>
		public static void Reset() {
			SaveIfDirty();
			foreach (var child in new List<Setting>(Root.Children)) Root.Remove(child);
			_byPath.Clear();
			_unknownKeys.Clear();
			_path = null;
			_keepOriginal = false;
			_dirty = false;
			_batchDepth = 0;
		}

		public static void MarkDirty() { _dirty = true; SaveIfDirty(); }
		public static void SaveIfDirty() { if (_dirty) Save(); }

		public static T GetSetting<T>(string path) where T : Setting
			=> (_byPath.TryGetValue(path, out var s) ? s : null) as T;

		/// <summary>Resolve a CATEGORY by dotted path, walking segment-wise from Root: the flat index
		/// holds leaves only, and category paths never contain dotted keys (unlike action-key leaves).</summary>
		public static CategorySetting GetCategory(string path) {
			CategorySetting cat = Root;
			foreach (var seg in path.Split('.')) {
				cat = cat.Get<CategorySetting>(seg);
				if (cat == null) return null;
			}
			return cat;
		}

		/// <summary>Rebuild the flat index of settings by FullPath. Call after the tree is built or changes.</summary>
		public static void Reindex() {
			_byPath.Clear();
			Walk(Root);
		}

		private static void Walk(CategorySetting cat) {
			foreach (var c in cat.Children) {
				if (c is CategorySetting cc) Walk(cc);
				else _byPath[c.FullPath] = c; // flat: dotted keys (e.g. action keys) are stored verbatim
			}
		}

		/// <summary>Apply the saved file over the defaults. On <see cref="LoadOutcome.Unreadable"/>
		/// nothing is applied, and the caller should not overwrite the file with a normalizing
		/// save.</summary>
		public static LoadOutcome Load() {
			_unknownKeys.Clear();
			if (_path == null || !File.Exists(_path)) return LoadOutcome.NoFile;
			JObject doc;
			try {
				doc = Parse(File.ReadAllText(_path));
			} catch (Exception e) {
				// A warning: the session goes on with defaults, the file is kept, and the caller is
				// told so the player hears it.
				Log.Warn("Settings: could not read " + _path + " (using defaults; a copy is kept as " + BadFileName + "): " + e.Message);
				SetAside(BadFileName);
				return LoadOutcome.Unreadable;
			}
			if (doc == null) return LoadOutcome.Loaded; // an empty file

			var v = doc[VersionKey];
			int version = v != null && v.Type == JTokenType.Integer ? (int)v : 0;
			if (version != SchemaVersion) {
				Log.Warn("Settings: the file is version " + version + ", not " + SchemaVersion
					+ ": starting from defaults (the old file is kept as " + OldFileName + ")");
				SetAside(OldFileName);
				return LoadOutcome.OtherVersion;
			}
			foreach (var property in doc.Properties()) {
				if (property.Name == VersionKey) continue;
				Apply(property.Name, property.Value);
			}
			return LoadOutcome.Loaded;
		}

		// The file's text as one JSON object; null for an empty file. Strings that look like dates
		// stay strings, so a value comes back exactly as it was written.
		private static JObject Parse(string text) {
			if (text.Trim().Length == 0) return null;
			using (var reader = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None }) {
				var doc = JObject.Load(reader);
				while (reader.Read()) { } // throws on anything but comments after the object
				return doc;
			}
		}

		// One saved value: onto its setting when there is one, else kept for a later save.
		private static void Apply(string path, JToken value) {
			if (_byPath.TryGetValue(path, out var s)) LoadOne(path, s, value);
			else _unknownKeys[path] = value;
		}

		// One saved value onto its setting. A value that throws is skipped (the setting keeps its
		// default) so it cannot cost the values after it. An error: the player's choice is gone.
		private static void LoadOne(string path, Setting setting, JToken value) {
			try { setting.LoadValue(value); }
			catch (Exception e) { Log.Error("Settings: could not load " + path + " (keeping the default): " + e.Message); }
		}

		// Copy the settings file beside itself under another name. When that fails nothing is saved
		// for the rest of the session, so the file is still there to be recovered.
		private static void SetAside(string name) {
			try { File.Copy(_path, Path.Combine(Path.GetDirectoryName(_path), name), overwrite: true); }
			catch (Exception e) {
				_keepOriginal = true;
				Log.Error("Settings: could not copy the file to " + name + " (nothing will be saved this session): " + e.Message);
			}
		}

		/// <summary>Apply previously-unknown saved keys to settings that now exist (subtrees created
		/// after the initial Load). Call after creating the new settings + Reindex.</summary>
		public static void ReapplyUnknown() {
			if (_unknownKeys.Count == 0) return;
			var applied = new List<string>();
			foreach (var kv in _unknownKeys)
				if (_byPath.TryGetValue(kv.Key, out var s)) { LoadOne(kv.Key, s, kv.Value); applied.Add(kv.Key); }
			foreach (var k in applied) _unknownKeys.Remove(k);
		}

		private static int _batchDepth;

		/// <summary>Suppress the per-change file writes while mutating MANY settings (the Reset
		/// buttons touch hundreds, and a save each is a visible stall); one save when the batch ends.
		/// Direct Save() calls inside the batch defer too.</summary>
		public static void Batch(System.Action action) {
			_batchDepth++;
			try { action(); }
			finally { _batchDepth--; if (_batchDepth == 0) SaveIfDirty(); }
		}

		public static void Save() {
			if (_batchDepth > 0) { _dirty = true; return; } // deferred to the batch end
			_dirty = false;
			if (_path == null || _keepOriginal) return;
			try {
				var doc = new JObject { [VersionKey] = SchemaVersion };
				foreach (var kv in _byPath) {
					if (kv.Value.IsDefault) continue; // defaults are not persisted
					var boxed = kv.Value.BoxedValue;
					doc[kv.Key] = boxed == null ? JValue.CreateNull() // null = an inheriting override
						: boxed is JToken token ? token.DeepClone()
						: JToken.FromObject(boxed, Serializer);
				}
				foreach (var kv in _unknownKeys)
					if (doc.Property(kv.Key) == null) doc[kv.Key] = kv.Value.DeepClone();
				WriteAtomic(_path, doc.ToString(Formatting.Indented));
			} catch (Exception e) {
				Log.Error("Settings: could not save " + _path + ": " + e.Message);
			}
		}

		// Write the whole file to a temporary sibling, then swap it in, so a crash or a full disk
		// mid-write leaves the previous file whole.
		private static void WriteAtomic(string path, string text) {
			var tmp = path + ".tmp";
			File.WriteAllText(tmp, text);
			if (!File.Exists(path)) {
				File.Move(tmp, path);
				return;
			}
			try {
				File.Replace(tmp, path, null);
			} catch (Exception e) when (e is PlatformNotSupportedException || e is IOException) {
				// Some runtimes and file systems cannot replace in place: overwrite, then clean up.
				Log.Warn("Settings: could not replace " + path + " in place, overwriting it: " + e.Message);
				File.Copy(tmp, path, overwrite: true);
				File.Delete(tmp);
			}
		}
	}
}
