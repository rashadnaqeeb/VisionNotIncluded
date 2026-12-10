using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.Graph {
	public class GraphAnnouncerTests {
		private static GraphNode Node(string label, GraphNode parent = null) => new GraphNode {
			Id = ControlId.Structural(label),
			Vtable = new NodeVtable { Announcements = new[] { NodeAnnouncement.Static(label) } },
			Parent = parent,
		};

		private static GraphNode Context(string label, string role = null, GraphNode parent = null) => new GraphNode {
			Id = ControlId.Structural("ctx:" + label),
			Vtable = new NodeVtable {
				Announcements = role == null
					? new[] { NodeAnnouncement.Static(label) }
					: new[] { NodeAnnouncement.Static(label), NodeAnnouncement.Static(role) },
			},
			Parent = parent,
			Focusable = false,
		};

		[Fact]
		public void EntryFromNothingReadsFullChain() {
			var options = Context("Options");
			var list = Context("Difficulty settings", "list", options);
			var node = Node("Normal, radio button, selected", list);

			Assert.Equal("Options, Difficulty settings, list, Normal, radio button, selected",
				GraphAnnouncer.ComposeFull(node));
		}

		[Fact]
		public void SiblingMoveReadsLeafOnly() {
			var list = Context("Difficulty settings", "list");
			var from = Node("Easy", list);
			var to = Node("Hard", list);

			Assert.Equal("Hard", GraphAnnouncer.Compose(from, to));
		}

		[Fact]
		public void EnteringNestedContextReadsEnteredLevels() {
			var outer = Context("Options");
			var from = Node("Back", outer);
			var list = Context("Difficulty settings", "list", outer);
			var to = Node("Normal", list);

			Assert.Equal("Difficulty settings, list, Normal", GraphAnnouncer.Compose(from, to));
		}

		[Fact]
		public void AscendReadsLeafOnly() {
			var outer = Context("Options");
			var list = Context("Difficulty settings", "list", outer);
			var from = Node("Normal", list);
			var to = Node("Back", outer);

			Assert.Equal("Back", GraphAnnouncer.Compose(from, to));
		}

		[Fact]
		public void DescendingFromGroupOntoItsChildReadsChildOnly() {
			// The group is ON the child's chain AND is the from-node: the prefix swallows it
			// (stepping into your own group never re-announces the group).
			var group = Node("Combat");
			group.Expandable = true;
			group.Expanded = true;
			var child = Node("Auto pause on combat start, toggle, on", group);

			Assert.Equal("Auto pause on combat start, toggle, on", GraphAnnouncer.Compose(group, child));
		}

		[Fact]
		public void EnteringAGroupFromOutsideReadsTheGroup() {
			var group = Node("Combat");
			group.Expandable = true;
			group.Expanded = true;
			var child = Node("Auto pause on combat start, toggle, on", group);
			var elsewhere = Node("Tabs");

			Assert.Equal("Combat, Auto pause on combat start, toggle, on",
				GraphAnnouncer.Compose(elsewhere, child));
		}

		[Fact]
		public void ExpandedStateWordAppendsToGroups() {
			var group = Node("Combat");
			group.Expandable = true;
			group.Expanded = false;
			try {
				GraphAnnouncer.ExpandedStateText = e => e ? "expanded" : "collapsed";
				Assert.Equal("Combat, collapsed", GraphAnnouncer.ComposeFull(group));
				group.Expanded = true;
				Assert.Equal("Combat, expanded", GraphAnnouncer.ComposeFull(group));
				group.Vtable.SpeaksOwnExpansion = true; // adapter nodes carry their own state word
				Assert.Equal("Combat", GraphAnnouncer.ComposeFull(group));
			} finally { GraphAnnouncer.ExpandedStateText = null; }
		}

		[Fact]
		public void DuplicateContainerLabelIsSkipped() {
			// A "Game difficulty" section wrapping the "Game difficulty" control: the section stays silent.
			var section = Context("Game difficulty");
			var to = Node("Game difficulty, menu button", section);
			Assert.Equal("Game difficulty, menu button", GraphAnnouncer.ComposeFull(to));

			// But a control that merely STARTS with different text keeps its container.
			var other = Node("Game difficulty presets, menu button", Context("Game difficulty"));
			Assert.Equal("Game difficulty, Game difficulty presets, menu button",
				GraphAnnouncer.ComposeFull(other));
		}

		private static readonly ControlType TestButton = new ControlType {
			Key = "button",
			Order = new[] { AnnouncementKinds.Label, AnnouncementKinds.Role, AnnouncementKinds.Value, AnnouncementKinds.Enabled, AnnouncementKinds.Position },
			Common = () => new[] { new NodeAnnouncement(() => "button", kind: AnnouncementKinds.Role) },
		};

		private static GraphNode TypedNode(ControlType type, params NodeAnnouncement[] parts) => new GraphNode {
			Id = ControlId.Structural("typed"),
			Vtable = new NodeVtable { ControlType = type, Announcements = parts },
		};

		[Fact]
		public void ControlTypeSuppliesRoleAndOrdering() {
			// Parts declared out of order: the type's kind order sorts them; the common role merges in.
			var node = TypedNode(TestButton,
				new NodeAnnouncement(() => "on", kind: AnnouncementKinds.Value),
				new NodeAnnouncement(() => "Hold position", kind: AnnouncementKinds.Label));

			Assert.Equal("Hold position, button, on", GraphAnnouncer.ComposeFull(node));
		}

		[Fact]
		public void NodePartOverridesCommonOfSameKind() {
			var node = TypedNode(TestButton,
				new NodeAnnouncement(() => "Continue", kind: AnnouncementKinds.Label),
				new NodeAnnouncement(() => "menu button", kind: AnnouncementKinds.Role));

			Assert.Equal("Continue, menu button", GraphAnnouncer.ComposeFull(node));
		}

		[Fact]
		public void KindlessPartsKeepDeclarationOrderAfterKnownKinds() {
			var node = TypedNode(TestButton,
				new NodeAnnouncement(() => "custom one"),
				new NodeAnnouncement(() => "Continue", kind: AnnouncementKinds.Label),
				new NodeAnnouncement(() => "custom two"));

			Assert.Equal("Continue, button, custom one, custom two", GraphAnnouncer.ComposeFull(node));
		}

		[Fact]
		public void PartFilterDropsParts() {
			var node = TypedNode(TestButton,
				new NodeAnnouncement(() => "Continue", kind: AnnouncementKinds.Label));
			try {
				GraphAnnouncer.PartFilter = (type, part) => part.Kind != AnnouncementKinds.Role;
				Assert.Equal("Continue", GraphAnnouncer.ComposeFull(node));
			} finally { GraphAnnouncer.PartFilter = null; }
		}

		[Fact]
		public void LeafTextJoinsAnnouncementParts() {
			var node = new GraphNode {
				Id = ControlId.Structural("x"),
				Vtable = new NodeVtable {
					Announcements = new[] {
						NodeAnnouncement.Static("Hold position"),
						NodeAnnouncement.Static("toggle"),
						new NodeAnnouncement(() => "on", live: true),
						new NodeAnnouncement(() => null), // empty at speak time: silent
					},
				},
			};
			Assert.Equal("Hold position, toggle, on", GraphAnnouncer.ComposeFull(node));
		}

		[Fact]
		public void TransitionLabelLeads() {
			var from = Node("A");
			var to = Node("B");
			Assert.Equal("next column, B", GraphAnnouncer.Compose(from, to, "next column"));
		}

		[Fact]
		public void ContextChangeAtSameDepthReadsNewLevel() {
			var from = Node("Wood", Context("Raw materials", "table"));
			var to = Node("Planks", Context("Building materials", "table"));

			Assert.Equal("Building materials, table, Planks", GraphAnnouncer.Compose(from, to));
		}

		private static NodeAnnouncement Part(string text, string kind) => new NodeAnnouncement(() => text, kind: kind);

		[Fact]
		public void AHintIsSpokenLastAndOnlyOnEnteringItsLevel() {
			var section = new GraphNode {
				Id = ControlId.Structural("ctx:Vents"),
				Vtable = new NodeVtable { Announcements = new[] { Part("Vents", AnnouncementKinds.Label), Part("Where gas leaves the room", AnnouncementKinds.Hint) } },
				Focusable = false,
			};
			var first = Node("Gas vent", section);
			var second = Node("High pressure vent", section);

			Assert.Equal("Vents, Gas vent, Where gas leaves the room", GraphAnnouncer.Compose(null, first));
			Assert.Equal("High pressure vent", GraphAnnouncer.Compose(first, second));
		}

		[Fact]
		public void AHintTheControlHasJustSaidIsNotRepeated() {
			var section = new GraphNode {
				Id = ControlId.Structural("ctx:Vents"),
				Vtable = new NodeVtable { Announcements = new[] { Part("Vents", AnnouncementKinds.Label), Part("Where gas leaves the room", AnnouncementKinds.Hint) } },
				Focusable = false,
			};
			var node = new GraphNode {
				Id = ControlId.Structural("vent"),
				Vtable = new NodeVtable { Announcements = new[] { Part("Gas vent", AnnouncementKinds.Label), Part("Where gas leaves the room", AnnouncementKinds.Tooltip) } },
				Parent = section,
			};

			Assert.Equal("Vents, Gas vent, Where gas leaves the room", GraphAnnouncer.Compose(null, node));
		}

		[Fact]
		public void AHintWhoseWordsOnlyAppearInsideTheLineIsSpoken() {
			var section = new GraphNode {
				Id = ControlId.Structural("ctx:Vents"),
				Vtable = new NodeVtable { Announcements = new[] { Part("Vents", AnnouncementKinds.Label), Part("Gas", AnnouncementKinds.Hint) } },
				Focusable = false,
			};
			var node = Node("Gas vent", section);
			Assert.Equal("Vents, Gas vent, Gas", GraphAnnouncer.Compose(null, node));
		}

		[Fact]
		public void ATooltipThatRepeatsTheLineIsDropped() {
			GraphNode With(string tooltip) => new GraphNode {
				Id = ControlId.Structural("n"),
				Vtable = new NodeVtable { Announcements = new[] { Part("Gas vent", AnnouncementKinds.Label), Part(tooltip, AnnouncementKinds.Tooltip) } },
			};

			Assert.Equal("Gas vent", GraphAnnouncer.LeafText(With("gas vent")));
			Assert.Equal("Gas vent, Releases gas", GraphAnnouncer.LeafText(With("Releases gas")));
		}

		[Fact]
		public void TextsAreComparedAsTheyWillBeSpoken() {
			var node = new GraphNode {
				Id = ControlId.Structural("n"),
				Vtable = new NodeVtable { Announcements = new[] { Part("<b>Gas</b> vent", AnnouncementKinds.Label), Part("Gas <i>vent</i>", AnnouncementKinds.Tooltip) } },
			};
			Assert.Equal("<b>Gas</b> vent, Gas <i>vent</i>", GraphAnnouncer.LeafText(node));

			GraphAnnouncer.SpokenForm = text => text.Replace("<b>", "").Replace("</b>", "").Replace("<i>", "").Replace("</i>", "");
			try {
				// The tooltip goes; what is spoken is left as the game wrote it.
				Assert.Equal("<b>Gas</b> vent", GraphAnnouncer.LeafText(node));
			} finally {
				GraphAnnouncer.SpokenForm = null;
			}
		}

		[Fact]
		public void TabOntoALineInAnOpenGroupSaysTheGroupItIsIn() {
			var group = Node("Storage");
			group.Expandable = true;
			group.Expanded = true;
			group.StopKey = "list";
			var line = Node("Sand", group);
			line.StopKey = "list";
			var elsewhere = Node("Close");
			elsewhere.StopKey = "buttons";

			// From another part of the screen, as from nothing: the player hears where they are.
			Assert.Equal("Storage, Sand", GraphAnnouncer.Compose(elsewhere, line));
			Assert.Equal("Storage, Sand", GraphAnnouncer.Compose(null, line));
		}

		[Fact]
		public void APositionPartIsNeverInFrontOfWhatItIsThePositionOf() {
			var type = new ControlType { Key = "cell", Order = new[] { AnnouncementKinds.Position, AnnouncementKinds.Label } };
			var node = new GraphNode {
				Id = ControlId.Structural("n"),
				Vtable = new NodeVtable {
					ControlType = type,
					Announcements = new[] { Part("row 2", AnnouncementKinds.Position), Part("Oxygen", AnnouncementKinds.Label), new NodeAnnouncement(() => "custom") },
				},
			};
			Assert.Equal("Oxygen, custom, row 2", GraphAnnouncer.LeafText(node));
		}

		[Fact]
		public void LeafTextCanLeaveOneKindOut() {
			var node = new GraphNode {
				Id = ControlId.Structural("n"),
				Vtable = new NodeVtable { Announcements = new[] { Part("Launch", AnnouncementKinds.Label), Part("disabled", AnnouncementKinds.Enabled) } },
			};
			Assert.Equal("Launch", GraphAnnouncer.LeafText(node, AnnouncementKinds.Enabled));
			Assert.Equal("Launch, disabled", GraphAnnouncer.LeafText(node));
		}

		[Fact]
		public void ANodeThatSaysItsOwnPositionGetsNoStampedOne() {
			GraphNode Stamped(bool speaksOwn) => new GraphNode {
				Id = ControlId.Structural("n"),
				Vtable = new NodeVtable { Announcements = new[] { NodeAnnouncement.Static("Entry") }, SpeaksOwnPosition = speaksOwn },
				PositionIndex = 2,
				PositionCount = 5,
			};
			GraphAnnouncer.PositionText = (index, count) => index + " of " + count;
			try {
				Assert.Equal("Entry, 2 of 5", GraphAnnouncer.LeafText(Stamped(false)));
				Assert.Equal("Entry", GraphAnnouncer.LeafText(Stamped(true)));
			} finally {
				GraphAnnouncer.PositionText = null;
			}
		}

		[Fact]
		public void TextsAScreenJoinsItselfFollowTheSameRule() {
			Assert.Equal("Tile, 1x1, Increases Duplicant runspeed. Missing resources: Raw Mineral",
				GraphAnnouncer.Join(new[] { "Tile", "1x1", null, "Increases Duplicant runspeed.", "Missing resources: Raw Mineral" }));
		}

		[Fact]
		public void AfterASentenceEndTheNextPartFollowsWithASpaceAlone() {
			// A message's text, then its link count: parts joined to parts.
			var message = new GraphNode {
				Id = ControlId.Structural("m"),
				Vtable = new NodeVtable { Announcements = new[] { NodeAnnouncement.Static("Duplicants are mopping."), NodeAnnouncement.Static("2 links") } },
			};
			Assert.Equal("Duplicants are mopping. 2 links", GraphAnnouncer.LeafText(message));
			// A line ending in a question mark or an exclamation mark, then the stamped position.
			GraphNode Stamped(string label) => new GraphNode {
				Id = ControlId.Structural("n"),
				Vtable = new NodeVtable { Announcements = new[] { NodeAnnouncement.Static(label) } },
				PositionIndex = 1,
				PositionCount = 7,
			};
			GraphAnnouncer.PositionText = (index, count) => index + " of " + count;
			try {
				Assert.Equal("Plant domestication. 1 of 7", GraphAnnouncer.LeafText(Stamped("Plant domestication.")));
				Assert.Equal("Ready? 1 of 7", GraphAnnouncer.LeafText(Stamped("Ready?")));
				Assert.Equal("Go! 1 of 7", GraphAnnouncer.LeafText(Stamped("Go!")));
				// Anything else still takes the comma.
				Assert.Equal("Planting, 1 of 7", GraphAnnouncer.LeafText(Stamped("Planting")));
			} finally {
				GraphAnnouncer.PositionText = null;
			}
		}

		[Fact]
		public void InSubmenusAGroupSaysItLeadsIntoOneAndItsNameWhenSteppedInto() {
			var group = Node("Base");
			group.Expandable = true;
			group.Expanded = true;
			var line = Node("Ladder", group);
			var outside = Node("Dig");
			GraphAnnouncer.ExpandedStateText = expanded => expanded ? "expanded" : "collapsed";
			GraphAnnouncer.SubmenuText = () => "submenu";
			try {
				Assert.Equal("Base, submenu", GraphAnnouncer.LeafText(group));
				// Stepping on from another submenu into this one: its name alone, then the line.
				Assert.Equal("Base, Ladder", GraphAnnouncer.Compose(outside, line));
			} finally {
				GraphAnnouncer.ExpandedStateText = null;
				GraphAnnouncer.SubmenuText = null;
			}
		}
	}
}
