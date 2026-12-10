using System.Collections.Generic;
using System.Text.RegularExpressions;
using HarmonyLib;
using OniAccess.Util;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OniAccess.CrashDialog {
	/// <summary>
	/// Reads the game's crash dialog (<c>ReportErrorDialog</c>), the thing a
	/// player meets after any error, the mod's own included. It lives in the
	/// host and uses nothing of the module, so it still speaks when the module
	/// has failed: its own speech (<see cref="HostSpeech"/>), its own cursor,
	/// and the keys read from Unity directly.
	///
	/// Reading keys by polling is right here and nowhere else in the mod: the
	/// dialog turns the game's input off (<c>KScreenManager.DisableInput</c>),
	/// it is not one of the game's screens, and the module's input layer may
	/// not exist. While the dialog is up the module stands aside
	/// (<see cref="Mod.CrashDialogUp"/>): it reads no screen and takes no key.
	///
	/// Up and Down move through the dialog's lines, Home and End go to the ends,
	/// Enter presses the game's own control with a real click: a mod's
	/// checkbox, More Info, Report Crash, Continue, Quit. Enter on the note to
	/// the developers puts the keyboard in the game's text field; Enter or
	/// Escape there ends the typing. What the dialog shows is read as the game
	/// wrote it; the reader has no words of its own.
	/// </summary>
	internal static class CrashDialogReader {
		// The dialog the game is showing: a reference to the live component, set
		// from its Start and cleared from its OnDestroy.
		private static ReportErrorDialog _dialog;
		private static readonly LineList _cursor = new LineList();
		private static readonly List<DialogLine> _lines = new List<DialogLine>();
		private static bool _typing;
		private static int _readAgainIn;

		public static void Install(Harmony harmony) {
			harmony.Patch(AccessTools.Method(typeof(ReportErrorDialog), nameof(ReportErrorDialog.Start)),
				postfix: new HarmonyMethod(typeof(CrashDialogReader), nameof(Opened)));
			harmony.Patch(AccessTools.Method(typeof(ReportErrorDialog), nameof(ReportErrorDialog.OnDestroy)),
				prefix: new HarmonyMethod(typeof(CrashDialogReader), nameof(Closed)));
		}

		private static void Opened(ReportErrorDialog __instance) {
			_dialog = __instance;
			_cursor.Reset();
			_typing = false;
			_readAgainIn = 0;
			Mod.CrashDialogUp = true;
			// The crash title says what has happened; the rest is under the arrows.
			Say(_cursor.First(Lines()));
		}

		private static void Closed(ReportErrorDialog __instance) {
			if (!ReferenceEquals(_dialog, __instance)) return;
			_dialog = null;
			Mod.CrashDialogUp = false;
		}

		/// <summary>Every frame, from the host's ticker.</summary>
		public static void Tick() {
			if (_dialog == null) return;
			HostSpeech.Tick();

			// While the player types the note, every key belongs to the game's field.
			var field = _dialog.messageInputField;
			if (field.isFocused) {
				_typing = true;
				return;
			}
			if (_typing) {
				_typing = false;
				Say(_cursor.Current(Lines()));
				return;
			}

			// A press changes the dialog a frame later (a checkbox flips, More Info
			// becomes Copy to Clipboard): the line is read again then.
			if (_readAgainIn > 0 && --_readAgainIn == 0) Say(_cursor.Current(Lines()));

			if (UnityEngine.Input.GetKeyDown(KeyCode.DownArrow)) Say(_cursor.Move(Lines(), 1));
			else if (UnityEngine.Input.GetKeyDown(KeyCode.UpArrow)) Say(_cursor.Move(Lines(), -1));
			else if (UnityEngine.Input.GetKeyDown(KeyCode.Home)) Say(_cursor.First(Lines()));
			else if (UnityEngine.Input.GetKeyDown(KeyCode.End)) Say(_cursor.Last(Lines()));
			else if (UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)) {
				var line = _cursor.Current(Lines());
				if (line == null) return;
				if (line.Press == null) {
					Say(line);
					return;
				}
				line.Press();
				_readAgainIn = 2;
			}
		}

		private static void Say(DialogLine line) {
			if (line != null) HostSpeech.Speak(Plain(line.Text()), interrupt: true);
		}

		/// <summary>The dialog's lines as it shows them now, top to bottom.</summary>
		private static List<DialogLine> Lines() {
			var d = _dialog;
			_lines.Clear();
			_lines.Add(new DialogLine(d.CrashLabel, () => d.CrashLabel.text));

			if (d.CrashDescription.activeInHierarchy) {
				var field = d.messageInputField;
				_lines.Add(new DialogLine(field, () => global::STRINGS.UI.CRASHSCREEN.HEADER + ": " + field.text, field.ActivateInputField));
			}

			if (d.ModsInfo.activeInHierarchy) {
				_lines.Add(new DialogLine(d.ModsInfo, () => global::STRINGS.UI.CRASHSCREEN.HEADER_MODS));
				var mods = d.modEntryParent;
				for (int i = 0; i < mods.childCount; i++) {
					var entry = mods.GetChild(i).GetComponent<HierarchyReferences>();
					if (entry == null || !entry.gameObject.activeSelf) continue; // the prefab's own row
					var title = entry.GetReference<LocText>("Title");
					var toggle = entry.GetReference<MultiToggle>("EnabledToggle");
					// The game's own words for the checkbox, from its tooltip.
					var state = toggle.GetComponent<ToolTip>();
					_lines.Add(new DialogLine(toggle, () => title.text + ", " + state.OnToolTip(), () => Click(toggle)));
				}
			}

			if (d.StackTrace.activeInHierarchy) {
				var trace = d.StackTrace.GetComponentInChildren<LocText>();
				_lines.Add(new DialogLine(d.StackTrace, () => trace.text));
			}
			if (d.uploadInProgress.activeInHierarchy) _lines.Add(new DialogLine(d.progressText, () => d.progressText.text));
			if (d.referenceMessage.activeInHierarchy) _lines.Add(new DialogLine(d.messageText, () => d.messageText.text));

			Button(d.continueGameButton);
			Button(d.submitButton);
			Button(d.moreInfoButton);
			Button(d.quitButton);
			return _lines;
		}

		private static void Button(KButton button) {
			if (!button.gameObject.activeInHierarchy) return;
			var label = button.GetComponentInChildren<LocText>();
			_lines.Add(new DialogLine(button, () => label.text, () => Click(button)));
		}

		// A real left click through Unity's event system on the game's own
		// control: pointer down, up, click, so its listeners and sounds run.
		private static void Click(Component control) {
			var data = new PointerEventData(UnityEngine.EventSystems.EventSystem.current) {
				button = PointerEventData.InputButton.Left,
				clickCount = 1,
			};
			ExecuteEvents.Execute(control.gameObject, data, ExecuteEvents.pointerDownHandler);
			ExecuteEvents.Execute(control.gameObject, data, ExecuteEvents.pointerUpHandler);
			ExecuteEvents.Execute(control.gameObject, data, ExecuteEvents.pointerClickHandler);
		}

		private static readonly Regex Tags = new Regex("<[^<>]+>", RegexOptions.Compiled);

		/// <summary>A text without its markup tags and with its line breaks as
		/// spaces: all the cleaning the host does. The words are the game's.</summary>
		internal static string Plain(string text) {
			if (string.IsNullOrEmpty(text)) return "";
			return Regex.Replace(Tags.Replace(text, ""), @"\s+", " ").Trim();
		}
	}
}
