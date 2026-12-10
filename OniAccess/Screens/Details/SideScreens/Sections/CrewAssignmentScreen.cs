using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;
using CREW = STRINGS.UI.UISIDESCREENS.ASSIGNMENTGROUPCONTROLLER;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The rocket crew (<c>AssignmentGroupControllerSideScreen</c>), the
	/// secondary screen the pilot and crew side screen's edit crew button
	/// opens. Its name is the game's title and the number assigned. The
	/// duplicants on the rocket's world come under "Available", those on other
	/// worlds under the game's "Offworld". A row says the duplicant's name, the
	/// game's pilot designation, and assigned or unassigned; Enter clicks the
	/// row's toggle and says the new state and the crew's size.
	///
	/// The game reuses its rows by position and sorts them on every refresh,
	/// so a line takes its identity from the duplicant the row's portrait
	/// shows, and membership is read from the passenger module.
	/// </summary>
	internal sealed class CrewAssignmentScreen: SecondaryScreen<AssignmentGroupControllerSideScreen> {
		public CrewAssignmentScreen(AssignmentGroupControllerSideScreen view) : base(view) { }

		protected override object Subject(AssignmentGroupControllerSideScreen view) => view.target;

		public override string ScreenName =>
			base.ScreenName + ", " + string.Format(STRINGS.ONIACCESS.SKILLS.ASSIGNED, View.target.GetMembers().Count);

		protected override void Build(GraphBuilder b, AssignmentGroupControllerSideScreen view) {
			var here = new List<Row>();
			var away = new List<Row>();
			// The world the game compares with (RefreshRows): the rocket's interior.
			var world = RocketWorld(view.target);
			foreach (var go in view.identityRowMap) {
				if (!go.activeSelf) continue;
				var refs = go.GetComponent<HierarchyReferences>();
				var minion = (MinionAssignablesProxy)refs.GetReference<CrewPortrait>("Portrait").identityObject;
				var row = new Row {
					Minion = minion,
					Toggle = refs.GetReference<MultiToggle>("Toggle"),
					Name = refs.GetReference<LocText>("Label"),
					Designation = refs.GetReference<LocText>("Designation"),
				};
				(minion.GetTargetGameObject().GetMyWorld().ParentWorldId == world.ParentWorldId ? here : away).Add(row);
			}

			b.BeginStop("crew");
			b.PushContext(STRINGS.ONIACCESS.CREW_SCREEN.AVAILABLE);
			foreach (var row in here) b.AddItem(ControlId.Referenced(row.Minion, "crew"), Line(view.target, row, offworld: false));
			b.PopContext();
			if (away.Count > 0) {
				b.PushContext(CREW.OFFWORLD);
				foreach (var row in away) b.AddItem(ControlId.Referenced(row.Minion, "crew"), Line(view.target, row, offworld: true));
				b.PopContext();
			}
		}

		private static WorldContainer RocketWorld(AssignmentGroupController target) {
			var door = target.GetComponent<ClustercraftExteriorDoor>();
			return door != null ? door.GetInteriorDoor().GetMyWorld() : target.GetMyWorld();
		}

		private sealed class Row {
			public MinionAssignablesProxy Minion;
			public MultiToggle Toggle;
			public LocText Name;
			public LocText Designation;
		}

		private static NodeVtable Line(AssignmentGroupController target, Row row, bool offworld) {
			var minion = row.Minion;
			var name = row.Name;
			var designation = row.Designation;
			System.Func<string> label = () => {
				string text = Spoken.Text(name);
				// Off-world rows carry "Offworld" here, which their heading already says.
				string pilot = offworld ? null : Spoken.Text(designation);
				return Spoken.IsBlank(pilot) ? text : text + ", " + pilot;
			};
			System.Func<string> state = () => target.CheckMinionIsMember(minion)
				? (string)STRINGS.ONIACCESS.STATES.ASSIGNED : (string)STRINGS.ONIACCESS.STATES.UNASSIGNED;
			var toggle = row.Toggle;
			var node = GraphNodes.Switch(label, state, () => Press.Click(toggle), announceOnActivate: false);
			node.StateText = () => state() + ", " + string.Format(STRINGS.ONIACCESS.CREW_SCREEN.TOTAL_FORMAT, target.GetMembers().Count);
			node.Target = toggle;
			// The toggle's tooltip says only "assign" or "unassign", and for a
			// duplicant on another world that it is on another world.
			return node.WithTooltip(offworld ? () => (string)CREW.TOOLTIPS.DIFFERENT_WORLD : (System.Func<string>)null);
		}

		// The game closes it with the same button that opened it.
		protected override void Close(AssignmentGroupControllerSideScreen view) {
			foreach (var side in Details.sideScreens) {
				if (side.screenInstance is AssignPilotAndCrewSideScreen crew && crew.gameObject.activeInHierarchy) {
					Press.Click(crew.editCrewButton);
					return;
				}
			}
			// The game clears the crew screen when the pilot and crew screen hides.
			Log.Error("The crew assignment is open with no pilot and crew side screen to close it with");
		}
	}
}
