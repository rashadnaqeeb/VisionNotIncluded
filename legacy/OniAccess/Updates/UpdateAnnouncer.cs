using OniAccess.Handlers;
using OniAccess.Handlers.Screens;
using OniAccess.Speech;

namespace OniAccess.Updates {
	/// <summary>
	/// Speaks the launch update check's result once, queued a few seconds after
	/// the main menu handler first becomes active, so the menu's own announcement
	/// (and any boot dialog stacked over the menu) comes first. Disables itself
	/// once it has spoken or the check finished with nothing to say.
	/// </summary>
	public class UpdateAnnouncer: UnityEngine.MonoBehaviour {
		private const float DelaySeconds = 3f;

		private float _menuReachedAt = -1f;

		private void Update() {
			if (_menuReachedAt < 0f) {
				if (HandlerStack.ActiveHandler is MainMenuHandler)
					_menuReachedAt = UnityEngine.Time.unscaledTime;
				return;
			}
			// Held while the mod is toggled off, so the message is not dropped.
			if (UnityEngine.Time.unscaledTime - _menuReachedAt < DelaySeconds || !SpeechPipeline.IsActive)
				return;
			// Read Finished before taking the result: a check that finished after
			// TakeUpdate looked would otherwise be mistaken for a quiet one.
			bool finished = UpdateCheck.Finished;
			if (UpdateCheck.TakeUpdate()) {
				SpeechPipeline.SpeakQueued(STRINGS.ONIACCESS.SPEECH.MOD_OUT_OF_DATE);
				enabled = false;
			} else if (finished) {
				enabled = false;
			}
		}
	}
}
