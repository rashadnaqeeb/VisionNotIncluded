using System;
using System.Collections.Generic;
using OniAccess.Util;

namespace OniAccess.Events {
	/// <summary>
	/// The one way out for what the game does by itself. It collects <see cref="ModEvent"/>s and
	/// takes them up once per frame, in arrival order, so an event's line is never worked out in
	/// the middle of the game method that raised it. Each event that is switched on
	/// (<see cref="EventRegistry"/>) hands its line to the <see cref="EventPipeline"/>, which
	/// gathers lines for a moment, collapses identical ones, orders them, and passes each to
	/// speech and to the <see cref="History"/>.
	///
	/// It never interrupts: <see cref="Speak"/> queues behind what is being said. Nothing raised
	/// while a save loads is spoken or kept, and the history starts over with each load.
	///
	/// The dispatcher knows no speech, no clock and no game: <see cref="Speak"/>,
	/// <see cref="Now"/> and <see cref="Loading"/> are set before <see cref="Start"/>.
	/// </summary>
	public static class EventDispatcher {
		private static readonly List<ModEvent> _raised = new List<ModEvent>();
		private static EventPipeline _pipeline;
		private static double _hushedUntil;

		/// <summary>Speak one line. Must queue, never interrupt.</summary>
		public static Action<string> Speak { get; set; }

		/// <summary>A clock in seconds that does not stop with the game's pause.</summary>
		public static Func<double> Now { get; set; }

		/// <summary>True while a scene is loading, or the mod is switched off: nothing is spoken
		/// and nothing waits. The history is kept; it is emptied when the game swaps scenes
		/// (<see cref="SceneLoading"/>), since its places belong to one colony.</summary>
		public static Func<bool> Loading { get; set; }

		/// <summary>True from a load until the game has run for a moment (a loaded save starts
		/// paused). The game is restoring its state through the code that otherwise raises some
		/// events: one that is <see cref="EventDef.GatedAtLoad"/> is dropped now, one that is
		/// <see cref="EventDef.HeldAtLoad"/> waits until the game runs, and every other is spoken
		/// as it happens.</summary>
		public static Func<bool> Settling { get; set; }

		/// <summary>The history of spoken events. Null until <see cref="Start"/>.</summary>
		public static EventHistory History { get; private set; }

		/// <summary>After the settings have loaded: the pipeline and the history.</summary>
		public static void Start() {
			if (Speak == null || Answer == null || Now == null || Loading == null || Settling == null)
				throw new InvalidOperationException("EventDispatcher.Speak, Answer, Now, Loading and Settling must be set before Start");
			History = new EventHistory();
			_pipeline = new EventPipeline {
				Repeated = (text, count) => string.Format(STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT, text, count),
				Speak = Speak,
				Record = History.Append,
			};
		}

		/// <summary>Announce an event. Its line is asked for on the next <see cref="Tick"/>.</summary>
		public static void Raise(ModEvent e) {
			if (e == null) throw new ArgumentNullException(nameof(e));
			if (Loading() || Now() < _hushedUntil) return;
			if (e.Def.GatedAtLoad && Settling()) return;
			_raised.Add(e);
		}

		/// <summary>Announce an event whose text is known now. <paramref name="text"/> is already
		/// localized: the game's text, or a <c>LocString</c> of the mod. <paramref name="place"/> is
		/// where the history can jump to. <paramref name="detail"/> is kept in the history only.</summary>
		public static void Raise(EventDef def, string text, EventPlace? place = null, string detail = null)
			=> Raise(new TextEvent(def, text, place, detail));

		/// <summary>The speech of an event that answers a key the player just pressed (the game's
		/// pause or speed hotkey, cancelling a tool). Must interrupt. Set before <see cref="Start"/>.</summary>
		public static Action<string> Answer { get; set; }

		/// <summary>Announce an event that is the answer to a key the player just pressed. The
		/// raiser knows that; nothing else can. It is spoken at once, as any answer to a key is,
		/// cutting off what was being said, and it does not wait in the batch. It still has its
		/// switch and its line in the history. Only a scene load or the mod being off silences
		/// it: just after a load, before the game has run, the player's keys are still answered.</summary>
		public static void RaiseAsAnswer(EventDef def, string text, EventPlace? place = null) {
			if (Loading()) return;
			if (!EventRegistry.Enabled(def) || string.IsNullOrEmpty(text)) return;
			Answer(text);
			History.Append(new EventRecord(text, Now(), place));
		}

		/// <summary>Every frame: take up what was raised, speak what is due.</summary>
		public static void Tick() {
			if (Loading()) {
				_raised.Clear();
				_pipeline.Clear();
				return;
			}
			bool settling = Settling();
			double now = Now();
			// Only what is present now: an event raised while another's line is worked out waits
			// for the next tick. What is held waits here while the game settles, and is asked for
			// its line once the game runs.
			int n = _raised.Count;
			int kept = 0;
			for (int i = 0; i < n; i++) {
				var e = _raised[i];
				if (settling && e.Def.HeldAtLoad) _raised[kept++] = e;
				else Dispatch(e, now);
			}
			_raised.RemoveRange(kept, n - kept);
			_pipeline.Tick(now);
		}

		/// <summary>The game is about to swap scenes: what was raised, what waits to be spoken
		/// and the history all belong to the game being left. A tick cannot be relied on to see
		/// the load (<see cref="Loading"/> is true for part of one frame, after the module's
		/// tick), so this is called at the swap itself.</summary>
		public static void SceneLoading() => Forget();

		private static void Forget() {
			_raised.Clear();
			_pipeline.Clear();
			History.Reset();
		}

		private static void Dispatch(ModEvent e, double now) {
			try {
				if (!EventRegistry.Enabled(e.Def) || !e.Visible) return;
				string text = e.GetMessage();
				if (string.IsNullOrEmpty(text)) return;
				_pipeline.Raise(new EventLine(e.Def, text) {
					Detail = e.Detail,
					Place = e.Place,
					Silent = e.Silent,
					Unrecorded = e.Unrecorded,
				}, now);
			} catch (Exception ex) {
				// The player loses this announcement.
				Log.Error("[events] " + e.Def.Key + " could not be announced: " + ex);
			}
		}

		/// <summary>Drop the lines that are waiting to be spoken and stay silent for a moment: a
		/// screen is about to say what they lead up to.</summary>
		public static void Hush(double seconds) {
			_raised.Clear();
			_pipeline.DropPending();
			_hushedUntil = Now() + seconds;
		}

		/// <summary>Back to the state before <see cref="Start"/> (module Dispose).</summary>
		public static void Dispose() {
			_raised.Clear();
			_pipeline = null;
			_hushedUntil = 0;
			History = null;
		}

		private sealed class TextEvent: ModEvent {
			private readonly string _text;

			public TextEvent(EventDef def, string text, EventPlace? place, string detail) : base(def) {
				_text = text;
				Place = place;
				Detail = detail;
			}

			public override string GetMessage() => _text;
			public override EventPlace? Place { get; }
			public override string Detail { get; }
		}
	}
}
