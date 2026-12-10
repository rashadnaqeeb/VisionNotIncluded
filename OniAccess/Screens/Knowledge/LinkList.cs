using System;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// A short list of places to go, opened over a screen from one of its lines: the links of
	/// a codex line, a tech's or a skill's prerequisites. Enter closes the list and goes;
	/// Escape goes back to the line it was opened from.
	/// </summary>
	internal sealed class LinkList: Screen {
		private readonly Screen _parent;
		private readonly Func<string> _title;
		private readonly List<(Func<string> name, object key, System.Action go)> _items =
			new List<(Func<string>, object, System.Action)>();

		private LinkList(Screen parent, Func<string> title) {
			_parent = parent;
			_title = title;
		}

		/// <summary>Open the list over <paramref name="parent"/>. <paramref name="key"/> is
		/// each item's identity (an id string, or a key class comparing a game object by
		/// reference); <paramref name="go"/> runs after the list has closed.</summary>
		public static void Open<T>(Screen parent, Func<string> title, IEnumerable<T> items,
			Func<T, string> name, Func<T, object> key, Action<T> go) {
			var list = new LinkList(parent, title);
			foreach (var item in items) {
				var target = item;
				list._items.Add((() => name(target), key(target), () => go(target)));
			}
			parent.PushChild(list);
		}

		public override string Key => "knowledge.links";
		public override string ScreenName => _title();
		public override int Layer => _parent.Layer;
		public override bool IsActive() => _parent.IsActive();

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => _parent.RemoveChild(this));
		}

		public override void Build(GraphBuilder b) {
			b.BeginStop("links");
			foreach (var item in _items) {
				var go = item.go;
				b.AddItem(ControlId.Structural(item.key), GraphNodes.Button(item.name, () => {
					_parent.RemoveChild(this);
					go();
				}));
			}
		}
	}
}
