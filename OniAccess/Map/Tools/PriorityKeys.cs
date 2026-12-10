using OniAccess.GameHelpers;
using OniAccess.Input;
using UnityEngine;

namespace OniAccess.Map.Tools {
	/// <summary>
	/// The map's digit keys that set a priority, in the tools and in building
	/// placement: 1 to 9, and 0 for emergency, on the number row and the keypad.
	/// The digits are the game's build category hotkeys, which the mod blocks on
	/// the map, and its own priority keys, which that block also stops.
	/// </summary>
	public static class PriorityKeys {
		/// <summary>Register the ten keys as <paramref name="idPrefix"/>_0 to _9
		/// in a category. Each key's help line is the priority it sets.</summary>
		public static void Register(string idPrefix, InputCategory category, System.Action<int> set) {
			for (int digit = 0; digit <= 9; digit++) {
				int d = digit;
				InputManager.Register(idPrefix + "_" + d, () => PriorityFormat.FormatPriority(PriorityFormat.ForDigit(d)), category, () => set(d))
					.AddBinding(KeyCode.Alpha0 + d).AddBinding(KeyCode.Keypad0 + d)
					.Grouped(idPrefix);
			}
		}
	}
}
