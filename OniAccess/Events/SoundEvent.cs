namespace OniAccess.Events {
	/// <summary>
	/// An event whose line comes with one of the game's interface sounds. The
	/// sound plays when the dispatcher takes the event up, which it does only
	/// for an event that is switched on and not held back by a load: a switched
	/// off event makes no sound either.
	/// </summary>
	public sealed class SoundEvent: ModEvent {
		private readonly string _text;
		private readonly string _sound;

		public SoundEvent(EventDef def, string text, string sound, EventPlace? place) : base(def) {
			_text = text;
			_sound = sound;
			Place = place;
		}

		public override EventPlace? Place { get; }

		public override string GetMessage() {
			KFMOD.PlayUISound(GlobalAssets.GetSound(_sound));
			return _text;
		}
	}
}
