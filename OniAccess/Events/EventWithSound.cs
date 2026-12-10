namespace OniAccess.Events {
	/// <summary>
	/// An event whose line comes with one of the game's interface sounds. The
	/// sound plays when the dispatcher takes the event up, which it does only
	/// for an event that is switched on and not held back by a load: a switched
	/// off event makes no sound either. <c>stillTrue</c>, where given, says
	/// whether what happened still holds when the event is taken up (a line
	/// held over a load); when it does not, the event is dropped.
	/// </summary>
	public sealed class EventWithSound: ModEvent {
		private readonly string _text;
		private readonly string _sound;
		private readonly System.Func<bool> _stillTrue;

		public EventWithSound(EventDef def, string text, string sound, EventPlace? place, System.Func<bool> stillTrue = null) : base(def) {
			_text = text;
			_sound = sound;
			_stillTrue = stillTrue;
			Place = place;
		}

		public override bool Visible => _stillTrue == null || _stillTrue();

		public override EventPlace? Place { get; }

		public override string GetMessage() {
			Play(_sound);
			return _text;
		}

		/// <summary>Plays one of the game's interface sounds by name. A test replaces it.</summary>
		public static System.Action<string> Play = name => KFMOD.PlayUISound(GlobalAssets.GetSound(name));
	}
}
