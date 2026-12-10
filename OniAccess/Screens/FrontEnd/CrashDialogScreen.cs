using HarmonyLib;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The game's crash dialog (<c>ReportErrorDialog</c>), which the player meets
	/// after an error, the mod's own included. It is not one of the game's
	/// screens: the crash reporter makes it on a canvas of its own over
	/// everything, and while it is up the game's screens get no keys
	/// (<c>KScreenManager.DisableInput</c>). The mod's keys are read from the
	/// keyboard each frame, not from the game's screens, so they still work.
	///
	/// It is kept plain, since it must speak when other things have failed: its
	/// name ("Error"), the crash title, what the dialog shows in its mode (the
	/// field for a note to Klei, or the list of mods with their switches), the
	/// stack trace once More Info shows it, the upload's progress and result,
	/// and the buttons the game shows. Continue is shown only when
	/// the game can go on; pressing it closes the dialog, and focus returns to
	/// the screen under it. Escape does nothing here, as in the game.
	///
	/// Not registered: the host reads the dialog, so it speaks when the module
	/// has failed. Kept for the host's reader to compare with; the two patches
	/// below only keep the reference.
	/// </summary>
	internal sealed class CrashDialogScreen: Screen {
		/// <summary>The dialog the game is showing, or null. Set from its
		/// <c>Start</c> and cleared in its <c>OnDestroy</c>: it is not on the
		/// game's screen stack.</summary>
		internal static ReportErrorDialog Dialog;

		public override string Key => "ReportErrorDialog";
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.ERROR_SCREEN;
		public override int Layer => Layers.Overlay;

		public override bool IsActive() => Dialog != null;

		public override void Build(GraphBuilder b) {
			var dialog = Dialog;
			b.BeginStop("crash");
			b.Line(dialog.CrashLabel);
			// The note to Klei: the game fills the field with its request for one.
			if (dialog.CrashDescription.activeInHierarchy) b.TextField(dialog.messageInputField);
			if (dialog.ModsInfo.activeInHierarchy) {
				var mods = dialog.modEntryParent;
				for (int i = 0; i < mods.childCount; i++) {
					var entry = mods.GetChild(i).GetComponent<HierarchyReferences>();
					if (entry == null || !entry.gameObject.activeSelf) continue; // the prefab's own row
					var title = entry.GetReference<LocText>("Title");
					b.Toggle(entry.GetReference<MultiToggle>("EnabledToggle"), () => Spoken.Text(title));
				}
			}
			if (dialog.StackTrace.activeInHierarchy) b.Line(dialog.StackTrace.transform);
			b.Line(dialog.progressText);
			b.Line(dialog.messageText);
			b.Button(dialog.continueGameButton);
			b.Button(dialog.submitButton);
			b.Button(dialog.moreInfoButton);
			b.Button(dialog.quitButton);
		}
	}

	[HarmonyPatch(typeof(ReportErrorDialog), nameof(ReportErrorDialog.Start))]
	internal static class ReportErrorDialog_Start_Patch {
		private static void Postfix(ReportErrorDialog __instance) => CrashDialogScreen.Dialog = __instance;
	}

	[HarmonyPatch(typeof(ReportErrorDialog), nameof(ReportErrorDialog.OnDestroy))]
	internal static class ReportErrorDialog_OnDestroy_Patch {
		private static void Prefix(ReportErrorDialog __instance) {
			if (CrashDialogScreen.Dialog == __instance) CrashDialogScreen.Dialog = null;
		}
	}
}
