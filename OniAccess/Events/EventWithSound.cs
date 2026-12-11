namespace OniAccess.Events {
	/// <summary>
	/// An event whose line comes with one of the game's interface sounds. The
	/// sound plays when the dispatcher takes the event up, so an
	/// event held over a load sounds when it is spoken, and a dropped one not at all.
	/// </summary>
	public sealed class EventWithSound: ModEvent {
		private readonly string _text;
		private readonly string _sound;
		public EventWithSound(EventDef def, string text, string sound) : base(def) {
			_text = text;
			_sound = sound;
		}

		public override string GetMessage() {
			Play(_sound);
			return _text;
		}

		/// <summary>Plays one of the game's interface sounds by name. A test replaces it.</summary>
		public static System.Action<string> Play = name => KFMOD.PlayUISound(GlobalAssets.GetSound(name));
	}
}
