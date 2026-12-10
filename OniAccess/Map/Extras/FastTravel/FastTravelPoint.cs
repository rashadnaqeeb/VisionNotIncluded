namespace OniAccess.Map.Extras {
	/// <summary>
	/// One named fast travel point. Persisted to YAML in the colony folder: the
	/// property names are the file's format and must not change. Cell is on
	/// the shared grid; WorldId keeps each asteroid's list apart.
	/// Public, as the YAML serializer needs.
	/// </summary>
	public sealed class FastTravelPoint {
		public string Id { get; set; }
		public string Name { get; set; }
		public int WorldId { get; set; }
		public int Cell { get; set; }
	}
}
