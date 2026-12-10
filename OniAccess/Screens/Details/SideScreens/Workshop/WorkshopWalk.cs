using System;
using System.Collections.Generic;

namespace OniAccess.Screens.Details {
	/// <summary>What a node of a side screen's hierarchy is to the Workshop reader:
	/// the first control found on it, or a text.</summary>
	internal enum WalkKind { None, Slider, Toggle, MultiToggle, NumberField, TextField, Dropdown, Button, Text }

	/// <summary>One node of a side screen's hierarchy, as the Workshop reader sees it.</summary>
	internal interface IWalkNode {
		string Name { get; }
		/// <summary>The node's own active flag (an inactive node hides its children too).</summary>
		bool Active { get; }
		WalkKind Kind { get; }
		/// <summary>For a text: whether it shows anything now.</summary>
		bool HasText { get; }
		IWalkNode Parent { get; }
		IReadOnlyList<IWalkNode> Children { get; }
	}

	/// <summary>One line the Workshop reader declares: a control with the text
	/// that names it (and, for a number field, the text after it that gives its
	/// units), or a text of its own.</summary>
	internal sealed class WalkLine {
		public WalkKind Kind;
		public IWalkNode Node;
		public IWalkNode Label;
		public IWalkNode Units;
	}

	/// <summary>
	/// The walk of the reader for side screens no section covers (Workshop
	/// mods), apart from Unity so it can be tested offline. In the order of the
	/// hierarchy, the first control found on a node is one line and its
	/// children are not walked; a control with no text of its own is named by
	/// the nearest text beside it, which is then not read again as a line of
	/// its own; every other text that shows something is a line.
	/// </summary>
	internal static class WorkshopWalk {
		/// <summary>The lines of a side screen. <paramref name="content"/> is the
		/// screen's content container when it has an active one: it is walked
		/// first, then what the screen shows outside it, without its title bar
		/// and close button.</summary>
		public static List<WalkLine> Plan(IWalkNode screen, IWalkNode content) {
			var lines = new List<WalkLine>();
			var claimed = new HashSet<IWalkNode>();
			if (content == null) {
				Walk(screen, lines, claimed);
			} else {
				Walk(content, lines, claimed);
				foreach (var child in screen.Children) {
					if (child == content || !child.Active || IsSkipped(child.Name) || IsChrome(child.Name)) continue;
					if (!TryLine(child, lines, claimed)) Walk(child, lines, claimed);
				}
			}
			lines.RemoveAll(line => line.Kind == WalkKind.Text && claimed.Contains(line.Node));
			return lines;
		}

		private static void Walk(IWalkNode parent, List<WalkLine> lines, HashSet<IWalkNode> claimed) {
			foreach (var child in parent.Children) {
				if (!child.Active || IsSkipped(child.Name)) continue;
				if (!TryLine(child, lines, claimed)) Walk(child, lines, claimed);
			}
		}

		// False when the node is neither a control nor a text that shows
		// something: its children are walked instead.
		private static bool TryLine(IWalkNode node, List<WalkLine> lines, HashSet<IWalkNode> claimed) {
			switch (node.Kind) {
				case WalkKind.None:
					return false;
				case WalkKind.Text:
					if (!node.HasText) return false;
					lines.Add(new WalkLine { Kind = WalkKind.Text, Node = node });
					return true;
				case WalkKind.MultiToggle when HasToggleBeside(node):
					// The picture of a row whose toggle is a sibling (an expand arrow).
					return true;
				case WalkKind.Button:
					// Named by the texts inside it.
					lines.Add(new WalkLine { Kind = node.Kind, Node = node });
					return true;
				case WalkKind.NumberField:
				case WalkKind.TextField:
				case WalkKind.Dropdown: {
					// A field shows its own value inside it, so its name is beside it.
					var label = SiblingText(node) ?? SiblingText(node.Parent);
					var units = node.Kind == WalkKind.NumberField ? (FollowingUnits(node) ?? FollowingUnits(node.Parent)) : null;
					Claim(claimed, label, units);
					lines.Add(new WalkLine { Kind = node.Kind, Node = node, Label = label, Units = units });
					return true;
				}
				default: {
					var label = ChildText(node) ?? SiblingText(node) ?? SiblingText(node.Parent);
					Claim(claimed, label, null);
					lines.Add(new WalkLine { Kind = node.Kind, Node = node, Label = label });
					return true;
				}
			}
		}

		private static void Claim(HashSet<IWalkNode> claimed, IWalkNode label, IWalkNode units) {
			if (label != null) claimed.Add(label);
			if (units != null) claimed.Add(units);
		}

		private static bool IsText(IWalkNode node) => node.Active && node.Kind == WalkKind.Text && node.HasText;

		private static IWalkNode ChildText(IWalkNode node) {
			foreach (var child in node.Children)
				if (IsText(child)) return child;
			return null;
		}

		// The nearest text among the node's siblings, those before it first.
		private static IWalkNode SiblingText(IWalkNode node) {
			if (node?.Parent == null) return null;
			var siblings = node.Parent.Children;
			int at = IndexOf(siblings, node);
			for (int i = at - 1; i >= 0; i--)
				if (IsText(siblings[i])) return siblings[i];
			for (int i = at + 1; i < siblings.Count; i++)
				if (IsText(siblings[i])) return siblings[i];
			return null;
		}

		// The text right after a number field, unless a control follows it (then
		// it names that control).
		private static IWalkNode FollowingUnits(IWalkNode node) {
			if (node?.Parent == null) return null;
			var siblings = node.Parent.Children;
			for (int i = IndexOf(siblings, node) + 1; i < siblings.Count; i++) {
				var sibling = siblings[i];
				if (!sibling.Active) continue;
				if (!IsText(sibling)) return null;
				for (int j = i + 1; j < siblings.Count; j++) {
					if (!siblings[j].Active) continue;
					return HasControl(siblings[j]) ? null : sibling;
				}
				return sibling;
			}
			return null;
		}

		private static bool HasControl(IWalkNode node) {
			if (node.Kind != WalkKind.None && node.Kind != WalkKind.Text) return true;
			foreach (var child in node.Children)
				if (HasControl(child)) return true;
			return false;
		}

		private static bool HasToggleBeside(IWalkNode node) {
			if (node.Parent == null) return false;
			foreach (var sibling in node.Parent.Children)
				if (sibling != node && sibling.Active && HasKind(sibling, WalkKind.Toggle)) return true;
			return false;
		}

		private static bool HasKind(IWalkNode node, WalkKind kind) {
			if (node.Kind == kind) return true;
			foreach (var child in node.Children)
				if (HasKind(child, kind)) return true;
			return false;
		}

		private static int IndexOf(IReadOnlyList<IWalkNode> list, IWalkNode node) {
			for (int i = 0; i < list.Count; i++)
				if (list[i] == node) return i;
			return -1;
		}

		/// <summary>Parts only the mouse uses: scroll bars, drag and resize
		/// handles, step buttons beside a number.</summary>
		public static bool IsSkipped(string name) =>
			Has(name, "Scrollbar") || Has(name, "Drag") || Has(name, "Resize")
			|| Starts(name, "increment") || Starts(name, "decrement") || Starts(name, "Inc ") || Starts(name, "Dec ");

		/// <summary>The screen's own title bar and close button, outside its content.</summary>
		public static bool IsChrome(string name) => Has(name, "Title") || Has(name, "Header") || Has(name, "CloseButton");

		private static bool Has(string name, string part) => name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;

		private static bool Starts(string name, string part) => name.StartsWith(part, StringComparison.OrdinalIgnoreCase);
	}
}
