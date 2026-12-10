using System;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;
using UnityEngine.UI;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The reader for a side screen that no section covers: one a Workshop mod
	/// added, which the game's assembly does not have. It first says that the
	/// screen is unverified, then reads what it finds in the screen's live
	/// hierarchy (<see cref="WorkshopWalk"/>): sliders, toggles, number and text
	/// fields, dropdowns and buttons, each pressed or set as its kind is, and
	/// the texts that name nothing. A screen of the game's own is never read
	/// this way: every one has an entry of its own.
	/// </summary>
	internal sealed class WorkshopSideScreenSection: SideScreenSection<SideScreenContent> {
		/// <summary>Whether a side screen class may be read by this reader: one
		/// that is not the game's.</summary>
		public static bool Reads(Type screenType) => screenType.Assembly != typeof(SideScreenContent).Assembly;

		private static readonly HashSet<Type> _refused = new HashSet<Type>();

		// A title key with no string: the first text the screen shows, then the class's name.
		protected override string Title(SideScreenContent screen) {
			string title = screen.GetTitle();
			if (!Spoken.IsBlank(title) && !title.StartsWith("MISSING.", StringComparison.Ordinal)) return title;
			foreach (var text in screen.GetComponentsInChildren<LocText>()) {
				string shown = Spoken.Text(text);
				if (!Spoken.IsBlank(shown)) return shown;
			}
			return screen.GetType().Name;
		}

		protected override void Build(GraphBuilder b, SideScreenContent screen, GameObject target) {
			var type = screen.GetType();
			if (!Reads(type)) {
				// The registry lost a game class's entry: the registration test should have caught it.
				if (_refused.Add(type)) Log.Error("The Workshop reader was asked to read the game's side screen " + type.Name);
				return;
			}
			var root = new UnityWalkNode(screen.transform, null);
			var container = screen.ContentContainer;
			IWalkNode content = container != null && container.activeInHierarchy && container.transform != screen.transform
				? root.Find(container.transform) : null;
			var lines = WorkshopWalk.Plan(root, content);

			b.AddItem(ControlId.Structural(("workshop side screen", type.FullName)),
				GraphNodes.Text(() => STRINGS.ONIACCESS.WORKSHOP_SIDESCREEN.UNVERIFIED));
			Func<string> title = () => Title(screen);
			foreach (var line in lines) Declare(b, line, title);
		}

		private static void Declare(GraphBuilder b, WalkLine line, Func<string> title) {
			var t = ((UnityWalkNode)line.Node).Transform;
			Func<string> label = Text(line.Label) ?? title;
			switch (line.Kind) {
				case WalkKind.Slider:
					b.Slider(t.GetComponent<Slider>(), label);
					break;
				case WalkKind.Toggle:
					b.Toggle(t.GetComponent<KToggle>(), label);
					break;
				case WalkKind.MultiToggle:
					b.Toggle(t.GetComponent<MultiToggle>(), label);
					break;
				case WalkKind.NumberField:
					b.NumberField(t.GetComponent<KNumberInputField>(), label, Text(line.Units));
					break;
				case WalkKind.TextField:
					var kinput = t.GetComponent<KInputField>();
					if (kinput != null) b.TextField(kinput, label);
					else b.TextField(t.GetComponent<KInputTextField>(), label);
					break;
				case WalkKind.Dropdown:
					var game = t.GetComponent<DropDown>();
					if (game != null) b.DropDown(game, label);
					else if (t.GetComponent<Dropdown>() is Dropdown unity) b.Dropdown(unity, label);
					else b.Dropdown(t.GetComponent<TMPro.TMP_Dropdown>(), label);
					break;
				case WalkKind.Button:
					// Named by its own texts, else by its tooltip, else by the screen's title.
					var button = Clickable(t);
					b.Button(button, () => ControlNodes.NameOf(button, title));
					break;
				case WalkKind.Text:
					b.Line(t.GetComponent<LocText>());
					break;
			}
		}

		private static Func<string> Text(IWalkNode node) {
			if (node == null) return null;
			var text = ((UnityWalkNode)node).Transform.GetComponent<LocText>();
			return () => Spoken.Text(text);
		}

		private static Component Clickable(Transform t) =>
			(Component)t.GetComponent<KButton>() ?? t.GetComponent<Button>();

		/// <summary>A <c>Transform</c> as the walk sees it. Children are made when
		/// first asked for; a reader is made on every render, so nothing is kept.</summary>
		private sealed class UnityWalkNode: IWalkNode {
			public readonly Transform Transform;
			private readonly UnityWalkNode _parent;
			private List<IWalkNode> _children;

			public UnityWalkNode(Transform transform, UnityWalkNode parent) {
				Transform = transform;
				_parent = parent;
			}

			public string Name => Transform.name;
			public bool Active => Transform.gameObject.activeSelf;
			public IWalkNode Parent => _parent;

			public IReadOnlyList<IWalkNode> Children {
				get {
					if (_children == null) {
						_children = new List<IWalkNode>(Transform.childCount);
						for (int i = 0; i < Transform.childCount; i++)
							_children.Add(new UnityWalkNode(Transform.GetChild(i), this));
					}
					return _children;
				}
			}

			public UnityWalkNode Find(Transform target) {
				if (Transform == target) return this;
				foreach (UnityWalkNode child in Children) {
					var found = child.Find(target);
					if (found != null) return found;
				}
				return null;
			}

			public bool HasText {
				get {
					var text = Transform.GetComponent<LocText>();
					return text != null && !Spoken.IsBlank(Spoken.Text(text));
				}
			}

			// The first control on the node, in the order a control that contains
			// another is found before it.
			public WalkKind Kind {
				get {
					var go = Transform.gameObject;
					if (go.GetComponent<Slider>() != null) return WalkKind.Slider;
					if (go.GetComponent<KToggle>() != null) return WalkKind.Toggle;
					if (go.GetComponent<MultiToggle>() != null) return WalkKind.MultiToggle;
					if (go.GetComponent<KNumberInputField>() != null) return WalkKind.NumberField;
					if (go.GetComponent<KInputField>() != null || go.GetComponent<KInputTextField>() != null) return WalkKind.TextField;
					if (go.GetComponent<DropDown>() != null || go.GetComponent<Dropdown>() != null
						|| go.GetComponent<TMPro.TMP_Dropdown>() != null) return WalkKind.Dropdown;
					if (go.GetComponent<KButton>() != null || go.GetComponent<Button>() != null) return WalkKind.Button;
					if (go.GetComponent<LocText>() != null) return WalkKind.Text;
					return WalkKind.None;
				}
			}
		}
	}
}
