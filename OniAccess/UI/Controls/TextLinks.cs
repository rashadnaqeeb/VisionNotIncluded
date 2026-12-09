using System;
using System.Collections.Generic;
using System.Text;

namespace OniAccess.UI.Controls {
	/// <summary>One link of a rich text: the id the game follows and the text
	/// the game shows for it.</summary>
	public struct TextLink {
		/// <summary>The link's id, as written in the tag, without its quotes.</summary>
		public string Id;

		/// <summary>The text the link shows, with the markup inside it removed.
		/// Empty for a link that shows only a picture.</summary>
		public string Text;

		public TextLink(string id, string text) {
			Id = id;
			Text = text;
		}
	}

	/// <summary>
	/// The links of a rich text (<c>&lt;link="ID"&gt;text&lt;/link&gt;</c>: the
	/// codex cross references in articles, tooltips, messages and story text),
	/// in the order they appear, so a screen can declare a line to follow each.
	///
	/// Every link is returned, a repeated id and a link with no text included:
	/// whether an id leads anywhere is the caller's question. A link that is
	/// never closed is not a link, and ends the list. Text between an opening
	/// tag and the next closing tag is that link's, an opening tag inside it
	/// included, which is then markup like any other and is removed.
	///
	/// Following a link is the screen's own business.
	/// </summary>
	public static class TextLinks {
		private const string Open = "<link=";
		private const string Close = "</link>";

		/// <summary>The links in a rich text. <paramref name="richText"/> is the
		/// text with its tags, not the parsed text a label shows.</summary>
		public static IReadOnlyList<TextLink> In(string richText) {
			var links = new List<TextLink>();
			if (string.IsNullOrEmpty(richText)) return links;

			int from = 0;
			while (true) {
				int open = richText.IndexOf(Open, from, StringComparison.OrdinalIgnoreCase);
				if (open < 0) break;
				int idStart = open + Open.Length;
				int tagEnd = richText.IndexOf('>', idStart);
				if (tagEnd < 0) break;
				int close = richText.IndexOf(Close, tagEnd + 1, StringComparison.OrdinalIgnoreCase);
				if (close < 0) break;

				links.Add(new TextLink(
					Unquoted(richText.Substring(idStart, tagEnd - idStart)),
					WithoutTags(richText.Substring(tagEnd + 1, close - tagEnd - 1))));
				from = close + Close.Length;
			}
			return links;
		}

		/// <summary>The links in the text a live label was given. A label's parsed
		/// text has lost its tags, so its raw text is read. Not an overload of
		/// <see cref="In"/>: the offline tests have no TextMeshPro to resolve one
		/// against.</summary>
		public static IReadOnlyList<TextLink> InLabel(TMPro.TMP_Text label) => In(label.text);

		// The game writes the id in double quotes; TextMeshPro also takes it bare.
		private static string Unquoted(string id) {
			id = id.Trim();
			if (id.Length > 0 && IsQuote(id[0])) id = id.Substring(1);
			if (id.Length > 0 && IsQuote(id[id.Length - 1])) id = id.Substring(0, id.Length - 1);
			return id;
		}

		private static bool IsQuote(char c) => c == '"' || c == '\'';

		// The text without its tags, as the speech layer strips them: anything
		// between angle brackets with at least one character inside. A lone
		// bracket is text.
		private static string WithoutTags(string text) {
			if (text.IndexOf('<') < 0) return text;
			var sb = new StringBuilder(text.Length);
			int at = 0;
			while (at < text.Length) {
				int open = text.IndexOf('<', at);
				int close = open < 0 ? -1 : text.IndexOf('>', open + 1);
				if (close < 0) {
					sb.Append(text, at, text.Length - at);
					break;
				}
				if (close == open + 1) {
					sb.Append(text, at, close + 1 - at);
				} else {
					sb.Append(text, at, open - at);
				}
				at = close + 1;
			}
			return sb.ToString();
		}
	}
}
