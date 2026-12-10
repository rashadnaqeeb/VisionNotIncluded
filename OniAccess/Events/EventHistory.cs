using System.Collections.Generic;

namespace OniAccess.Events {
	/// <summary>
	/// The history of spoken events: one line per event, oldest first, each with the time it was
	/// spoken and the place it happened at when it has one. It keeps the last <see cref="Capacity"/>.
	///
	/// The player starts at the newest line: the first step, either way, reads it, the next step
	/// back the event before it. The line they stepped to stays theirs until a new event comes,
	/// which puts them back at the newest.
	/// </summary>
	public sealed class EventHistory {
		public const int Capacity = 200;

		private readonly List<EventRecord> _lines = new List<EventRecord>();
		private int _position;

		// The player has stepped to a line since the last event.
		private bool _stepped;

		public int Count => _lines.Count;

		/// <summary>Every line kept, oldest first.</summary>
		public IReadOnlyList<EventRecord> Lines => _lines;

		/// <summary>The line the player is on, or null when there is none.</summary>
		public EventRecord? Current => _lines.Count == 0 ? (EventRecord?)null : _lines[_position];

		/// <summary>Where a jump goes: the place of the line stepped to, else the newest line that
		/// has a place.</summary>
		public EventPlace? JumpPlace {
			get {
				if (_stepped) return _lines[_position].Place;
				for (int i = _lines.Count - 1; i >= 0; i--)
					if (_lines[i].Place != null) return _lines[i].Place;
				return null;
			}
		}

		public void Append(EventRecord line) {
			_lines.Add(line);
			if (_lines.Count > Capacity) _lines.RemoveAt(0);
			_position = _lines.Count - 1;
			_stepped = false;
		}

		/// <summary>One line back (-1) or on (1). At either end the player stays where they are.</summary>
		public void Step(int by) {
			if (_lines.Count == 0) return;
			int to = _position + by;
			if (_stepped && to >= 0 && to < _lines.Count) _position = to;
			_stepped = true;
		}

		public void Reset() {
			_lines.Clear();
			_position = 0;
			_stepped = false;
		}
	}
}
