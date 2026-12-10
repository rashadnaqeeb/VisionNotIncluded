using OniAccess.Speech;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine.Video;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The game's video player: the tutorial videos, the intro on the first
	/// launch and the victory cinematics. While a video plays the mod speaks its
	/// timed descriptions (<see cref="VideoDescriptions"/>) as the clip reaches
	/// each one, queued behind whatever is being said.
	///
	/// An unskippable video shows nothing to press, so nothing is listed. Once
	/// the game shows its close button (a skippable video from the start, a
	/// victory sequence when its loop begins) the screen lists the text over the
	/// video, Close and Proceed. Escape is the game's: it stops a skippable
	/// video or a slideshow.
	///
	/// The intro on the first launch opens over the main menu, and the game
	/// sorts it above the main menu (a modal screen), so it keeps the focus
	/// while it plays.
	/// </summary>
	public sealed class VideoPlayerScreen: GameScreen<VideoScreen> {
		public VideoPlayerScreen(VideoScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.VIDEO.PLAYING;

		// The clip the description cursor belongs to, and how many of its lines
		// have been spoken. The screen's own state: the descriptions already
		// said in this playing of the clip.
		private VideoClip _clip;
		private int _spoken;

		public override void OnPush() {
			base.OnPush();
			_clip = null;
			_spoken = 0;
			// The game's own sound for the video, lowered so the descriptions are
			// heard over it. The game makes one sound instance per video it plays.
			if (View.audioHandle.isValid()) View.audioHandle.setVolume(0.3f);
		}

		public override void OnUpdate() {
			base.OnUpdate();
			var player = View.videoPlayer;
			if (!player.gameObject.activeInHierarchy || player.clip == null) return; // a slideshow
			if (player.clip != _clip) {
				_clip = player.clip;
				_spoken = 0;
			}
			var lines = VideoDescriptions.For(_clip.name);
			if (lines == null) return;
			// A looping clip starts its time again; its lines are spoken once.
			double time = player.time;
			while (_spoken < lines.Count && lines[_spoken].time <= time) {
				Tts.Speak(lines[_spoken].text(), SpeechKind.Event);
				_spoken++;
			}
		}

		protected override void Build(GraphBuilder b, VideoScreen view) {
			// While the video cannot be skipped there is nothing to press.
			if (!Press.Shown(view.closeButton)) return;
			b.BeginStop("video");
			// The text over the video (the victory message, a tutorial's title),
			// its parts in the game's order.
			if (Press.Shown(view.overlayContainer)) b.Line("overlay", () => Overlay(view));
			// The close button is a picture with no tooltip.
			b.Button(view.closeButton, () => Named(view.closeButton, () => global::STRINGS.UI.TOOLTIPS.CLOSETOOLTIP));
			b.Button(view.proceedButton);
		}

		// The overlay's texts joined: with a comma, except after a label that
		// ends in a colon ("Tutorial: DUPLICANT MOVEMENT").
		private static string Overlay(VideoScreen view) {
			var sb = new System.Text.StringBuilder();
			foreach (var text in view.overlayContainer.GetComponentsInChildren<LocText>(includeInactive: false)) {
				string part = Spoken.Text(text);
				if (Spoken.IsBlank(part)) continue;
				if (sb.Length > 0) sb.Append(sb[sb.Length - 1] == ':' ? " " : ", ");
				sb.Append(part.Trim());
			}
			return sb.ToString();
		}

		private static string Named(KButton button, System.Func<string> fallback) {
			string text = Spoken.Texts(button);
			if (Spoken.IsBlank(text)) text = Spoken.Tooltip(button);
			return Spoken.IsBlank(text) ? fallback() : text;
		}
	}
}
