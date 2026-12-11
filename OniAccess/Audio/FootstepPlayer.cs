using UnityEngine;

namespace OniAccess.Audio {
	/// <summary>
	/// The footstep for a cell, with the game's own sounds (FMOD Studio events
	/// through KFMOD), played at the sound listener:
	///
	/// - A tile: "&lt;surface&gt;_footstep" by the tile's prefab.
	/// - A solid element: "Ore_bump_&lt;category&gt;", the category the game's
	///   own ore bump uses.
	/// - A liquid: "Liquid_footstep", with the liquid's depth.
	/// - Gas or vacuum: only a ladder sounds. Anything else is silent.
	///
	/// An event the game does not have falls back to "Ore_bump_rock". The
	/// "_land" events carry a shoe sound and are not used.
	/// </summary>
	internal static class FootstepPlayer {
		public static void Play(int cell) {
			if (!AudioSettings.Footsteps.On) return;

			if (Grid.Foundation[cell]) {
				PlayEvent(FoundationCategory(cell) + "_footstep", cell);
				return;
			}
			Element element = Grid.Element[cell];
			if (element.IsSolid) {
				PlayEvent("Ore_bump_" + OreBumpCategory(element), cell);
				return;
			}
			if (element.IsLiquid) {
				PlayEvent("Liquid_footstep", cell);
				return;
			}
			var go = Grid.Objects[cell, (int)ObjectLayer.Building];
			var building = go != null ? go.GetComponent<BuildingComplete>() : null;
			if (building != null && building.GetComponent<Ladder>() != null)
				PlayEvent(building.Def.PrefabID == "LadderFast" ? "Ladder_footstep_Plastic" : "Ladder_footstep", cell);
		}

		private static void PlayEvent(string name, int cell) {
			string sound = GlobalAssets.GetSound(name, true) ?? GlobalAssets.GetSound("Ore_bump_rock", true);
			if (sound == null) {
				// The game has neither event: the player loses footsteps.
				Util.Log.Error($"FootstepPlayer: no sound for '{name}' and no Ore_bump_rock");
				return;
			}
			Vector3 position = SoundListenerController.Instance != null
				? SoundListenerController.Instance.transform.GetPosition()
				: Vector3.zero;
			var instance = KFMOD.BeginOneShot(sound, position);
			if (!instance.isValid()) {
				// The player misses this footstep.
				Util.Log.Error($"FootstepPlayer: the game could not start '{sound}'");
				return;
			}
			float volume = AudioSettings.Footsteps.Volume;
			instance.setVolume(volume);
			float depth = SoundUtil.GetLiquidDepth(cell);
			if (depth > 0f) instance.setParameterByName("liquidDepth", depth);
			KFMOD.EndOneShot(instance);
			AudioTrace.Write($"footstep: {name} as {sound}, volume {volume:0.00}" + (depth > 0f ? $", liquid depth {depth:0.00}" : ""));
		}

		private static string FoundationCategory(int cell) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Building];
			var building = go != null ? go.GetComponent<BuildingComplete>() : null;
			if (building == null) return "Tile";
			switch (building.Def.PrefabID) {
				case "PlasticTile": return "TilePlastic";
				case "GlassTile": return "TileGlass";
				case "BunkerTile": return "TileBunker";
				case "MetalTile": return "TileMetal";
				case "CarpetTile": return "Carpet";
				case "SnowTile": return "TileSnow";
				case "WoodTile": return "TileWood";
				default: return "Tile";
			}
		}

		private static string OreBumpCategory(Element element) {
			string category = element.substance.GetOreBumpSound();
			if (!string.IsNullOrEmpty(category)) return category;
			if (element.HasTag(GameTags.RefinedMetal)) return "RefinedMetal";
			if (element.HasTag(GameTags.Metal)) return "RawMetal";
			return "rock";
		}
	}
}
