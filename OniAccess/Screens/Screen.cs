using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using OniAccess.UI;

namespace OniAccess.Screens {
	/// <summary>
	/// Base for a navigable screen. A screen says when it is showing
	/// (<see cref="IsActive"/>, asked every frame of the live game), where it
	/// sits (<see cref="Layer"/>), and what it contains (<see cref="Build"/>,
	/// declared fresh from the live game on every render).
	///
	/// A screen over one of the game's own screen classes derives from
	/// <see cref="GameScreen{T}"/> and is registered with
	/// <see cref="ScreenManager.RegisterGame{T}"/>; the manager makes one per live
	/// instance. Anything else (the map, the mod's own menus, a view that is not
	/// a KScreen) derives from this class and is registered once with
	/// <see cref="ScreenManager.Register"/>.
	///
	/// Lifecycle, dispatched by ScreenManager from the stack diff: OnPush
	/// (entered the stack), then OnFocus (became the focused screen); OnUnfocus,
	/// then OnPop on the way out. A covered screen gets OnUnfocus and, when
	/// uncovered, OnFocus without another OnPush, so its remembered focus
	/// survives.
	///
	/// Input is owned by the active Navigator, which ScreenManager attaches to
	/// the focused screen.
	/// </summary>
	public abstract class Screen {
		/// <summary>Screen-level actions the navigator runs by id (see <see cref="ActionIds"/>).</summary>
		public virtual IEnumerable<ElementAction> GetActions() {
			yield break;
		}

		/// <summary>Find an advertised action by id and execute it. Returns true if found.</summary>
		public bool InvokeAction(string id) {
			foreach (var a in GetActions()) {
				if (a.Id != id) continue;
				a.Execute();
				return true;
			}
			return false;
		}

		/// <summary>Stable identity for the dev server and the log ("MainMenu", "mod.settings").</summary>
		public abstract string Key { get; }

		/// <summary>The screen's content. The navigator calls this on every render:
		/// declare controls fresh from the live game each call and keep nothing.
		/// Focus persists by <see cref="UI.Graph.ControlId"/> identity. Declare
		/// nothing while the screen's content does not exist yet.</summary>
		public virtual void Build(UI.Graph.GraphBuilder b) { }

		/// <summary>Keep this screen's navigation state (focus, stop memory, tree
		/// expansion) when it leaves the stack. Default false: closing a window
		/// resets it. True where leaving is not really closing (a panel the game
		/// hides for a moment) or where resuming is the point (a history log).</summary>
		public virtual bool KeepStateOnPop => false;

		/// <summary>The Tab stop initial focus lands on when the screen first gains a
		/// cursor. Null is the graph's start node.</summary>
		public virtual object InitialFocusStop => null;

		/// <summary>Spoken when the screen gains focus. Null or empty is silent.</summary>
		public virtual string ScreenName => null;

		/// <summary>Stack layer: higher sits on top (see <see cref="Layers"/>).</summary>
		public virtual int Layer => Layers.Base;

		/// <summary>Is this screen showing? Asked every frame.</summary>
		public abstract bool IsActive();

		/// <summary>When true the screen starts with no focused element: the arrows
		/// fall through to the screen's other categories (the map cursor), and Tab
		/// enters the screen's element tree. Tabbing past the ends, or Escape,
		/// returns to this unfocused state.</summary>
		public virtual bool StartUnfocused => false;

		/// <summary>When true, and this is the focused screen, the mod's keys stand
		/// down so raw keys reach the game (the key binding dialog, which reads the
		/// keyboard itself).</summary>
		public virtual bool CapturesRawInput => false;

		/// <summary>Whether typing letters runs the type-ahead search over the
		/// focused stop. Off where letters are shortcuts.</summary>
		public virtual bool AllowsTypeahead => true;

		/// <summary>What the type-ahead search ranges over: every line with nothing
		/// under it, in any group, opened or not (the default); only the level
		/// focus is on; or always the top level. A line that must not be found (a
		/// command row, a pinned duplicate) sets
		/// <see cref="UI.Graph.NodeVtable.ExcludeFromSearch"/> on its node.</summary>
		public virtual UI.Graph.SearchScope SearchScope => UI.Graph.SearchScope.Leaves;

		/// <summary>When 0 or more, the search always ranges over the lines exactly
		/// this many groups deep, whatever <see cref="SearchScope"/> and the focus
		/// are (a report always searches its statistics level).</summary>
		public virtual int SearchDepth => -1;

		/// <summary>Keep search results of one top-level group together, group by
		/// group, in place of best match first across the groups (clothing by slot).</summary>
		public virtual bool SearchGroupsByRoot => false;

		/// <summary>How far Up, Down and the group jump range in a screen with
		/// groups: over the whole level (the default), or only inside the section
		/// focus is in (<see cref="CrossingScope.WithinGrandparent"/>).</summary>
		public virtual CrossingScope Crossing => CrossingScope.FullTree;

