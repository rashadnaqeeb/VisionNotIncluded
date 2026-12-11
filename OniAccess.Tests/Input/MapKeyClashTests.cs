using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Screens.ModMenu;
using OniAccess.UI;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Input {
	/// <summary>
	/// Every key the mod registers, as the module's load registers them: the
	/// shared keys, then each area's. No two keys that can be live together may
	/// share a combo, on Windows or on a Mac, where
	/// <see cref="KeyboardBinding.ForPlatform"/> moves some combos onto others'
	/// modifiers. The map's context has the most keys, so the map core owns
	/// this test; it covers every area's keys.
	/// </summary>
	public class MapKeyClashTests: IDisposable {
		// Registering starts the navigator, which hooks itself into line review
		// and, when reset, hands the input method back to Unity.
		private readonly Action<bool> _setIme = Navigation.SetIme;
		private readonly Func<string> _focusedText = OniAccess.Speech.LineReview.FocusedText;
		private readonly Func<object> _focusedIdentity = OniAccess.Speech.LineReview.FocusedIdentity;

		public MapKeyClashTests() {
			Navigation.SetIme = on => { };
			Unregister();
		}

		public void Dispose() {
			Unregister();
			InputUtil.IsMacOverride = null;
			Navigation.SetIme = _setIme;
			OniAccess.Speech.LineReview.FocusedText = _focusedText;
			OniAccess.Speech.LineReview.FocusedIdentity = _focusedIdentity;
		}

		// As ModuleMain.Load registers the keys, for one platform.
		private static List<KeyClashes.ActionKeys> Registered(bool isMac) {
			InputUtil.IsMacOverride = isMac;
			CoreInput.Register();
			foreach (var area in Areas.All) area.RegisterInput();
			return InputManager.Actions.Select(a => new KeyClashes.ActionKeys {
				Action = a.Key,
				Category = a.Category,
				Chords = a.Bindings.Select(b => b.Chord).ToList(),
			}).ToList();
		}

		// What registering the keys set up, forgotten as ModuleMain.Dispose
		// forgets it. The areas' own Dispose cannot run here (the map's lets go
		// of game objects, which needs the engine), so an area whose
		// RegisterInput keeps anything beside its InputManager actions has that
		// reset here, as the map's list of documented game keys is.
		private static void Unregister() {
			MapInput.Reset();
			Navigation.Reset();
			InputManager.Reset();
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void NoTwoKeysThatCanBeLiveTogetherShareACombo(bool isMac) {
			var registered = Registered(isMac);
			Assert.Contains("map.move_up", registered.Select(a => a.Action));
			var clashes = KeyClashes.Defaults(registered);
			Assert.True(clashes.Count == 0, string.Join("; ", clashes.Select(c => c.first + " and " + c.second + " on " + c.chord.Replace("\n", " "))));
		}

		// A screen's own keys are live with the menu keys: a key given to one of them that a
		// menu key has is taken from it, and the player is told.
		[Theory]
		[InlineData("notifications.dismiss", "ui.home", KeyCode.Home)]
		[InlineData("resources.clear_pins", "ui.home", KeyCode.Home)]
		[InlineData("diagnostics.pin", "ui.home", KeyCode.Home)]
		[InlineData("starmap.launch", "ui.home", KeyCode.Home)]
		[InlineData("knowledge.tree_prerequisites", "ui.home", KeyCode.Home)]
		[InlineData("priorities.reset", "tables.next_world", KeyCode.Tab)]
		public void ARebindFindsTheOwnerInTheGroupLiveWithIt(string key, string owner, KeyCode taken) {
			Registered(isMac: false);
			Assert.Equal(new[] { owner }, KeyRebinding.Owners(InputManager.Find(key), new KeyboardBinding(taken)).Select(a => a.Key).ToArray());
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void TheKeypadsEnterDoesWhatEnterDoes(bool isMac) {
			foreach (var action in Registered(isMac))
				foreach (var chord in InputManager.Find(action.Action).Bindings.OfType<KeyboardBinding>().Where(b => b.Key == KeyCode.Return))
					Assert.True(InputManager.Find(action.Action).Bindings.OfType<KeyboardBinding>().Any(b => b.Key == KeyCode.KeypadEnter
						&& b.Ctrl == chord.Ctrl && b.Shift == chord.Shift && b.Alt == chord.Alt && b.Cmd == chord.Cmd), action.Action);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void EveryMapKeysOwnCombosDiffer(bool isMac) {
			foreach (var action in Registered(isMac).Where(a => a.Category == MapInput.Category))
				Assert.True(action.Chords.Distinct().Count() == action.Chords.Count, action.Action);
		}
	}
}
