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
			string entryId = entry.id;
			string prefix = "codex:" + entryId + "/c";

			// In a building's article the conversions are one grouped line per converter.
			var converterSummary = CodexWidgetText.GetConverterSummary(entryId);

			string lastLockedId = null;
			for (int ci = 0; ci < entry.contentContainers.Count; ci++) {
				var cc = entry.contentContainers[ci];
				if (!CodexHelper.IsContainerVisible(cc)) continue;
				string key = prefix + ci;

				if (CodexHelper.IsContainerLocked(cc)) {
					// One line per run of containers behind the same lock, as the game shows one indicator.
					if (cc.lockID != lastLockedId) {
						lastLockedId = cc.lockID;
						lines.Add(new CodexLine {
							Id = ControlId.Referenced(cc, key + "/locked"),
							Text = STRINGS.ONIACCESS.CODEX.LOCKED_CONTENT,
							ContainerIndex = ci,
							Shown = cc.go,
						});
					}
					continue;
				}
				lastLockedId = null;

				if (cc.content == null) continue;
				if (TryAddSubEntriesLine(lines, cc, ci, key, entry)) continue;

				for (int w = 0; w < cc.content.Count; w++) {
					var widget = cc.content[w];
					if (!CodexHelper.IsWidgetVisible(widget)) continue;
					string wkey = key + "/w" + w;

					if (converterSummary != null) {
						// The game's rows the grouped conversions repeat. The per-cycle
						// conversion panels stay: they give cycle totals the summary does not.
						string raw = widget is CodexText rawCt ? rawCt.text
							: widget is CodexTextWithTooltip rawCtwt ? rawCtwt.text : null;
						if (raw != null && CodexWidgetText.IsSuppressedRow(raw, converterSummary)) continue;
					}

					if (widget is CodexElementCategoryList ecl) {
						AddElementCategoryLines(lines, ecl, ci, wkey, cc);
						continue;
					}

					if (widget is CodexPreTitleLinks preTitleLinks) {
						AddPreTitleLinkLines(lines, preTitleLinks, ci, wkey, cc);
						continue;
					}

					// A label with an icon and the body text after it are one line (a critter's drops).
					if (widget is CodexIndentedLabelWithIcon cili) {
						string label = CodexWidgetText.Text(cili, entryId);
						var body = NextBodyText(cc.content, ref w);
						string text = body == null ? label : string.IsNullOrEmpty(label) ? body.text : label + ", " + body.text;
						if (Spoken.IsBlank(text)) continue;
						lines.Add(new CodexLine {
							Id = ControlId.Referenced(cili, wkey),
							Text = text,
							ContainerIndex = ci,
							Shown = cc.go,
							Links = body != null && HasLinkMarkup(body.text) ? () => TextLinksOf(body.text) : (Func<List<TextLink>>)null,
						});
						continue;
					}

					var parts = CodexWidgetText.Lines(widget, entryId);
					if (parts != null) {
						bool heading = CodexWidgetText.IsHeading(widget);
						string tooltip = CodexWidgetText.Tooltip(widget);
						var video = widget as CodexVideo;
						for (int p = 0; p < parts.Count; p++) {
							string part = parts[p];
							var line = new CodexLine {
								Id = ControlId.Referenced(widget, parts.Count == 1 ? wkey : wkey + "/l" + p),
								Text = part,
								Heading = heading && parts.Count == 1,
								ContainerIndex = ci,
								Shown = cc.go,
								Video = video,
								// The tooltip goes with the last line of the text it belongs to.
								Tooltip = p == parts.Count - 1 ? tooltip : null,
							};
							var panel = widget;
							bool textLinks = (widget is CodexText || widget is CodexTextWithTooltip) && HasLinkMarkup(part);
							bool panelLinks = parts.Count == 1 && CodexWidgetText.HasPanelLinks(widget);
							if (textLinks || panelLinks)
								line.Links = () => {
									var links = textLinks ? TextLinksOf(part) : new List<TextLink>();
									if (panelLinks) links.AddRange(CodexWidgetText.PanelLinks(panel));
									return links;
								};
							lines.Add(line);
						}
					}

					// The grouped conversions go right under the Effects heading.
					if (converterSummary != null && widget is CodexText headingCt
							&& headingCt.style == CodexTextStyle.Subtitle
							&& headingCt.text == (string)STRINGS.CODEX.HEADERS.BUILDINGEFFECTS) {
						for (int g = 0; g < converterSummary.GroupedItems.Count; g++)
							lines.Add(new CodexLine {
								Id = ControlId.Referenced(widget, wkey + "/converter" + g),
								Text = converterSummary.GroupedItems[g],
								ContainerIndex = ci,
								Shown = cc.go,
							});
					}
				}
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

		/// <summary>The links of a line that lead to an entry or a sub-entry, each id once.</summary>
		public static List<TextLink> FollowableLinks(CodexLine line) {
			var result = new List<TextLink>();
			if (line.Links == null) return result;
			var seen = new HashSet<string>();
			foreach (var link in line.Links()) {
				if (!CodexHelper.IsLinkTarget(link.Id)) continue;
				if (seen.Add(link.Id)) result.Add(link);
			}
			return result;
		}

		private static List<TextLink> TextLinksOf(string rawText) => new List<TextLink>(TextLinks.In(rawText));

		private static bool HasLinkMarkup(string rawText) => rawText.IndexOf("<link", StringComparison.OrdinalIgnoreCase) >= 0;

		private static readonly HashSet<string> s_warnedPages = new HashSet<string>();

		private static void AddPreTitleLinkLines(List<CodexLine> lines, CodexPreTitleLinks widget, int ci, string wkey, ContentContainer cc) {
			foreach (var (label, pageId, _) in widget.links) {
				if (!CodexCache.entries.ContainsKey(pageId)) {
					// The game's button would land on its page-not-found article. Said once per
					// page: the article's lines are laid out on every render.
					if (s_warnedPages.Add(pageId))
						Util.Log.Warn("Codex: the reference link to '" + pageId + "' is not a codex entry");
					continue;
				}
				string id = pageId;
				lines.Add(new CodexLine {
					Id = ControlId.Referenced(widget, wkey + "/ref:" + pageId),
					Text = label,
					ContainerIndex = ci,
					Shown = cc.go,
					Links = () => new List<TextLink> { new TextLink(id, label) },
				});
			}
		}

		// The category's header, then every element the game lists under it.
		private static void AddElementCategoryLines(List<CodexLine> lines, CodexElementCategoryList widget, int ci, string wkey, ContentContainer cc) {
			if (!string.IsNullOrEmpty(widget.label))
				lines.Add(new CodexLine {
					Id = ControlId.Referenced(widget, wkey),
					Text = widget.label,
					Heading = true,
					ContainerIndex = ci,
					Shown = cc.go,
				});
			foreach (var prefab in Assets.GetPrefabsWithTag(widget.categoryTag))
				lines.Add(new CodexLine {
					Id = ControlId.Referenced(prefab, wkey + "/" + prefab.PrefabID()),
					Text = prefab.GetProperName(),
					ContainerIndex = ci,
					Shown = cc.go,
				});
		}

		/// <summary>The next shown widget after <paramref name="w"/> when it is body
		/// text, which then counts as read; else null.</summary>
		private static CodexText NextBodyText(List<ICodexWidget> widgets, ref int w) {
			for (int i = w + 1; i < widgets.Count; i++) {
				if (!CodexHelper.IsWidgetVisible(widgets[i])) continue;
				if (widgets[i] is CodexText ct && ct.style == CodexTextStyle.Body) {
					w = i;
					return ct;
				}
				break;
			}
			return null;
		}

		/// <summary>
		/// The container that lists the article's own sub-entries, as one heading
		/// line: "entries: Sweetle, Grubgrub", which follows those links. Found by
		/// its shape: one subtitle and body texts that are all links to this
		/// article's sub-entries, nothing else but space. A container that links
		/// anywhere else is read as it is.
		/// </summary>
		private static bool TryAddSubEntriesLine(List<CodexLine> lines, ContentContainer cc, int ci, string key, CodexEntry entry) {
			if (entry.subEntries == null || entry.subEntries.Count < 2) return false;

			CodexText header = null;
			var names = new List<string>();
			var links = new List<TextLink>();
			foreach (var widget in cc.content) {
				if (!CodexHelper.IsWidgetVisible(widget)) continue;
				if (widget is CodexSpacer) continue;
				if (!(widget is CodexText ct)) return false;
				if (ct.style == CodexTextStyle.Subtitle) {
					if (header != null) return false;
					header = ct;
					continue;
				}
				var widgetLinks = TextLinks.In(ct.text);
				if (widgetLinks.Count == 0) return false;
				foreach (var link in widgetLinks)
					if (!IsSubEntryOf(link.Id, entry)) return false;
				names.Add(ct.text);
				links.AddRange(widgetLinks);
			}
			if (header == null || names.Count < 2) return false;

			string text = string.Format(STRINGS.ONIACCESS.CODEX.SUBENTRIES_FMT, string.Join(", ", names));
			lines.Add(new CodexLine {
				Id = ControlId.Referenced(cc, key + "/entries"),
				Text = text,
				Heading = true,
				ContainerIndex = ci,
				Shown = cc.go,
				Links = () => new List<TextLink>(links),
			});
			return true;
		}

		private static bool IsSubEntryOf(string linkId, CodexEntry entry) {
			foreach (var sub in entry.subEntries)
				if (string.Equals(sub.id, linkId, StringComparison.OrdinalIgnoreCase)) return true;
			return false;
		}
	}
}