		private static readonly InputCategory[] UiOnly = { InputCategory.UI };

		/// <summary>The input categories this screen uses, in priority order (an
		/// identical chord in two categories resolves to the earlier one). Default:
		/// menu navigation.</summary>
		public virtual IReadOnlyList<InputCategory> InputCategories => UiOnly;

		/// <summary>When true this screen owns the keyboard: the categories of the
		/// screens below it are off, and none of the game's hotkeys act. Default
		/// true, as for every menu; the map is not exclusive.</summary>
		public virtual bool Exclusive => true;

		/// <summary>When true, and this is the focused screen, the keys of
		/// <see cref="InputCategory.Global"/> are off: the player is typing into this
		/// screen (a text field being edited), and the settings key or the help key
		/// must not fire on what they type. The screen's own categories stay live,
		/// and so does the mod's on and off key, which is in
		/// <see cref="InputCategory.Always"/> and types no character.</summary>
		public virtual bool BlocksGlobalKeys => false;

		/// <summary>Whether Escape is left to the game while this screen is focused.
		/// True for a screen over one of the game's own, which closes itself on the
		/// game's Escape; the mod then neither handles Escape nor keeps it from the
		/// game. False where the mod must close the screen (its own menus).</summary>
		public virtual bool BackGoesToGame => false;

		/// <summary>A window the player opens from the map: leaving it returns to
		/// the unfocused map, not to the control that opened it.</summary>
		public virtual bool IsPlayerWindow => false;

		public virtual void OnPush() { }

		public virtual void OnFocus() {
			// The screen's name: the answer to the key that opened it, or queued behind
			// what is being spoken for a screen the game opened (the speech layer tells
			// which). The navigator separately reads the focused element.
			if (ScreenManager.ReturningFromChild) return; // back from its own list: no name again
			// Back from a screen that was over it: the same, except for a screen
			// that comes back with nothing focused (the map), where the name is all
			// there is to hear.
			if (ScreenManager.Regained && !StartUnfocused) return;
			// The key that closed the screen over this one was answered in words
			// (a jump's readout, the world picked): the name would only trail it.
			if (ScreenManager.AnsweredWhileAway) return;
			Tts.Speak(ScreenName, SpeechKind.ScreenChange);
		}

		public virtual void OnUnfocus() { }
		public virtual void OnPop() { }

		/// <summary>On a screen that starts unfocused: the Tab stop focus was in has
		/// emptied, and the keyboard is back with the map. Focus is never moved to
		/// another stop by itself.</summary>
		public virtual void OnStopGone() { }

		/// <summary>Per-frame update for the focused screen, dispatched by ScreenManager.</summary>
		public virtual void OnUpdate() { }

		// ---- child screens: sub-screens the mod itself opens within a screen ----
		// A screen can host one ActiveChild (which can host its own, forming a
		// chain): a dropdown's list of choices, a drill-in. The focused screen is
		// the chain's deepest. Children are pushed and removed by their parent;
		// ScreenManager re-syncs focus each frame. Removing an outer screen
		// disposes its whole chain.

		/// <summary>The screen hosting this one as a child, or null for an outer screen.</summary>
		public Screen ParentScreen { get; private set; }

		/// <summary>The screen that pushed this one as a child. Unlike <see cref="ParentScreen"/>
		/// it is kept after the child is removed, so the manager can tell where focus returns from.</summary>
		public Screen OpenedFrom { get; private set; }

		public Screen ActiveChild { get; private set; }

		public Screen DeepestActiveScreen() {
			var s = this;
			while (s.ActiveChild != null) s = s.ActiveChild;
			return s;
		}

		/// <summary>Push a sub-screen as this screen's active child, replacing any
		/// existing one. It becomes the focused screen on ScreenManager's next tick.</summary>
		public void PushChild(Screen child) {
			if (child == null || child == ActiveChild) return;
			if (ActiveChild != null) RemoveChild(ActiveChild);
			child.ParentScreen = this;
			child.OpenedFrom = this;
			ActiveChild = child;
			ScreenManager.Safe(child.OnPush, child, "OnPush");
		}

		/// <summary>Remove this screen's active child, its own chain first.</summary>
		public void RemoveChild(Screen child) {
			if (child == null || ActiveChild != child) return;
			if (child.ActiveChild != null) child.RemoveChild(child.ActiveChild);
			// A throwing child still leaves: the unlink below always runs.
			ScreenManager.Forget(child);
			ScreenManager.Safe(child.OnPop, child, "OnPop");
			ScreenManager.Safe(() => Navigation.ScreenClosed(child), child, "ScreenClosed");
			child.ParentScreen = null;
			ActiveChild = null;
		}
	}
}
