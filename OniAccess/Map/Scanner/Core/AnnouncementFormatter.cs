namespace OniAccess.Map.Scanner.Core {
	/// <summary>
	/// The scanner's lines: "{name}, {distance}, {i} of {n}", with the detail
	/// (an element's mass) after the distance, and no distance on the reference
	/// place itself. The count is always spoken: it says how many there are.
	/// </summary>
	public static class AnnouncementFormatter {
		public static string FormatInstance(string name, string distance, string detail, int index, int count) {
			string position = string.Format((string)STRINGS.ONIACCESS.SCANNER.INSTANCE_OF, index, count);
			bool hasDistance = !string.IsNullOrEmpty(distance);
			if (!string.IsNullOrEmpty(detail)) {
				return hasDistance
					? string.Format((string)STRINGS.ONIACCESS.SCANNER.INSTANCE_WITH_DISTANCE_MASS, name, distance, detail, position)
					: string.Format((string)STRINGS.ONIACCESS.SCANNER.INSTANCE_NO_DISTANCE_MASS, name, detail, position);
			}
			return hasDistance
				? string.Format((string)STRINGS.ONIACCESS.SCANNER.INSTANCE_WITH_DISTANCE, name, distance, position)
				: string.Format((string)STRINGS.ONIACCESS.SCANNER.INSTANCE_NO_DISTANCE, name, position);
		}

		/// <summary>A name with its count where it covers more than one place: "12 Sandstone".</summary>
		public static string WithCount(int count, string name) =>
			count > 1 ? string.Format((string)STRINGS.ONIACCESS.SCANNER.CLUSTER_LABEL, count, name) : name;
	}
}
