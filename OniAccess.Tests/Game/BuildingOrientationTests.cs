using System.Runtime.Serialization;
using OniAccess.GameHelpers;
using Xunit;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>How a building's rotation is named, and which buildings are
	/// read from their input end. The naming of a transit tube crossing asks
	/// the building's prefab for a component, which needs the game.</summary>
	public class BuildingOrientationTests {
		private static string Up => STRINGS.ONIACCESS.BUILD_MENU.ORIENT_UP;
		private static string Right => STRINGS.ONIACCESS.BUILD_MENU.ORIENT_RIGHT;
		private static string Down => STRINGS.ONIACCESS.BUILD_MENU.ORIENT_DOWN;
		private static string Left => STRINGS.ONIACCESS.BUILD_MENU.ORIENT_LEFT;
		private static string Horizontal => STRINGS.ONIACCESS.BUILD_MENU.ORIENT_HORIZONTAL;
		private static string Vertical => STRINGS.ONIACCESS.BUILD_MENU.ORIENT_VERTICAL;

		// A building definition with only the fields the helpers read. The
		// game's is a Unity asset, which cannot be constructed offline.
		private static BuildingDef Def(int width, int height, ObjectLayer layer = ObjectLayer.Building) {
			var def = (BuildingDef)FormatterServices.GetUninitializedObject(typeof(BuildingDef));
			def.WidthInCells = width;
			def.HeightInCells = height;
			def.ObjectLayer = layer;
			return def;
		}

		[Fact]
		public void EachPermittedRotationNamesItsOrientations() {
			// Full rotation: the way the building points.
			Assert.Equal(Up, BuildingOrientation.GetOrientationName(Orientation.Neutral, PermittedRotations.R360));
			Assert.Equal(Right, BuildingOrientation.GetOrientationName(Orientation.R90, PermittedRotations.R360));
			Assert.Equal(Down, BuildingOrientation.GetOrientationName(Orientation.R180, PermittedRotations.R360));
			Assert.Equal(Left, BuildingOrientation.GetOrientationName(Orientation.R270, PermittedRotations.R360));

			// A quarter turn only: upright or on its side.
			Assert.Equal(Vertical, BuildingOrientation.GetOrientationName(Orientation.Neutral, PermittedRotations.R90));
			Assert.Equal(Horizontal, BuildingOrientation.GetOrientationName(Orientation.R90, PermittedRotations.R90));

			// Mirrored left to right.
			Assert.Equal(Right, BuildingOrientation.GetOrientationName(Orientation.Neutral, PermittedRotations.FlipH));
			Assert.Equal(Left, BuildingOrientation.GetOrientationName(Orientation.FlipH, PermittedRotations.FlipH));

			// Mirrored top to bottom.
			Assert.Equal(Up, BuildingOrientation.GetOrientationName(Orientation.Neutral, PermittedRotations.FlipV));
			Assert.Equal(Down, BuildingOrientation.GetOrientationName(Orientation.FlipV, PermittedRotations.FlipV));
		}

		[Fact]
		public void AnUnknownOrientationReadsUp() {
			Assert.Equal(Up, BuildingOrientation.GetOrientationName((Orientation)99, PermittedRotations.R360));
		}

		[Fact]
		public void AHorizontalFlowBuildingIsNamedAQuarterTurnClockwise() {
			// Unrotated, its contents flow left to right, so it points right.
			Assert.Equal(Right, BuildingOrientation.GetOrientationName(Orientation.Neutral, PermittedRotations.R360, horizontalFlow: true));
			Assert.Equal(Down, BuildingOrientation.GetOrientationName(Orientation.R90, PermittedRotations.R360, horizontalFlow: true));
			Assert.Equal(Left, BuildingOrientation.GetOrientationName(Orientation.R180, PermittedRotations.R360, horizontalFlow: true));
			Assert.Equal(Up, BuildingOrientation.GetOrientationName(Orientation.R270, PermittedRotations.R360, horizontalFlow: true));
		}

		[Fact]
		public void AReverseFlowBuildingIsNamedAQuarterTurnTheOtherWay() {
			Assert.Equal(Left, BuildingOrientation.GetOrientationName(Orientation.Neutral, PermittedRotations.R360, horizontalFlow: true, reverseFlow: true));
			Assert.Equal(Up, BuildingOrientation.GetOrientationName(Orientation.R90, PermittedRotations.R360, horizontalFlow: true, reverseFlow: true));
			Assert.Equal(Right, BuildingOrientation.GetOrientationName(Orientation.R180, PermittedRotations.R360, horizontalFlow: true, reverseFlow: true));
			Assert.Equal(Down, BuildingOrientation.GetOrientationName(Orientation.R270, PermittedRotations.R360, horizontalFlow: true, reverseFlow: true));
		}

		[Fact]
		public void AHeavyWattJointPlateIsHorizontalOrVertical() {
			// It rotates a full turn, but its two ends are alike.
			var plate = Def(3, 1);
			plate.BuildLocationRule = BuildLocationRule.HighWattBridgeTile;
			plate.PermittedRotations = PermittedRotations.R360;
			Assert.Equal(Horizontal, BuildingOrientation.GetOrientationName(Orientation.Neutral, plate));
			Assert.Equal(Vertical, BuildingOrientation.GetOrientationName(Orientation.R90, plate));
			Assert.Equal(Horizontal, BuildingOrientation.GetOrientationName(Orientation.R180, plate));
			Assert.Equal(Vertical, BuildingOrientation.GetOrientationName(Orientation.R270, plate));
		}

		[Fact]
		public void WideBuildingsThatCarrySomethingAcrossAreHorizontalFlow() {
			var bridge = Def(3, 1);
			bridge.InputConduitType = ConduitType.Liquid;
			bridge.OutputConduitType = ConduitType.Liquid;
			Assert.True(BuildingOrientation.IsHorizontalFlowBuilding(bridge));

			var wireBridge = Def(3, 1);
			wireBridge.BuildLocationRule = BuildLocationRule.WireBridge;
			Assert.True(BuildingOrientation.IsHorizontalFlowBuilding(wireBridge));

			var redirector = Def(2, 1);
			redirector.UseHighEnergyParticleInputPort = true;
			redirector.UseHighEnergyParticleOutputPort = true;
			Assert.True(BuildingOrientation.IsHorizontalFlowBuilding(redirector));

			// A gate of any shape.
			Assert.True(BuildingOrientation.IsHorizontalFlowBuilding(Def(1, 1, ObjectLayer.LogicGate)));

			// Wide with nothing to carry, and a pump that is as tall as it is wide.
			Assert.False(BuildingOrientation.IsHorizontalFlowBuilding(Def(3, 1)));
			var pump = Def(2, 2);
			pump.InputConduitType = ConduitType.None;
			pump.OutputConduitType = ConduitType.Liquid;
			Assert.False(BuildingOrientation.IsHorizontalFlowBuilding(pump));
		}

		[Fact]
		public void OnlyATallFullyRotatableBuildingWithBothPortsIsVerticalFlow() {
			BuildingDef Valve() {
				var def = Def(1, 2);
				def.InputConduitType = ConduitType.Gas;
				def.OutputConduitType = ConduitType.Gas;
				def.PermittedRotations = PermittedRotations.R360;
				return def;
			}

			Assert.True(BuildingOrientation.IsVerticalFlowBuilding(Valve()));
			Assert.True(BuildingOrientation.IsFlowBuilding(Valve()));
			Assert.False(BuildingOrientation.IsHorizontalFlowBuilding(Valve()));

			var notRotatable = Valve();
			notRotatable.PermittedRotations = PermittedRotations.Unrotatable;
			Assert.False(BuildingOrientation.IsFlowBuilding(notRotatable));

			var noOutput = Valve();
			noOutput.OutputConduitType = ConduitType.None;
			Assert.False(BuildingOrientation.IsFlowBuilding(noOutput));

			var square = Valve();
			square.WidthInCells = 2;
			Assert.False(BuildingOrientation.IsFlowBuilding(square));
		}

		[Fact]
		public void AFlowBuildingsInputEndIsItsDeclaredPortOrItsLeftmostCell() {
			// A valve declares its input port.
			var valve = Def(1, 2);
			valve.InputConduitType = ConduitType.Liquid;
			valve.OutputConduitType = ConduitType.Liquid;
			valve.PermittedRotations = PermittedRotations.R360;
			valve.UtilityInputOffset = new CellOffset(0, 1);
			valve.PlacementOffsets = new[] { new CellOffset(0, 0), new CellOffset(0, 1) };
			Assert.Equal(new CellOffset(0, 1), BuildingOrientation.FlowInputOffset(valve));

			// A gate and a wire bridge declare none: the leftmost cell, wherever
			// it stands in the list.
			var gate = Def(2, 2, ObjectLayer.LogicGate);
			gate.UtilityInputOffset = new CellOffset(5, 5);
			gate.PlacementOffsets = new[] { new CellOffset(1, 0), new CellOffset(0, 0), new CellOffset(-1, 0) };
			Assert.Equal(new CellOffset(-1, 0), BuildingOrientation.FlowInputOffset(gate));
		}

		// Every bridge and joint plate runs left to right unrotated; one test says
		// when it runs up and down, for the readout, the skips and placement alike.
		[Fact]
		public void ABridgeTurnedAQuarterRunsVertically() {
			Assert.False(BuildingOrientation.IsTurnedVertical(Orientation.Neutral));
			Assert.True(BuildingOrientation.IsTurnedVertical(Orientation.R90));
			Assert.False(BuildingOrientation.IsTurnedVertical(Orientation.R180));
			Assert.True(BuildingOrientation.IsTurnedVertical(Orientation.R270));
		}
	}
}
