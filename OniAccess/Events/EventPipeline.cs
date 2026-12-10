using System;
using System.Collections.Generic;

namespace OniAccess.Events {
	/// <summary>
	/// Everything between "an event has a line to say" and "the line is spoken". No Unity and no
	/// game types, so the rules are unit tested without the game:
	/// <list type="bullet">
	/// <item>Lines are gathered for <see cref="BatchSeconds"/> from the first one, so things the game
	/// fires together are ordered and collapsed together.</item>
	/// <item>Identical lines of one event that follow each other become one line with a count
	/// ("Stress x3"); the first
	/// place among them is kept, for the repeat rule.</item>
	/// <item>Lines are ordered by their event's priority, then by arrival.</item>
	/// <item>A line an event with a repeat time spoke that recently, about the same place, is dropped.</item>
	/// </list>
	/// Speech is the callback. The pipeline never interrupts: that is the
	/// caller's speech function, which queues. Whether an event is switched on is decided before a
	/// line gets here, by <see cref="EventDispatcher"/>.
	/// </summary>
	public sealed class EventPipeline {
		/// <summary>How long lines are gathered before they are spoken, in seconds.</summary>
		public const double BatchSeconds = 0.2;

		private readonly List<EventLine> _pending = new List<EventLine>();
		private readonly Dictionary<(EventDef, string, EventPlace?), double> _spokenAt = new Dictionary<(EventDef, string, EventPlace?), double>();
		private double _batchStart;

		/// <summary>The text of a line that stands for several: text and count.</summary>
		public Func<string, int, string> Repeated { get; set; } = (text, count) => text + " x" + count;

		/// <summary>Speak one line. Must queue, never interrupt.</summary>
		public Action<string> Speak { get; set; }

		public int PendingCount => _pending.Count;

		/// <summary>Take a line. <paramref name="now"/> is any clock in seconds that does not stop
		/// with the game's pause.</summary>
		public void Raise(EventLine line, double now) {
			if (_pending.Count == 0) _batchStart = now;
			_pending.Add(line);
		}

		/// <summary>Speak what has waited long enough. Call every frame.</summary>
		public void Tick(double now) {
			if (_pending.Count == 0 || now < _batchStart + BatchSeconds) return;
			Flush(now);
		}

		/// <summary>Speak everything that is waiting, now.</summary>
		public void Flush(double now) {
			if (_pending.Count == 0) return;
			var lines = Collapse(_pending);
			_pending.Clear();
			// A stable sort: List.Sort is not, so order by priority and then by position.
			var order = new List<int>(lines.Count);
			for (int i = 0; i < lines.Count; i++) order.Add(i);
			order.Sort((a, b) => {
				int byPriority = lines[a].Event.Priority.CompareTo(lines[b].Event.Priority);
				return byPriority != 0 ? byPriority : a.CompareTo(b);
			});
			Forget(now);
			foreach (int index in order) {
				var line = lines[index];
				if (TooSoon(line, now)) continue;
				Speak(line.Count > 1 ? Repeated(line.Text, line.Count) : line.Text);
			}
		}

		/// <summary>Drop what is waiting to be spoken.</summary>
		public void DropPending() => _pending.Clear();

		/// <summary>Drop what is waiting and what was remembered (the colony is gone).</summary>
		public void Clear() {
			_pending.Clear();
			_spokenAt.Clear();
		}

		// Identical lines of one event that follow each other become the first of them. Lines
		// that came between keep them apart, so what happened is never heard out of order: a
		// status gained, ended and gained again is three lines, not "x2" and then "ended".
		private static List<EventLine> Collapse(List<EventLine> pending) {
			var result = new List<EventLine>(pending.Count);
			foreach (var line in pending) {
				var last = result.Count > 0 ? result[result.Count - 1] : null;
				if (last != null && last.Event == line.Event && last.Text == line.Text) {
					last.Count += line.Count;
					if (last.Place == null) last.Place = line.Place;
					continue;
				}
				result.Add(line);
			}
			return result;
		}

		private bool TooSoon(EventLine line, double now) {
			double window = line.Event.RepeatSeconds;
			if (window <= 0) return false;
			// Per place: two buildings of one kind in the same trouble are two things, with the same text.
			var key = (line.Event, line.Text, line.Place);
			if (_spokenAt.TryGetValue(key, out double at) && now - at < window) return true;
			_spokenAt[key] = now;
			return false;
		}

		// Remembered lines are only needed for as long as the longest repeat time; an hour is
		// longer than any, and keeps the table from growing for a whole session.
		private void Forget(double now) {
			if (_spokenAt.Count < 256) return;
			var old = new List<(EventDef, string, EventPlace?)>();
			foreach (var pair in _spokenAt)
				if (now - pair.Value > 3600) old.Add(pair.Key);
			foreach (var key in old) _spokenAt.Remove(key);
		}
	}
}
