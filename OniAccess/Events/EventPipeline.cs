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
	/// ("Stress x3").</item>
	/// <item>Lines are ordered by their event's priority, then by arrival.</item>
	/// </list>
	/// Speech is the callback. The pipeline never interrupts: that is the
	/// caller's speech function, which queues. Whether an event is switched on is decided before a
	/// line gets here, by <see cref="EventDispatcher"/>.
	/// </summary>
	public sealed class EventPipeline {
		/// <summary>How long lines are gathered before they are spoken, in seconds.</summary>
		public const double BatchSeconds = 0.2;

		private readonly List<EventLine> _pending = new List<EventLine>();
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
			foreach (int index in order) {
				var line = lines[index];
				Speak(line.Count > 1 ? Repeated(line.Text, line.Count) : line.Text);
			}
		}

		/// <summary>Drop what is waiting to be spoken.</summary>
		public void DropPending() => _pending.Clear();

		/// <summary>Drop what is waiting (the colony is gone).</summary>
		public void Clear() => _pending.Clear();

		// Identical lines of one event that follow each other become the first of them. Lines
		// that came between keep them apart, so what happened is never heard out of order: a
		// status gained, ended and gained again is three lines, not "x2" and then "ended".
		private static List<EventLine> Collapse(List<EventLine> pending) {
			var result = new List<EventLine>(pending.Count);
			foreach (var line in pending) {
				var last = result.Count > 0 ? result[result.Count - 1] : null;
				if (last != null && last.Event == line.Event && last.Text == line.Text) {
					last.Count += line.Count;
					continue;
				}
				result.Add(line);
			}
			return result;
		}
	}
}
