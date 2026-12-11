using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.UI;
using OniAccess.UI.Announcements;
using OniAccess.UI.Graph;

namespace OniAccess.Tests {
	/// <summary>A screen whose content a test supplies.</summary>
	internal sealed class TestScreen: Screen {
		public string Name = "test";
		public System.Action<GraphBuilder> Content;
		public int Builds;
		public int BackCalls;
		public int StopsGone;
		public bool GoesToGame;
		public bool Unfocused;
		public bool Typeahead = true;
		public SearchScope Scope = SearchScope.Leaves;
		public int Depth = -1;
		public bool GroupsByRoot;
		public CrossingScope Cross = CrossingScope.WholeLevel;

		public override string Key => Name;
		public override string ScreenName => Name;
		public override bool IsActive() => true;
		public override void Build(GraphBuilder b) {
			Builds++;
			Content(b);
		}
		public override bool BackGoesToGame => GoesToGame;
		public override bool StartUnfocused => Unfocused;
		public override bool AllowsTypeahead => Typeahead;
		public override SearchScope SearchScope => Scope;
		public override int SearchDepth => Depth;
		public override bool SearchGroupsByRoot => GroupsByRoot;
		public override CrossingScope Crossing => Cross;
		public override void OnStopGone() => StopsGone++;
		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => BackCalls++);
		}
	}

	/// <summary>
	/// The navigator without the game: the clock, the frame number, the modifier keys, typed
	/// text, speech and sound are the test's. A frame is driven as the module drives it: the
	/// keys, then the focus update, then the typed characters.
	/// </summary>
	internal sealed class NavKit: IDisposable {
		/// <summary>Each line as "Kind: text", in the order spoken.</summary>
		public readonly List<string> Spoken = new List<string>();
		/// <summary>"step" or "wrap", in the order played.</summary>
		public readonly List<string> Sounds = new List<string>();
		public readonly List<string> Errors = new List<string>();
		public float Now = 100f;
		public int Frame = 1000;
		public AdjustStep Step = AdjustStep.Small;
		public bool Verbose;
		public bool ChordHeld;
		public readonly GraphNavigator Nav;
		private string _typed = "";

		public NavKit(TestScreen screen = null) {
			Navigation.Now = () => Now;
			Navigation.Frame = () => Frame;
			Navigation.Say = (text, kind) => Spoken.Add(kind + ": " + text);
			Navigation.StepOf = action => Step;
			Navigation.ChordHeld = () => ChordHeld;
			Navigation.Composing = () => false;
			Navigation.SetIme = on => { };
			Navigation.MoveSound = wrapped => Sounds.Add(wrapped ? "wrap" : "step");
			TypedText.Reset();
			TypedText.Source = () => {
				string typed = _typed;
				_typed = "";
				return typed;
			};
			TypedText.KeyDown = () => false;
			TypedText.BackspaceDown = () => false;
			Verbosity.Source = () => Verbose;
			AnnouncementRegistry.Install();
			GraphErrors.Reset();
			GraphErrors.OnError = Errors.Add;
			Navigation.Active = Nav = new GraphNavigator();
			if (screen != null) Open(screen);
		}

		public void Dispose() {
			Navigation.Active = new GraphNavigator();
			AnnouncementRegistry.Reset();
			GraphErrors.OnError = null;
			GraphErrors.Reset();
			Verbosity.Source = null;
			TypedText.Reset();
		}

		/// <summary>The screen takes the focus, and one frame passes, with
		/// <paramref name="typedThatFrame"/> typed in it.</summary>
		public void Open(TestScreen screen, string typedThatFrame = "") {
			Navigation.Attach(screen);
			Tick(typed: typedThatFrame);
		}

		/// <summary>One frame with no key: the focus update, then the typed characters.</summary>
		public void Tick(float seconds = 0.016f, string typed = "") {
			Now += seconds;
			Frame++;
			_typed = typed;
			TypedText.Tick();
			Navigation.EnsureFocus();
			Navigation.TickTypeahead();
			TypedText.EndFrame();
		}

		/// <summary>One frame in which these characters are typed.</summary>
		public void Type(string text) => Tick(typed: text);

		/// <summary>A menu key goes down. Answers whether the navigator took it.</summary>
		public bool Press(string key) => Navigation.DispatchJustPressed(new InputAction(key, () => key, InputCategory.UI));

		/// <summary>What was spoken since the last call.</summary>
		public string[] Take() {
			var lines = Spoken.ToArray();
			Spoken.Clear();
			return lines;
		}

		public string[] TakeSounds() {
			var sounds = Sounds.ToArray();
			Sounds.Clear();
			return sounds;
		}

		public string At => (string)Nav.FocusedNodeId?.StructuralKey;
	}
}
