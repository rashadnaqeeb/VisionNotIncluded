using System.Collections.Generic;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens {
	/// <summary>
	/// The last-resort reader for a modal game screen that no mod screen covers:
	/// its texts and its buttons, in the order the game lays them out, each
	/// button pressed with a real click. Without it the player would meet a
	/// silent screen that holds the keyboard. It is a stopgap: the screen
	/// manager warns once per screen class that meets it, so a reader of its
	/// own gets written.
	///
	/// A modal with nothing to read is on <see cref="NothingToRead"/> instead: it
	/// is not read, the screens under it stand aside while it is up, and there
	/// is no warning.
	/// </summary>
	internal sealed class UncoveredModalScreen: GameScreen<KScreen> {
		/// <summary>The game's modal screens that show nothing to read.</summary>
		public static readonly HashSet<string> NothingToRead = new HashSet<string> {
			// A full-screen loading picture over the main menu and a save load.
			nameof(LoadingOverlay),
		};

		public UncoveredModalScreen(KScreen view) : base(view) { }

		public override string Key => View.GetType().Name;

		// No name of its own: the first line it lands on is the screen's own text.
		public override string ScreenName => null;

		private readonly List<Component> _controls = new List<Component>();

		protected override void Build(GraphBuilder b, KScreen view) {
			_controls.Clear();
			Collect(view.transform);
			foreach (var control in _controls) {
				if (control is LocText text) b.Line(text);
				else b.Button(control);
			}
		}

		// Depth first, in the hierarchy's order: what the game shows top to bottom.
		// A button is one line, its own texts are its label.
		private void Collect(Transform t) {
			if (!t.gameObject.activeInHierarchy) return;
			var button = t.GetComponent<KButton>();
			if (button != null) {
				_controls.Add(button);
				return;
			}
			var text = t.GetComponent<LocText>();
			if (text != null && !Spoken.IsBlank(Spoken.Text(text))) _controls.Add(text);
			for (int i = 0; i < t.childCount; i++) Collect(t.GetChild(i));
		}
	}
}
