namespace OniAccess.Screens.Details {
	/// <summary>
	/// A count in words with the singular string for one: "1 item", "3 items".
	/// The string for many has a "{0}" for the count; the one for one has none.
	/// </summary>
	internal static class Counted {
		public static string Of(int count, string one, string many) =>
			count == 1 ? one : string.Format(many, count);
	}
}
