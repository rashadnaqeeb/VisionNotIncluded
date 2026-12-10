namespace OniAccess.Screens.Details {
	/// <summary>
	/// A count in words with the singular string for one: "1 item", "3 items".
	/// The plural strings are the released ones with "{0}"; each has a
	/// separate string for one, so neither is reworded.
	/// </summary>
	internal static class Counted {
		public static string Of(int count, string one, string many) =>
			count == 1 ? one : string.Format(many, count);
	}
}
