using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OniAccess.Util;
using YamlDotNet.Serialization;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// The colony's fast travel points, in <c>oniaccess-bookmarks.yml</c> in the
	/// colony folder beside the saves, never inside a save, so a save given to
	/// someone without the mod loads as it is. A save in the colony's autosave
	/// folder uses the colony folder, so manual saves and autosaves share one
	/// file. The file is the mod's own data: it is read when the colony folder
	/// changes and written on every change.
	/// </summary>
	internal static class FastTravelStorage {
		private const string FileName = "oniaccess-bookmarks.yml";

		/// <summary>The file's top level. Public, as the YAML serializer needs.</summary>
		public sealed class Data {
			public List<FastTravelPoint> Points { get; set; } = new List<FastTravelPoint>();
		}

		private static Data _data = new Data();
		private static string _loadedDir;
		// The game a colony not saved yet was playing, whose points are in memory only.
		private static Game _unsavedGame;

		/// <summary>The points of one world, by name.</summary>
		internal static List<FastTravelPoint> ForWorld(int worldId) {
			EnsureLoaded();
			return _data.Points
				.Where(p => p.WorldId == worldId)
				.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
				.ToList();
		}

		internal static FastTravelPoint Add(string name, int worldId, int cell) {
			EnsureLoaded();
			var point = new FastTravelPoint {
				Id = Guid.NewGuid().ToString("N"),
				Name = name,
				WorldId = worldId,
				Cell = cell,
			};
			_data.Points.Add(point);
			Save();
			return point;
		}

		internal static void Rename(string id, string newName) {
			EnsureLoaded();
			var point = _data.Points.FirstOrDefault(p => p.Id == id);
			if (point == null) return;
			point.Name = newName;
			Save();
		}

		internal static void Relocate(string id, int newCell) {
			EnsureLoaded();
			var point = _data.Points.FirstOrDefault(p => p.Id == id);
			if (point == null) return;
			point.Cell = newCell;
			Save();
		}

		internal static void Remove(string id) {
			EnsureLoaded();
			_data.Points.RemoveAll(p => p.Id == id);
			Save();
		}

		// The colony folder of the active save, or null for a colony not saved yet.
		private static string ColonyDir() {
			string activePath = SaveLoader.GetActiveSaveFilePath();
			if (string.IsNullOrEmpty(activePath)) return null;
			string dir = Path.GetDirectoryName(activePath);
			if (string.IsNullOrEmpty(dir)) return null;
			if (string.Equals(Path.GetFileName(dir), SaveLoader.AUTOSAVE_FOLDER, StringComparison.OrdinalIgnoreCase))
				dir = Path.GetDirectoryName(dir);
			return dir;
		}

		private static void EnsureLoaded() {
			string dir = ColonyDir();
			if (dir == null && _loadedDir == null && !ReferenceEquals(_unsavedGame, Game.Instance)) {
				// Another colony not saved yet.
				_data = new Data();
				_unsavedGame = Game.Instance;
				return;
			}
			if (string.Equals(dir, _loadedDir, StringComparison.OrdinalIgnoreCase)) return;
			// A colony saved for the first time keeps the points made before its
			// first save: they are written to its new folder.
			bool firstSave = _loadedDir == null && dir != null && _data.Points.Count > 0
				&& ReferenceEquals(_unsavedGame, Game.Instance) && !File.Exists(Path.Combine(dir, FileName));
			_loadedDir = dir;
			_unsavedGame = dir == null ? Game.Instance : null;
			if (firstSave) {
				Save();
				return;
			}
			_data = new Data();
			if (dir == null) return;
			string path = Path.Combine(dir, FileName);
			if (!File.Exists(path)) return;
			try {
				_data = Parse(File.ReadAllText(path));
			} catch (Exception ex) {
				// The player has lost the colony's fast travel points.
				Log.Error("FastTravelStorage: could not read " + path + ": " + ex);
				_data = new Data();
			}
		}

		// A colony with no save yet keeps its points in memory until its first save.
		private static void Save() {
			if (_loadedDir == null) return;
			string path = Path.Combine(_loadedDir, FileName);
			try {
				Directory.CreateDirectory(_loadedDir);
				File.WriteAllText(path, Write(_data));
			} catch (Exception ex) {
				// The change is lost with the next load.
				Log.Error("FastTravelStorage: could not write " + path + ": " + ex);
			}
		}

		/// <summary>The file's text: unknown properties are passed over, so a
		/// file written by a later version still reads.</summary>
		internal static Data Parse(string yaml) {
			var data = new DeserializerBuilder().IgnoreUnmatchedProperties().Build().Deserialize<Data>(yaml) ?? new Data();
			if (data.Points == null) data.Points = new List<FastTravelPoint>();
			return data;
		}

		/// <summary>The file's text, every property written even at its default.</summary>
		internal static string Write(Data data) => new SerializerBuilder().EmitDefaults().Build().Serialize(data);

		internal static void Reset() {
			_data = new Data();
			_loadedDir = null;
			_unsavedGame = null;
		}
	}
}
