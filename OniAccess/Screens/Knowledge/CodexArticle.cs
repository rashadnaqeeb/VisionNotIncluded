using System;
using System.Collections.Generic;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Knowledge {
	/// <summary>One line of an article as the content part reads it.</summary>
	internal sealed class CodexLine {
		/// <summary>From the article, the container and the widget the line comes from.</summary>
		public ControlId Id;

		/// <summary>What the line says, with the game's markup.</summary>
		public string Text;

		/// <summary>The tooltip the game shows on it, or null.</summary>
		public string Tooltip;

		/// <summary>A title, a subtitle or a collapsible header.</summary>
		public bool Heading;

		/// <summary>The index of the container the line comes from in the article's list.</summary>
		public int ContainerIndex;

		/// <summary>Where the game laid the line's container out, for a sighted observer;
		/// may be null.</summary>
		public UnityEngine.GameObject Shown;

		/// <summary>The links the line carries, read when Enter is pressed; null for none.</summary>
		public Func<List<TextLink>> Links;

		/// <summary>The video the line stands for, or null.</summary>
		public CodexVideo Video;
	}

	/// <summary>
	/// An article as lines, in the order the game lays it out, read from the
	/// article's data (<c>CodexCache.entries</c>) as the game's
	/// <c>CodexScreen.ChangeArticle</c> walks it:
	///  - containers for another DLC are skipped; a run of containers behind one
	///    lock the save has not opened is one "locked content" line;
	///  - each widget says what <see cref="CodexWidgetText"/> gives it; a label
	///    with an icon is joined with the body text after it ("Meat, 4800 kcal");
	///  - an element category list is its header and then each element;
	///  - the reference links above a Plants or Creatures page are a line each;
	///  - the container that only lists the article's own sub-entries is one line,
	///    "entries: Sweetle, Grubgrub";
	///  - in a building's article the conversions are one line per converter
	///    under the Effects heading, and the game's rows they repeat are left out.
	/// </summary>
	internal static class CodexArticle {
		/// <summary>The lines of an article; empty for an article with none.</summary>
		public static List<CodexLine> Lines(CodexEntry entry) {
			var lines = new List<CodexLine>();
			if (entry?.contentContainers == null) return lines;
			var conversions = CodexConversions.Of(entry.id);

			string lastLockedId = null;
			for (int i = 0; i < entry.contentContainers.Count; i++) {
				var cc = entry.contentContainers[i];
				if (!CodexHelper.IsContainerVisible(cc)) continue;
				var container = new Container(lines, entry, i, conversions);

				if (CodexHelper.IsContainerLocked(cc)) {
					// One line per run of containers behind the same lock, as the game shows one indicator.
					if (cc.lockID != lastLockedId) container.AddLocked();
					lastLockedId = cc.lockID;
					continue;
				}
				lastLockedId = null;
				if (cc.content != null) container.AddContent();
			}
			return lines;
		}

		/// <summary>The line an opened sub-entry's section starts on: the first line of
		/// its first container, or of the next container that has a line.</summary>
		public static CodexLine SubEntryStart(List<CodexLine> lines, CodexEntry entry, SubEntry sub) {
			if (sub?.contentContainers == null || sub.contentContainers.Count == 0) return null;
			int at = entry.contentContainers.IndexOf(sub.contentContainers[0]);
			if (at < 0) return null;
			foreach (var line in lines)
				if (line.ContainerIndex >= at) return line;
			return null;
		}

		/// <summary>The links of a line that lead to an entry or a sub-entry, every one in
		/// the line's order, also two to the same article.</summary>
		public static List<TextLink> FollowableLinks(CodexLine line) {
			var result = new List<TextLink>();
			if (line.Links == null) return result;
			foreach (var link in line.Links())
				if (CodexHelper.IsLinkTarget(link.Id)) result.Add(link);
			return result;
		}

		private static List<TextLink> TextLinksOf(string rawText) => new List<TextLink>(TextLinks.In(rawText));

		private static bool HasLinkMarkup(string rawText) => rawText.IndexOf("<link", StringComparison.OrdinalIgnoreCase) >= 0;

		// The pages already named in the log: the article's lines are laid out on every render.
		private static readonly HashSet<string> s_warnedPages = new HashSet<string>();

		/// <summary>One container of the article, adding its lines to the article's.</summary>
		private sealed class Container {
			private readonly List<CodexLine> _lines;
			private readonly CodexEntry _entry;
			private readonly int _index;
			private readonly ContentContainer _container;
			private readonly CodexConversions _conversions; // null where the article has none

			public Container(List<CodexLine> lines, CodexEntry entry, int index, CodexConversions conversions) {
				_lines = lines;
				_entry = entry;
				_index = index;
				_container = entry.contentContainers[index];
				_conversions = conversions;
			}

			// A line for something of the container: the game object it comes from, and a key
			// for it within the container.
			private CodexLine Add(object source, string key, string text) {
				var line = new CodexLine {
					Id = ControlId.Referenced(source, "codex:" + _entry.id + "/c" + _index + "/" + key),
					Text = text,
					ContainerIndex = _index,
					Shown = _container.go,
				};
				_lines.Add(line);
				return line;
			}

			public void AddLocked() => Add(_container, "locked", STRINGS.ONIACCESS.CODEX.LOCKED_CONTENT);

			public void AddContent() {
				if (AddSubEntries()) return;
				for (int w = 0; w < _container.content.Count; w++) {
					var widget = _container.content[w];
					if (!CodexHelper.IsWidgetVisible(widget)) continue;
					if (_conversions != null && _conversions.Replaces(widget)) continue;
					string key = "w" + w;
					switch (widget) {
						case CodexElementCategoryList category:
							AddElementCategory(category, key);
							break;
						case CodexPreTitleLinks links:
							AddPreTitleLinks(links, key);
							break;
						case CodexIndentedLabelWithIcon label:
							AddIconLabel(label, key, ref w);
							break;
						default:
							AddWidget(widget, key);
							break;
					}
				}
			}

			private void AddWidget(ICodexWidget widget, string key) {
				var parts = CodexWidgetText.Lines(widget, _entry.id);
				if (parts != null) {
					bool whole = parts.Count == 1;
					bool isText = widget is CodexText || widget is CodexTextWithTooltip;
					bool panelLinks = whole && CodexWidgetText.HasPanelLinks(widget);
					for (int p = 0; p < parts.Count; p++) {
						string part = parts[p];
						var line = Add(widget, whole ? key : key + "/l" + p, part);
						line.Heading = whole && CodexWidgetText.IsHeading(widget);
						line.Video = widget as CodexVideo;
						// The tooltip goes with the last line of the text it belongs to.
						if (p == parts.Count - 1) line.Tooltip = CodexWidgetText.Tooltip(widget);
						bool textLinks = isText && HasLinkMarkup(part);
						if (textLinks || panelLinks)
							line.Links = () => {
								var links = textLinks ? TextLinksOf(part) : new List<TextLink>();
								if (panelLinks) links.AddRange(CodexWidgetText.PanelLinks(widget));
								return links;
							};
					}
				}

				// The conversions go right under the Effects heading.
				if (_conversions != null && widget is CodexText heading
					&& heading.style == CodexTextStyle.Subtitle
					&& heading.text == (string)STRINGS.CODEX.HEADERS.BUILDINGEFFECTS)
					for (int g = 0; g < _conversions.Lines.Count; g++)
						Add(widget, key + "/converter" + g, _conversions.Lines[g]);
			}

			// A label with an icon and the body text after it are one line (a critter's drops).
			private void AddIconLabel(CodexIndentedLabelWithIcon widget, string key, ref int w) {
				string label = CodexWidgetText.Text(widget, _entry.id);
				var body = NextBodyText(ref w);
				string text = body == null ? label : string.IsNullOrEmpty(label) ? body.text : label + ", " + body.text;
				if (Spoken.IsBlank(text)) return;
				var line = Add(widget, key, text);
				if (body != null && HasLinkMarkup(body.text)) line.Links = () => TextLinksOf(body.text);
			}

			// The next shown widget after w when it is body text, which then counts as read; else null.
			private CodexText NextBodyText(ref int w) {
				var widgets = _container.content;
				for (int i = w + 1; i < widgets.Count; i++) {
					if (!CodexHelper.IsWidgetVisible(widgets[i])) continue;
					if (!(widgets[i] is CodexText text) || text.style != CodexTextStyle.Body) return null;
					w = i;
					return text;
				}
				return null;
			}

			private void AddPreTitleLinks(CodexPreTitleLinks widget, string key) {
				foreach (var (label, pageId, _) in widget.links) {
					if (!CodexCache.entries.ContainsKey(pageId)) {
						// The game's button would land on its page-not-found article.
						if (s_warnedPages.Add(pageId))
							Util.Log.Warn("Codex: the reference link to '" + pageId + "' is not a codex entry");
						continue;
					}
					var link = new TextLink(pageId, label);
					Add(widget, key + "/ref:" + pageId, label).Links = () => new List<TextLink> { link };
				}
			}

			// The category's header, then every element the game lists under it.
			private void AddElementCategory(CodexElementCategoryList widget, string key) {
				if (!string.IsNullOrEmpty(widget.label)) Add(widget, key, widget.label).Heading = true;
				foreach (var prefab in Assets.GetPrefabsWithTag(widget.categoryTag))
					Add(prefab, key + "/" + prefab.PrefabID(), prefab.GetProperName());
			}

			// The container that lists the article's own sub-entries, as one heading
			// line: "entries: Sweetle, Grubgrub", which follows those links. Found by
			// its shape: one subtitle and body texts that are all links to this
			// article's sub-entries, nothing else but space. A container that links
			// anywhere else is read as it is.
			private bool AddSubEntries() {
				if (_entry.subEntries == null || _entry.subEntries.Count < 2) return false;

				bool header = false;
				var names = new List<string>();
				var links = new List<TextLink>();
				foreach (var widget in _container.content) {
					if (!CodexHelper.IsWidgetVisible(widget)) continue;
					if (widget is CodexSpacer) continue;
					if (!(widget is CodexText text)) return false;
					if (text.style == CodexTextStyle.Subtitle) {
						if (header) return false;
						header = true;
						continue;
					}
					var textLinks = TextLinks.In(text.text);
					if (textLinks.Count == 0) return false;
					foreach (var link in textLinks)
						if (!_entry.subEntries.Exists(sub => string.Equals(sub.id, link.Id, StringComparison.OrdinalIgnoreCase))) return false;
					names.Add(text.text);
					links.AddRange(textLinks);
				}
				if (!header || names.Count < 2) return false;

				var line = Add(_container, "entries", string.Format(STRINGS.ONIACCESS.CODEX.SUBENTRIES_FMT, string.Join(", ", names)));
				line.Heading = true;
				line.Links = () => new List<TextLink>(links);
				return true;
			}
		}
	}
}
