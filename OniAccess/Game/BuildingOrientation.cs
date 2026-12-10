namespace OniAccess.GameHelpers {
	/// <summary>
	/// How a building's rotation is named, and which buildings carry something
	/// from an input end to an output end (bridges, gates, valves): those are
	/// anchored and described from their input end.
	/// </summary>
	public static class BuildingOrientation {
		/// <summary>Whether a building that runs left to right unrotated (every
		/// bridge, the joint plates) runs up and down in this orientation.</summary>
		public static bool IsTurnedVertical(Orientation orientation) =>
			orientation == Orientation.R90 || orientation == Orientation.R270;

		public static string GetOrientationName(
				Orientation orientation, BuildingDef def) {
			if (def.BuildLocationRule == BuildLocationRule.HighWattBridgeTile)
				return IsTurnedVertical(orientation)
					? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_VERTICAL
					: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_HORIZONTAL;
			if (def.BuildingComplete.GetComponent<TravelTubeBridge>() != null)
				return orientation == Orientation.Neutral
					? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_HORIZONTAL
					: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_VERTICAL;
			bool isHorizontalFlow = IsHorizontalFlowBuilding(def);
			bool isReverseFlow = isHorizontalFlow
				&& def.UseHighEnergyParticleInputPort
				&& def.UseHighEnergyParticleOutputPort;
			return GetOrientationName(
				orientation, def.PermittedRotations,
				isHorizontalFlow, isReverseFlow);
		}

		public static string GetOrientationName(
				Orientation orientation, PermittedRotations permitted,
				bool horizontalFlow = false, bool reverseFlow = false) {
			switch (permitted) {
				case PermittedRotations.R90:
					return orientation == Orientation.Neutral
						? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_VERTICAL
						: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_HORIZONTAL;
				case PermittedRotations.FlipH:
					return orientation == Orientation.FlipH
						? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_LEFT
						: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_RIGHT;
				case PermittedRotations.FlipV:
					return orientation == Orientation.FlipV
						? (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_DOWN
						: (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_UP;
				default:
					if (reverseFlow) {
						orientation = orientation switch {
							Orientation.R90 => Orientation.Neutral,
							Orientation.R180 => Orientation.R90,
							Orientation.R270 => Orientation.R180,
							_ => Orientation.R270,
						};
					} else if (horizontalFlow) {
						orientation = orientation switch {
							Orientation.R90 => Orientation.R180,
							Orientation.R180 => Orientation.R270,
							Orientation.R270 => Orientation.Neutral,
							_ => Orientation.R90,
						};
					}
					switch (orientation) {
						case Orientation.R90: return (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_RIGHT;
						case Orientation.R180: return (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_DOWN;
						case Orientation.R270: return (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_LEFT;
						default: return (string)STRINGS.ONIACCESS.BUILD_MENU.ORIENT_UP;
					}
			}
		}

		/// <summary>
		/// Returns the placement offset with minimum x — the input end of a
		/// horizontal flow building at Neutral orientation.
		/// </summary>
		public static CellOffset InputEndOffset(BuildingDef def) {
			int minX = int.MaxValue;
			CellOffset result = default;
			foreach (var offset in def.PlacementOffsets) {
				if (offset.x < minX) {
					minX = offset.x;
					result = offset;
				}
			}
			return result;
		}

		public static bool IsHorizontalFlowBuilding(BuildingDef def) {
			if (def.ObjectLayer == ObjectLayer.LogicGate)
				return true;
			if (def.WidthInCells <= def.HeightInCells)
				return false;
			if (def.InputConduitType != ConduitType.None || def.OutputConduitType != ConduitType.None)
				return true;
			if (def.BuildLocationRule == BuildLocationRule.WireBridge
				|| def.BuildLocationRule == BuildLocationRule.HighWattBridgeTile)
				return true;
			if (def.UseHighEnergyParticleInputPort && def.UseHighEnergyParticleOutputPort)
				return true;
			return false;
		}

		/// <summary>
		/// A vertical flow-through building: taller than wide, fully
		/// rotatable, with conduit input and output at opposite ends.
		/// Matches the valve family (valves, limit valves, shutoffs)
		/// and no other game buildings.
		/// </summary>
		public static bool IsVerticalFlowBuilding(BuildingDef def) {
			return def.WidthInCells < def.HeightInCells
				&& def.InputConduitType != ConduitType.None
				&& def.OutputConduitType != ConduitType.None
				&& def.PermittedRotations == PermittedRotations.R360;
		}

		/// <summary>
		/// Flow buildings anchor the cursor, extents, and port descriptions
		/// on their input-end cell instead of the bottom-left corner.
		/// </summary>
		public static bool IsFlowBuilding(BuildingDef def) {
			return IsHorizontalFlowBuilding(def) || IsVerticalFlowBuilding(def);
		}

		/// <summary>
		/// Unrotated input-end cell of a flow building. Vertical flow
		/// buildings always declare their input via UtilityInputOffset;
		/// horizontal flow includes logic gates and wire bridges, which
		/// do not, so their input end is the leftmost placement offset.
		/// </summary>
		public static CellOffset FlowInputOffset(BuildingDef def) {
			return IsVerticalFlowBuilding(def)
				? def.UtilityInputOffset
				: InputEndOffset(def);
		}
	}
}
