using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;

namespace OniAccess.Map.Cursor {
	/// <summary>
	/// The map's input context. Every key that acts on the tile map is
	/// registered into <see cref="Category"/>, by the area that owns the
	/// feature, from that area's own registration file:
	///
	/// <code>
	/// InputManager.Register("map.read_coordinates", () => STRINGS.ONIACCESS.HELP.READ_COORDS, MapInput.Category, ReadCoordinates)
	///     .AddBinding(KeyCode.K, shift: true);
	/// </code>
	///
	/// The category is live while the map has the keyboard: the map screen is on
	/// the stack and no menu that owns the keyboard is over it. The game keeps
	/// its own hotkeys there; a map key takes its chord away from the game only
	/// while it is live. A map key that takes a chord the game binds by default
	/// says so in a comment at its registration and in
	/// <c>docs/hotkey-reference.md</c>.
	///
	/// A mode over the map (a tool, placement) is a screen of its own above the
	/// map screen, not exclusive, with its own category listed first: its keys
	/// shadow the map's keys of the same chord while it is up, and every other
	/// map key stays live.
	///
	/// A key that does nothing in the current state says so. <see cref="Refuse"/>
	/// is the one way to do that: the line, with the game's refusal sound.
	/// </summary>
	public static class MapInput {
		/// <summary>The tile map's keys.</summary>
		public static readonly InputCategory Category = new InputCategory("map", () => STRINGS.ONIACCESS.HANDLERS.COLONY_VIEW, inMenus: false);

		/// <summary>Whether the map's keys are live this frame: the map is showing
		/// and no menu owns the keyboard over it. The cursor's per-frame work
		/// (the mouse lock, camera sync) runs under the same condition.</summary>
		public static bool Live {
			get {
				var live = InputManager.LiveCategories;
				for (int i = 0; i < live.Count; i++)
					if (live[i] == Category) return true;
				return false;
			}
		}

		/// <summary>A map key that could do nothing: say why, with the game's
		/// refusal sound. The line answers the key, so it interrupts.</summary>
		public static void Refuse(string why) {
			UI.Controls.Press.Refused();
			Speech.Tts.Speak(why, Speech.SpeechKind.KeyAnswer);
		}

		/// <summary>Whether a key is refused because the cell it would act on is in the fog: it has then said so.</summary>
		public static bool RefusedInFog(int cell) {
			if (Fog.IsRevealed(cell)) return false;
			Refuse(STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED);
			return true;
		}

		/// <summary>Play one of the game's interface sounds by name.</summary>
		public static void PlaySound(string name) => UI.Controls.Press.Sound(name);

		/// <summary>
		/// A hotkey of the game that the map's help lists so the player can find
		/// it: the game's action and the help line. The mod does not take these
		/// keys. The key's name is read from the game's own bindings when the
		/// help is shown (<c>GameUtil.GetActionString</c>), so a rebound key is
		/// listed as the player has it.
		/// </summary>
		public readonly struct GameKey {
			public readonly Action Action;
			public readonly System.Func<string> Label;

			public GameKey(Action action, System.Func<string> label) {
				Action = action;
				Label = label;
			}
		}

		private static readonly List<GameKey> _gameKeys = new List<GameKey>();

		/// <summary>The game's hotkeys documented on the map, in registration order.</summary>
		public static IReadOnlyList<GameKey> GameKeys => _gameKeys;

		/// <summary>List one of the game's own hotkeys in the map's help.</summary>
		public static void DocumentGameKey(Action action, System.Func<string> label) => _gameKeys.Add(new GameKey(action, label));

		internal static void Reset() => _gameKeys.Clear();
	}
}
