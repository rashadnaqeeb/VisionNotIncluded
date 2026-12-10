using System;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// What the configuration tab says and does for one of the game's side
	/// screen classes. Derive from <see cref="SideScreenSection{T}"/>.
	/// </summary>
	public abstract class SideScreenSection {
		/// <summary>The game's side screen class this section reads.</summary>
		public abstract Type ScreenType { get; }

		internal abstract string TitleOf(SideScreenContent screen);

		internal abstract void BuildFor(GraphBuilder b, SideScreenContent screen, GameObject target);
	}

	/// <summary>
	/// The section for the side screen class <typeparamref name="T"/>. It names
	/// that class's own fields and presses that class's own controls, so a
	/// member the game renames or removes is a build error. It holds no state:
	/// it is handed the live side screen on every render, only while the game
	/// shows it, and declares what that screen shows now.
	/// </summary>
	public abstract class SideScreenSection<T>: SideScreenSection where T : SideScreenContent {
		public sealed override Type ScreenType => typeof(T);

		/// <summary>The heading over the section's lines: the game's title for the
		/// side screen. Override it where the game's title key has no string.</summary>
		protected virtual string Title(T screen) => screen.GetTitle();

		/// <summary>Declare the side screen's lines. <paramref name="target"/> is
		/// the selected thing. Declare nothing when the game shows nothing in it.</summary>
		protected abstract void Build(GraphBuilder b, T screen, GameObject target);

		internal sealed override string TitleOf(SideScreenContent screen) => Title((T)screen);

		internal sealed override void BuildFor(GraphBuilder b, SideScreenContent screen, GameObject target) =>
			Build(b, (T)screen, target);
	}
}
