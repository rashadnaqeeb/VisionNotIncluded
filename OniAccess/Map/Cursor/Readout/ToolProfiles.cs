using System;
using System.Collections.Generic;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>How a tool's sections combine with the overlay's.</summary>
	public enum ToolProfileMode {
		/// <summary>The tool's sections are the whole readout.</summary>
		Replace,
		/// <summary>The tool's sections come first, then the overlay's.</summary>
		Prepend,
		/// <summary>The overlay's sections come first, then the tool's: for what
		/// should be heard last, so the player can cut it off (a building's extent).</summary>
		Append,
	}

	/// <summary>What a tool adds to the tile readout while it is the active tool.</summary>
	public sealed class ToolProfile {
		public ToolProfileMode Mode { get; }
		public IReadOnlyList<ICellSection> Sections { get; }

		public ToolProfile(ToolProfileMode mode, IReadOnlyList<ICellSection> sections) {
			Mode = mode;
			Sections = sections;
		}
	}

	/// <summary>
	/// The tool profiles, by the game's tool class. The tools and building
	/// areas register theirs from their own registration files:
	///
	/// <code>
	/// ToolProfiles.Register&lt;DigTool&gt;(new ToolProfile(ToolProfileMode.Prepend, new ICellSection[] { selection, dig }));
	/// ToolProfiles.Register&lt;BuildTool&gt;(tool => tool.def.isKAnimTile ? tiles : buildings);
	/// </code>
	///
	/// Nothing is switched on or off: on every readout the composer asks the
	/// game which tool is active (<c>PlayerController.ActiveTool</c>) and takes
	/// the profile registered for its class, or for the nearest base class that
	/// has one. A tool with no profile leaves the overlay's readout as it is.
	/// </summary>
	public static class ToolProfiles {
		private static readonly Dictionary<Type, Func<InterfaceTool, ToolProfile>> _profiles = new Dictionary<Type, Func<InterfaceTool, ToolProfile>>();

		/// <summary>One profile for a tool class.</summary>
		public static void Register<T>(ToolProfile profile) where T : InterfaceTool => _profiles[typeof(T)] = _ => profile;

		/// <summary>A profile chosen from the live tool each time it is asked for
		/// (the build tool's depends on the building in hand). Null leaves the
		/// overlay's readout as it is.</summary>
		public static void Register<T>(Func<T, ToolProfile> choose) where T : InterfaceTool => _profiles[typeof(T)] = tool => choose((T)tool);

		/// <summary>The profile of the tool that is active now, or null.</summary>
		public static ToolProfile Active() {
			if (_profiles.Count == 0 || PlayerController.Instance == null) return null;
			var tool = PlayerController.Instance.ActiveTool;
			if (tool == null) return null;
			for (var type = tool.GetType(); type != null && type != typeof(InterfaceTool); type = type.BaseType)
				if (_profiles.TryGetValue(type, out var choose)) return choose(tool);
			return null;
		}

		internal static void Reset() => _profiles.Clear();
	}

	/// <summary>
	/// The rectangle a tool is in the middle of: its first corner is set and the
	/// cursor is the other. The areas whose modes take rectangles (tools,
	/// sandbox, placement) each register a function that answers the pending
	/// first corner, or <c>Grid.InvalidCell</c> when none is pending. With the
	/// "Rectangle size while selecting" setting on, the tile readout carries the
	/// rectangle's size.
	/// </summary>
	public static class PendingRectangle {
		private static readonly List<Func<int>> _sources = new List<Func<int>>();

		public static void Register(Func<int> firstCorner) => _sources.Add(firstCorner);

		/// <summary>The pending first corner, or <c>Grid.InvalidCell</c>.</summary>
		public static int FirstCorner() {
			for (int i = 0; i < _sources.Count; i++) {
				int cell = _sources[i]();
				if (cell != Grid.InvalidCell) return cell;
			}
			return Grid.InvalidCell;
		}

		internal static void Reset() => _sources.Clear();
	}
}
