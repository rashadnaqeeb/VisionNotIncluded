using System;
using System.Collections.Generic;

namespace OniAccess.Events {
	/// <summary>
	/// Everything between "an event has a line to say" and "the line is spoken". No Unity and no
	/// game types, so the rules are unit tested without the game:
	/// <list type="bullet">
	/// <item>Lines are gathered for <see cref="BatchSeconds"/> from the first one, so things the game
	/// fires together are ordered and collapsed together.</item>
	/// <item>Identical lines of one event become one line with a count ("Stress x3"); the first
	/// place among them is kept.</item>
	/// <item>Lines are ordered by their event's priority, then by arrival.</item>
	/// <item>A line an event with a repeat time spoke that recently, about the same place, is dropped.</item>
	/// </list>
	/// Speech and the history are the two callbacks. The pipeline never interrupts: that is the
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

		/// <summary>Keep one line in the history: its final text, the time and its place.</summary>
		public Action<EventRecord> Record { get; set; }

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
				string text = line.Count > 1 ? Repeated(line.Text, line.Count) : line.Text;
				if (!line.Unrecorded) {
					string kept = string.IsNullOrEmpty(line.Detail) ? text : text + ". " + line.Detail;
					Record(new EventRecord(kept, now, line.Place));
				}
				if (!line.Silent) Speak(text);
			}
		}

		/// <summary>Drop what is waiting to be spoken, unspoken and unkept.</summary>
		public void DropPending() => _pending.Clear();

		/// <summary>Drop what is waiting and what was remembered (the colony is gone).</summary>
		public void Clear() {
			_pending.Clear();
			_spokenAt.Clear();
		}

		// Identical lines of one event, spoken and kept the same way, become the first of them.
		private static List<EventLine> Collapse(List<EventLine> pending) {
			var result = new List<EventLine>(pending.Count);
			var seen = new Dictionary<(EventDef, bool, bool, string), EventLine>();
			foreach (var line in pending) {
				var key = (line.Event, line.Silent, line.Unrecorded, line.Text);
				if (seen.TryGetValue(key, out var first)) {
					first.Count += line.Count;
					if (first.Place == null) first.Place = line.Place;
					if (string.IsNullOrEmpty(first.Detail)) first.Detail = line.Detail;
					continue;
				}
				seen[key] = line;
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
