using System.Collections.Generic;
using HarmonyLib;

using OniAccess.Widgets;

namespace OniAccess.Handlers.Screens {
	/// <summary>
	/// Handler for SaveScreen (save game dialog from Pause menu).
	///
	/// Flat list: "New Save" button, existing save entries (overwrite targets),
	/// and close button. Each save entry shows filename + date from
	/// HierarchyReferences "Title" and "Date" refs (RectTransform -> LocText).
	/// </summary>
	public class SaveScreenHandler: BaseWidgetHandler {
		public override string DisplayName => (string)STRINGS.UI.FRONTEND.SAVESCREEN.TITLE;

		public override IReadOnlyList<HelpEntry> HelpEntries { get; }

		public SaveScreenHandler(KScreen screen) : base(screen) {
			HelpEntries = BuildHelpEntries();
		}

		public override bool DiscoverWidgets(KScreen screen) {
			_widgets.Clear();

			WidgetDiscoveryUtil.TryAddButtonField(screen, "newSaveButton", null, _widgets);

			bool foundSaves = false;
			int activeChildren = 0;
			try {
				var oldSavesRoot = Traverse.Create(screen).Field("oldSavesRoot")
					.GetValue<UnityEngine.Transform>();
				if (oldSavesRoot != null) {
					for (int i = 0; i < oldSavesRoot.childCount; i++) {
						var child = oldSavesRoot.GetChild(i);
						if (child == null || !child.gameObject.activeSelf) continue;
						activeChildren++;

						var refs = child.GetComponent<HierarchyReferences>();
						if (refs == null) continue;

						string label = BuildSaveEntryLabel(refs);
						if (string.IsNullOrEmpty(label)) continue;

						var kbutton = child.GetComponent<KButton>();
						Widget w = kbutton != null
							? (Widget)new ButtonWidget {
								Label = label,
								Component = kbutton,
								GameObject = child.gameObject
							}
							: new LabelWidget {
								Label = label,
								GameObject = child.gameObject
							};
						_widgets.Add(w);
						foundSaves = true;
					}
					Util.Log.Debug($"SaveScreenHandler: oldSavesRoot has {oldSavesRoot.childCount} children ({activeChildren} active), {(foundSaves ? "found" : "no")} saves");
				} else {
					Util.Log.Warn("SaveScreenHandler: oldSavesRoot field is null");
				}
			} catch (System.Exception ex) {
				Util.Log.Error($"SaveScreenHandler.DiscoverWidgets(oldSavesRoot): {ex.Message}");
			}

			WidgetDiscoveryUtil.TryAddButtonField(screen, "closeButton", null, _widgets);

			Util.Log.Debug($"SaveScreenHandler.DiscoverWidgets: {_widgets.Count} widgets");
			// Not ready if active children exist but none resolved to widgets
			// (clones may not be fully initialized yet)
			return foundSaves || activeChildren == 0;
		}

		/// <summary>
		/// Build label from HierarchyReferences "Title" and "Date" refs.
		/// Same RectTransform -> LocText pattern as SaveLoadHandler.
		/// </summary>
		private string BuildSaveEntryLabel(HierarchyReferences refs) {
			var parts = new List<string>();

			string title = GetReferenceText(refs, "Title");
			if (!string.IsNullOrEmpty(title)) parts.Add(title);

			string date = GetReferenceText(refs, "Date");
			if (!string.IsNullOrEmpty(date)) parts.Add(SaveDates.Split(date));

			return parts.Count > 0 ? string.Join(", ", parts) : null;
		}

		private string GetReferenceText(HierarchyReferences refs, string refName) {
			if (!refs.HasReference(refName)) return null;
			try {
				var component = refs.GetReference(refName);
				if (component == null) return null;
				var locText = component as LocText
					?? component.gameObject.GetComponent<LocText>();
				if (locText != null && !string.IsNullOrEmpty(locText.text))
					return locText.text.Trim();
			} catch (System.Exception ex) {
				Util.Log.Error($"SaveScreenHandler.GetReferenceText({refName}): {ex.Message}");
			}
			return null;
		}
	}

	internal static class SaveDates {
		// The game writes a save's time and date with nothing between them
		// ("1:17:5810 / Dec / 2026": SaveScreen.AddExistingSaveFile formats
		// "{0:H:mm:ss}" straight before the date, where the load screen puts
		// " - "), which is heard as one number. The two are said as two parts.
		// The time's separator follows the system's culture.
		private static readonly System.Text.RegularExpressions.Regex TimeThenDate =
			new System.Text.RegularExpressions.Regex(@"^(\d{1,2}[^\d\s]\d{2}[^\d\s]\d{2})(\S)");

		public static string Split(string text) => TimeThenDate.Replace(text, "$1, $2");
	}
}
