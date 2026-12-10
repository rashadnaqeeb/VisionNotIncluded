using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Skip;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>
	/// The utility skip's step rule: whether a skip in a utility overlay
	/// carries on from one cell's piece into the next. Reading pieces off
	/// the grid needs the game; the rule does not.
	/// </summary>
	public class UtilityPieceTests {
		private const UtilityConnections Horizontal
			= UtilityConnections.Left | UtilityConnections.Right;

		private static UtilityPiece Built(UtilityConnections connections,
				bool junction = false) {
			return new UtilityPiece {
				Present = true,
				Connections = connections,
				Junction = junction,
			};
		}

		private static UtilityPiece Planned(string prefab,
				UtilityConnections connections = Horizontal) {
			return new UtilityPiece {
				Present = true,
				Blueprint = true,
				Prefab = prefab == null ? default : new Tag(prefab),
				Connections = connections,
			};
		}

		[Fact]
		public void StraightLineContinues() {
			Assert.True(
				UtilityPiece.Continues(Built(Horizontal), Built(Horizontal),
					StepDirection.Right));
		}

		// Direction matters: the pieces touch left-right, not up-down
		[Fact]
		public void PerpendicularStepStops() {
			Assert.False(
				UtilityPiece.Continues(Built(Horizontal), Built(Horizontal),
					StepDirection.Up));
		}

		// A pipe ending beside another pipe it does not join
		[Fact]
		public void UnjoinedNeighborStops() {
			Assert.False(
				UtilityPiece.Continues(Built(Horizontal),
					Built(UtilityConnections.Right), StepDirection.Right));
		}

		[Fact]
		public void EnteringJunctionStops() {
			Assert.False(
				UtilityPiece.Continues(Built(Horizontal),
					Built(Horizontal | UtilityConnections.Up, junction: true),
					StepDirection.Right));
		}

		[Fact]
		public void LeavingJunctionContinues() {
			Assert.True(
				UtilityPiece.Continues(
					Built(Horizontal | UtilityConnections.Up, junction: true),
					Built(Horizontal), StepDirection.Right));
		}

		// The skip lands on the corner or end, not the cell past it
		[Fact]
		public void EnteringCornerStops() {
			Assert.False(
				UtilityPiece.Continues(Built(Horizontal),
					Built(UtilityConnections.Left | UtilityConnections.Up),
					StepDirection.Right));
		}

		[Fact]
		public void EnteringEndStops() {
			Assert.False(
				UtilityPiece.Continues(Built(Horizontal),
					Built(UtilityConnections.Left), StepDirection.Right));
		}

		[Fact]
		public void LeavingCornerContinues() {
			Assert.True(
				UtilityPiece.Continues(
					Built(UtilityConnections.Right | UtilityConnections.Up),
					Built(Horizontal), StepDirection.Right));
		}

		[Fact]
		public void LineIntoEmptyStops() {
			Assert.False(
				UtilityPiece.Continues(Built(Horizontal), UtilityPiece.None,
					StepDirection.Right));
		}

		[Fact]
		public void EmptyIntoEmptyContinues() {
			Assert.True(
				UtilityPiece.Continues(UtilityPiece.None, UtilityPiece.None,
					StepDirection.Right));
		}

		[Fact]
		public void BuiltIntoBlueprintStops() {
			Assert.False(
				UtilityPiece.Continues(Built(Horizontal),
					Planned("LiquidConduit"), StepDirection.Right));
		}

		[Fact]
		public void BlueprintPrefabChangeStops() {
			Assert.False(
				UtilityPiece.Continues(Planned("LiquidConduit"),
					Planned("InsulatedLiquidConduit"), StepDirection.Right));
		}

		// A planned bridge's middle carries no prefab of its own
		[Fact]
		public void BlueprintIntoBlueprintBridgeContinues() {
			Assert.True(
				UtilityPiece.Continues(Planned("LiquidConduit"),
					Planned(null), StepDirection.Right));
		}

		[Fact]
		public void ReplacementEdgeStops() {
			var replaced = Built(Horizontal);
			replaced.Replacement = new Tag("InsulatedLiquidConduit");
			Assert.False(
				UtilityPiece.Continues(Built(Horizontal), replaced,
					StepDirection.Right));
		}
	}
}
