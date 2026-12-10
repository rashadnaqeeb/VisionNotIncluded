using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace OniAccess.Map.Scanner.Core {
	/// <summary>
	/// The tester's stopwatch over one scanner key: the key is cut into named
	/// stages, each with its time and what it allocated. Debug only: every call
	/// to <see cref="Begin"/> and <see cref="Mark"/> is compiled out of a release
	/// build.
	///
	/// A mark closes the stage that ran since the mark before it. A stage marked
	/// more than once in a key (a source scanned for several categories) is
	/// summed. A source's own marks are named "source.part"; the mark with the
	/// source's bare name is what was left of its scan after them.
	/// </summary>
	public static class ScanProbe {
		public struct Stage {
			public string Name;
			public double Milliseconds;
			public long Bytes;
			/// <summary>What the stage made (entries, items), where it says.</summary>
			public int Count;
		}

		private static readonly List<Stage> _stages = new List<Stage>();
		private static long _startTicks, _lastTicks, _startBytes, _lastBytes;
		private static int _collections;

		public static IReadOnlyList<Stage> Stages => _stages;

		[Conditional("DEBUG")]
		public static void Begin() {
			_stages.Clear();
			_collections = GC.CollectionCount(0);
			_startBytes = _lastBytes = GC.GetTotalMemory(false);
			_startTicks = _lastTicks = Stopwatch.GetTimestamp();
		}

		[Conditional("DEBUG")]
		public static void Mark(string stage, int count = 0) {
			long ticks = Stopwatch.GetTimestamp();
			long bytes = GC.GetTotalMemory(false);
			double ms = (ticks - _lastTicks) * 1000.0 / Stopwatch.Frequency;
			int index = -1;
			for (int i = 0; i < _stages.Count; i++)
				if (_stages[i].Name == stage) index = i;
			if (index < 0) {
				_stages.Add(new Stage { Name = stage, Milliseconds = ms, Bytes = bytes - _lastBytes, Count = count });
			} else {
				var s = _stages[index];
				s.Milliseconds += ms;
				s.Bytes += bytes - _lastBytes;
				s.Count += count;
				_stages[index] = s;
			}
			// The probe's own work is in no stage.
			_lastBytes = GC.GetTotalMemory(false);
			_lastTicks = Stopwatch.GetTimestamp();
		}

		/// <summary>Since <see cref="Begin"/>.</summary>
		public static double TotalMilliseconds => (Stopwatch.GetTimestamp() - _startTicks) * 1000.0 / Stopwatch.Frequency;

		/// <summary>Allocated since <see cref="Begin"/>; meaningless when <see cref="Collected"/>.</summary>
		public static long TotalBytes => GC.GetTotalMemory(false) - _startBytes;

		/// <summary>A garbage collection ran since <see cref="Begin"/>: the byte counts are wrong.</summary>
		public static bool Collected => GC.CollectionCount(0) != _collections;

		/// <summary>"12.3 ms, 456 KB: elements.flood 5.1 ms 0 KB, elements 0.4 ms 120 KB /12323, ..."</summary>
		public static string Report() {
			var text = new StringBuilder();
			text.Append(TotalMilliseconds.ToString("0.00")).Append(" ms, ");
			text.Append(Collected ? "a collection ran" : (TotalBytes / 1024) + " KB");
			text.Append(':');
			foreach (var s in _stages) {
				text.Append(' ').Append(s.Name).Append(' ').Append(s.Milliseconds.ToString("0.00")).Append(" ms ")
					.Append(s.Bytes / 1024).Append(" KB");
				if (s.Count != 0) text.Append(" /").Append(s.Count);
				text.Append(',');
			}
			return text.ToString().TrimEnd(',');
		}
	}
}
