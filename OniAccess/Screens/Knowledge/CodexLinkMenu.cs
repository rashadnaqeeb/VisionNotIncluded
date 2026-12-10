using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// The links of one line of a codex article, for a line with several:
	/// "{N} links", one line per link. Enter follows it; Escape goes back to
	/// the line.
	/// </summary>
	internal sealed class CodexLinkMenu: Screen {
		private readonly CodexDatabaseScreen _parent;
		private readonly List<TextLink> _links;

		public CodexLinkMenu(CodexDatabaseScreen parent, List<TextLink> links) {
			_parent = parent;
			_links = links;
		}

		public override string Key => "codex.links";
		public override string ScreenName => string.Format(STRINGS.ONIACCESS.CODEX.LINK_MENU, _links.Count);
		public override int Layer => _parent.Layer;
		public override bool IsActive() => _parent.IsActive();

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => _parent.RemoveChild(this));
		}

		public override void Build(GraphBuilder b) {
			b.BeginStop("codex.links");
			foreach (var link in _links) {
				string id = link.Id;
				string text = string.IsNullOrEmpty(link.Text) ? id : link.Text;
				var node = GraphNodes.Button(() => text, () => {
					_parent.RemoveChild(this);
					_parent.Follow(id);
				});
				b.AddItem(ControlId.Structural("codex.link:" + id), node);
			}
		}
	}
}
