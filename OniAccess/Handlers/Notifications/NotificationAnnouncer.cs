using System;
using System.Collections.Generic;

using OniAccess.Speech;

namespace OniAccess.Handlers.Notifications {
	/// <summary>
	/// Announces new notifications via SpeechPipeline with a 200ms quiet-window.
	/// Same-title notifications collapse into "{title} x{count}".
	/// Different-title notifications queue FIFO.
	///
	/// Called from TileCursorHandler.Tick() each frame. Each new arrival resets
	/// the timer, so the flush only fires after 200ms of silence.
	///
	/// During load phase (before first unpause), notifications accumulate without
	/// flushing. On first unpause, everything is announced in one batch, then
	/// normal 200ms batching takes over.
	/// </summary>
	internal sealed class NotificationAnnouncer {
		private const float BatchWindowSeconds = 0.2f;
		private const float FirstBatchWindowSeconds = 1.0f;

		private readonly NotificationTracker _tracker;
		private bool _batchPending;
		private float _batchStart;
		private bool _loadPhase = true;
		private bool _firstFlush = true;

		/// <summary>
		/// Tracks the last-announced group counts by titleText. On flush, only groups
		/// with new or increased counts are announced. This avoids re-announcing
		/// notifications that are still showing. A removal lowers the count in silence.
		/// </summary>
		private readonly Dictionary<string, int> _knownCounts = new Dictionary<string, int>();

		/// <summary>
		/// Injectable time source for offline testing. Defaults to Unity unscaledTime.
		/// </summary>
		internal static Func<float> TimeSource = () => UnityEngine.Time.unscaledTime;

		/// <summary>
		/// Injectable pause check for offline testing. Defaults to SpeedControlScreen.
		/// </summary>
		internal static Func<bool> IsPaused = () =>
			SpeedControlScreen.Instance != null && SpeedControlScreen.Instance.IsPaused;

		internal NotificationAnnouncer(NotificationTracker tracker) {
			_tracker = tracker;
			_tracker.OnChanged += OnChanged;
		}

		internal void Detach() {
			_tracker.OnChanged -= OnChanged;
		}

		private void OnChanged() {
			LowerKnownCounts();
			if (!_tracker.HasNew) return;
			_batchPending = true;
			_batchStart = TimeSource();
		}

		internal void Tick() {
			if (_loadPhase) {
				if (IsPaused()) return;
				_loadPhase = false;
				_batchPending = true;
				_batchStart = TimeSource();
				return;
			}
			if (!_batchPending) return;
			float window = _firstFlush ? FirstBatchWindowSeconds : BatchWindowSeconds;
			if (TimeSource() - _batchStart < window) return;
			_firstFlush = false;
			Flush();
		}

		private void Flush() {
			_batchPending = false;
			_tracker.ClearNew();

			var groups = _tracker.Groups;
			bool first = true;
			for (int i = 0; i < groups.Count; i++) {
				var group = groups[i];
				_knownCounts.TryGetValue(group.TitleText, out int knownCount);

				if (group.Count <= knownCount) continue;

				string text;
				if (group.Count > 1)
					text = string.Format(
						(string)STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT,
						group.TitleText, group.Count);
				else
					text = group.TitleText;

				if (first) {
					SpeechPipeline.SpeakInterrupt(text);
					first = false;
				} else {
					SpeechPipeline.SpeakQueued(text);
				}

				_knownCounts[group.TitleText] = group.Count;
			}
		}

		/// <summary>
		/// Brings the known counts down to what is still showing, so an alert that
		/// ended is announced when it comes back.
		/// </summary>
		private void LowerKnownCounts() {
			var known = new Dictionary<string, int>(_knownCounts);
			_knownCounts.Clear();
			foreach (var group in _tracker.Groups)
				if (known.TryGetValue(group.TitleText, out int count))
					_knownCounts[group.TitleText] = Math.Min(count, group.Count);
		}
	}
}
