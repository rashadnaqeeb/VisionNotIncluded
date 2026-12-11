namespace OniAccess.Audio {
	/// <summary>
	/// The landing earcons of a cell, in order: temperature band, passability,
	/// utility presence. A new cell cancels the sequence still waiting and
	/// stops its channels; a sequence that has played out rings on.
	///
	/// Also the one-shot clip a game event plays (the Auto-Sweeper's pickup),
	/// on its own channel: a cursor move neither cancels it nor is cancelled
	/// by it, and a second one-shot stops the first.
	/// </summary>
	internal static class EarconScheduler {
		private static readonly Sequencer _sequence = new Sequencer("earcons");
		private static readonly Sequencer _oneShot = new Sequencer("one-shot") { Holds = true };
		private static readonly EarconBatches _batches = new EarconBatches(_sequence);
		private static readonly TemperatureBandEarconSet _temperatureBand = new TemperatureBandEarconSet();
		private static readonly EarconSet[] _sets = {
			_temperatureBand,
			new PassabilityEarconSet(),
			new UtilityPresenceEarconSet(),
		};

		public static void PlayForCell(int cell, HashedString overlayMode) {
			_sequence.Cancel();
			_batches.Reset();
			foreach (var set in _sets) {
				if (!set.IsActive(overlayMode) || !set.Setting.On) continue;
				_batches.Volume = set.Setting.Volume;
				set.AddBatches(cell, _batches);
			}
			_sequence.Start();
		}

		public static void PlayOneShot(string clipName, float volume) {
			if (!AudioLibrary.TryGet(clipName, out var sound)) return;
			_oneShot.Cancel();
			_oneShot.Play(sound, clipName, volume);
			_oneShot.Start();
		}

		/// <summary>The next band earcon compares with nothing.</summary>
		public static void ResetTransitionState() => _temperatureBand.Reset();

		public static void CancelAll() => _sequence.Cancel();

		public static void Tick() {
			_sequence.Tick();
		}

		/// <summary>Everything stopped, the one-shot too, and the history forgotten.</summary>
		public static void StopAll() {
			_sequence.Cancel();
			_oneShot.Cancel();
			_temperatureBand.Reset();
		}
	}
}
