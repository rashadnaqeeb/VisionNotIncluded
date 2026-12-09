#if DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using OniAccess.Screens;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OniAccess.Dev {
	/// <summary>
	/// The game's live UI, for the dev driver's /gui. With no query: the game's
	/// own screen stack, top first, with what the mod makes of each screen. With
	/// <c>path=NAME</c>: every shown object whose path contains NAME, as an
	/// indented tree of the objects that carry text or a control. It needs no
	/// knowledge of any screen, so it works on screens the mod does not cover
	/// yet. <c>all=1</c> includes inactive objects; <c>depth=N</c> caps the depth.
	/// </summary>
	internal static class GuiInspector {
		public static string Dump(string query) {
			var q = DevServer.Query(query);
			if (!q.TryGetValue("path", out string path)) return Stack();
			bool all = q.TryGetValue("all", out string a) && a == "1";
			int maxDepth = 40;
			if (q.TryGetValue("depth", out string d)) int.TryParse(d, out maxDepth);

			var sb = new StringBuilder();
			var canvases = new List<Canvas>(UnityEngine.Object.FindObjectsByType<Canvas>(
				all ? FindObjectsInactive.Include : FindObjectsInactive.Exclude, FindObjectsSortMode.None));
			canvases.Sort((x, y) => x.sortingOrder.CompareTo(y.sortingOrder));
			foreach (var canvas in canvases) {
				if (!canvas.isRootCanvas) continue;
				var lines = new List<string>();
				Walk(canvas.transform, 1, maxDepth, all, path, canvas.name, lines);
				if (lines.Count == 0) continue;
				sb.Append("canvas ").Append(canvas.name).Append(" (order ").Append(canvas.sortingOrder).Append(")\n");
				foreach (var line in lines) sb.Append(line).Append('\n');
			}
			return sb.Length == 0 ? "(no UI matched)\n" : sb.ToString();
		}

		private static string Stack() {
			var sb = new StringBuilder();
			sb.Append("scene: ").Append(DevApi.Scene()).Append('\n');
			sb.Append("game screens, top first:\n");
			var manager = KScreenManager.Instance;
			if (manager == null) return sb.Append("  (no screen manager)\n").ToString();
			var views = manager.screenStack;
			for (int i = views.Count - 1; i >= 0; i--) {
				var view = views[i];
				if (view == null) continue;
				sb.Append("  ").Append(view.GetType().Name).Append(" \"").Append(view.name).Append('"');
				sb.Append(view.IsScreenActive() ? "" : " | inactive");
				if (view.IsModal()) sb.Append(" | modal");
				sb.Append(" | sort ").Append(view.GetSortKey());
				sb.Append(ScreenManager.Covers(view.GetType()) ? " | covered" : "");
				sb.Append('\n');
			}
			return sb.ToString();
		}

		private static bool Walk(Transform t, int depth, int maxDepth, bool all, string filter, string path, List<string> lines) {
			bool any = false;
			foreach (Transform child in t) {
				if (!all && !child.gameObject.activeInHierarchy) continue;
				string childPath = path + "/" + child.name;
				string own = Describe(child);
				bool matches = childPath.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
				int at = lines.Count;
				bool below = depth < maxDepth && Walk(child, depth + 1, maxDepth, all, filter, childPath, lines);
				if ((own != null && matches) || below) {
					lines.Insert(at, new string(' ', depth * 2) + child.name + (own != null && matches ? ": " + own : ""));
					any = true;
				}
			}
			return any;
		}

		private static string Describe(Transform t) {
			var parts = new List<string>();
			var views = new List<string>();
			var canvasGroup = t.GetComponent<CanvasGroup>();
			if (canvasGroup != null && (canvasGroup.alpha <= 0f || !canvasGroup.interactable))
				parts.Add("group alpha " + canvasGroup.alpha.ToString("0.##") + (canvasGroup.interactable ? "" : " not interactable"));
			foreach (var c in t.GetComponents<Component>()) {
				switch (c) {
					case KButton button: parts.Add("KButton" + (button.isInteractable ? "" : " (disabled)")); break;
					case MultiToggle multi: parts.Add("MultiToggle state " + multi.CurrentState); break;
					case KToggle toggle: parts.Add("KToggle " + (toggle.isOn ? "on" : "off") + Flags(toggle)); break;
					case Toggle toggle: parts.Add("Toggle " + (toggle.isOn ? "on" : "off") + Flags(toggle)); break;
					case Slider slider: parts.Add("Slider " + slider.value + " of " + slider.minValue + ".." + slider.maxValue + Flags(slider)); break;
					case TMP_Dropdown dropdown: parts.Add("Dropdown " + dropdown.value + Flags(dropdown)); break;
					case TMP_InputField input: parts.Add("InputField \"" + input.text + "\"" + Flags(input)); break;
					case Button button: parts.Add("Button" + Flags(button)); break;
					case TMP_Text text:
						if (!string.IsNullOrWhiteSpace(text.text)) parts.Add("\"" + text.text.Replace("\n", " / ") + "\"");
						break;
					case ToolTip tip: parts.Add("ToolTip"); break;
					default:
						// The game's own classes: name them, so a reader knows which class to open.
						if (c != null && c.GetType().Namespace == null && !(c is Graphic) && !(c is Transform) && !(c is CanvasRenderer))
							views.Add(c.GetType().Name);
						break;
				}
			}
			if (views.Count > 0) parts.Add("[" + string.Join(" ", views) + "]");
			return parts.Count == 0 ? null : string.Join(", ", parts);
		}

		private static string Flags(Selectable s) => s.IsInteractable() ? "" : " (disabled)";
	}
}
#endif
