using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The dialog a message notification opens (tutorials, codex unlocks, the
	/// game's other messages). Its name is the title the game shows, which the
	/// game upper-cases. Then the texts of the message; the tutorial video's
	/// button, which exists only on a message that arrived this session (the
	/// clip is not saved); Close; Next Message while the game has more; and
	/// "don't show again" where the game offers it.
	///
	/// A text with one codex link follows it on Enter. A text with several is a
	/// group of its links; Escape in it goes back to the text. Following a link
	/// opens the codex over the dialog.
	///
	/// The game's dialog has no Escape of its own: the game passes Escape on to
	/// the screens under it, which open the pause menu. So Escape presses the
	/// dialog's close button.
	/// </summary>
	public sealed class MessageDialogScreen: GameScreen<MessageDialogFrame> {
		public MessageDialogScreen(MessageDialogFrame view) : base(view) { }

		public override string ScreenName {
			get {
				string title = Spoken.Text(View.title);
				return Spoken.IsBlank(title) ? (string)STRINGS.ONIACCESS.NOTIFICATIONS.MESSAGE_DIALOG : title;
			}
		}

		public override bool BackGoesToGame => false;

		// Escape in a text's list of links goes back to the text; anywhere else
		// it closes the dialog.
		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => {
				if (Navigation.FocusedIdentity is ControlId id && id.StructuralKey is LinkKey && id.Reference is LocText text)
					Navigation.FocusNode(ControlNodes.Id(text), byKey: true);
				else Press.Click(View.closeButton);
			});
		}

		// The identity of one link in a text's list: the text and the link's place in it.
		private sealed class LinkKey: System.IEquatable<LinkKey> {
			private readonly LocText _text;
			private readonly int _index;

			public LinkKey(LocText text, int index) {
				_text = text;
				_index = index;
			}

			public bool Equals(LinkKey other) => other != null && ReferenceEquals(_text, other._text) && _index == other._index;
			public override bool Equals(object obj) => Equals(obj as LinkKey);
			public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(_text) * 31 + _index;
			public override string ToString() => "link:" + _index;
		}

		protected override void Build(GraphBuilder b, MessageDialogFrame view) {
			b.BeginStop("message");
			foreach (var text in view.body.GetComponentsInChildren<LocText>(includeInactive: false)) {
				if (text.GetComponentInParent<VideoWidget>() != null) continue; // the video's own captions
				Text(b, text);
			}
			var video = view.body.GetComponentInChildren<VideoWidget>(includeInactive: false);
			if (video != null)
				b.Button(video.button, () => STRINGS.ONIACCESS.NOTIFICATIONS.PLAY_VIDEO).WithoutTooltip();
			b.Button(view.closeButton, () => STRINGS.UI.CONFIRMDIALOG.OK).WithoutTooltip();
			b.Button(view.nextMessageButton, () => STRINGS.ONIACCESS.NOTIFICATIONS.NEXT_MESSAGE).WithoutTooltip();
			// The toggle's pictures are the wrong way round (its state 1 is unticked),
			// so its state is read from the setting it controls. Ticking it hides
			// every tutorial, not only this one.
			b.Toggle(view.dontShowAgainButton, () => !Tutorial.ShouldShowTutorials,
				() => STRINGS.ONIACCESS.NOTIFICATIONS.DONT_SHOW_AGAIN).WithoutTooltip();
		}

		// One text of the message, with the codex links it has.
		private static void Text(GraphBuilder b, LocText text) {
			if (!Press.Shown(text) || Spoken.IsBlank(Spoken.Text(text))) return;
			var id = ControlNodes.Id(text);
			var links = TextLinks.InLabel(text);
			var line = ControlNodes.Line(text);
			if (links.Count == 0) {
				b.AddItem(id, line);
				return;
			}
			if (links.Count == 1) {
				string only = links[0].Id;
				line.OnActivate = () => CodexLinks.Follow(text, only);
				b.AddItem(id, line);
				return;
			}
			int count = links.Count;
			line.ControlType = ControlTypes.Group;
			b.BeginGroup(id, line.WithValue(() => string.Format(STRINGS.ONIACCESS.CODEX.LINK_MENU, count), live: false));
			for (int i = 0; i < links.Count; i++) {
				var link = links[i];
				b.AddItem(ControlId.Referenced(text, new LinkKey(text, i)),
					GraphNodes.Button(() => Spoken.IsBlank(link.Text) ? link.Id : link.Text, () => CodexLinks.Follow(text, link.Id)));
			}
			b.EndGroup();
		}
	}
}
