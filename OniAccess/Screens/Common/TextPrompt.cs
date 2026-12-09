using OniAccess.Speech;
using OniAccess.UI.Controls;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Common {
	/// <summary>
	/// Asks the player for one line of text where the game has no field to
	/// type in: a name for a bookmark or a scanner category, a search. The
	/// prompt is one of the game's own text fields (a copy of the save-name
	/// dialog's, kept off screen), so typing, the caret, selection, the
	/// clipboard and the input method editor work as in any field
	/// (<see cref="TextEdit"/>). Enter gives the text to the caller; Escape
	/// closes the prompt and the caller hears nothing.
	/// </summary>
	public static class TextPrompt {
		/// <summary>
		/// Open the prompt over the focused screen. <paramref name="name"/> is
		/// spoken first, then "Editing" and <paramref name="initialText"/>.
		/// <paramref name="onConfirm"/> gets the text on Enter, before the prompt
		/// is gone, so the screen under it is back with the change in place. An
		/// empty text is given like any other: what it means is the caller's rule.
		/// </summary>
		public static void Open(string name, string initialText, System.Action<string> onConfirm) {
			// The save-name dialog's field, from the game's prefab, under the
			// canvas that outlives every scene.
			var prefab = ScreenPrefabs.Instance.FileNameDialog.inputField;
			var field = Object.Instantiate(prefab.gameObject, Global.Instance.globalCanvas.transform, worldPositionStays: false)
				.GetComponent<KInputTextField>();
			// Speech is the interface: the field is not for looking at.
			((RectTransform)field.transform).anchoredPosition = new Vector2(-100000f, -100000f);

			Tts.Speak(name, SpeechKind.KeyAnswer);
			bool begun = TextEdit.Begin(field, confirmed => {
				string text = field.text ?? "";
				Object.Destroy(field.gameObject);
				if (confirmed) onConfirm(text);
			}, currentText: initialText ?? "");
			if (!begun) {
				Object.Destroy(field.gameObject);
				Log.Error("TextPrompt: the prompt \"" + name + "\" could not start an edit");
			}
		}
	}
}
