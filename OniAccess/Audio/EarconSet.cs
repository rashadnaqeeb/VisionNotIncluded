namespace OniAccess.Audio {
	/// <summary>
	/// One kind of landing earcon: whether it plays in an overlay, its
	/// setting and volume, and the clips it plays for a cell.
	/// </summary>
	internal abstract class EarconSet {
		public abstract bool IsEnabled { get; }
		public abstract float Volume { get; }
		public abstract bool IsActive(HashedString overlayMode);

		/// <summary>Add this cell's batches, each begun with <see cref="EarconBatches.Begin"/>.</summary>
		public abstract void AddBatches(int cell, EarconBatches into);
	}

	/// <summary>
	/// The earcon sequence for one cell as it is built: batches of clips
	/// played together, 50 ms apart, each at its set's volume.
	/// </summary>
	internal sealed class EarconBatches {
		public const float BatchDelaySeconds = 0.05f;

		private readonly Sequencer _sequencer;
		private bool _any;

		/// <summary>The volume of the set adding batches now.</summary>
		public float Volume;

		public EarconBatches(Sequencer sequencer) {
			_sequencer = sequencer;
		}

		public void Reset() => _any = false;

		/// <summary>Start a batch: the clips added after this play together.</summary>
		public void Begin() {
			if (_any) _sequencer.Wait(BatchDelaySeconds);
			_any = true;
		}

		public void Clip(string name) {
			if (AudioLibrary.TryGet(name, out var sound)) _sequencer.Play(sound, name, Volume);
		}
	}
}
