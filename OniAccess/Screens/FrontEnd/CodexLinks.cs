namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// Following a codex link inside one of the game's texts. The game follows
	/// one when it is clicked (<c>TextLinkHandler.OnPointerClick</c>), but finds
	/// the link from the mouse position over the laid-out text, so there is no
	/// control to press. This does what that handler does once it has the link,
	/// in the same order: the label's own override, the "page not found" page
	/// for an entry the codex does not show, opening the codex, then
	/// <c>CodexScreen.ChangeArticle</c> and the anchor. An allowed direct call
	/// (rulings, "following a codex text link").
	/// </summary>
	internal static class CodexLinks {
		/// <summary>Follow the link <paramref name="linkId"/> (as written in the
		/// text's tag) of <paramref name="label"/>.</summary>
		internal static void Follow(LocText label, string linkId) {
			string id = CodexCache.FormatLinkID(linkId);
			string anchor = null;
			int hash = id.IndexOf('#');
			if (hash >= 0) {
				anchor = id.Substring(hash + 1);
				id = id.Substring(0, hash);
			}
			var handler = label.GetComponent<TextLinkHandler>();
			if (handler != null && handler.overrideLinkAction != null && !handler.overrideLinkAction(id)) return;
			if (!CodexCache.entries.TryGetValue(id, out var entry)) {
				var sub = CodexCache.FindSubEntry(id);
				if (sub == null || sub.disabled) id = "PAGENOTFOUND";
			} else if (entry.disabled) {
				id = "PAGENOTFOUND";
			}
			var menu = ManagementMenu.Instance;
			if (!menu.codexScreen.gameObject.activeInHierarchy) menu.ToggleCodex();
			menu.codexScreen.ChangeArticle(id, playClickSound: true);
			if (anchor != null) menu.codexScreen.FocusContainer(CodexCache.FindAnchoredContainer(id, anchor));
		}
	}
}
