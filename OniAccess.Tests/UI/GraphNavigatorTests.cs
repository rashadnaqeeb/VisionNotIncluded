using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.UI;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.UI {
	/// <summary>The navigator on a screen a test declares: what a key moves, what is spoken and as
	/// which kind of line, and which of the game's two menu sounds plays.</summary>
	public class GraphNavigatorTests: IDisposable {
		private NavKit _nav;

		public void Dispose() => _nav?.Dispose();

		private static ControlId Id(string key) => ControlId.Structural(key);
		private static NodeVtable Line(string text) => GraphNodes.Text(() => text);

		private static TestScreen List(params string[] lines) => new TestScreen {
			Content = b => {
				foreach (string line in lines) b.AddItem(Id(line), Line(line));
			},
		};

		// A top level of total, food (meat, bread) and fuel (coal, wood).
		private static void Goods(GraphBuilder b) {
			b.AddItem(Id("total"), Line("total"));
			b.BeginGroup(Id("food"), GraphNodes.Group(() => "food")).AddItem(Id("meat"), Line("meat")).AddItem(Id("bread"), Line("bread")).EndGroup();
			b.BeginGroup(Id("fuel"), GraphNodes.Group(() => "fuel")).AddItem(Id("coal"), Line("coal")).AddItem(Id("wood"), Line("wood")).EndGroup();
		}

		// ---- landing and moving ----

		[Fact]
		public void TheLandingOnANewScreenIsSpokenOnceAsAScreenChange() {
			_nav = new NavKit(new TestScreen {
				Content = b => {
					b.PushContext("Options");
					b.AddItem(Id("a"), Line("alpha")).AddItem(Id("b"), Line("beta"));
					b.PopContext();
				},
			});
			Assert.Equal(new[] { "ScreenChange: Options, alpha" }, _nav.Take());
			_nav.Tick();
			_nav.Tick(1f);
			Assert.Empty(_nav.Take());
		}

		[Fact]
		public void AConditionSaysItsStateFirstAndAgainWhenItChanges() {
			string state = "not met";
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("a"), GraphNodes.Condition(() => "Has astronaut", () => state)
					.WithTooltip(() => "A tooltip")).AddItem(Id("b"), Line("other")),
			});
			Assert.Equal(new[] { "ScreenChange: not met, Has astronaut, A tooltip" }, _nav.Take());
			state = "met";
			_nav.Tick(1f);
			Assert.Equal(new[] { "LiveChange: met" }, _nav.Take());
			_nav.Press("ui.down");
			Assert.Equal("b", _nav.At);
			_nav.Type("has"); // found by what it is about, not by its state
			Assert.Equal("a", _nav.At);
		}

		[Fact]
		public void DownAnswersTheKeyWithTheStepSoundAndGoesRoundWithTheClick() {
			_nav = new NavKit(List("alpha", "beta"));
			_nav.Take();
			Assert.True(_nav.Press("ui.down"));
			Assert.Equal(new[] { "KeyAnswer: beta" }, _nav.Take());
			Assert.Equal(new[] { "step" }, _nav.TakeSounds());
			_nav.Press("ui.down");
			Assert.Equal(new[] { "KeyAnswer: alpha" }, _nav.Take());
			Assert.Equal(new[] { "wrap" }, _nav.TakeSounds());
			_nav.Press("ui.up");
			Assert.Equal("beta", _nav.At);
			Assert.Equal(new[] { "wrap" }, _nav.TakeSounds());
		}

		[Fact]
		public void AListOfOneLineIsSilentOnUpAndDown() {
			_nav = new NavKit(List("alone"));
			_nav.Take();
			_nav.Press("ui.down");
			_nav.Press("ui.up");
			Assert.Empty(_nav.Take());
			Assert.Empty(_nav.TakeSounds());
		}

		[Fact]
		public void HomeReadsTheFirstLineWithTheStepSoundEvenWhenFocusIsOnIt() {
			_nav = new NavKit(List("alpha", "beta", "gamma"));
			_nav.Take();
			_nav.Press("ui.home");
			Assert.Equal(new[] { "KeyAnswer: alpha" }, _nav.Take());
			Assert.Equal(new[] { "step" }, _nav.TakeSounds());
			_nav.Press("ui.end");
			Assert.Equal(new[] { "KeyAnswer: gamma" }, _nav.Take());
			Assert.Equal(new[] { "step" }, _nav.TakeSounds());
		}

		[Fact]
		public void TabGoesRoundTheStopsWithTheClickAndIsSilentWithOneStop() {
			var screen = new TestScreen {
				Content = b => {
					b.BeginStop("left").AddItem(Id("a"), Line("alpha"));
					b.BeginStop("right").AddItem(Id("b"), Line("beta"));
				},
			};
			_nav = new NavKit(screen);
			_nav.Take();
			_nav.Press("ui.next");
			Assert.Equal(new[] { "KeyAnswer: beta" }, _nav.Take());
			Assert.Equal(new[] { "step" }, _nav.TakeSounds());
			_nav.Press("ui.next");
			Assert.Equal("a", _nav.At);
			Assert.Equal(new[] { "wrap" }, _nav.TakeSounds());
			_nav.Press("ui.prev");
			Assert.Equal("b", _nav.At);
			Assert.Equal(new[] { "wrap" }, _nav.TakeSounds());

			_nav.Dispose();
			// With one stop Tab has nowhere to go: the key is taken, and nothing is said or played.
			_nav = new NavKit(List("alpha", "beta"));
			_nav.Take();
			Assert.True(_nav.Press("ui.next"));
			Assert.Empty(_nav.Take());
			Assert.Empty(_nav.TakeSounds());
		}

		// With the verbose interface on, Tab says where the part stands among the screen's parts,
		// after the line it lands on.
		[Fact]
		public void VerboseTabSaysThePartsPosition() {
			var screen = new TestScreen {
				Content = b => {
					b.BeginStop("left").AddItem(Id("a"), Line("alpha"));
					b.BeginStop("right").AddItem(Id("b"), Line("beta"));
				},
			};
			_nav = new NavKit(screen) { Verbose = true };
			_nav.Take();
			_nav.Press("ui.next");
			Assert.Equal(new[] { "KeyAnswer: beta", "KeyAnswer: " + string.Format(STRINGS.ONIACCESS.VERBOSE.TAB_OF, 2, 2) }, _nav.Take());
			_nav.Verbose = false;
			_nav.Press("ui.next");
			Assert.Equal(new[] { "KeyAnswer: alpha" }, _nav.Take());
		}

		// ---- groups ----

		[Fact]
		public void RightGoesIntoAGroupAndLeftComesBackOutWithNoSound() {
			_nav = new NavKit(new TestScreen { Content = Goods });
			_nav.Press("ui.down");
			_nav.Take();
			_nav.TakeSounds();
			_nav.Press("ui.right");
			// The group is where the player came from: only the line is read.
			Assert.Equal(new[] { "KeyAnswer: meat" }, _nav.Take());
			_nav.Press("ui.right"); // a line with nothing under it
			Assert.Empty(_nav.Take());
			_nav.Press("ui.left");
			Assert.Equal(new[] { "KeyAnswer: food" }, _nav.Take());
			_nav.Press("ui.left"); // the top level
			Assert.Empty(_nav.Take());
			Assert.Empty(_nav.TakeSounds());
		}

		[Fact]
		public void EnterGoesIntoAGroupThatHasNoPressOfItsOwn() {
			_nav = new NavKit(new TestScreen { Content = Goods });
			_nav.Press("ui.down");
			_nav.Take();
			_nav.Press("ui.activate");
			Assert.Equal("meat", _nav.At);
			Assert.Equal(new[] { "KeyAnswer: meat" }, _nav.Take());
		}

		[Fact]
		public void DownRunsOnIntoTheNextGroupAndNamesIt() {
			_nav = new NavKit(new TestScreen { Content = Goods });
			_nav.Press("ui.down");
			_nav.Press("ui.right");
			_nav.Press("ui.down");
			_nav.Take();
			_nav.TakeSounds();
			_nav.Press("ui.down"); // bread is the last line of food
			Assert.Equal(new[] { "KeyAnswer: fuel, coal" }, _nav.Take());
			Assert.Equal(new[] { "step" }, _nav.TakeSounds());
			_nav.Press("ui.down");
			_nav.Press("ui.down"); // round from the last line of the level to its first
			Assert.Equal("meat", _nav.At);
			Assert.Equal(new[] { "step", "wrap" }, _nav.TakeSounds());
		}

		[Fact]
		public void TheGroupJumpGoesToTheFirstLineOfTheNextGroupAndIsDownOnTheTopLevel() {
			_nav = new NavKit(new TestScreen { Content = Goods });
			_nav.Press("ui.groupNext"); // top level: as Down
			Assert.Equal("food", _nav.At);
			_nav.Press("ui.right");
			_nav.Take();
			_nav.TakeSounds();
			_nav.Press("ui.groupNext");
			Assert.Equal(new[] { "KeyAnswer: fuel, coal" }, _nav.Take());
			Assert.Equal(new[] { "step" }, _nav.TakeSounds());
			_nav.Press("ui.groupNext"); // round to the first group
			Assert.Equal("meat", _nav.At);
			Assert.Equal(new[] { "wrap" }, _nav.TakeSounds());
		}

		[Fact]
		public void AFlatListLeavesTheGroupJumpAlone() {
			_nav = new NavKit(List("alpha", "beta"));
			_nav.Take();
			Assert.False(_nav.Press("ui.groupNext"));
			Assert.Equal("alpha", _nav.At);
			Assert.Empty(_nav.Take());
		}

		[Fact]
		public void MovesOnTheThirdLevelStayInsideTheSectionWhenTheScreenSaysSo() {
			// Two sections, each with stores of contents: Up and Down among the contents must
			// not leave the section.
			System.Action<GraphBuilder> content = b => {
				b.BeginGroup(Id("north"), GraphNodes.Group(() => "north"));
				b.BeginGroup(Id("bin"), GraphNodes.Group(() => "bin")).AddItem(Id("sand"), Line("sand")).EndGroup();
				b.BeginGroup(Id("tank"), GraphNodes.Group(() => "tank")).AddItem(Id("water"), Line("water")).EndGroup();
				b.EndGroup();
				b.BeginGroup(Id("south"), GraphNodes.Group(() => "south"));
				b.BeginGroup(Id("crate"), GraphNodes.Group(() => "crate")).AddItem(Id("ore"), Line("ore")).EndGroup();
				b.EndGroup();
			};
			_nav = new NavKit(new TestScreen { Content = content, Cross = CrossingScope.WithinGrandparent });
			_nav.Press("ui.right");
			_nav.Press("ui.right");
			Assert.Equal("sand", _nav.At);
			_nav.Press("ui.down");
			Assert.Equal("water", _nav.At);
			_nav.Take();
			_nav.Press("ui.down");
			Assert.Equal("sand", _nav.At); // round inside north, not on to ore
			_nav.Dispose();

			_nav = new NavKit(new TestScreen { Content = content });
			_nav.Press("ui.right");
			_nav.Press("ui.right");
			_nav.Press("ui.down");
			_nav.Press("ui.down");
			Assert.Equal("ore", _nav.At);
		}

		// ---- pressing and values ----

		[Fact]
		public void EnterSpeaksTheNewStateOnceAndAChangeFromTheGameIsALiveChange() {
			bool on = false;
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("sound"), GraphNodes.Toggle(() => "Sound", () => on, () => on = !on)),
			});
			Assert.Equal(new[] { "ScreenChange: Sound, off" }, _nav.Take());
			_nav.Press("ui.activate");
			Assert.Equal(new[] { "KeyAnswer: on" }, _nav.Take());
			_nav.Tick();
			_nav.Tick(1f);
			Assert.Empty(_nav.Take()); // the live value was just said in answer to the key
			on = false;
			_nav.Tick();
			Assert.Equal(new[] { "LiveChange: off" }, _nav.Take());
		}

		[Fact]
		public void LeftAndRightChangeAFocusedValueByTheStepTheModifiersAskFor() {
			int value = 5;
			var steps = new List<string>();
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("volume"), GraphNodes.Slider(() => "Volume", () => value.ToString(), (sign, step) => {
					steps.Add(sign + " " + step);
					value += sign;
					return true;
				})),
			});
			_nav.Take();
			_nav.Step = AdjustStep.Large;
			Assert.True(_nav.Press("ui.right"));
			_nav.Step = AdjustStep.Small;
			_nav.Press("ui.left");
			Assert.Equal(new[] { "1 Large", "-1 Small" }, steps.ToArray());
			Assert.Equal(new[] { "KeyAnswer: 6", "KeyAnswer: 5" }, _nav.Take());
		}

		[Fact]
		public void ADisabledControlIsListedAndSaysWhy() {
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("print"), GraphNodes.Button(() => "Print", () => { }, () => false, () => "Needs research")),
			});
			Assert.Equal(new[] { "ScreenChange: Print, unavailable, Needs research" }, _nav.Take());
		}

		[Fact]
		public void TheRoleWordAndThePositionAreSpokenOnlyWithTheVerboseInterfaceOn() {
			var screen = new TestScreen {
				Content = b => {
					b.AddItem(Id("dig"), GraphNodes.Button(() => "Dig", () => { }).WithTooltip(() => "Marks tiles to be dug"));
					b.AddItem(Id("mop"), GraphNodes.Button(() => "Mop", () => { }));
				},
			};
			_nav = new NavKit(screen);
			Assert.Equal(new[] { "ScreenChange: Dig, Marks tiles to be dug" }, _nav.Take());
			_nav.Verbose = true;
			_nav.Press("ui.down");
			_nav.Press("ui.up");
			// Today's order: the control's own text, the role, the tooltip, the count.
			Assert.Equal(new[] { "KeyAnswer: Mop, button, 2 of 2", "KeyAnswer: Dig, button, Marks tiles to be dug, 1 of 2" }, _nav.Take());
		}

		// ---- the game changing things ----

		[Fact]
		public void WhenTheFocusedRowGoesFocusLandsOnItsNeighbourAndSaysSo() {
			var rows = new List<string> { "alpha", "beta", "gamma" };
			_nav = new NavKit(new TestScreen {
				Content = b => {
					foreach (string row in rows) b.AddItem(Id(row), Line(row));
				},
			});
			_nav.Press("ui.down");
			_nav.Take();
			rows.Remove("beta");
			_nav.Tick(0.6f);
			Assert.Equal("gamma", _nav.At);
			Assert.Equal(new[] { "LiveChange: gamma" }, _nav.Take());
		}

		[Fact]
		public void TheIdleRebuildRunsTwiceASecondAndAKeyRebuildsAtOnce() {
			var screen = List("alpha", "beta");
			_nav = new NavKit(screen);
			int afterLanding = screen.Builds;
			for (int i = 0; i < 20; i++) _nav.Tick(0.02f); // 0.4 seconds of frames
			Assert.Equal(afterLanding, screen.Builds);
			_nav.Tick(0.2f);
			Assert.Equal(afterLanding + 1, screen.Builds);
			_nav.Press("ui.down");
			Assert.True(screen.Builds > afterLanding + 1);
		}

		[Fact]
		public void AValueThatChangesBetweenRebuildsIsStillSpokenAtOnce() {
			string amount = "5";
			var screen = new TestScreen {
				Content = b => b.AddItem(Id("water"), new NodeVtable {
					Announcements = new[] { GraphNodes.LabelPart(() => "Water"), GraphNodes.ValuePart(() => amount) },
				}),
			};
			_nav = new NavKit(screen);
			_nav.Take();
			int builds = screen.Builds;
			amount = "6";
			_nav.Tick(0.02f);
			Assert.Equal(new[] { "LiveChange: 6" }, _nav.Take());
			Assert.Equal(builds, screen.Builds);
		}

		[Fact]
		public void APressedButtonThatGoesAwayIsFollowedAfterAMomentNotAHalfSecond() {
			var rows = new List<string> { "open", "other" };
			_nav = new NavKit(new TestScreen {
				Content = b => {
					foreach (string row in rows) {
						string name = row;
						b.AddItem(Id(name), GraphNodes.Button(() => name, () => rows.Remove(name)));
					}
				},
			});
			_nav.Take();
			_nav.Press("ui.activate");
			_nav.Tick(0.02f);
			// The button may have opened a screen that is a moment in coming: where focus fell is
			// not read in front of it.
			Assert.Empty(_nav.Take());
			_nav.Tick(0.1f);
			Assert.Equal(new[] { "LiveChange: other" }, _nav.Take());
		}

		// ---- screens coming and going ----

		[Fact]
		public void FocusComingBackToAScreenReadsTheControlAloneNotItsPathAgain() {
			var first = new TestScreen {
				Name = "first",
				Content = b => {
					b.PushContext("Options");
					b.AddItem(Id("a"), Line("alpha")).AddItem(Id("b"), Line("beta"));
					b.PopContext();
				},
			};
			_nav = new NavKit(first);
			_nav.Press("ui.down");
			_nav.Open(new TestScreen { Name = "second", Content = b => b.AddItem(Id("x"), Line("over")) });
			_nav.Take();
			_nav.Open(first);
			Assert.Equal(new[] { "ScreenChange: beta" }, _nav.Take());
			Assert.Equal("b", _nav.At);
		}

		[Fact]
		public void AClosedScreenStartsAtItsTopAgain() {
			var first = List("alpha", "beta");
			_nav = new NavKit(first);
			_nav.Press("ui.down");
			_nav.Open(List("over"));
			Navigation.ScreenClosed(first);
			_nav.Take();
			_nav.Open(first);
			Assert.Equal(new[] { "ScreenChange: alpha" }, _nav.Take());
		}

		[Fact]
		public void AScreenThatStartsUnfocusedIsEnteredWithTabAndLeftWithEscape() {
			var map = new TestScreen {
				Name = "Map", Unfocused = true, GoesToGame = true,
				Content = b => b.BeginStop("hud").AddItem(Id("a"), Line("alpha")).AddItem(Id("b"), Line("beta")),
			};
			_nav = new NavKit(map);
			Assert.Empty(_nav.Take());
			Assert.False(Navigation.HasFocus);
			Assert.True(Navigation.BackGoesToGame); // nothing of the mod's to close: Escape is the game's
			Assert.False(_nav.Press("ui.down"));    // the arrows are the cursor's
			_nav.Press("ui.next");
			Assert.Equal(new[] { "KeyAnswer: alpha" }, _nav.Take());
			Assert.False(Navigation.BackGoesToGame);
			Assert.True(_nav.Press("ui.back"));
			Assert.False(Navigation.HasFocus);
			Assert.Equal(new[] { "KeyAnswer: Map" }, _nav.Take());
			Assert.Equal(0, map.BackCalls);
		}

		[Fact]
		public void OpeningAGroupWithNothingInItSaysNothing() {
			_nav = new NavKit(new TestScreen {
				Content = b => {
					b.AddItem(Id("top"), Line("top"));
					b.BeginGroup(Id("bare"), GraphNodes.Group(() => "bare")).EndGroup();
				},
			});
			_nav.Press("ui.down");
			_nav.Take();
			Assert.True(_nav.Press("ui.activate"));
			Assert.True(_nav.Press("ui.right"));
			Assert.Empty(_nav.Take());
			Assert.Equal("bare", _nav.At);
		}

		[Fact]
		public void EscapeInsideAGroupClosesTheScreenAndLeftLeavesTheGroup() {
			var screen = new TestScreen { Content = Goods };
			_nav = new NavKit(screen);
			_nav.Press("ui.down");
			_nav.Press("ui.right");
			_nav.Take();
			_nav.Press("ui.left");
			Assert.Equal(new[] { "KeyAnswer: food" }, _nav.Take());
			_nav.Press("ui.right");
			_nav.Press("ui.back");
			Assert.Equal(1, screen.BackCalls);
		}

		[Fact]
		public void EscapeInsideAGroupOfAGameScreenIsTheGames() {
			_nav = new NavKit(new TestScreen { Content = Goods, GoesToGame = true });
			_nav.Press("ui.down");
			_nav.Press("ui.right");
			Assert.True(Navigation.BackGoesToGame);
		}

		// ---- presses ----

		[Fact]
		public void APressOnADisabledButtonIsSentAndSaysUnavailable() {
			int presses = 0;
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("print"), GraphNodes.Button(() => "Print", () => presses++, () => false, () => "Needs research")),
			});
			_nav.Take();
			_nav.Press("ui.activate");
			Assert.Equal(1, presses); // the game's control refuses, with its own sound
			Assert.Equal(new[] { "KeyAnswer: unavailable, Needs research" }, _nav.Take());
		}

		// The skills screen's Assign: what the press did is its answer, and a press that is not
		// sent says why, even after one that was.
		[Fact]
		public void AButtonThatIsNotPressedWhileDisabledSaysWhyInPlaceOfItsAnswer() {
			bool enabled = true;
			string did = null;
			var assign = GraphNodes.Button(() => "Assign", () => did = "Assigned", () => enabled, () => "No empty slots", pressWhenDisabled: false)
				.Answer(() => did);
			_nav = new NavKit(new TestScreen { Content = b => b.AddItem(Id("assign"), assign) });
			_nav.Press("ui.activate");
			enabled = false;
			_nav.Take();
			_nav.Press("ui.activate");
			Assert.Equal(new[] { "KeyAnswer: unavailable, No empty slots" }, _nav.Take());
		}

		[Fact]
		public void AButtonThatDisablesItselfByThePressSaysUnavailableOnce() {
			bool enabled = true;
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("apply"), GraphNodes.Button(() => "Apply", () => enabled = false, () => enabled)),
			});
			_nav.Take();
			_nav.Press("ui.activate");
			_nav.Tick();
			_nav.Tick(1f);
			Assert.Equal(new[] { "KeyAnswer: unavailable" }, _nav.Take());
		}

		[Theory]
		[InlineData("Auto|selected|3", "Auto|selected|4", "4")]
		// A part that went blank: the line as it is now.
		[InlineData("Auto|selected|3", "Auto||4", "Auto, 4")]
		[InlineData("Auto|selected", "Auto|", "Auto")]
		[InlineData("Auto|on", "Auto|on", null)]
		public void APressIsAnsweredWithWhatItChangedOnTheLine(string before, string now, string answer) {
			Assert.Equal(answer, GraphNavigator.Changed(new List<string>(before.Split('|')), new List<string>(now.Split('|'))));
		}

		// A stand-in for a Unity object the game can destroy.
		private sealed class Destroyable {
			public bool Destroyed;
		}

		[Fact]
		public void AControlTheGameDestroysUnderFocusIsNotReadBeforeTheNextRender() {
			var old = new Destroyable();
			var rebuilt = new Destroyable();
			var prev = GraphNavigator.Destroyed;
			GraphNavigator.Destroyed = o => o is Destroyable d && d.Destroyed;
			try {
				Func<Destroyable, NodeVtable> slider = d => {
					var node = GraphNodes.Text(() => "Flow")
						.WithValue(() => d.Destroyed ? throw new NullReferenceException("destroyed slider") : "5 kg");
					node.Target = d; // as every control node's target is its control
					return node;
				};
				// The identity is the panel's, which the game keeps: only the control is made anew.
				var panel = new Destroyable();
				_nav = new NavKit(new TestScreen {
					Content = b => b.AddItem(ControlId.Referenced(panel, "flow"), slider(old.Destroyed ? rebuilt : old)),
				});
				_nav.Take();
				_nav.Tick(0.6f); // past an idle render: the frames after it read the kept render
				old.Destroyed = true; // the game makes the panel again, between two renders
				_nav.Tick();
				_nav.Tick();
				Assert.Empty(_nav.Errors);
				Assert.Equal("Flow, 5 kg", _nav.Nav.FocusedText());
				Assert.Empty(_nav.Errors);
			} finally {
				GraphNavigator.Destroyed = prev;
			}
		}

		[Fact]
		public void AStepAtTheEndOfASliderSaysNothing() {
			int value = 9;
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("s"), GraphNodes.Slider(() => "Volume", () => value.ToString(), (sign, step) => {
					int to = Math.Max(0, Math.Min(10, value + sign));
					bool moved = to != value;
					value = to;
					return moved; // the boundary sound is the caller's, as Set.Slider plays it
				})),
			});
			_nav.Take();
			_nav.Press("ui.right");
			Assert.Equal(new[] { "KeyAnswer: 10" }, _nav.Take());
			_nav.Press("ui.right");
			_nav.Tick();
			Assert.Empty(_nav.Take());
			// Enter still reads the value, and a step back says it.
			_nav.Press("ui.activate");
			Assert.Equal(new[] { "KeyAnswer: 10" }, _nav.Take());
			_nav.Press("ui.left");
			Assert.Equal(new[] { "KeyAnswer: 9" }, _nav.Take());
		}

		private sealed class StateBox {
			public string Text;
		}

		[Fact]
		public void APressThatSwapsTheControlUnderTheLineIsAnsweredOnce() {
			// The suit dock's request: one line over two of the game's buttons, which the press swaps.
			// Each button reads its own text, so the old line keeps saying "Deliver Suit" until the
			// next render puts the line over the other button.
			var request = new StateBox { Text = "Deliver Suit" };
			var cancel = new StateBox { Text = "Cancel Request" };
			bool requested = false;
			_nav = new NavKit(new TestScreen {
				Content = b => {
					var button = requested ? cancel : request;
					var node = GraphNodes.Button(() => button.Text, () => requested = true).LiveLabel();
					node.Target = button;
					b.AddItem(Id("suit request"), node);
				},
			});
			_nav.Take();
			_nav.Press("ui.activate");
			_nav.Tick();
			_nav.Tick();
			_nav.Tick(0.6f);
			Assert.Equal(new[] { "KeyAnswer: Cancel Request" }, _nav.Take());
		}

		[Fact]
		public void APressThatBlanksALivePartSaysTheLineOnce() {
			bool selected = true;
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("a"), GraphNodes.ChoiceOption(() => "Option A", () => selected, () => selected = false)
					.WithTooltip(() => "Picks A")),
			});
			_nav.Take();
			_nav.Press("ui.activate");
			_nav.Tick();
			var said = _nav.Take();
			Assert.Equal(1, said.Length);
			Assert.DoesNotContain("Option A, Option A", said[0]);
			Assert.StartsWith("KeyAnswer: Option A", said[0]);
		}

		[Fact]
		public void EnterOnADisabledDropdownSaysUnavailable() {
			bool opened = false;
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("d"), GraphNodes.Dropdown(() => "Mode", () => "Fast", () => opened = true, () => false)),
			});
			_nav.Take();
			_nav.Press("ui.activate");
			Assert.False(opened);
			Assert.Equal(new[] { "KeyAnswer: unavailable" }, _nav.Take());
		}

		[Fact]
		public void WhatAPressChangesOnItsLineLaterIsSpokenAsTheGamesChange() {
			string label = "Save";
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("save"), GraphNodes.Button(() => label, () => { })),
			});
			_nav.Take();
			_nav.Press("ui.activate");
			_nav.Tick(1f);
			Assert.Empty(_nav.Take());
			label = "Saved"; // the game's work finished after the moment of the press
			_nav.Tick(0.2f);
			Assert.Equal(new[] { "LiveChange: Saved" }, _nav.Take());
			label = "Save";
			_nav.Tick(0.2f);
			Assert.Empty(_nav.Take()); // only the first change answers the press
		}

		[Fact]
		public void TheOtherPartsAPressChangesAreSaidWithItsAnswer() {
			bool on = false;
			int count = 0;
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("t"), GraphNodes.Toggle(() => "Auto", () => on, () => { on = !on; count++; })
					.WithValue(() => count + " uses")),
			});
			_nav.Take();
			_nav.Press("ui.activate");
			_nav.Tick();
			var said = _nav.Take();
			Assert.Equal(1, said.Length);
			Assert.Contains("1 uses", said[0]);
		}

		[Fact]
		public void EnterOnAPickerGoesToTheNextOptionAndEnterOnASliderReadsItAgain() {
			int at = 0;
			string[] options = { "Above", "Below" };
			_nav = new NavKit(new TestScreen {
				Content = b => {
					b.AddItem(Id("p"), GraphNodes.Picker(() => "Activate if", () => options[at], sign => at = (at + sign + 2) % 2));
					b.AddItem(Id("s"), GraphNodes.Slider(() => "Threshold", () => "50%", (sign, step) => true));
				},
			});
			_nav.Take();
			_nav.Press("ui.activate");
			Assert.Equal(1, at);
			Assert.Equal(new[] { "KeyAnswer: Below" }, _nav.Take());
			_nav.Press("ui.down");
			_nav.Take();
			_nav.Press("ui.activate");
			Assert.Equal(new[] { "KeyAnswer: 50%" }, _nav.Take());
		}

		[Fact]
		public void APressThatRelabelsItsButtonSaysTheNewLabelOnce() {
			bool enabled = true;
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("power"), GraphNodes.Button(() => enabled ? "Disable Building" : "Enable Building", () => enabled = !enabled)),
			});
			_nav.Take();
			_nav.Press("ui.activate");
			Assert.Equal(new[] { "KeyAnswer: Enable Building" }, _nav.Take());
			_nav.Tick();
			_nav.Tick(0.6f);
			Assert.Empty(_nav.Take());
		}

		[Fact]
		public void APressThatChangesItsLinesValueSaysItOnceAsTheKeysAnswer() {
			string colour = "Red";
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("cell"), GraphNodes.Button(() => "Pixel 1", () => colour = "Blue").WithValue(() => colour)),
			});
			_nav.Take();
			_nav.Press("ui.activate");
			Assert.Equal(new[] { "KeyAnswer: Blue" }, _nav.Take());
			_nav.Tick();
			_nav.Tick(0.6f);
			Assert.Empty(_nav.Take()); // the live watch does not say it again
		}

		[Fact]
		public void AChangeTheGameMakesAFewFramesAfterThePressIsStillItsAnswer() {
			string label = "Wrangle";
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("w"), GraphNodes.Button(() => label, () => { })),
			});
			_nav.Take();
			_nav.Press("ui.activate");
			_nav.Tick();
			label = "Cancel Wrangle";
			_nav.Tick();
			Assert.Equal(new[] { "KeyAnswer: Cancel Wrangle" }, _nav.Take());
		}

		[Fact]
		public void APressThatChangesNothingLeavesTheLiveWatchAlone() {
			string stock = "5";
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("buy"), GraphNodes.Button(() => "Buy", () => { }).WithValue(() => stock)),
			});
			_nav.Take();
			_nav.Press("ui.activate");
			_nav.Tick(0.7f); // the moment for the press's own answer has passed
			stock = "4";
			_nav.Tick();
			Assert.Equal(new[] { "LiveChange: 4" }, _nav.Take());
		}

		[Fact]
		public void ALabelThatChangesWithNoPressIsNotSpoken() {
			string label = "Uptime 5%";
			_nav = new NavKit(new TestScreen { Content = b => b.AddItem(Id("u"), GraphNodes.Button(() => label, () => { })) });
			_nav.Take();
			label = "Uptime 6%";
			_nav.Tick(0.6f);
			Assert.Empty(_nav.Take());
		}

		[Fact]
		public void AScreensOwnKeyRunsOnTheFocusedLineAndSaysItsState() {
			var pinned = new HashSet<string>();
			_nav = new NavKit(new TestScreen {
				Content = b => {
					foreach (string name in new[] { "water", "algae" }) {
						string row = name;
						b.AddItem(Id(row), GraphNodes.Text(() => row).On("test.pin",
							() => { if (!pinned.Add(row)) pinned.Remove(row); },
							() => pinned.Contains(row) ? "pinned" : "unpinned"));
					}
					b.AddItem(Id("total"), GraphNodes.Text(() => "total"));
				},
			});
			_nav.Press("ui.down");
			_nav.Take();
			Assert.True(Navigation.RunKey("test.pin"));
			Assert.True(pinned.Contains("algae"));
			Assert.Equal(new[] { "KeyAnswer: pinned" }, _nav.Take());
			// A line with nothing for the key leaves it to the caller.
			_nav.Press("ui.down");
			Assert.False(Navigation.RunKey("test.pin"));
			Assert.False(Navigation.RunKey("test.other"));
		}

		[Fact]
		public void ALabelThatEndsInAColonLeadsIntoItsValueWithoutAComma() {
			_nav = new NavKit(new TestScreen {
				Content = b => {
					b.AddItem(Id("t"), GraphNodes.Slider(() => "Threshold:", () => "1000 g", (sign, step) => true));
					b.AddItem(Id("m"), GraphNodes.Slider(() => "<b>Mode:</b>", () => "Below", (sign, step) => true).WithTooltip(() => "Sends green"));
					b.AddItem(Id("n"), GraphNodes.Slider(() => "Name", () => "5", (sign, step) => true));
				},
			});
			// The colon is judged as spoken: here, with the bold tag gone.
			GraphAnnouncer.SpokenForm = OniAccess.Speech.TextFilter.FilterForSpeech;
			try {
				_nav.Press("ui.down");
				_nav.Press("ui.down");
				Assert.Equal(new[] {
					"ScreenChange: Threshold: 1000 g",
					"KeyAnswer: <b>Mode:</b> Below, Sends green",
					"KeyAnswer: Name, 5",
				}, _nav.Take());
				_nav.Press("ui.up");
				Assert.Equal("<b>Mode:</b> Below. Sends green", _nav.Nav.FocusedText()); // line review joins the same way
			} finally {
				GraphAnnouncer.SpokenForm = null;
			}
		}

		[Fact]
		public void FocusComingBackToALineThePlayerHasJustHeardIsQuiet() {
			// A cancelled text edit: "Cancelled, Higbo" was the answer; the field's line is not
			// read again when the edit's screen goes.
			var parent = new TestScreen { Name = "parent", Content = b => { b.AddItem(Id("name"), Line("Rename, Higbo")); b.AddItem(Id("b"), Line("beta")); } };
			var edit = new TestScreen { Name = "", Content = b => { } };
			_nav = new NavKit(parent);
			_nav.Take();
			_nav.Open(edit);
			Navigation.FocusNode(Id("name"), quiet: true, on: parent);
			_nav.Open(parent);
			_nav.Tick();
			Assert.Empty(_nav.Take());
			Assert.Equal("name", _nav.At);
			// Without the request (a confirmed edit) the line is read once, with its new text.
			_nav.Open(edit);
			_nav.Open(parent);
			_nav.Tick();
			Assert.Equal(new[] { "ScreenChange: Rename, Higbo" }, _nav.Take());
		}

		[Fact]
		public void AQuietRequestOutlivesTheMomentNoScreenHasTheFocus() {
			// The screen manager holds focus for a moment as a screen closes, with no screen
			// attached; the cancelled edit's request for the line under it waits through that.
			var parent = new TestScreen { Name = "parent", Content = b => { b.AddItem(Id("name"), Line("Rename, Higbo")); b.AddItem(Id("b"), Line("beta")); } };
			var edit = new TestScreen { Name = "", Content = b => { } };
			_nav = new NavKit(parent);
			_nav.Take();
			_nav.Open(edit);
			Navigation.FocusNode(Id("name"), quiet: true, on: parent);
			Navigation.Attach(null);
			_nav.Tick();
			_nav.Open(parent);
			_nav.Tick();
			Assert.Empty(_nav.Take());
			Assert.Equal("name", _nav.At);
			// A request for a screen that closes goes with it.
			_nav.Open(edit);
			Navigation.FocusNode(Id("b"), on: parent);
			_nav.Nav.ScreenClosed(parent);
			_nav.Open(parent);
			_nav.Tick();
			Assert.Equal("name", _nav.At);
		}

		[Fact]
		public void AFocusRequestMadeForAScreenBeforeItHasTheFocusIsKept() {
			var parent = new TestScreen { Name = "parent", Content = b => { b.AddItem(Id("a"), Line("alpha")); b.AddItem(Id("b"), Line("beta")); } };
			var child = new TestScreen { Name = "child", Content = b => b.AddItem(Id("c"), Line("gamma")) };
			_nav = new NavKit(parent);
			_nav.Open(child);
			_nav.Take();
			// The child, closing, says where its parent should land.
			Navigation.FocusNode(Id("b"), on: parent);
			_nav.Open(parent);
			Assert.Equal("b", _nav.At);
			// A request with no screen named does not outlive the screen it was made on.
			Navigation.FocusNode(Id("a"));
			_nav.Open(child);
			_nav.Open(parent);
			Assert.Equal("b", _nav.At);
		}

		// The screen over it is rendered, and moves, between the request and its closing.
		[Theory]
		[InlineData("node")]
		[InlineData("stop")]
		[InlineData("quiet")]
		public void AFocusRequestForAnotherScreenWaitsThroughTheAttachedOnesRenders(string kind) {
			var parent = new TestScreen { Name = "parent", Content = b => { b.AddItem(Id("a"), Line("alpha")); b.BeginStop("second"); b.AddItem(Id("b"), Line("beta")); } };
			bool more = true;
			var child = new TestScreen { Name = "child", Content = b => { if (more) b.AddItem(Id("c"), Line("gamma")); b.AddItem(Id("b"), Line("delta")); } };
			_nav = new NavKit(parent);
			_nav.Open(child);
			if (kind == "stop") Navigation.FocusStop("second", on: parent);
			else Navigation.FocusNode(Id("b"), quiet: kind == "quiet", on: parent);
			_nav.Take();
			more = false; // the child's line goes: focus moves there by itself, and is read
			_nav.Tick(1f);
			Assert.Equal(new[] { "LiveChange: delta" }, _nav.Take());
			_nav.Open(parent);
			Assert.Equal("b", _nav.At);
			Assert.Equal(kind == "quiet" ? new string[0] : new[] { "ScreenChange: beta" }, _nav.Take());
		}

		[Fact]
		public void ATooltipGivenToANodeReplacesTheOneItHad() {
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("dig"), GraphNodes.Button(() => "Dig", () => { })
					.WithTooltip(() => "first").WithTooltip(() => "second").WithValue(() => "3 orders")),
			});
			Assert.Equal(new[] { "ScreenChange: Dig, 3 orders, second" }, _nav.Take());
		}

		// ---- failures ----

		[Fact]
		public void ABuildThatThrowsIsReportedOnceAndTheFrameGoesOn() {
			_nav = new NavKit(new TestScreen { Content = b => throw new InvalidOperationException("no view") });
			_nav.Tick();
			_nav.Tick(1f);
			Assert.Equal(1, _nav.Errors.Count);
			Assert.True(_nav.Errors[0].Contains("no view"), _nav.Errors[0]);
			Assert.False(_nav.Press("ui.down"));
		}

		[Fact]
		public void AHandlerThatThrowsIsReportedAndTheKeyCountsAsTaken() {
			_nav = new NavKit(new TestScreen {
				Content = b => b.AddItem(Id("bad"), GraphNodes.Button(() => "Bad", () => throw new InvalidOperationException("gone"))),
			});
			Assert.True(_nav.Press("ui.activate"));
			Assert.True(_nav.Errors.Count == 1 && _nav.Errors[0].Contains("ui.activate") && _nav.Errors[0].Contains("gone"), string.Join(" | ", _nav.Errors));
		}

		// ---- line review ----

		[Fact]
		public void TheReviewTextPutsTheTooltipAndTheCountOnLinesOfTheirOwn() {
			string amount = "5";
			_nav = new NavKit(new TestScreen {
				Content = b => {
					b.AddItem(Id("water"), new NodeVtable {
						ControlType = ControlTypes.Button,
						Announcements = new[] { GraphNodes.LabelPart(() => "Water"), GraphNodes.ValuePart(() => amount), GraphNodes.TooltipPart(() => "Clean and cold") },
					});
					b.AddItem(Id("sand"), Line("Sand"));
				},
			});
			Assert.Equal("Water, 5. Clean and cold", Navigation.FocusedText());
			object identity = Navigation.FocusedIdentity;
			amount = "6"; // read live, and the same control
			Assert.Equal("Water, 6. Clean and cold", Navigation.FocusedText());
			Assert.True(identity.Equals(Navigation.FocusedIdentity));
			_nav.Verbose = true;
			Assert.Equal("Water, 6, button. Clean and cold. 1 of 2", Navigation.FocusedText());
			_nav.Press("ui.down");
			Assert.False(identity.Equals(Navigation.FocusedIdentity));
			_nav.Dispose();
			_nav = null;
			Assert.Null(Navigation.FocusedText());
			Assert.Null(Navigation.FocusedIdentity);
		}

		// ---- lines that landing selects ----

		// Lines that landing selects, over a "game" that keeps one selected and lists its details.
		private sealed class Selector {
			public string Selected = "alpha";
			public bool Ready = true, Takes = true;
			public readonly List<string> Presses = new List<string>();

			public void Build(GraphBuilder b) {
				b.BeginStop("list");
				foreach (string line in new[] { "alpha", "beta", "gamma" }) {
					string name = line;
					var node = GraphNodes.ChoiceOption(() => name, () => Selected == name, () => { });
					node.Chosen = () => Selected == name;
					node.Choose = () => {
						if (!Ready) return false;
						Presses.Add(name);
						if (Takes) Selected = name;
						return true;
					};
					b.AddItem(Id(name), node);
				}
				b.BeginStop("details").AddItem(Id("of " + Selected), Line("details of " + Selected));
			}
		}

		[Fact]
		public void LandingOnASelectorSelectsItOnceAndSaysOnlyItsLine() {
			var game = new Selector();
			_nav = new NavKit(new TestScreen { Content = game.Build });
			_nav.Tick(1f);
			Assert.Empty(game.Presses); // the one the game has selected is not pressed
			_nav.Take();
			_nav.Press("ui.down");
			_nav.Tick();
			_nav.Tick(1f);
			Assert.Equal(new[] { "beta" }, game.Presses.ToArray());
			Assert.Equal(new[] { "KeyAnswer: beta" }, _nav.Take());
			// The other part shows it, and coming back to it presses nothing.
			_nav.Press("ui.next");
			Assert.Equal("of beta", _nav.At);
			_nav.Tick();
			_nav.Press("ui.prev");
			_nav.Tick();
			Assert.Equal(new[] { "beta" }, game.Presses.ToArray());
		}

		[Fact]
		public void ALandingTheScreenAsksForSelectsWithoutSayingSelected() {
			var game = new Selector();
			_nav = new NavKit(new TestScreen { Content = game.Build });
			_nav.Take();
			Navigation.FocusNode(Id("gamma"), byKey: true);
			_nav.Tick();
			_nav.Tick();
			Assert.Equal("gamma", game.Selected);
			Assert.Equal(new[] { "KeyAnswer: gamma" }, _nav.Take());
		}

		[Fact]
		public void ASelectorWhoseControlIsNotThereYetIsPressedWhenItIs() {
			var game = new Selector { Ready = false };
			_nav = new NavKit(new TestScreen { Content = game.Build });
			_nav.Press("ui.down");
			_nav.Tick();
			_nav.Tick();
			game.Ready = true;
			_nav.Tick();
			Assert.Equal(new[] { "beta" }, game.Presses.ToArray());
			Assert.Empty(_nav.Errors);
		}

		[Fact]
		public void AKeyRightAfterALandingFindsTheLineSelected() {
			var game = new Selector();
			_nav = new NavKit(new TestScreen { Content = game.Build });
			_nav.Type("g"); // lands after the frame's focus update
			_nav.Press("ui.next");
			Assert.Equal("of gamma", _nav.At);
		}

		[Fact]
		public void ASelectorThatDoesNotTakeIsPressedOnceAndReported() {
			var game = new Selector { Takes = false };
			_nav = new NavKit(new TestScreen { Content = game.Build });
			_nav.Press("ui.down");
			for (int i = 0; i < 5; i++) _nav.Tick(0.3f);
			Assert.Equal(new[] { "beta" }, game.Presses.ToArray());
			Assert.Single(_nav.Errors);
			// Another landing tries again.
			_nav.Press("ui.down");
			_nav.Tick();
			Assert.Equal(new[] { "beta", "gamma" }, game.Presses.ToArray());
		}
	}
}
